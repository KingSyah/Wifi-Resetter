# Changelog

Format mengikuti [Keep a Changelog](https://keepachangelog.com/) dan [SemVer](https://semver.org/).

## [1.1.1] - 2026-12-05

### Diperbaiki
- Error "Method not found: String.Split(Char, StringSplitOptions)" yang muncul saat ada langkah bermasalah (misalnya Reset TCP/IP), sehingga aplikasi macet berputar. Penyebabnya build yang tidak kompatibel dengan .NET Framework 4.8.

## [1.1.0] - 2026-12-05

### Ditambahkan
- Dua bahasa Indonesia / English dengan saklar `ID | EN`
- Penjelasan penyebab peringatan langsung di kartu langkah
- Tombol **Detail** berisi penjelasan, saran perbaikan, dan potongan output perintah
- Ikon aplikasi

### Diubah
- Layout lebih ringkas (600 x 468 px pada 100% DPI)
- Panel log terbuka ke samping sehingga tinggi jendela tetap
- Ringkasan akhir menampilkan jumlah peringatan

### Dihapus
- Tautan Trakteer dan hiasan di footer

## [1.0.0] - 2026-12-05

Rilis pertama versi C# native, menggantikan *Wifi Reset Script 1.0.0.2* (`.bat`).

### Ditambahkan
- Aplikasi portable satu `.exe` (WinForms, .NET Framework 4.8)
- Tombol **RESET SEKARANG** dengan 7 langkah berurutan dan status live
- Progress bar, tombol **BATALKAN**, panel log, dan tombol **Restart PC**
- Tema gelap, dukungan DPI tinggi, dan permintaan hak Administrator otomatis
- `build.bat` untuk build tanpa Visual Studio

### Diubah
- Perintah berjalan tanpa jendela CMD, output tampil di log aplikasi
- Keberhasilan akhir ditentukan dari hasil ping, bukan sekadar perintah selesai

### Dihapus
- Ketergantungan pada `.bat` dan Bat To Exe Converter
