# Zevn Shell 0.1.3 — draf catatan rilis

Rilis ini menambah satu halaman baru untuk melihat kondisi server, dan membuat
panel log jauh lebih enak dibaca saat mencari satu masalah di ribuan baris.

Draf: nomor di `VERSION` belum diubah, dan installer 0.1.3 belum dibangun.

## Yang baru

### Halaman Monitoring

Menu **Monitoring** memantau semua host di project aktif, satu koneksi SSH per host:

- Angka CPU (persen dan load), RAM, disk akar, serta kecepatan jaringan masuk dan
  keluar.
- Sampel tiap 3 detik selama halaman terbuka; grafik CPU menyimpan 60 sampel
  terakhir (3 menit).
- Badge **LIVE**, **MENGHUBUNGKAN**, atau **GAGAL**. Host yang gagal punya tombol
  coba lagi dan menampilkan pesan penyebabnya.
- Baris ringkas OS, jumlah core, uptime, dan load dari server.
- Posisi gulir dipertahankan saat angka diperbarui, jadi kartu tidak melompat ke atas.

### Live Logs

- Kode warna ANSI dari server ditampilkan sesuai aslinya, bukan teks mentah.
- Filter tingkat **Semua / ERROR / WARN** dan kotak pencarian yang menyaring baris
  tanpa peka huruf besar/kecil; baris yang cocok ditandai dan jumlahnya ditampilkan.
- Tombol **Ke akhir** muncul saat Anda menggulir ke atas. Gulir otomatis tetap
  berhenti selama Anda membaca baris lama, lalu lanjut lagi setelah kembali ke dasar.
- Tombol **Ekspor** menyimpan seluruh isi buffer ke berkas teks (tanpa kode warna).

### Perbaikan

- Penulisan file lewat SFTP, termasuk simpan `.env`, kini memakai file sementara di
  server. Bila koneksi putus di tengah jalan, file lama tidak lagi setengah tertimpa,
  dan file sementara dibersihkan saat penulisan gagal.
- Pesan kegagalan koneksi SSH diterjemahkan ke bahasa Indonesia beserta langkah
  perbaikannya: batas waktu, port ditolak, host tidak terjangkau, nama host tidak
  ditemukan, dan koneksi ditutup server.

## Unduhan

| Berkas | Arsitektur |
| --- | --- |
| `Zevn-Shell-0.1.3-Windows-x64-Setup.exe` | Windows x64 (Intel/AMD) |
| `Zevn-Shell-0.1.3-Windows-arm64-Setup.exe` | Windows on ARM |

Persyaratan: Windows 10 versi 2004 (build 19041) atau lebih baru, x64 atau ARM64.
Terminal SSH memakai OpenSSH Client bawaan Windows; bila belum ada, aplikasi
menampilkan petunjuk pemasangannya.

Installer belum ditandatangani secara digital, jadi Windows SmartScreen bisa
menampilkan peringatan "Unknown publisher" saat pertama dijalankan. Pilih
**More info → Run anyway** bila Anda sudah mengunduh berkas dari halaman rilis resmi
repo ini.

## Meningkatkan dari 0.1.2

Pasang installer di atas versi lama; vault, host, project, dan pengaturan perangkat
tetap dipakai. Tidak ada migrasi data yang perlu dijalankan. Aplikasi memeriksa rilis
terbaru di GitHub, sehingga versi 0.1.2 akan menawarkan pembaruan ke 0.1.3.

## Catatan

- Monitoring dan filter log belum diuji end-to-end ke server SSH nyata pada rilis
  ini; keduanya baru dicoba dengan data demo.
- Monitoring hanya membaca host milik project yang sedang aktif.
- Ekspor log menulis isi buffer yang sedang dipegang aplikasi, bukan seluruh isi
  berkas log di server.

Lisensi MIT — dibuat oleh Wawazer.
