# DeskFold — PRD, glossary, ADR, diagram, dan wiring repo

## Context

Pengguna ingin aplikasi Windows yang menaruh **folder ala HP di desktop**: tile folder bisa dibuka/tutup, isinya file apa saja, tanpa mengubah desktop asli. Repo `D:/Project/desk-fold` masih kosong (bukan git repo, tanpa `.agents/prd.md`), dan belum ada PRD di vault.

Permintaan langsung: jalankan grill-me lalu **buat PRD**. Interview sudah selesai (3 ronde, semua keputusan terkunci di bawah). Plan ini mengeksekusi Phase 2–4 skill `prd-obsidian`: tulis PRD ke vault, glossary, 2 ADR, diagram archify, baris Index, lalu pointer `.agents/prd.md` + `AGENTS.md` di repo. **Tidak ada kode aplikasi dalam plan ini** — implementasi menyusul lewat `to-tickets`/`tdd` terhadap PRD.

Keputusan terkunci dari interview:

| Aspek | Keputusan |
|---|---|
| Platform | Windows 10 (1809+) & 11, x64 |
| Model | Tile di desktop, klik → panel menempel, klik luar/Esc menutup |
| Isi | File/shortcut/folder apa pun via drag-drop; file asli tidak disentuh |
| Desktop | Overlay non-destruktif; ikon asli tetap |
| Stack | C# / .NET 8 + WPF, self-contained, portable ZIP |
| Tile | Preview 2×2 + badge `+N`, label di bawah |
| Klik | Single click |
| Posisi | Snap ke grid, cell 96 px, spacing 16 px |
| Panel | Menempel ke tile, 4 kolom, ikon 64 px, scroll >12 item, hindari tepi layar |
| Item ops | Context menu, reorder via drag, drag-out ke desktop, rename inline |
| Robustness | Missing item ditandai, single instance, autostart default, clamp saat display berubah, config korup = backup + mulai kosong |
| Nama/slug | DeskFold / `desk-fold` |
| Distribusi | ZIP portable self-contained |

## Approach

Semua path absolut. Tulis persis seperti di bawah; jangan mengarang ulang isi.

### Step 1 — Buat folder proyek vault

Buat `D:/Project/002-ObsidianVault/Projects/DeskFold/` dan subfolder `ADRs/`.

### Step 2 — Tulis `D:/Project/002-ObsidianVault/Projects/DeskFold/PRD.md`

Isi file persis (frontmatter + body):

````markdown
---
project: desk-fold
title: DeskFold
status: approved
created: 2026-12-10
updated: 2026-12-10
repo: D:/Project/desk-fold
remote: ""
tags:
  - prd
---

# DeskFold — Folder HP di desktop Windows

## Problem Statement

Desktop Windows yang dipakai harian cepat penuh ikon: shortcut aplikasi kerja, file proyek yang sedang dikerjakan, installer, dan sisa unduhan. Menata manual dengan folder asli tidak menyelesaikan masalah, karena folder asli hanya terlihat sebagai satu ikon dan harus dibuka lewat Explorer — jendela baru, dua klik, lalu isinya baru terbaca. Yang dibutuhkan justru sebaliknya: isi kelompok terlihat dari desktop, dan satu klik sudah cukup untuk membukanya.

Fitur bawaan Windows tidak menyediakan ini. Fences dan sejenisnya hanya mengelompokkan ikon tanpa memperkecil jejak; folder asli di desktop tetap menampilkan satu ikon generik. Aplikasi yang sudah ada juga mengambil arah lain. AppGroup memindahkan pengelompokan ke taskbar dengan popup ala Windows 11, sehingga desktop tetap berantakan. WinLaunch membuat launchpad layar penuh, sehingga pengguna harus membuka layar lain sebelum bisa memilih aplikasi. Win11DesktopGroups sudah mendekati kebutuhan, tetapi preview tile-nya tidak menunjukkan pola isi dan penempatannya tidak punya aturan grid yang tegas.

Akibatnya, pengguna menghabiskan waktu memindai ikon satu per satu setiap kali berpindah konteks kerja, dan berhenti menata desktop karena menata berarti kehilangan akses satu klik.

## Solution

DeskFold adalah utilitas tray Windows 10/11 yang menaruh tile folder di lapisan desktop, tepat di atas wallpaper. Satu tile berukuran 96×96 px berisi preview 2×2 ikon item pertama; bila isinya lebih dari empat, muncul badge `+N` dengan sisa jumlah item. Nama folder tampil di bawah tile.

