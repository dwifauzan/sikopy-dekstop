# Database

SIKOPY menyimpan semua data di PostgreSQL (versi 13 atau lebih baru). Halaman ini membahas:
- membuat database baru
- memperbarui database yang sudah ada
- menghubungkan aplikasi ke database
- mengatasi masalah yang sering muncul

Contoh di sini memakai nama database **`sikopy`**. PostgreSQL menganggap `Sikopy` dan
`sikopy` sebagai **database yang berbeda**, jadi pakai nama yang sama di semua tempat,
termasuk di `database.local.json`.

---

## Daftar isi

1. [Database baru](#database-baru)
2. [Memperbarui database yang sudah ada](#memperbarui-database-yang-sudah-ada)
3. [Menghubungkan aplikasi](#menghubungkan-aplikasi)
4. [Akun admin pertama](#akun-admin-pertama)
5. [Tabel](#tabel)
6. [Mengubah skema](#mengubah-skema)
7. [Pemecahan masalah](#pemecahan-masalah)

---

## Database baru

`database/schema.sql` selalu berisi skema **lengkap dan terbaru**, termasuk semua
migrasi. Untuk database baru yang masih kosong, cukup jalankan satu file ini.

### Command line

```bash
createdb -U postgres sikopy
psql -U postgres -d sikopy -f database/schema.sql
```

### pgAdmin

1. Klik kanan **Databases → Create → Database…**, beri nama `sikopy`, lalu **Save**.
2. Klik kanan `sikopy` dan pilih **Query Tool**.
3. **File → Open File**, lalu pilih `database/schema.sql`.
4. Tekan **F5** untuk menjalankannya.
5. Klik kanan `sikopy` dan pilih **Refresh**. Harus ada 9 tabel di
   **Schemas → public → Tables**.

### TablePlus

Hubungkan, pilih database `sikopy`, buka `database/schema.sql` di query baru, lalu jalankan seluruh isinya.

---

## Memperbarui database yang sudah ada

Kalau database-mu dibuat sebelumnya, **jangan jalankan `schema.sql` lagi**, karena
tabelnya sudah ada. Jalankan hanya migrasi yang belum ada, urut sesuai nomor:

| Migrasi | Menambahkan | Kamu perlu ini jika… |
|---|---|---|
| `001_initial_schema.sql` | Semua tabel | Tidak pernah; sudah tercakup di `schema.sql` |
| `002_raw_material_constraints.sql` | Stok/harga tidak boleh negatif; baris riwayat harus valid | Bahan Baku menampilkan error constraint |
| `003_user_active_flag.sql` | `pengguna.is_aktif`, dipakai untuk menonaktifkan akun | Login gagal dengan pesan "Struktur database belum sesuai" |

```bash
psql -U postgres -d sikopy -f database/migrations/003_user_active_flag.sql
```

Cara mengecek apa yang sudah ada di database-mu:

```sql
-- 002 sudah dijalankan jika query ini menghasilkan 4 baris
SELECT conname FROM pg_constraint WHERE conname LIKE 'ck_%';

-- 003 sudah dijalankan jika query ini menghasilkan 1 baris
SELECT column_name FROM information_schema.columns
WHERE table_name = 'pengguna' AND column_name = 'is_aktif';
```

> Setiap kali pull dan ada file baru di `database/migrations/`, jalankan file itu sebelum
> membuka aplikasi.

---

## Menghubungkan aplikasi

Aplikasi mencari connection string dengan urutan ini:

1. variabel lingkungan `SIKOPY_DATABASE_CONNECTION_STRING`;
2. file `SIKOPY.Desktop/database.local.json`.

### Disarankan: file lokal

```bash
cp SIKOPY.Desktop/database.local.example.json SIKOPY.Desktop/database.local.json
```

```json
{
  "ConnectionString": "Host=localhost;Port=5432;Database=sikopy;Username=postgres;Password=password_kamu"
}
```

- Hapus `Password=...` kalau server lokalmu tidak meminta password.
- File ini ada di `.gitignore`, jadi password-mu tidak pernah ikut di-commit.
- File ini disalin ke samping aplikasi saat build. Setelah mengubahnya, jalankan atau build ulang.

### Alternatif: variabel lingkungan

Ini mengalahkan isi file, tapi hanya di terminal atau konfigurasi run IDE tempat kamu mengaturnya.

```bash
# macOS / Linux
export SIKOPY_DATABASE_CONNECTION_STRING='Host=localhost;Port=5432;Database=sikopy;Username=postgres;Password=password_kamu'
```

```powershell
# Windows PowerShell
$env:SIKOPY_DATABASE_CONNECTION_STRING = "Host=localhost;Port=5432;Database=sikopy;Username=postgres;Password=password_kamu"
```

Di Rider, tambahkan di **Run → Edit Configurations… → SIKOPY.Desktop → Environment variables**.

---

## Akun admin pertama

Akun baru yang dibuat di halaman **Daftar** mendapat peran `Pelanggan`.
Untuk membuat admin pertama, daftar di aplikasi, lalu jalankan:

```sql
UPDATE pengguna SET peran = 'Admin' WHERE nama_pengguna = 'username_kamu';
```

Setelah itu, kelola akun lain dari halaman **Pengguna** di aplikasi:
ubah peran, reset password, nonaktifkan akun. Perannya adalah `Pelanggan`,
`Staf` dan `Admin`.

Terkunci, misalnya karena satu-satunya admin lupa password? Jadikan akun lain admin
dengan SQL di atas, lalu reset password-nya dari **Pengguna**.

---

## Tabel

| Tabel | Isi |
|---|---|
| `pengguna` | Akun: username, hash password, nama, peran (`peran`), `is_aktif` |
| `jenis_biji_kopi_mentah` | Jenis green bean (terisi otomatis dari form) |
| `metode_proses` | Metode proses (terisi otomatis dari form) |
| `biji_kopi_mentah` | Green bean: asal, stok dalam **kg**, harga per kg |
| `batch_roasting` | Batch roasting: green bean dipakai (**g**), hasil (**g**), level, tanggal |
| `biji_kopi_roasted` | Produk roast bean, satu per batch: stok dalam **g**, `harga_per_gram` |
| `riwayat_stok` | Setiap perubahan stok (MASUK/KELUAR). `referensi` = kode batch atau nomor invoice |
| `penjualan` | Penjualan: nomor invoice, pembeli, total |
| `detail_penjualan` | Baris penjualan: produk, gram, harga per gram, subtotal |

Data yang punya riwayat tidak pernah dihapus permanen. Batch, produk dan akun
disembunyikan dengan `is_aktif = FALSE`. Satu-satunya pengecualian adalah **Hapus permanen**
pada green bean, yang hanya diizinkan bila belum ada batch yang memakainya.

---

## Mengubah skema

1. Tambahkan file bernomor baru: `database/migrations/004_nama_singkat.sql`. Bungkus dengan
   `BEGIN; … COMMIT;`, dan pakai `IF NOT EXISTS` bila bisa, supaya aman dijalankan dua kali.
2. Lakukan perubahan yang sama di `database/schema.sql`, supaya database baru juga mendapatkannya.
3. Tambahkan satu baris di tabel [Memperbarui database yang sudah ada](#memperbarui-database-yang-sudah-ada).
4. Tulis di PR bahwa teman tim harus menjalankan migrasinya.

Jangan pernah mengubah migrasi yang sudah di-merge. Buat migrasi baru.

---

## Pemecahan masalah

| Pesan | Solusi |
|---|---|
| "Koneksi database belum diatur" | Buat `SIKOPY.Desktop/database.local.json` ([Menghubungkan aplikasi](#menghubungkan-aplikasi)) |
| "Database tidak ditemukan" | Nama di connection string tidak cocok. Cek `sikopy` vs `Sikopy` |
| "Login ke database gagal" | Username atau password di connection string salah |
| "Struktur database belum sesuai" | Ada migrasi yang belum dijalankan. Lihat [Memperbarui database yang sudah ada](#memperbarui-database-yang-sudah-ada) |
| "Tidak dapat terhubung ke database" | PostgreSQL tidak berjalan, atau host/port salah |
| `current transaction is aborted` saat import | Yang penting hanya error **pertama**. Biasanya tabelnya sudah ada. Untuk database dev yang kosong, hapus, buat ulang, lalu import lagi |

Untuk mereset database dev lokal, hapus di pgAdmin (**Delete/Drop**), buat lagi,
lalu jalankan `schema.sql`. **Ini menghapus semua datanya.**
