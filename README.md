# DeskFold

> **Status: Prototype — belum final.**
> Fitur, skema konfigurasi, dan perilaku aplikasi masih bisa berubah tanpa pemberitahuan. Jangan gunakan untuk data penting tanpa backup.

DeskFold adalah utilitas tray Windows 10/11 yang menampilkan **folder asli di disk** sebagai tile di desktop, sehingga isi folder terlihat langsung dan bisa dibuka dengan satu klik — tanpa memindahkan atau menduplikasi file.

Folder tetap folder biasa di File Explorer. DeskFold hanya menambahkan lapisan overlay non-destruktif: ikon desktop asli tidak disentuh, tidak ada daftar item terpisah, dan disk adalah satu-satunya sumber kebenaran isi folder.

## Fitur

- **Tile folder di desktop** — tile 96×96 px dengan preview 2×2 entri pertama, badge `+N`, dan label nama folder (nama tampilan bisa diubah).
- **Panel folder satu klik** — panel menempel ke tile, grid 4 kolom ikon 64 px, scroll untuk folder besar, breadcrumb, navigasi subfolder, dan Backspace untuk naik satu level.
- **Tutup tanpa tombol** — klik di luar panel, tekan `Esc`, atau klik tile yang sama.
- **Drag & drop masuk** — seret file/folder dari Explorer ke tile atau panel. Move untuk volume sama, copy untuk volume berbeda, `Shift`/`Ctrl` untuk memaksa move/copy, dengan dialog konflik standar Windows.
- **Drag & drop keluar** — seret entri dari panel keluar menjadi file di desktop/folder lain.
- **Rename & hapus** — rename inline (nama file asli ikut berubah, bentrok ditolak), hapus ke Recycle Bin dengan konfirmasi inline.
- **Urutan ikon custom** — atur urutan lewat drag; disimpan di konfigurasi aplikasi, bukan di dalam folder.
- **Sinkron dengan disk** — perubahan dari Explorer langsung tercermin lewat `FileSystemWatcher`.
- **Grid tile** — tile bebas diseret dan menempel ke grid 96 px + spacing 16 px; posisi disimpan per monitor.
- **Tray & autostart** — buat tile dari menu tray, sembunyikan tampilkan tile, aktif otomatis saat login (bisa dimatikan), keluar.
- **Tahan gangguan** — single instance, config rusak dibackup lalu mulai kosong, folder hilang ditandai "Folder tidak ditemukan", akses ditolak ditangani tanpa crash.

## Persyaratan

- Windows 10 (1809+) atau Windows 11, x64
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (hanya untuk build)
- Tanpa hak administrator, tanpa installer, tanpa dependency NuGet pihak ketiga

## Build & Jalankan

```powershell
# Build
dotnet build DeskFold.sln

# Jalankan test domain
dotnet test DeskFold.sln

# Publish portable (self-contained, single-folder)
dotnet publish src/DeskFold/DeskFold.csproj -c Release -r win-x64 --self-contained true -o publish

# Jalankan
.\publish\DeskFold.exe
```

Untuk distribusi, isi folder `publish\` dapat dibungkus menjadi ZIP (dirancang agar pengguna cukup mengekstrak ZIP dan menjalankan `DeskFold.exe`).

## Cara Pakai

1. Ekstrak seluruh isi arsip ke satu folder milik sendiri (misalnya `C:\Users\<nama>\Apps\DeskFold`). Jangan jalankan langsung dari dalam ZIP.
2. Jalankan `DeskFold.exe`. Windows mungkin menampilkan peringatan SmartScreen karena binary belum ditandatangani: **More info → Run anyway**.
3. Ikon DeskFold muncul di area tray. Windows 11 sering menyembunyikannya: klik `^` lalu klik kanan ikon DeskFold.
4. Klik kanan ikon tray → **Buat tile dari folder...** → pilih folder asli di disk. Tile muncul di desktop.
5. Klik tile untuk membuka panel folder. Klik kanan tile untuk Buka / Ganti nama tampilan / Pilih folder lain / Hapus tile.
6. Menu tray berisi **Sembunyikan tile**, **Aktif otomatis saat login**, dan **Keluar**.

## Data Aplikasi

- Config: `%APPDATA%\DeskFold\config.json`
- Log: `%APPDATA%\DeskFold\deskfold.log`
- Config rusak otomatis dibackup ke `config.corrupt-<waktu>.json`
- Autostart ditulis ke registry `HKCU\...\CurrentVersion\Run` (hanya nilai ini yang ditulis ke registry)

## Struktur Repo

```
src/
  DeskFold.Core/      Domain murni (tanpa UI/filesystem nyata): order resolver, directory listing,
                      panel navigation, drop planner, grid geometry, rename guard, layout store
  DeskFold/           Aplikasi WPF: desktop layer host, tile, panel, tray, interop shell
tests/
  DeskFold.Core.Tests/  Unit test xUnit untuk modul domain
```

## Status & Batasan Prototype

- **Belum final.** API, skema config (`schemaVersion: 1`), dan perilaku UI dapat berubah.
- Window desktop-layer, OLE drag-drop nyata, tray, autostart, dan dialog konflik Windows belum diuji otomatis — verifikasi manual.
- Binary belum ditandatangani, sehingga SmartScreen bisa memperingatkan.
- Batasan sadar: tanpa elevasi admin, tanpa pencarian di panel, tanpa multi-select, tanpa sort bawaan selain urutan custom, tanpa dukungan macOS/Linux.
- Konfigurasi dan posisi tile disimpan per monitor; saat susunan monitor berubah, posisi di-clamp ke work area yang tersedia.

## Lisensi

Belum ditentukan.