Klik sekali tile membuka panel folder yang menempel ke tile: empat kolom ikon 64 px dengan label, dapat digulir bila isinya lebih dari dua belas, dan otomatis membuka ke arah yang tidak terpotong tepi layar. Klik item menjalankan file atau aplikasi lewat shell, sama seperti membuka dari desktop. Panel tertutup saat pengguna mengklik di luar panel, menekan Esc, atau mengklik tile lagi.

Isi folder berasal dari drag-drop apa pun dari Explorer atau desktop: `.exe`, `.lnk`, `.url`, dokumen, maupun folder. File asli tidak dipindah, disalin, atau diubah; DeskFold hanya menyimpan path beserta label dan urutannya. Item dapat diurutkan ulang dengan drag, diganti namanya inline, dibuka lokasi filenya lewat menu klik kanan, dilepas dari folder tanpa menghapus file, atau diseret keluar panel menjadi shortcut di desktop.

Tile bebas diseret namun menempel ke grid 96 px dengan spacing 16 px, dan posisinya disimpan per monitor sehingga kembali ke tempat yang sama setelah restart atau logout. Desktop asli tidak disentuh: ikon asli tetap ada, dan tidak ada file pengguna yang dipindah.

Konfigurasi disimpan sebagai JSON di `%APPDATA%\DeskFold`. Aplikasi berjalan satu instance, otomatis aktif saat login (dapat dimatikan dari tray), dan didistribusikan sebagai arsip portable yang tidak memerlukan hak administrator.

## User Stories

