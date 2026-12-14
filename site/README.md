# Halaman promosi Zevn Shell

Situs statis `https://shell.zevn.web.id` disimpan di folder `shell-zevn/` di
akar repo. Tidak perlu build: berkas di sana dikirim apa adanya.

Lihat `shell-zevn/README.md` untuk langkah deploy dan setelan DNS.

## Isi folder ini

Folder ini hanya berisi README ini. Berkas situs lama sudah pindah ke
`shell-zevn/`:

- `public/` dihapus supaya tidak ada dua salinan situs.
- `deploy.json` dan `sites-worker.js` dihapus karena keduanya hanya menunjuk ke
  `./public` yang sudah tidak ada.

## Situs Freebuff lama

`https://zevn-shell-6hgb1m.freebuff.site/` masih hidup (balas 200) dan memakai
isi terakhir yang di-deploy. Alamat ini bukan alamat utama lagi.

Berkas deploynya sudah dihapus, jadi situs itu tidak bisa di-deploy ulang dari
folder ini. Bila nanti ingin mematikannya, hapus situs `Zevn Shell` dari
dashboard Freebuff. Bila ingin men-deploy ulang situs itu, kembalikan dulu
`public/` atau ubah `assetsDirectory` di `deploy.json` ke folder yang ada.

## Domain

`shell.zevn.web.id` ditautkan ke proyek Vercel `zevn-shell`. Di Cloudflare,
record DNS harus CNAME `shell` ke `a0486f2e684158b4.vercel-dns-017.com` dengan
proxy **DNS only** (awan abu-abu). Redirect Rule lama ke alamat freebuff harus
dimatikan.

## Isi situs

Tombol unduh menunjuk ke aset rilis GitHub 0.1.3 untuk x64 dan tag `Release`
untuk ARM64. Bila versi naik, perbarui tautan dan teks versi di
`shell-zevn/index.html`, lalu deploy ulang.
