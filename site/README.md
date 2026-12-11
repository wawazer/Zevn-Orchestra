# Halaman promosi Zevn Shell

Situs statis untuk `https://shell.zevn.web.id`. Tidak perlu build: berkas di
`public/` dikirim apa adanya.

## Deploy

Situs Freebuff Sites: `Zevn Shell`, id `3f6b2e58-7c41-4a93-9d0b-5b1e2c4d7a10`.

- `deploy.json` — manifest Sites (worker `sites-worker.js`, aset `./public`).
- `sites-worker.js` — meneruskan request ke `env.ASSETS`.

Setelah isi diubah, deploy ulang lalu periksa status terbitnya.

Domain `shell.zevn.web.id` dipasang lewat Cloudflare Redirect Rule, bukan lewat
panel Sites. Record DNS-nya A `192.0.2.1` dengan proxy aktif, lalu sebuah
Redirect Rule mengarahkan seluruh request ke `https://zevn-shell-6hgb1m.freebuff.site`.
Alamat freebuff tetap terlihat di address bar.

Tombol unduh menunjuk ke aset rilis GitHub `Release`
(`Zevn-Shell-0.1.2-Windows-x64-Setup.exe` dan `...-arm64-...`). Bila versi
naik, perbarui tautan dan teks versi di `public/index.html`.