1. Sebagai pengguna dengan desktop penuh ikon, saya ingin membuat tile folder baru dari menu tray, sehingga saya bisa mulai menata tanpa membuka aplikasi lain.
2. Sebagai pengguna, saya ingin memberi nama folder saat pertama dibuat, sehingga kelompoknya langsung dikenali.
3. Sebagai pengguna, saya ingin mengganti nama folder dengan mengklik labelnya, sehingga penamaan bisa diperbaiki kapan saja.
4. Sebagai pengguna, saya ingin melihat hingga empat ikon item pertama di dalam tile, sehingga isi folder terbaca tanpa membukanya.
5. Sebagai pengguna, saya ingin melihat badge `+N` ketika isi folder lebih dari empat item, sehingga jumlah sisanya diketahui sekilas.
6. Sebagai pengguna, saya ingin tile menampilkan ikon asli tiap file, sehingga saya mengenali item dari ikonnya, bukan dari nama generik.
7. Sebagai pengguna, saya ingin membuka panel folder dengan satu klik pada tile, sehingga membuka folder terasa seperti di ponsel.
8. Sebagai pengguna, saya ingin panel muncul menempel di dekat tile, sehingga mata tidak perlu mencari ke tengah layar.
9. Sebagai pengguna, saya ingin menutup panel dengan mengklik di luar panel, sehingga tidak perlu mencari tombol tutup.
10. Sebagai pengguna, saya ingin menutup panel dengan tombol Esc, sehingga bisa menutupnya dari keyboard.
11. Sebagai pengguna, saya ingin mengklik tile yang sama untuk menutup panel, sehingga membuka dan menutup terasa seperti satu tombol.
12. Sebagai pengguna, saya ingin mengklik item di panel untuk menjalankan file atau aplikasinya, sehingga meluncurkan sesuatu tetap satu klik.
13. Sebagai pengguna, saya ingin dokumen di dalam folder terbuka dengan aplikasi default-nya, sehingga tidak perlu memilih aplikasi setiap kali.
14. Sebagai pengguna, saya ingin shortcut `.lnk` menjalankan targetnya beserta argumen yang tersimpan, sehingga shortcut yang sudah ada tetap berfungsi.
15. Sebagai pengguna, saya ingin menyeret file, shortcut, atau folder dari Explorer ke atas tile, sehingga menambah item tidak memerlukan dialog.
16. Sebagai pengguna, saya ingin menyeret item langsung ke panel yang sedang terbuka, sehingga penambahan bisa dilakukan di dalam folder.
17. Sebagai pengguna, saya ingin menyeret beberapa file sekaligus ke satu folder, sehingga menata banyak item tidak dilakukan satu per satu.
18. Sebagai pengguna, saya ingin menyeret item di dalam panel untuk mengubah urutannya, sehingga item terpenting menempati preview 2×2 di tile.
19. Sebagai pengguna, saya ingin membuka menu klik kanan pada item berisi Buka, Buka lokasi file, dan Hapus dari folder, sehingga semua aksi item ada di satu tempat.
20. Sebagai pengguna, saya ingin menghapus item hanya melepasnya dari folder tanpa menyentuh file aslinya, sehingga tidak ada risiko kehilangan data.
21. Sebagai pengguna, saya ingin menyeret item keluar dari panel sehingga menjadi shortcut di desktop, sehingga item bisa dikeluarkan dari kelompok bila perlu.
22. Sebagai pengguna, saya ingin menyeret tile untuk memindahkannya, sehingga susunan desktop mengikuti kebiasaan saya.
23. Sebagai pengguna, saya ingin tile menempel ke grid saat dilepas, sehingga susunan tetap rapi tanpa harus presisi.
24. Sebagai pengguna, saya ingin posisi tile tersimpan per monitor dan kembali setelah restart, sehingga susunan tidak perlu diatur ulang setiap hari.
25. Sebagai pengguna dengan beberapa monitor, saya ingin tile kembali ke monitor asalnya, sehingga kelompok kerja tetap di layar kerja.
26. Sebagai pengguna, saya ingin panel membuka ke arah yang tidak terpotong tepi layar, sehingga isi panel selalu terlihat utuh.
27. Sebagai pengguna, saya ingin panel dapat digulir ketika isinya lebih dari dua belas item, sehingga folder besar tetap bisa dipakai.
28. Sebagai pengguna, saya ingin melihat item yang file-nya sudah hilang ditandai secara khusus, sehingga saya tahu mengapa item itu tidak bisa dibuka.
29. Sebagai pengguna, saya ingin membersihkan item yang hilang dari menu klik kanan, sehingga folder tidak menyimpan rujukan mati.
30. Sebagai pengguna, saya ingin DeskFold aktif otomatis saat login, sehingga tile sudah ada ketika saya mulai bekerja.
31. Sebagai pengguna, saya ingin mematikan autostart dari menu tray, sehingga aplikasi tidak selalu berjalan bila tidak diinginkan.
32. Sebagai pengguna, saya ingin membuka ulang file exe tidak membuat instance kedua, sehingga tidak ada dua set tile yang bertumpuk.
33. Sebagai pengguna, saya ingin tile tetap terlihat setelah resolusi, skala DPI, atau konfigurasi monitor berubah, sehingga tile tidak menghilang di luar layar.
34. Sebagai pengguna, saya ingin tile bisa disembunyikan sementara dari menu tray, sehingga desktop bisa dipakai tanpa tile saat butuh.
35. Sebagai pengguna, saya ingin perubahan isi folder langsung terlihat pada preview tile, sehingga preview tidak pernah basi.
36. Sebagai pengguna, saya ingin config yang rusak tidak membuat aplikasi gagal jalan, sehingga saya tetap bisa memakai aplikasi setelah kejadian tak terduga.
37. Sebagai pengguna, saya ingin tile tidak muncul di Alt+Tab dan tidak menutupi jendela aplikasi lain, sehingga aplikasi ini terasa bagian dari desktop, bukan jendela tambahan.
38. Sebagai pengguna, saya ingin menjalankan aplikasi tanpa hak administrator dan tanpa instalasi, sehingga bisa dipakai di komputer kerja yang dibatasi.
39. Sebagai pengguna, saya ingin memastikan DeskFold tidak mengubah, memindahkan, atau menghapus file asli saya, sehingga saya bisa mempercayainya untuk file penting.

## Implementation Decisions

**Stack dan distribusi.** C# / .NET 8, WPF, target `net8.0-windows`, `win-x64`, publish self-contained single-folder (bukan single-file, agar startup cepat dan ikon/asset mudah diperiksa). Tanpa dependency NuGet pihak ketiga: tray memakai `System.Windows.Forms.NotifyIcon` lewat `<UseWindowsForms>true</UseWindowsForms>`. Aplikasi berjalan tanpa hak administrator, tanpa driver, tanpa hook keyboard/mouse global.

**Modul dan tanggung jawab.**

