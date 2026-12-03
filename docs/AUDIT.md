# Audit kode — 2026-11-29

Audit seluruh repo pada commit `13ac475`. Temuan diberi nomor supaya bisa disebut
seperti "perbaiki 2 dan 5". Centang atau hapus setiap temuan setelah diperbaiki.

**Isi repo ini:** SIKOPY adalah aplikasi desktop (Avalonia, .NET 10) untuk roastery
kopi. Staf mencatat stok green bean, mencatat batch roasting dan mengatur harga.
Pelanggan membeli roast bean di Etalase. Setiap salinan aplikasi terhubung langsung
ke satu database PostgreSQL; tidak ada server di tengahnya.

**Beban yang diasumsikan:** satu roastery, beberapa staf dan sejumlah pelanggan, mungkin
dua atau tiga salinan aplikasi berjalan bersamaan ke satu database lokal atau kantor.

Kode inti untuk stok dan uang sudah kokoh. Setiap perubahan stok berjalan dalam satu
transaksi (sekumpulan penulisan database yang semuanya berhasil atau semuanya gagal), dan
checkout mengunci baris yang diubahnya, jadi dua orang yang membayar bersamaan tidak bisa
menjual melebihi stok. Masalah paling serius adalah cara aplikasi login ke database.

---

## Wajib diperbaiki

### 1. Setiap salinan aplikasi login ke database sebagai `postgres`, sang superuser

`SIKOPY.Desktop/database.local.json` (sudah dicek: `rolsuper = t`)

- **Apa ini:** Connection string disimpan sebagai teks biasa di file di samping
  aplikasi. Superuser adalah akun database tanpa batasan.
- **Masalah:** Siapa pun yang bisa membuka file itu mendapat hak penuh atas database.
  Superuser bahkan bisa menjalankan perintah shell di mesin database lewat
  `COPY … TO PROGRAM`. Kalau pelanggan memakai aplikasi di PC toko, ia bisa membaca file itu.
- **Solusi:** Buat role biasa (`CREATE ROLE sikopy_app LOGIN PASSWORD '…'`). Beri role itu
  `SELECT, INSERT, UPDATE, DELETE` pada 9 tabel dan `USAGE` pada sequence-nya
  (penghitung yang membuat id baru). Pakai role itu di connection string. Kira-kira
  5 baris SQL ditambah satu langkah di `database/README.md`.
- **Jika dilewati:** Satu file yang bocor berarti kendali penuh atas database dan mesin
  tempat database berjalan. Cek peran di dalam aplikasi tetap jadi keterbatasan yang
  diketahui; perbaikan ini membatasi kerusakan hanya pada tabel milik SIKOPY.

---

## Sebaiknya diperbaiki

### 2. Total penjualan di Riwayat salah setelah 200 penjualan

`SIKOPY/ViewModels/Riwayat/HistoryViewModel.cs`, `SIKOPY/Database/Etalase/SalesRepository.cs`

- **Apa ini:** Tab Penjualan menampilkan "N penjualan · Rp total".
- **Masalah:** `GetSalesAsync` hanya mengembalikan 200 penjualan terbaru, dan totalnya
  hanya menjumlahkan itu. Mulai penjualan ke-201, layar menampilkan "200 penjualan" dan
  total yang terlalu kecil, tanpa keterangan bahwa datanya terpotong. Tab stok sudah
  menulis "500 transaksi terbaru"; tab ini belum.
- **Solusi:** Tiru pola tab stok:
  `sales.Count >= 200 ? "200 penjualan terbaru · …" : …`. Satu baris.
- **Jika dilewati:** Orang mengira total itu adalah semua penjualan dan salah menghitung uang.

### 3. Keranjang tetap ada setelah logout

`SIKOPY/ViewModels/Utama/MainViewModel.cs`

- **Apa ini:** `Logout` menghapus user yang login tetapi tidak menghapus `Shop.CartItems`.
- **Masalah:** Pelanggan A mengisi keranjang lalu logout. Pelanggan B login di PC yang sama,
  melihat keranjang A, dan bisa membayarnya atas nama B.
- **Solusi:** Di `Logout`, kosongkan keranjang di memori sebelum `ShowLogin()`. Kalau
  keranjang memang harus bertahan setelah logout, simpan per user
  (`shop_cart_{userId}.json`).
- **Jika dilewati:** Di PC toko yang dipakai bersama, pesanan satu pelanggan tercatat atas
  nama pelanggan lain.

### 4. Green bean yang sudah dipakai batch tidak bisa dihapus atau disembunyikan

`SIKOPY/Views/BahanBaku/RawMaterialsView.axaml`

