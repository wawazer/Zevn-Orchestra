# Halaman promosi Zevn Shell

Situs statis untuk `https://shell.zevn.web.id`. Tidak perlu build: berkas di
`public/` dikirim apa adanya.

## Deploy

Produksi berjalan di Vercel, proyek `zevn-shell` (akun `wawazer`).

```
cd site/public
vercel deploy --prod --yes
```

Alamat Vercel: `https://zevn-shell.vercel.app`.

Situs Freebuff Sites (`Zevn Shell`, id `3f6b2e58-7c41-4a93-9d0b-5b1e2c4d7a10`)
masih ada, tetapi bukan alamat utama lagi. `deploy.json` dan `sites-worker.js`
hanya dipakai untuk situs itu.

## Domain

`shell.zevn.web.id` ditautkan ke proyek Vercel `zevn-shell`. Di Cloudflare,
record DNS harus CNAME `shell` ke `a0486f2e684158b4.vercel-dns-017.com` dengan
proxy **DNS only** (awan abu-abu). Redirect Rule lama ke alamat freebuff harus
dimatikan.

## Isi

Tombol unduh menunjuk ke aset rilis GitHub `Release`
(`Zevn-Shell-0.1.2-Windows-x64-Setup.exe` dan `...-arm64-...`). Bila versi
naik, perbarui tautan dan teks versi di `public/index.html`, lalu deploy ulang.
