//! Tes integrasi editor `.env` (`SftpClient.read_text` / `write_text`) terhadap
//! server SFTP russh di loopback.
//!
//! Yang diuji adalah klaim halaman Env: file dibaca apa adanya, file yang belum
//! ada dikenali sebagai `None`, file raksasa ditolak, isi lama disalin ke `.bak`
//! dengan izin file yang sama, dan menimpa file tidak mengubah izinnya.

#[path = "support/sftp.rs"]
mod sftp_server;

use zevn_core::{CoreError, SftpClient, SshTarget};

const OLD: &str = "# konfigurasi toko\n\
APP_NAME=Toko Zevn\n\
export DB_HOST=127.0.0.1\n\
\n\
DB_PASSWORD=rahasia-lama\n\
DEBUG=false\n";

// Sama dengan OLD, hanya satu nilai berubah — komentar, urutan, dan baris kosong utuh.
const NEW: &str = "# konfigurasi toko\n\
APP_NAME=Toko Zevn\n\
export DB_HOST=127.0.0.1\n\
\n\
DB_PASSWORD=rahasia-lama\n\
DEBUG=true\n";

#[tokio::test(flavor = "multi_thread", worker_threads = 2)]
async fn env_text_roundtrip() {
    // known_hosts tes ditulis ke folder sementara, bukan ~/.ssh milik pengguna.
    let home = std::env::temp_dir().join(format!("zevn-env-test-{}", std::process::id()));
    let _ = std::fs::remove_dir_all(&home);
    let root = home.join("root");
    std::fs::create_dir_all(root.join("srv/toko")).unwrap();
    std::fs::write(root.join("srv/toko/.env"), OLD).unwrap();
    unsafe { std::env::set_var("HOME", &home) };

    let modes = sftp_server::FsState::default();
    modes.set("/srv/toko/.env", 0o640);
    let srv = sftp_server::serve(root.clone(), modes.clone()).await;

    let target = SshTarget {
        hostname: "127.0.0.1".into(),
        port: srv.port,
        username: "tester".into(),
        password: Some("rahasia".into()),
        private_key: None,
        passphrase: None,
        use_agent: false,
        proxy: None,
    };
    let c = SftpClient::connect(target).await.expect("connect");

    // Baca file yang ada: isi apa adanya, termasuk komentar dan baris kosong.
    assert_eq!(
        c.read_text("/srv/toko/.env".into()).await.unwrap().as_deref(),
        Some(OLD)
    );

    // File belum ada → None, halaman Env menampilkannya sebagai "file baru".
    assert_eq!(c.read_text("/srv/toko/belum.env".into()).await.unwrap(), None);

    // Folder ditolak dengan pesan yang bisa dibaca pengguna.
    match c.read_text("/srv/toko".into()).await {
        Err(CoreError::Io { msg }) => assert!(msg.contains("folder"), "{msg}"),
        other => panic!("harusnya error folder, dapat {other:?}"),
    }

    // Di atas 1 MB ditolak sebelum isinya diangkut.
    std::fs::write(root.join("srv/toko/besar.env"), vec![b'a'; 1024 * 1024 + 1]).unwrap();
    match c.read_text("/srv/toko/besar.env".into()).await {
        Err(CoreError::Io { msg }) => assert!(msg.contains("1 MB"), "{msg}"),
        other => panic!("harusnya error ukuran, dapat {other:?}"),
    }

    // Simpan dengan backup: isi lama pindah ke .bak, izinnya ikut.
    let bak = c.write_text("/srv/toko/.env".into(), NEW.into(), true).await.unwrap();
    assert_eq!(bak.as_deref(), Some("/srv/toko/.env.bak"));
    assert_eq!(std::fs::read_to_string(root.join("srv/toko/.env")).unwrap(), NEW);
    assert_eq!(std::fs::read_to_string(root.join("srv/toko/.env.bak")).unwrap(), OLD);
    assert_eq!(
        modes.get("/srv/toko/.env.bak"),
        Some(0o640),
        "izin .bak harus sama dengan file aslinya"
    );
    assert_eq!(
        modes.get("/srv/toko/.env"),
        Some(0o640),
        "menimpa file tidak boleh mengubah izinnya"
    );
    // Isi baru ditulis ke `<path>.tmp` lalu diganti nama, jadi tidak ada sisa file sementara.
    assert!(
        !root.join("srv/toko/.env.tmp").exists(),
        ".tmp harus hilang setelah simpan"
    );
    let renames = modes.renames();
    assert!(
        renames.contains(&("/srv/toko/.env.tmp".to_string(), "/srv/toko/.env".to_string())),
        "rename .tmp → .env tidak tercatat: {renames:?}"
    );

    // Baca ulang mengembalikan isi baru.
    assert_eq!(
        c.read_text("/srv/toko/.env".into()).await.unwrap().as_deref(),
        Some(NEW)
    );

    // Penulisan gagal sebelum rename (server menolak tulis ke file sementara):
    // klien harus menghapus `<path>.tmp` dan tidak menyentuh file aslinya.
    modes.fail_write("/srv/toko/.env.tmp");
    let renames_before = modes.renames().len();
    match c.write_text("/srv/toko/.env".into(), "RUSAK=1\n".into(), false).await {
        Err(CoreError::Ssh { .. }) => {}
        other => panic!("harusnya error tulis, dapat {other:?}"),
    }
    assert!(
        !root.join("srv/toko/.env.tmp").exists(),
        ".tmp harus dihapus saat penulisan gagal"
    );
    assert!(
        modes.removes().contains(&"/srv/toko/.env.tmp".to_string()),
        "klien tidak mengirim hapus .tmp: {:?}",
        modes.removes()
    );
    assert_eq!(
        std::fs::read_to_string(root.join("srv/toko/.env")).unwrap(),
        NEW,
        "file asli tidak boleh berubah saat penulisan gagal"
    );
    assert_eq!(
        modes.renames().len(),
        renames_before,
        "penulisan yang gagal tidak boleh sampai rename"
    );

    // File baru: tanpa backup, file dibuat apa adanya.
    assert_eq!(
        c.write_text("/srv/toko/baru.env".into(), "A=1\nB=2\n".into(), true).await.unwrap(),
        None
    );
    assert_eq!(
        std::fs::read_to_string(root.join("srv/toko/baru.env")).unwrap(),
        "A=1\nB=2\n"
    );

    c.close().await;
    let _ = std::fs::remove_dir_all(&home);
}