- **Apa ini:** Sisa dari review dokumentasi sebelumnya.
- **Masalah:** **Hapus permanen** menolak green bean itu, dan **Nonaktifkan** dijadikan
  komentar, jadi green bean itu tetap ada di daftar selamanya. Dialog hapus masih
  menyuruh pengguna menekan tombol **Nonaktifkan** yang disembunyikan.
- **Solusi:** Buka komentar 3 baris itu. Kode di baliknya (`ConfirmDeactivateAsync`,
  `RawMaterialRepository.DeactivateAsync`) masih berfungsi.
- **Jika dilewati:** Green bean lama menumpuk di daftar.

### 5. Belum ada tes untuk kode uang dan stok

`SalesRepository.CheckoutAsync`, `RoastingRepository.UpdateAsync` / `DeactivateAsync`

- **Apa ini:** Kode ini memindahkan stok dan uang, dan tidak ada yang mengeceknya
  secara otomatis.
- **Masalah:** Perubahan kecil, seperti membuang `FOR UPDATE` (kunci baris) atau
  membalik `>=`, bisa membuat orang menjual melebihi stok atau kehilangan green bean
  saat batch dihapus. Tidak ada yang gagal untuk memperingatkanmu.
- **Solusi:** Tambahkan satu project xUnit (framework tes .NET) yang berjalan ke
  database sementara. Tulis satu tes: buat batch, jual sebagian, lalu cek bahwa checkout
  kedua yang melebihi sisa stok gagal, dan stok serta riwayat tetap cocok.
- **Jika dilewati:** Bug stok baru ketahuan sebagai angka yang salah beberapa minggu kemudian.

### 6. Kode mati dan salinan buatan sendiri dari class library di view model toko

`SIKOPY/ViewModels/Etalase/ShopWindowViewModel.cs`

- **Apa ini:** Ada beberapa bagian yang tidak dipakai atau sudah disediakan toolkit:
  - Satu-satunya pemanggil adalah `new()` di `MainViewModel`, jadi konstruktor dengan
    parameter batch, overload `LoadProducts(batches…)` dan `MapBatches` tidak terpakai.
  - Hook `persistCartAction` dan `loadPersistedCartFunc` tidak pernah diisi.
  - Dua class private `RelayCommand` meniru apa yang sudah disediakan
    CommunityToolkit.Mvvm.
- **Masalah:** Sekitar 100 baris yang harus dibaca dan dirawat seseorang, di file
  terbesar di repo.
- **Solusi:** Hapus konstruktor, overload, `MapBatches` dan kedua hook yang tidak terpakai.
  Ganti class private itu dengan `CommunityToolkit.Mvvm.Input.RelayCommand` /
  `RelayCommand<T>`. Pemanggilannya tetap sama, kecuali `RaiseCanExecuteChanged()`
  menjadi `NotifyCanExecuteChanged()`.
- **Jika dilewati:** Orang berikutnya yang mengubah keranjang membaca kode yang tidak melakukan apa-apa.

---

## Bagus jika ada

### 7. Pembantu yang sama ada dua kali

`SIKOPY/Database/BahanBaku/RawMaterialRepository.cs` `Nullable(...)` dan
`SIKOPY/Database/BatchRoasting/RoastingRepository.cs` `Typed(...)`

- **Apa ini:** Keduanya membuat parameter SQL bertipe yang boleh NULL.
- **Masalah:** Kodenya sama persis. `SalesRepository` sudah memakai
  `RoastingRepository.Typed`.
- **Solusi:** Hapus `Nullable` dan panggil `RoastingRepository.Typed`. Hemat 3 baris.
- **Jika dilewati:** Tidak ada yang rusak.

### Hal kecil yang tidak dibahas

- Username membedakan huruf besar dan kecil, jadi `Admin` dan `admin` bisa sama-sama ada.
- Harga per kg yang bukan kelipatan 10 akan dibulatkan saat disimpan per gram.
- `GetBatchesAsync` punya batas default 50 yang tidak terpakai.

---

**Kesimpulan:** perbaiki 1 dulu, lalu 2 dan 3. Keduanya hanya satu atau dua baris.

**Penghematan:** sekitar -105 baris dan 0 dependency bisa dibuang (temuan 6 dan 7).

**Tidak dicek:** sebagian besar layar `.axaml` selain yang disebut di atas, pengecekan input
`RawMaterialsViewModel` dan `RoastingViewModel` secara menyeluruh, `LoginViewModel`, dan
peluncur Android/iOS/Browser. Aplikasi tidak dijalankan, dan belum ada tes yang bisa dijalankan.