- *App shell* — startup, single instance (named mutex + aktivasi instance lama), orkestrasi service, shutdown bersih.
- *Desktop layer host* — satu window borderless per monitor, menutup work area monitor, tanpa taskbar entry, `WS_EX_TOOLWINDOW`, z-order dijaga di bawah window biasa dan di atas wallpaper, tidak pernah topmost. Tile hidup di dalam window ini.
- *Tile renderer* — menggambar tile 96×96: preview 2×2, badge `+N`, label nama, state hover/drag/missing.
- *Folder panel* — window terpisah yang boleh menerima fokus (untuk Esc), 4 kolom, ikon 64 px, scroll vertikal, penempatan dihitung agar tidak terpotong tepi layar dan tetap menempel ke tile.
- *Grid geometry* — fungsi murni: snap koordinat layar ke cell 96 px + spacing 16 px, clamp posisi tile ke work area monitor, hitung titik jangkar panel (kiri-bawah/kanan-bawah/kiri-atas/kanan-atas) berdasarkan ruang yang tersedia.
- *Folder model* — daftar item terurut, pemilihan empat item pertama untuk preview, hitungan sisa untuk badge, penanda missing, duplikat folder dengan id baru.
- *Icon provider* — ekstraksi ikon shell per path dengan cache di memori berkunci `(path, lastWrite, size)`, fallback ikon tipe file bila ekstraksi gagal; `FileSystemWatcher` per direktori item untuk refresh preview.
- *Drag-drop bridge* — target OLE pada tile dan panel, menerima `CF_HDROP`, menormalkan `.lnk`/`.url`/folder menjadi item, menolak drop path yang tidak ada.
- *Launcher* — menjalankan item via shell (`UseShellExecute`), working directory folder item, kegagalan dilaporkan lewat balloon tray, bukan dialog modal.
- *Layout store* — baca/tulis JSON di `%APPDATA%\DeskFold\config.json`, tulis atomik (tulis temp lalu replace), validasi skema, backup file rusak ke `config.corrupt-<timestamp>.json` lalu mulai dari konfigurasi kosong.
- *Tray & startup* — menu Buat folder, Tampilkan/Sembunyikan tile, Autostart (checkbox), Keluar; autostart lewat nilai HKCU `...\CurrentVersion\Run`, default aktif pada run pertama.
- *Display watcher* — mendengar perubahan resolusi/DPI/monitor dan memicu re-anchor + clamp semua tile.

**Skema konfigurasi** (dibekukan; semua field wajib ada saat menulis, pembaca harus toleran terhadap field hilang):

```json
{
  "schemaVersion": 1,
  "folders": [
    {
      "id": "8f0c1d2e-...",
      "name": "Kerja",
      "monitor": "\\\\.\\DISPLAY1",
      "gridX": 2,
      "gridY": 1,
      "items": [
        { "id": "b31a...", "label": "VS Code", "target": "C:\\Apps\\Code.exe", "args": "", "workingDir": "C:\\Apps" }
      ]
    }
  ],
  "settings": {
    "cellSize": 96,
    "gridSpacing": 16,
    "autostart": true,
    "tilesVisible": true,
    "iconCacheLimit": 512
  }
}
```

Setiap item hanya menyimpan rujukan (`target`, `args`, `workingDir`, `label`); tidak ada operasi filesystem terhadap target selain membaca metadata dan ikon.

**Interaksi.** Single click membuka panel; klik di luar panel, Esc, atau klik tile yang sama menutupnya. Panel tidak mencuri fokus dari aplikasi lain kecuali saat dibuka oleh klik pengguna pada tile. Drag tile men-snap ke grid dan langsung dipersist saat drop selesai. Rename inline memakai textbox di tempat; Enter menyimpan, Esc membatalkan. Hapus item hanya menghapus entri; hapus folder meminta konfirmasi inline di tray/panel (tanpa dialog modal), dan tidak pernah menyentuh file.

**Lapisan desktop.** Tile tidak boleh muncul di Alt+Tab, tidak boleh topmost, tidak boleh menghalangi klik ke window aplikasi. Bila window host menerima klik pada area kosong, klik diteruskan ke desktop (window host tidak aktifkan diri). Bila Explorer restart, host melekat ulang dan tile digambar ulang.

**Perilaku gagal.** Item missing ditandai dan tetap bisa dihapus. Path yang di-drop tapi tidak ada ditolak tanpa dialog. Config korup = backup + config kosong. Ikon yang gagal diekstrak memakai ikon generik. Semua kegagalan launch masuk log ringan di `%APPDATA%\DeskFold\deskfold.log` dengan rotasi 1 MB.

**Bahasa.** Seluruh teks UI berbahasa Indonesia.

## Testing Decisions

Satu seam: batas antara lapisan domain dan dunia luar. Domain adalah fungsi murni yang tidak menyentuh registry, shell, atau filesystem nyata; adapter menyediakan `IIconSource`, `IPathProbe`, `IProcessLauncher`, dan `IClock`.

