# shell-zevn

Situs statis untuk `https://shell.zevn.web.id`. Isinya sama dengan situs lama
`https://zevn-shell-6hgb1m.freebuff.site`, tetapi berkas di folder ini dipakai
sendiri untuk deploy ke Vercel. Tidak perlu build: berkas dikirim apa adanya.

## Deploy

Proyek Vercel: `zevn-shell` (akun `wawazer`).

```
cd shell-zevn
vercel link --project zevn-shell
vercel deploy --prod --yes
```

Jalankan perintah di folder ini, bukan di akar repo. Bila `index.html` tidak ada
di folder yang di-deploy, alamat akan membalas 404.

## Domain

`shell.zevn.web.id` ditautkan ke proyek `zevn-shell`. Di Cloudflare, record DNS
harus CNAME `shell` ke `a0486f2e684158b4.vercel-dns-017.com` dengan proxy
**DNS only** (awan abu-abu). Redirect Rule ke alamat freebuff harus mati.

## Isi

Tombol unduh menunjuk ke aset rilis GitHub 0.1.3:

- `https://github.com/wawazer/Zevn-Orchestra/releases/download/0.1.3/Zevn-Shell-0.1.2-Windows-x64-Setup.exe`
  (nama berkas aset di rilis 0.1.3 masih memakai label 0.1.2)
- ARM64 masih memakai tag `Release` (0.1.2), karena rilis 0.1.3 belum punya
  berkas arm64.

Bila versi naik, perbarui tautan dan teks versi di `index.html`, lalu deploy
ulang.
