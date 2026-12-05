# WiFi Reset

Aplikasi Windows native (C#) untuk mereset jaringan dengan satu klik. Portable, satu file `.exe`, tanpa instalasi.

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4)
![Version](https://img.shields.io/badge/version-1.1.1-brightgreen)

![](https://raw.githubusercontent.com/KingSyah/Wifi-Resetter/refs/heads/main/Screenshot.png)


## Fitur

- Reset jaringan otomatis dan berurutan lewat satu tombol
- Status live per langkah, progress bar, dan tombol pembatalan
- Peringatan dengan penjelasan penyebab dan saran perbaikan dalam bahasa sederhana
- Mendukung dua bahasa (Indonesia / English), mengikuti bahasa Windows
- Tema gelap, mendukung DPI tinggi
- Portable: tidak menulis ke registry maupun file pengaturan

## Langkah yang dijalankan

| # | Langkah | Perintah |
|---|---------|----------|
| 1 | Reset Winsock | `netsh winsock reset` |
| 2 | Reset TCP/IP | `netsh int ip reset` |
| 3 | Bersihkan cache DNS | `ipconfig /flushdns` |
| 4 | Bersihkan cache ARP | `netsh interface ip delete arpcache` |
| 5 | Lepas alamat IP | `ipconfig /release` |
| 6 | Perbarui alamat IP | `ipconfig /renew` |
| 7 | Tes koneksi | `ping -n 4 8.8.8.8` |

## Penggunaan

1. Jalankan `WifiReset.exe` dan setujui prompt UAC (wajib Administrator).
2. Klik **RESET SEKARANG**.
3. Jika ada peringatan, klik **Detail** untuk melihat penyebab dan saran.
4. Restart PC bila diminta agar reset Winsock dan TCP/IP aktif penuh.

> Koneksi internet akan terputus sebentar selama proses berjalan. Itu normal.

## Build

Membutuhkan Windows 10/11 (.NET Framework 4.8 sudah bawaan).

```bat
build.bat
```

Hasil build ada di `dist\WifiReset.exe`. Alternatif: buka `WifiReset.csproj` di Visual Studio 2019/2022.

## Struktur Proyek

```
WifiReset/
├─ src/            Kode sumber (UI, engine reset, lokalisasi)
├─ app.ico         Ikon aplikasi
├─ app.manifest    Hak Administrator + DPI aware
├─ build.bat       Build tanpa Visual Studio
├─ WifiReset.csproj
└─ CHANGELOG.md
```

## Keamanan dan Privasi

Aplikasi hanya menjalankan perintah bawaan Windows dari `System32`. Satu-satunya koneksi keluar adalah ping ke `8.8.8.8` untuk tes koneksi.

## Changelog

Lihat [CHANGELOG.md](CHANGELOG.md).

---

**English:** WiFi Reset is a portable, native C# Windows app that resets your network in one click (Winsock, TCP/IP, DNS, ARP, IP release/renew, then a ping test). Run `WifiReset.exe` as Administrator, click **RESET NOW**, and restart your PC when finished. Build with `build.bat`.

© 2026 KingSyah
