# SIKOPY — Panduan Developer

> Dokumen teknis untuk tim pengembang. Ringkasan proyek untuk umum ada di [README](../README.md).

Aplikasi inventaris dan penjualan untuk roastery kopi. Staf mencatat stok green bean,
mencatat batch roasting, mengatur harga roast bean, dan melihat semuanya di dashboard.
Pelanggan membeli roast bean lewat **Etalase** (toko).

Dibuat dengan [Avalonia UI](https://avaloniaui.net/) dan .NET 10, memakai database PostgreSQL.
Satu kode yang sama berjalan di Desktop (Windows, macOS, Linux), Android, iOS dan Browser;
**Desktop adalah target utama** dan yang kami uji.

---

## Daftar isi

1. [Mulai cepat](#mulai-cepat)
2. [Fitur per peran](#fitur-per-peran)
3. [Alur perubahan stok](#alur-perubahan-stok)
4. [Struktur proyek](#struktur-proyek)
5. [Bekerja dengan kode](#bekerja-dengan-kode)
6. [Platform lain](#platform-lain)
7. [Keterbatasan yang diketahui](#keterbatasan-yang-diketahui)
8. [Dokumentasi lain](#dokumentasi-lain)

---

## Mulai cepat

Lakukan sekali, berurutan. Rincian setiap langkah database ada di
[database/README.md](../database/README.md).

**1. Instal**

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Cek dengan `dotnet --version` (harus muncul `10.0.x`).
- PostgreSQL 13 atau lebih baru, ditambah pgAdmin atau TablePlus kalau lebih suka tampilan GUI.
- IDE: JetBrains Rider (disarankan), Visual Studio 2026, atau VS Code + C# Dev Kit.

**2. Buat database**

```bash
createdb -U postgres sikopy
psql -U postgres -d sikopy -f database/schema.sql
```

Sudah punya database dari sebelumnya? Jangan jalankan `schema.sql` lagi. Jalankan
[migrasi yang belum ada](../database/README.md#memperbarui-database-yang-sudah-ada) saja.

**3. Beri tahu aplikasi letak database**

```bash
cp SIKOPY.Desktop/database.local.example.json SIKOPY.Desktop/database.local.json
```

Ubah file baru itu: isi nama database dan password milikmu. File ini ada di `.gitignore`, jadi tidak pernah ikut di-commit.

**4. Jalankan**

```bash
dotnet run --project SIKOPY.Desktop
```

**5. Jadikan akunmu admin**

Daftar akun di halaman **Daftar**. Akun baru selalu berperan pelanggan, jadi naikkan perannya sekali:

```sql
UPDATE pengguna SET peran = 'Admin' WHERE nama_pengguna = 'username_kamu';
```

Login ulang. Setelah itu, atur peran orang lain dari halaman **Pengguna**.

---

## Fitur per peran

Ada tiga peran. Perubahan peran berlaku saat orang itu login berikutnya.

| Menu | Pelanggan | Staf | Admin |
|---|:---:|:---:|:---:|
| Dashboard | | ✅ | ✅ |
| Bahan Baku | | ✅ | ✅ |
| Batch Roasting | | ✅ | ✅ |
| Etalase | ✅ | ✅ | ✅ |
| Riwayat | | ✅ | ✅ |
| Pengguna | | | ✅ |

Setelah login, staf langsung masuk ke **Dashboard** dan pelanggan ke **Etalase**.
Contoh tampilan setiap halaman per peran ada di [docs/screenshots/](screenshots/).

### Dashboard
- Total stok green bean dan roast bean.
- Jumlah green bean yang stoknya menipis (di bawah 50 kg) dan roast bean yang belum punya harga.
- Batch minggu ini (minggu dimulai Senin), green bean yang dipakai, dan rata-rata susutnya.
- Penjualan hari ini dan bulan ini, daftar green bean yang stoknya menipis, dan 5 penjualan terbaru.

### Bahan Baku
- **Green bean:** daftar, pencarian, dan filter berdasarkan jenis, proses atau stok menipis.
  - Tambah green bean, bisa sekalian dengan stok awal.
  - Ubah data green bean dengan tombol ✏️. Mengubah data tidak pernah mengubah stok.
  - Hapus green bean secara permanen. Ditolak bila green bean itu sudah dipakai batch roasting.
- **Roast Bean:** semua produk roast bean beserta stok dan harga jualnya. Atur harga per kg dengan tombol ✏️.
  - Produk baru muncul di Etalase setelah harganya diatur.
- **Riwayat Stok Terbaru:** 10 perubahan stok green bean terakhir.

### Batch Roasting
- Catat batch: green bean yang dipakai (kg), hasil roasting (g), level roasting dan catatan.
- **Edit** batch. Stok hanya disesuaikan sebesar selisihnya.
- **Detail batch ↗** menampilkan:
  - jumlah yang dipakai, hasil, dan susut
  - sisa roast bean dan harganya
  - pembuat batch dan riwayat stoknya
- **Hapus** mengembalikan green bean ke stok dan mengeluarkan roast bean-nya. Ditolak bila sebagian roast bean itu sudah terjual atau terpakai.

### Etalase
- Menampilkan roast bean yang aktif, punya stok, dan sudah punya harga. Bisa dicari dan diurutkan.
- Masukkan ke keranjang, ubah jumlah gram, dan simpan keranjang untuk nanti.
- **Bayar** membuat pesanan. Stok dan harga dicek ulang ke database saat itu juga, jadi tidak ada yang bisa membeli melebihi stok.

### Riwayat
- **Mutasi Stok:** semua perubahan stok, baik green bean maupun roast bean.
  - Cari berdasarkan produk, kode batch atau nomor invoice.
  - Filter berdasarkan arah (masuk/keluar) dan rentang tanggal.
- **Penjualan:** semua penjualan beserta invoice, pembeli, produk dan totalnya.

### Pengguna (khusus admin)
- **Ubah peran:** mengganti peran seseorang.
- **Reset password:** membuat password acak dan menampilkannya sekali, untuk diberikan ke pengguna. **Lupa password?** di halaman login hanya meminta pengguna menghubungi admin; tidak ada reset mandiri.
- **Nonaktifkan / Aktifkan:** akun nonaktif tidak bisa login, tetapi datanya tetap ada.
- Aturan keamanan:
  - Admin aktif terakhir tidak bisa diturunkan perannya atau dinonaktifkan.
  - Admin tidak bisa mengubah peran atau menonaktifkan dirinya sendiri.

---

## Alur perubahan stok

Setiap perubahan stok terjadi dalam **satu transaksi database**, bersama satu baris di
`riwayat_stok`, sehingga stok dan riwayat selalu cocok.

| Aksi | Green bean | Roast bean | Yang juga dicatat |
|---|---|---|---|
| Tambah green bean dengan stok awal | + kg | | riwayat MASUK |
| Buat batch | − kg dipakai | + g hasil | batch, produk, 2 baris riwayat |
| Edit batch | ± selisih | ± selisih | riwayat untuk setiap selisih |
| Hapus batch | + kg kembali | jadi 0 | baris riwayat; batch disembunyikan, tidak dihapus |
| Bayar (checkout) | | − g terjual | penjualan + detailnya, riwayat KELUAR dengan nomor invoice |

Harga disimpan **per gram** (`harga_per_gram`). Layar menampilkan dan menerima harga per kg.

---

## Struktur proyek

```
SIKOPY/
├── SIKOPY/                     # Aplikasi bersama: hampir semua pekerjaan ada di sini
│   ├── Views/<Fitur>/          # Layar .axaml; XxxView berpasangan dengan XxxViewModel
│   ├── ViewModels/<Fitur>/     # Satu ViewModel per layar (CommunityToolkit.Mvvm)
│   │                           #   ViewModelBase.cs + PageItem.cs (dipakai bersama) ada langsung di ViewModels/
│   ├── Models/<Fitur>/         # Kelas data sederhana (+ teks siap tampil)
│   │                           #   Models/Pengguna: UserAccount (abstract) → Admin/Staff/CustomerAccount
│   ├── Database/<Fitur>/       # Akses SQL (Npgsql), satu repository per fitur
│   │                           #   semua repository turunan Database/Koneksi/RepositoryBase
│   │                           #   Database/Koneksi/: koneksi, RepositoryBase, pesan error
│   ├── Helpers/                # PasswordHasher (PBKDF2), NumberInput
│   ├── Behaviors/              # Penyaring input (hanya angka, dll.)
│   ├── GlobalUsings.cs         # Membuka semua namespace supaya file bisa saling memakai tipe
│   └── Styles/Icons.axaml      # Ikon sidebar dan tombol
├── SIKOPY.Desktop/             # Peluncur desktop + database.local.json
├── SIKOPY.Android/ .iOS/ .Browser/   # Peluncur lain (tipis)
├── database/                   # schema.sql, migrations/, README
├── docs/                       # ARCHITECTURE.md, CONTRIBUTING.md, AUDIT.md, screenshots/
└── Directory.Packages.props    # Semua versi NuGet di satu tempat
```

Setiap file punya komentar dokumentasi berbahasa Indonesia (`/// <summary>` di C#, `<!-- -->` di
bagian atas setiap `.axaml`) yang menjelaskan apa yang dilakukan dan tujuannya.

Setiap folder layer punya subfolder fitur yang sama: `Autentikasi`, `Utama` (jendela utama,
sidebar, navigasi), `Dashboard`, `BahanBaku`, `BatchRoasting`, `Etalase`, `Riwayat`,
`Pengguna`. Sebuah fitur hanya punya subfolder yang dibutuhkan (mis. `Autentikasi` tidak punya
model; ia memakai `Models/Pengguna/UserAccount`). Namespace selalu sama dengan folder,
mis. `SIKOPY.ViewModels.Etalase`.

**Navigasi** ada di `ViewModels/Utama/MainViewModel.cs`. Method `ShowXxx()` di sana
berpindah halaman, dan mengecek peran lebih dulu. `Views/Utama/MainView.axaml` adalah
sidebar-nya. Menyembunyikan menu di sidebar saja tidak cukup: setiap halaman juga harus
dijaga di `MainViewModel`.

---

## Bekerja dengan kode

| Tugas | Perintah |
|---|---|
| Jalankan | `dotnet run --project SIKOPY.Desktop` |
| Build (harus 0 warning) | `dotnet build SIKOPY.Desktop` |
| Avalonia DevTools | Tekan **F12** di build Debug |

**Menambah layar:**
1. Buat `ViewModels/<Fitur>/XxxViewModel.cs` (namespace `SIKOPY.ViewModels.<Fitur>`) dan
   `Views/<Fitur>/XxxView.axaml` (namespace `SIKOPY.Views.<Fitur>`). `ViewLocator` memasangkan
   keduanya lewat nama, jadi nama subfolder fitur harus sama persis di keduanya. Tambahkan
   namespace baru ke `GlobalUsings.cs`.
2. Tambahkan properti dan method `ShowXxx()` di `MainViewModel`, lengkap dengan cek peran.
3. Tambahkan menu di sidebar `MainView.axaml`.

**Mengubah database:**
1. Tambahkan file bernomor baru, misalnya `database/migrations/004_xxx.sql`.
2. Lakukan perubahan yang sama di `database/schema.sql`.
3. Sebutkan di PR, karena teman tim harus menjalankannya sebelum pull.

Jangan pernah mengubah migrasi yang sudah di-merge.

**Alur Git:**
1. Bekerja di `dev`, atau di branch fitur dari `dev`.
2. Buat pull request ke `main`.
3. Pakai format pesan [Conventional Commits](https://www.conventionalcommits.org/) (`feat:`, `fix:`, `docs:` …).

Aturan lain ada di [docs/CONTRIBUTING.md](CONTRIBUTING.md).

### Teknologi

| Bagian | Teknologi | Versi |
|---|---|---|
| Runtime | .NET | 10.0 |
| UI | Avalonia UI (tema Fluent) | 12.1.4 |
| MVVM | CommunityToolkit.Mvvm | 8.4.2 |
| Database | PostgreSQL + Npgsql | PG 13+ |
| Versi paket | NuGet Central Package Management (`Directory.Packages.props`) | — |

---

## Platform lain

Bagian ini hanya perlu untuk build mobile atau browser.

```bash
dotnet workload install android ios     # + wasm-tools untuk Browser
```

| Platform | Perintah | Catatan |
|---|---|---|
| Browser | `dotnet run --project SIKOPY.Browser` | `https://localhost:7169` |
| Android | `dotnet build SIKOPY.Android -t:Run -f net10.0-android` | Butuh **JDK 21** (JDK lebih baru gagal dengan `XA0030`) dan Android SDK platform **36** persis |
| iOS | `dotnet build SIKOPY.iOS -t:Run -f net10.0-ios` | Hanya macOS, butuh Xcode: `sudo xcode-select -s /Applications/Xcode.app/Contents/Developer`, `sudo xcodebuild -license accept`, lalu `xcodebuild -downloadPlatform iOS` untuk simulator |

Untuk menginstal Android SDK platform 36 yang dibutuhkan build, jalankan perintah ini. Sesuaikan kedua path dengan komputermu.

```bash
dotnet build SIKOPY.Android/SIKOPY.Android.csproj -t:InstallAndroidDependencies -f net10.0-android \
  "-p:AndroidSdkDirectory=$HOME/Library/Android/sdk" \
  "-p:JavaSdkDirectory=/Applications/Android Studio.app/Contents/jbr/Contents/Home" \
  -p:AcceptAndroidSDKLicenses=true
```

File koneksi database hanya ada untuk Desktop. Build Mobile dan Browser saat ini
tidak bisa terhubung ke server PostgreSQL lokal.

---

## Keterbatasan yang diketahui

- **Peran hanya dijaga oleh aplikasi.** Setiap salinan aplikasi terhubung langsung ke
  PostgreSQL dengan hak penuh. Siapa pun yang punya connection string bisa mengubah data.
  Perbaikannya butuh server/API di tengah, atau peran database yang terpisah.
- Perubahan peran dan penonaktifan berlaku saat **login berikutnya**. Orang yang sedang
  login tetap punya akses sampai ia keluar.
- Setelah password di-reset, pengguna tidak dipaksa memilih password baru. Belum ada
  juga layar untuk mengganti password sendiri.
- Keranjang Etalase disimpan **per komputer**, bukan per akun
  (`<LocalAppData>/SIKOPY/shop_cart.json`).
- Di Bahan Baku, menu **⋯** green bean **Tambah stok masuk** dan **Nonaktifkan**
  dijadikan komentar di `RawMaterialsView.axaml`. Kodenya masih berfungsi, tapi tidak ada
  tombol yang memanggilnya, jadi stok green bean hanya bisa diisi saat green bean pertama
  kali ditambahkan. Mengubah data green bean memakai tombol ✏️.
- Belum ada tes otomatis.

---

## Dokumentasi lain

| Dokumen | Isi |
|---|---|
| [database/README.md](../database/README.md) | Setup database, migrasi, koneksi, pemecahan masalah |
| [docs/PRESENTASI.md](PRESENTASI.md) | Bahan presentasi: peta MVVM, urutan baca file, konsep OOP, class diagram, alur login |
| [docs/ARCHITECTURE.md](ARCHITECTURE.md) | Struktur aplikasi, dasar MVVM, alur saat aplikasi dibuka, menambah layar |
| [docs/CONTRIBUTING.md](CONTRIBUTING.md) | Alur Git, pesan commit, aturan penulisan kode |
| [docs/AUDIT.md](AUDIT.md) | Daftar bug dan hal yang perlu diperbaiki |
| [docs/screenshots/](screenshots/) | Screenshot setiap halaman per peran |
