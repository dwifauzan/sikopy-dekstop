# SIKOPY — Sistem Informasi Kopi Roastery

SIKOPY adalah aplikasi desktop untuk membantu sebuah **roastery kopi** (usaha sangrai kopi)
mengelola **persediaan bahan baku, proses produksi (roasting), dan penjualan** dalam satu sistem.

![Dashboard SIKOPY](docs/screenshots/admin/01-dashboard.png)

---

## Daftar isi

1. [Latar belakang](#1-latar-belakang)
2. [Tujuan](#2-tujuan)
3. [Pengguna dan hak akses](#3-pengguna-dan-hak-akses)
4. [Fitur utama](#4-fitur-utama)
5. [Alur proses bisnis](#5-alur-proses-bisnis)
6. [Aturan bisnis penting](#6-aturan-bisnis-penting)
7. [Desain sistem](#7-desain-sistem)
8. [Desain database](#8-desain-database)
9. [Teknologi yang digunakan](#9-teknologi-yang-digunakan)
10. [Cara menjalankan](#10-cara-menjalankan)
11. [Dokumentasi lengkap](#11-dokumentasi-lengkap)
12. [Tim pengembang](#12-tim-pengembang)

---

## 1. Latar belakang

Di sebuah roastery, kopi melewati beberapa tahap:

1. **Green bean** (biji kopi mentah) dibeli dari petani/pemasok dan disimpan sebagai stok (kg).
2. Green bean **disangrai (roasting)** dalam satu *batch*. Saat disangrai, berat biji
   berkurang karena kadar air menguap. Pengurangan ini disebut **susut**.
3. Hasilnya, **roast bean** (kopi sangrai), diberi harga dan **dijual** ke pelanggan per gram.

Jika dicatat secara manual (buku atau spreadsheet terpisah), sering muncul masalah:

- stok green bean dan roast bean tidak cocok dengan kenyataan;
- susut setiap batch tidak terpantau, sehingga sulit menilai efisiensi produksi;
- kopi bisa terjual melebihi stok yang ada;
- tidak ada jejak (riwayat) siapa mengubah stok, kapan, dan karena apa.

SIKOPY dibuat untuk menyatukan seluruh tahap tersebut dalam satu aplikasi dan satu database.

---

## 2. Tujuan

- Mencatat stok green bean dan roast bean secara **akurat dan selalu sinkron**.
- Mencatat setiap **batch roasting** beserta **susut**-nya secara otomatis.
- Menyediakan **etalase** tempat pelanggan membeli roast bean tanpa bisa membeli melebihi stok.
- Menyimpan **riwayat** setiap perubahan stok dan penjualan sebagai bahan laporan.
- Menyajikan **ringkasan (dashboard)** untuk membantu pengambilan keputusan, misalnya
  green bean mana yang perlu dibeli lagi.
- Membatasi akses sesuai **peran** pengguna.

---

## 3. Pengguna dan hak akses

Ada tiga peran pengguna. Setiap orang mendaftar sendiri sebagai pelanggan; admin yang
menaikkan perannya menjadi staf atau admin.

| Menu | Pelanggan | Staf | Admin | Kegunaan |
|---|:---:|:---:|:---:|---|
| Dashboard | | ✅ | ✅ | Ringkasan stok, produksi, dan penjualan |
| Bahan Baku | | ✅ | ✅ | Kelola green bean dan harga roast bean |
| Batch Roasting | | ✅ | ✅ | Catat proses sangrai |
| Etalase | ✅ | ✅ | ✅ | Belanja roast bean |
| Riwayat | | ✅ | ✅ | Laporan mutasi stok dan penjualan |
| Pengguna | | | ✅ | Kelola akun dan peran |

---

## 4. Fitur utama

Screenshot lengkap setiap halaman per peran ada di [docs/screenshots/](docs/screenshots/).

### Login dan pendaftaran
Pengguna masuk dengan username dan password. Password disimpan dalam bentuk **hash**
(PBKDF2), bukan teks asli, sehingga tidak bisa dibaca meskipun database bocor.

![Login](docs/screenshots/umum/01-login.png)

### Dashboard
Menampilkan total stok, jumlah green bean yang stoknya menipis (di bawah 50 kg),
jumlah batch dan rata-rata susut minggu ini, penjualan hari ini dan bulan ini,
serta 5 penjualan terbaru.

### Bahan Baku
Staf menambah, mengubah dan menghapus data green bean (asal, jenis, metode proses,
ketinggian, grade, harga, stok), lengkap dengan pencarian dan filter. Di halaman ini
juga staf menentukan **harga jual roast bean**.

![Bahan Baku](docs/screenshots/admin/02-bahan-baku.png)

### Batch Roasting
Staf mencatat batch: green bean yang dipakai (kg), hasil sangrai (gram), level roasting
dan catatan rasa. Sistem otomatis:
- mengurangi stok green bean,
- membuat produk roast bean baru,
- menghitung **susut** = 1 − (hasil ÷ green bean dipakai).

![Batch Roasting](docs/screenshots/admin/03-batch-roasting.png)

### Etalase dan keranjang
Pelanggan melihat roast bean yang tersedia, memasukkannya ke keranjang (per gram),
lalu membayar. Saat membayar, stok dan harga **dicek ulang ke database**, sehingga
pembelian tidak bisa melebihi stok.

![Etalase](docs/screenshots/pelanggan/02-etalase-keranjang.png)

### Riwayat
Laporan semua **mutasi stok** (masuk/keluar), dengan filter tanggal, arah dan pencarian,
serta daftar **penjualan** lengkap dengan nomor invoice dan totalnya.

![Riwayat](docs/screenshots/admin/06-riwayat-mutasi-stok.png)

### Pengguna (khusus admin)
Admin mengubah peran, mereset password (sistem membuat password acak), dan
menonaktifkan akun.

![Pengguna](docs/screenshots/admin/08-pengguna.png)

---

## 5. Alur proses bisnis

```mermaid
flowchart LR
    A[Green bean masuk<br/>stok + kg] --> B[Batch roasting<br/>stok green bean − kg]
    B --> C[Roast bean baru<br/>stok + gram, susut dihitung]
    C --> D[Staf mengatur<br/>harga jual]
    D --> E[Tampil di Etalase]
    E --> F[Pelanggan bayar<br/>stok roast bean − gram]
    A & B & F --> G[(Riwayat stok)]
    F --> H[(Penjualan + invoice)]
    G & H --> I[Dashboard dan laporan Riwayat]
```

Setiap panah yang mengubah stok juga menulis satu baris **riwayat stok**, sehingga
setiap perubahan bisa ditelusuri.

---

## 6. Aturan bisnis penting

| Aturan | Alasan |
|---|---|
| Setiap perubahan stok dan catatan riwayatnya disimpan dalam **satu transaksi database** | Stok dan riwayat tidak mungkin berbeda; jika satu langkah gagal, semuanya dibatalkan |
| Saat dua pelanggan membayar bersamaan, baris produk **dikunci** sebentar | Mencegah stok terjual dua kali |
| Harga dan stok saat bayar diambil dari **database**, bukan dari layar | Harga tidak bisa dimanipulasi dari sisi pengguna |
| Mengedit batch hanya menyesuaikan stok sebesar **selisihnya** | Stok tetap konsisten tanpa perlu menghapus dan membuat ulang |
| Batch tidak bisa dihapus jika roast bean-nya sudah terjual | Data penjualan tetap valid |
| Data yang punya riwayat **tidak dihapus permanen**, hanya dinonaktifkan | Riwayat dan laporan tetap utuh |
| Admin aktif terakhir tidak bisa diturunkan atau dinonaktifkan | Sistem tidak terkunci tanpa admin |

---

## 7. Desain sistem

Aplikasi memakai pola **MVVM (Model – View – ViewModel)**, yang memisahkan tampilan
dari logika:

```mermaid
flowchart LR
    V[View<br/>tampilan layar .axaml] <-->|binding| VM[ViewModel<br/>logika dan data layar]
    VM --> R[Repository<br/>query SQL]
    R --> DB[(PostgreSQL)]
    VM --> M[Model<br/>kelas data]
```

| Lapisan | Peran | Folder |
|---|---|---|
| **View** | Apa yang dilihat pengguna | `SIKOPY/Views/<Fitur>/` |
| **ViewModel** | Menerima aksi pengguna, memvalidasi input, mengatur halaman | `SIKOPY/ViewModels/<Fitur>/` |
| **Model** | Bentuk data (green bean, batch, penjualan, dll.) | `SIKOPY/Models/<Fitur>/` |
| **Repository** | Membaca dan menulis database | `SIKOPY/Database/<Fitur>/` |

Setiap lapisan dikelompokkan lagi per fitur: Autentikasi, Utama, Dashboard, BahanBaku,
BatchRoasting, Etalase, Riwayat, Pengguna. Setiap file dan fungsi diberi komentar
dokumentasi berbahasa Indonesia.

---

## 8. Desain database

Database terdiri dari 9 tabel:

```mermaid
erDiagram
    jenis_biji_kopi_mentah ||--o{ biji_kopi_mentah : "jenis"
    metode_proses ||--o{ biji_kopi_mentah : "metode"
    biji_kopi_mentah ||--o{ batch_roasting : "dipakai di"
    pengguna ||--o{ batch_roasting : "membuat"
    batch_roasting ||--o{ biji_kopi_roasted : "menghasilkan"
    biji_kopi_mentah ||--o{ riwayat_stok : "mutasi"
    biji_kopi_roasted ||--o{ riwayat_stok : "mutasi"
    pengguna ||--o{ penjualan : "membeli"
    penjualan ||--|{ detail_penjualan : "berisi"
    biji_kopi_roasted ||--o{ detail_penjualan : "terjual"
```

| Tabel | Isi |
|---|---|
| `pengguna` | Akun, hash password, peran, status aktif |
| `jenis_biji_kopi_mentah`, `metode_proses` | Data master jenis biji dan metode proses |
| `biji_kopi_mentah` | Green bean: asal, stok (kg), harga per kg |
| `batch_roasting` | Proses sangrai: green bean dipakai, hasil, level, tanggal |
| `biji_kopi_roasted` | Produk roast bean dari tiap batch: stok (gram), harga per gram |
| `riwayat_stok` | Setiap perubahan stok (MASUK/KELUAR) beserta referensinya |
| `penjualan`, `detail_penjualan` | Transaksi penjualan dan rinciannya |

Skema lengkap: [database/schema.sql](database/schema.sql).

---

## 9. Teknologi yang digunakan

| Bagian | Teknologi |
|---|---|
| Bahasa pemrograman | C# (.NET 10) |
| Antarmuka (UI) | Avalonia UI 12 (bisa berjalan di Windows, macOS dan Linux) |
| Pola arsitektur | MVVM dengan CommunityToolkit.Mvvm |
| Database | PostgreSQL, diakses dengan Npgsql |
| Keamanan password | PBKDF2 (hash + salt) |

---

## 10. Cara menjalankan

Kebutuhan: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) dan PostgreSQL 13+.

```bash
# 1. Buat database dan tabelnya
createdb -U postgres sikopy
psql -U postgres -d sikopy -f database/schema.sql

# 2. Atur koneksi database (lalu isi nama database dan password di file ini)
cp SIKOPY.Desktop/database.local.example.json SIKOPY.Desktop/database.local.json

# 3. Jalankan aplikasi
dotnet run --project SIKOPY.Desktop
```

Daftar akun lewat halaman **Daftar**, lalu jadikan admin dengan SQL:

```sql
UPDATE pengguna SET peran = 'Admin' WHERE nama_pengguna = 'username_kamu';
```

Langkah lengkap dan pemecahan masalah ada di [Panduan Developer](docs/PANDUAN-DEVELOPER.md).

---

## 11. Dokumentasi lengkap

| Dokumen | Isi |
|---|---|
| [docs/PRESENTASI.md](docs/PRESENTASI.md) | Bahan presentasi: peta MVVM, urutan baca file, konsep OOP, class diagram, alur login |
| [docs/PANDUAN-DEVELOPER.md](docs/PANDUAN-DEVELOPER.md) | Panduan teknis lengkap: setup, struktur kode, alur stok, cara menambah fitur |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Penjelasan arsitektur dan MVVM |
| [database/README.md](database/README.md) | Setup database, migrasi, tabel |
| [docs/CONTRIBUTING.md](docs/CONTRIBUTING.md) | Aturan kerja tim: Git, commit, penulisan kode |
| [docs/AUDIT.md](docs/AUDIT.md) | Hasil audit kode dan daftar perbaikan |
| [docs/screenshots/](docs/screenshots/) | Screenshot setiap halaman per peran |

---