- *Diuji otomatis (xUnit, tanpa UI):* grid geometry (snap, clamp lintas work area, jangkar panel di keempat sisi termasuk kasus ruang sempit), folder model (urutan, pemilihan preview 2×2, hitungan badge, penanda missing, duplikat), layout store (round-trip JSON, toleransi field hilang, file korup menghasilkan backup + config kosong, tulis atomik tidak meninggalkan file parsial). Launcher diverifikasi lewat fake yang mencatat argv/working directory; drag-drop bridge diuji dengan daftar path hasil normalisasi, bukan dengan OLE nyata.
- *Tidak diuji otomatis:* perilaku window desktop-layer, OLE drag-drop nyata, klik di luar panel, tray icon, autostart registry. Ini diverifikasi dengan checklist manual di `Verification`; WPF window layer tidak bisa dijalankan headless di CI.
- *Yang membuat test baik:* hanya menguji perilaku yang terlihat pengguna atau kontrak yang dipersistenkan (JSON), bukan detail implementasi seperti nama method internal atau urutan event.
- *Prior art:* tidak ada; repo kosong. Pola test mengikuti konvensi .NET: project `tests` terpisah, satu file per modul domain, tanpa mocking framework (fake manual).

## Out of Scope

Subfolder di dalam folder, import/export konfigurasi, launchpad layar penuh, popup dari taskbar, menyembunyikan atau mengganti ikon desktop asli, pencarian di dalam panel, navigasi keyboard selain Esc, menjalankan item sebagai administrator, MSIX dan installer, sinkronisasi antar-PC atau cloud, tema kustom di luar light/dark sistem, animasi selain fade sederhana, dukungan macOS/Linux, tile per virtual desktop, dan widget di Task View.

## Further Notes

**Non-functional.** RAM idle ≤100 MB, waktu dari proses start sampai tile tergambar ≤1,5 detik pada SSD, drag tile dan panel tetap 60 fps, folder dengan 50 item tetap responsif, tanpa akses jaringan, registry hanya ditulis untuk autostart.

**Referensi yang dianalisis.** AppGroup (C#, WinUI 3, 817★) — popup grup dari taskbar, grup = shortcut, tidak menyentuh desktop. WinLaunch (C#, WPF, 309★) — launchpad layar penuh dengan halaman dan folder, aktivasi hotkey/hot-corner. Win11DesktopGroups (C#, WPF .NET 8, 11★) — tile folder di desktop dengan flyout dan drag-drop item; paling dekat dengan model DeskFold. Ketiganya menjadi prior art untuk interop shell, ekstraksi ikon, dan drag-drop.

**Ukuran sukses v1.** Desktop dengan 30+ ikon dipadatkan menjadi paling banyak 6 tile; membuka aplikasi apa pun dari desktop memerlukan paling banyak 2 klik; tidak ada file pengguna yang berubah, berpindah, atau terhapus akibat operasi DeskFold.

**ADR.**
- `ADRs/0001-stack-wpf-net8.md` — pilihan stack dan distribusi portable.
- `ADRs/0002-desktop-overlay-grid.md` — overlay non-destruktif, grid 96 px, single click.

**Risiko teknis.** Urutan z-order window desktop bergantung pada perilaku Explorer; bila host tertutup wallpaper atau ikon, mitigasi: host adalah window biasa paling bawah (tanpa `SetParent`) dan z-order ditegakkan ulang saat aktivasi. Perubahan DPI per-monitor dapat menggeser tile; clamp saat watcher menerima event.

**Glossary.** [[Projects/DeskFold/GLOSSARY]]

![[architecture.svg]]
````

### Step 3 — Tulis `D:/Project/002-ObsidianVault/Projects/DeskFold/GLOSSARY.md`

Isi persis:

```markdown
---
project: desk-fold
title: DeskFold Glossary
updated: 2026-12-10
---

# DeskFold Glossary

| Istilah | Definisi | Muncul di |
|---|---|---|
| Tile | Kotak 96×96 px di lapisan desktop yang mewakili satu folder; menampilkan preview 2×2 dan label nama. | PRD — Solution, User Stories 1–11 |
| Panel | Window folder yang menempel ke tile, berisi grid 4 kolom ikon item. | PRD — Solution, User Stories 7–27 |
| Item | Satu rujukan di dalam folder: path target, argumen, working directory, dan label. File asli tidak disalin. | PRD — Solution, Implementation Decisions (skema) |
| Folder (DeskFold) | Kumpulan terurut item dengan nama, id, dan posisi grid pada satu monitor. | PRD — Implementation Decisions |
| Preview 2×2 | Empat ikon item pertama yang ditampilkan di dalam tile. | PRD — User Stories 4, 18 |
| Badge `+N` | Angka sisa item di luar empat yang tampil di tile. | PRD — User Stories 5 |
| Cell / grid | Satuan penempatan 96 px dengan spacing 16 px; tile menempati satu cell. | PRD — User Stories 22–24, Implementation Decisions |
| Snap | Penempelan posisi tile ke cell terdekat saat drop. | PRD — User Stories 23 |
| Clamp | Pemaksaan posisi agar tetap berada di dalam work area monitor yang terlihat. | PRD — User Stories 33, Implementation Decisions |
| Work area | Area monitor dikurangi taskbar; batas sah penempatan tile dan panel. | PRD — Implementation Decisions |
| Desktop layer host | Window per monitor yang menjadi induk tile, di bawah window biasa dan tidak muncul di Alt+Tab. | PRD — Implementation Decisions |
| Missing item | Item yang path target-nya tidak lagi ada; ditandai dan bisa dilepas. | PRD — User Stories 28–29 |
| Layout store | Penyimpan JSON `config.json` di `%APPDATA%\DeskFold` beserta aturan tulis atomik dan repair. | PRD — Implementation Decisions |
| Seam | Batas domain murni vs adapter (`IIconSource`, `IPathProbe`, `IProcessLauncher`, `IClock`) tempat test berjalan. | PRD — Testing Decisions |
```

### Step 4 — Tulis dua ADR

`D:/Project/002-ObsidianVault/Projects/DeskFold/ADRs/0001-stack-wpf-net8.md`:

```markdown
# ADR-0001: Stack C# / .NET 8 + WPF, distribusi portable

- Date: 2026-12-10
- Status: accepted
- PRD: [[Projects/DeskFold/PRD]]

## Context

DeskFold perlu window transparan yang tinggal di lapisan desktop, drag-drop OLE dari Explorer, ekstraksi ikon shell, tray icon, dan autostart. Kandidat: WPF, WinUI 3, Tauri, Electron. Dua dari tiga aplikasi referensi memakai C#/WPF, sehingga pola interop shell-nya sudah terbukti. Pengguna meminta aplikasi yang tidak membebani Windows dan tidak rumit dipasang.

## Decision

C# / .NET 8 + WPF, target `net8.0-windows` `win-x64`, published self-contained sebagai arsip portable. Tray memakai `System.Windows.Forms.NotifyIcon` sehingga tidak ada dependency NuGet pihak ketiga. Tanpa installer, tanpa hak administrator.

## Consequences

Satu proses native dengan footprint idle puluhan MB, interop Win32 dan OLE tersedia langsung, dan tidak ada runtime yang perlu dipasang. Konsekuensinya, semua UI digambar sendiri (tidak ada komponen Fluent bawaan), dan distribusi berupa ZIP manual tanpa auto-update. WinUI 3 dan Tauri tertutup untuk v1 karena menambah kompleksitas packaging/plumbing tanpa manfaat yang diminta.

## Alternatives considered

WinUI 3 — tampilan Windows 11 native, tetapi window transparan berbasis desktop-layer lebih rumit dan menambah Windows App SDK. Tauri — UI fleksibel, tetapi interop shell (ikon, `.lnk`, drag-drop) dan window layer butuh plumbing ekstra. Electron — paling cepat dibuat, tetapi idle RAM beberapa kali lipat untuk widget desktop.
```

`D:/Project/002-ObsidianVault/Projects/DeskFold/ADRs/0002-desktop-overlay-grid.md`:

```markdown
# ADR-0002: Overlay non-destruktif dengan grid 96 px dan single click

- Date: 2026-12-10
- Status: accepted
- PRD: [[Projects/DeskFold/PRD]]

## Context

Dua model mungkin: menggantikan desktop (menyembunyikan ikon asli, semua lewat folder) atau menambah lapisan tile di atas desktop yang sudah ada. Model pertama memberi pengalaman paling mirip ponsel, tetapi memerlukan manipulasi shell, rawan rusak saat Explorer restart, dan membuat file pengguna tidak terlihat. Selain itu tile bisa diletakkan bebas, snap ke grid, atau selalu di tengah.

## Decision

Overlay non-destruktif: ikon desktop asli tetap, DeskFold hanya menambah window host per monitor yang berisi tile. Tile menempati grid 96 px dengan spacing 16 px dan men-snap saat drop. Membuka folder memakai single click, mengikuti rasa folder ponsel, bukan konvensi double-click ikon desktop.

## Consequences

Tidak ada file pengguna yang dipindah, tidak ada shell hook, dan aplikasi aman dilepas kapan saja. Konsekuensinya, ikon desktop asli dan tile bisa tumpang tindih secara visual bila pengguna menaruh keduanya di area yang sama, dan pengguna perlu membiasakan single click pada tile. Mengganti desktop dan penempatan bebas tanpa grid tertutup untuk v1.

## Alternatives considered

Menggantikan desktop — pengalaman lebih mirip ponsel, tetapi risiko merusak alur kerja Windows dan kehilangan akses ikon asli. Posisi bebas tanpa grid — lebih fleksibel, tetapi susunan cepat berantakan dan sulit dipulihkan setelah perubahan resolusi.
```

### Step 5 — Tambah baris di `D:/Project/002-ObsidianVault/Projects/Index.md`

Append tepat satu baris di akhir tabel:

```markdown
| [[Projects/DeskFold/PRD\|DeskFold]] | desk-fold | approved | D:/Project/desk-fold | 2026-12-10 |
```

Jangan ubah baris lain, jangan ubah header.

### Step 6 — Diagram archify

Baca `skill://archify` (kontrak IR) lebih dulu. Lalu tulis `D:/Project/002-ObsidianVault/Projects/DeskFold/architecture.json` dengan tipe `architecture`, tema mengikuti contoh di skill, berisi node dan edge berikut (nama sama persis, boleh menambah `description` satu baris):

Node (layer `client`, kecuali Windows Shell di layer `external`):

1. `App Shell` — startup, single instance, orkestrasi.
2. `Desktop Layer Host` — window per monitor, induk tile.
3. `Tile Renderer` — preview 2×2, badge, label.
4. `Folder Panel` — grid 4 kolom, scroll, penempatan.
5. `Drag & Drop Bridge` — OLE `CF_HDROP` → item.
6. `Icon Provider & Cache` — ekstraksi ikon shell + watcher.
7. `Launcher` — jalankan item via shell.
8. `Layout Store` — `config.json` atomik, repair.
9. `Tray & Startup` — menu tray, autostart HKCU.
10. `Display Watcher` — resolusi/DPI/monitor.
11. `Windows Shell` (external) — Explorer, ikon, `ShellExecute`.

Edge berarah:

```
App Shell -> Desktop Layer Host
App Shell -> Folder Panel
App Shell -> Layout Store
App Shell -> Tray & Startup
App Shell -> Display Watcher
Desktop Layer Host -> Tile Renderer
Tile Renderer -> Icon Provider & Cache
Folder Panel -> Icon Provider & Cache
Folder Panel -> Launcher
Folder Panel -> Drag & Drop Bridge
Tile Renderer -> Drag & Drop Bridge
Drag & Drop Bridge -> Layout Store
Icon Provider & Cache -> Windows Shell
Launcher -> Windows Shell
Display Watcher -> Layout Store
```

Render dari dalam folder proyek vault:

```powershell
cd D:\Project\002-ObsidianVault\Projects\DeskFold
node C:\Users\LENOVO\.agents\skills\archify\bin\archify.mjs render architecture architecture.json architecture.html
node C:\Users\LENOVO\.agents\skills\archify\bin\archify.mjs export-svg architecture architecture.json architecture.svg --theme dark
```

Kedua perintah harus exit 0 dan menghasilkan `architecture.html` serta `architecture.svg` non-trivial (>5 KB).

### Step 7 — Wiring repo

`D:/Project/desk-fold/.agents/prd.md` (buat folder `.agents`):

```markdown
---
project: desk-fold
prd: D:/Project/002-ObsidianVault/Projects/DeskFold/PRD.md
index: D:/Project/002-ObsidianVault/Projects/Index.md
---
Source of truth: `D:/Project/002-ObsidianVault/Projects/DeskFold/PRD.md`.
Read it before planning, coding, or reviewing. Update it (and `ADRs/`) when scope changes.
```

`D:/Project/desk-fold/AGENTS.md` (file baru, repo belum punya):

```markdown
# DeskFold

Windows 10/11 desktop folder tiles. C# / .NET 8 + WPF, portable x64.

## PRD (source of truth)

- Project: DeskFold (`desk-fold`)
- PRD: `D:/Project/002-ObsidianVault/Projects/DeskFold/PRD.md`
- Glossary: `D:/Project/002-ObsidianVault/Projects/DeskFold/GLOSSARY.md`
- Read the PRD before planning, coding, or reviewing. Requirements come from it.
- If a change contradicts the PRD, update the PRD first, then the code.
```

PRD tidak boleh disalin ke repo; hanya pointer.

### Step 8 — Laporkan

Sebutkan path persis: PRD, GLOSSARY, dua ADR, `architecture.json`/`.html`/`.svg`, `.agents/prd.md`, `AGENTS.md`, dan baris Index yang ditambahkan.

## Critical files & anchors

| File | Alasan |
|---|---|
| `D:/Project/002-ObsidianVault/Projects/Index.md` | Tabel sudah berisi 4 proyek; append satu baris, jangan restrukturisasi. |
| `D:/Project/002-ObsidianVault/Projects/TITA/PRD.md` | Konvensi PRD vault: H1 `# Nama — tagline`, bahasa Indonesia, story panjang. |
| `C:/Users/LENOVO/.agents/skills/prd-obsidian/SKILL.md` | Frontmatter PRD dan format baris Index yang wajib diikuti. |
| `C:/Users/LENOVO/.agents/skills/archify/SKILL.md` | Kontrak IR `architecture.json`; baca sebelum menulis IR. |
| `D:/Project/desk-fold` | Kosong, bukan git repo; jangan inisialisasi git, jangan tambahkan proyek .NET. |

## Verification

Jalankan setelah semua tulisan selesai, dari `D:/Project/002-ObsidianVault/Projects/DeskFold`:

1. `test -f PRD.md && test -f GLOSSARY.md && test -f ADRs/0001-stack-wpf-net8.md && test -f ADRs/0002-desktop-overlay-grid.md` → exit 0.
2. `grep -c '^## ' PRD.md` → 7 (Problem Statement, Solution, User Stories, Implementation Decisions, Testing Decisions, Out of Scope, Further Notes), dan `grep -n '^status:' PRD.md` → `status: approved`.
3. `grep -c '^[0-9]\+\. Sebagai' PRD.md` → 39 (semua user story terhitung, tidak ada yang hilang).
4. `grep -c 'architecture.svg' PRD.md` → 1 (embed sekali, di akhir Further Notes).
5. `grep -c 'DeskFold/PRD' ../../Projects/Index.md` → ≥1 dan baris baru berada di tabel; `grep -n 'desk-fold' ../../Projects/Index.md` menampilkan baris yang diappend.
6. `cd D:/Project/002-ObsidianVault/Projects/DeskFold && node C:/Users/LENOVO/.agents/skills/archify/bin/archify.mjs render architecture architecture.json architecture.html` → exit 0; ulangi `export-svg ... --theme dark`; lalu `test -s architecture.html && test -s architecture.svg && test $(stat -c %s architecture.svg) -gt 5000`.
7. `test -f D:/Project/desk-fold/.agents/prd.md && test -f D:/Project/desk-fold/AGENTS.md` → exit 0; `grep -c 'PRD' D:/Project/desk-fold/AGENTS.md` → ≥3.
8. `ls D:/Project/desk-fold` hanya menampilkan `AGENTS.md` dan `.agents` (tidak ada salinan PRD, tidak ada proyek .NET).

Bukti visual: buka `architecture.html` di browser (atau `start architecture.html`) dan pastikan 11 node + edge tampil tanpa error konsol; kalau archify punya `visual-check-browser`, jalankan sesuai skill.

## Assumptions & contingencies

- Status PRD `approved` karena approval plan ini adalah approval spec (Phase 2 sudah selesai lewat interview). Bila pengguna kemudian mengubah scope, ubah ke `draft` + tambah Changelog.
- `remote: ""` karena repo belum punya git remote. Bila nanti ada, isi URL-nya.
- Akar grid = sudut kiri-atas work area monitor; bila hasil di layar terasa meleset pada DPI 150%, ganti ke koordinat relatif (`gridX/gridY` terhadap work area) — sudah begitu di skema, tidak perlu ubah PRD.
- `--theme dark` diasumsikan sesuai vault gelap. Bila SVG terlihat salah tema, render ulang `--theme both` lalu embed satu file sesuai tema vault dan sesuaikan path di `![[...]]`.
- Bila `archify render` gagal karena skema IR berbeda dari dugaan, ikuti `skill://archify` apa adanya (field wajibnya) dan pertahankan node/edge di Step 6; jangan mengubah PRD untuk menyesuaikan diagram.
