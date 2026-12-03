# Arsitektur

Dokumen ini menjelaskan **bagaimana SIKOPY dibangun** dan **di mana kode-mu harus diletakkan**.
Ditulis untuk pemula. Kamu tidak perlu pengalaman Avalonia atau MVVM untuk mengikutinya.

---

## Istilah yang akan kamu temui

Kembali ke daftar ini kapan pun kamu bingung dengan sebuah istilah.

| Istilah | Arti sederhana |
|---|---|
| **Project** | Folder berisi file `.csproj`. Di-build menjadi satu program atau library. |
| **Solution** | Kumpulan project yang saling terkait (`SIKOPY.sln`). |
| **Avalonia** | Library yang dipakai untuk menggambar tombol, teks, jendela, dan lain-lain di semua platform. |
| **File `.axaml`** | File yang menggambarkan **tampilan** sebuah layar (ditulis dalam XML, mirip HTML). |
| **File `.axaml.cs`** | File C# pasangan file `.axaml` itu ("code-behind"). |
| **View** | Layar, atau bagian layar, yang **dilihat** pengguna. |
| **ViewModel** | Kelas C# yang menyimpan **data dan aksi** untuk sebuah View. |
| **Binding** | "Sambungan langsung" antara sesuatu di layar dan sebuah properti di ViewModel. |
| **Package** | Library siap pakai yang diunduh dari internet (NuGet), seperti Avalonia sendiri. |

---

## 1. Gambaran besar: satu aplikasi, empat peluncur

SIKOPY berjalan di **Desktop, Android, iOS dan Browser**, tapi aplikasinya **hanya ditulis sekali**.

Bayangkan seperti **satu kaset game dengan empat konsol berbeda**:
- **Kaset** (`SIKOPY/`) berisi seluruh game: semua layar, logika dan gambar.
- Setiap **konsol** (`SIKOPY.Desktop`, `SIKOPY.Android`, `SIKOPY.iOS`, `SIKOPY.Browser`) hanya tahu cara **menyalakan** kaset itu di perangkatnya sendiri.

```
                ┌──────────────────────────────┐
                │           SIKOPY             │  ← APLIKASINYA (layar, logika, gambar)
                │    99% kerja ada di sini     │
                └──────────────▲───────────────┘
                               │ dipakai keempatnya
        ┌───────────────┬──────┴────────┬────────────────┐
 SIKOPY.Desktop   SIKOPY.Android   SIKOPY.iOS     SIKOPY.Browser
 (Windows/Mac/    (HP dan          (iPhone/       (berjalan di
  Linux)           tablet)           iPad)          halaman web)
```

**Aturan #1:** tulis fitur di **`SIKOPY/`**. Keempat project peluncur sangat kecil dan jarang perlu disentuh.

Isi `SIKOPY/`:

| Folder / file | Isinya |
|---|---|
| `Views/<Fitur>/` | Layar (yang dilihat pengguna) |
| `ViewModels/<Fitur>/` | Data dan aksi di balik setiap layar |
| `Models/<Fitur>/` | Kelas data sederhana |
| `Database/<Fitur>/` | Repository (SQL), semuanya turunan `RepositoryBase` |
| `Database/Koneksi/` | Kode DB bersama: koneksi, `RepositoryBase`, pesan error |
| `Helpers/`, `Behaviors/` | Hash password, membaca angka, penyaring input |
| `GlobalUsings.cs` | Membuka semua namespace supaya file bisa saling memakai tipe |
| `Assets/` | Gambar dan ikon |
| `App.axaml` + `App.axaml.cs` | Pengaturan seluruh aplikasi (tema) dan kode yang membuka layar pertama |
| `ViewLocator.cs` | Pembantu yang mencari layar yang tepat untuk sebuah ViewModel (dijelaskan di [bagian 4](#4-viewlocator-cara-aplikasi-menemukan-layar-yang-tepat)) |

`<Fitur>` adalah salah satu dari: Autentikasi, Utama, Dashboard, BahanBaku, BatchRoasting, Etalase, Riwayat, Pengguna.

---

## 2. Yang terjadi saat aplikasi dibuka

Urutan kejadian saat seseorang membuka SIKOPY:

```
 1. Peluncur berjalan   →   2. Aplikasi memuat pengaturan   →   3. Layar pertama tampil
 (Desktop/Android/...)       (App.axaml)                          (MainView)
```

**Langkah 1: peluncur menjalankan aplikasi.** Setiap platform punya file "start" sendiri:

| Platform | File start | Fungsinya |
|---|---|---|
| Desktop | `SIKOPY.Desktop/Program.cs` | Membuka jendela biasa |
| Android | `SIKOPY.Android/MainActivity.cs` | Membuka aplikasi di HP |
| iOS | `SIKOPY.iOS/AppDelegate.cs` | Membuka aplikasi di iPhone |
| Browser | `SIKOPY.Browser/Program.cs` | Menggambar aplikasi di dalam `wwwroot/index.html` |

**Langkah 2: `App.axaml` memuat pengaturan seluruh aplikasi.**
Di sinilah tema diatur (Fluent, selalu terang karena desain SIKOPI hanya punya warna terang).
Di build Debug, file ini juga menyalakan **DevTools**: tekan **F12** saat aplikasi berjalan untuk memeriksa layar, mirip "Inspect Element" di browser.

**Langkah 3: `App.axaml.cs` menampilkan layar pertama.**
Desktop dan mobile menampilkan layar dengan cara berbeda:

| Platform | Yang ditampilkan |
|---|---|
| Desktop | `MainWindow` (sebuah jendela), dengan `MainView` di dalamnya |
| Android, iOS, Browser | `MainView` langsung (HP dan browser tidak punya "jendela") |

**Aturan #2:** `MainView` adalah layar pertama yang sebenarnya di **semua** platform. `MainWindow` hanya bingkai di desktop.
Jadi letakkan UI di **`MainView`** (atau layar di dalamnya), **bukan** di `MainWindow`. Kalau tidak, UI-nya tidak muncul di HP.

---

## 3. MVVM: cara sebuah layar disusun

SIKOPY memakai pola bernama **MVVM** (Model, View, ViewModel). Kedengarannya rumit, tapi idenya sederhana:
**pisahkan "tampilannya seperti apa" dari "apa yang dilakukannya".**

Bayangkan sebuah **restoran**:

| Bagian MVVM | Restoran | Di SIKOPY |
|---|---|---|
| **View** | Ruang makan dan menu: yang **dilihat** pelanggan | File `.axaml` di `Views/<Fitur>/` |
| **ViewModel** | Pelayan: menerima pesanan, membawa hasilnya | Kelas C# di `ViewModels/<Fitur>/` |
| **Model** | Dapur dan bahan: data yang sebenarnya | Kelas data di `Models/<Fitur>/` dan repository (SQL) di `Database/<Fitur>/` |

Pelanggan tidak pernah masuk ke dapur, dan dapur tidak peduli bagaimana ruang makannya. Setiap bagian punya satu tugas.

### Setiap layar selalu berpasangan

```
Views/Profil/ProfileView.axaml        ← tampilan layarnya
ViewModels/Profil/ProfileViewModel.cs ← data dan aksi tombol untuk layar itu
```

### Penjelasan ViewModel baris per baris

```csharp
public partial class ProfileViewModel : ViewModelBase
{
    [ObservableProperty] public partial string Name { get; set; } = "";

    [RelayCommand]
    private async Task SaveAsync() { /* simpan profil */ }
}
```

| Kode | Artinya |
|---|---|
| `: ViewModelBase` | Setiap ViewModel wajib turunan dari `ViewModelBase`. |
| `partial` | Wajib. Supaya toolkit bisa membuat kode tambahan secara otomatis. |
| `[ObservableProperty]` | "Saat `Name` berubah, perbarui layar secara otomatis." |
| `[RelayCommand]` pada `SaveAsync` | Membuat `SaveCommand` yang bisa dipakai tombol (akhiran `Async` dibuang dari namanya). |

### View terhubung ke ViewModel lewat "binding"

```xml
<UserControl ... x:DataType="vm:ProfileViewModel">
    <StackPanel>
        <TextBox Text="{Binding Name}" />
        <Button Content="Simpan" Command="{Binding SaveCommand}" />
    </StackPanel>
</UserControl>
```

- `{Binding Name}` adalah **kabel langsung**: saat pengguna mengetik, `Name` ikut berubah, dan saat kode mengubah `Name`, isi textbox ikut berubah.
- `{Binding SaveCommand}` artinya menekan tombol akan menjalankan `SaveAsync()`.
- `x:DataType="vm:ProfileViewModel"` memberi tahu compiler ViewModel mana yang dipakai layar ini. **Selalu tulis ini.** Kalau kamu salah ketik binding (misalnya `{Binding Nmae}`), build langsung gagal dan memberi tahu, bukannya layar diam-diam tidak menampilkan apa pun.

### Aturan yang perlu diingat

- ✅ Susunan layar ditulis di `.axaml`.
- ✅ Data dan logika ditulis di **ViewModel**.
- ❌ Jangan taruh logika (menyimpan, memuat, menghitung) di file code-behind `.axaml.cs`. Biarkan hampir kosong.

---

## 4. ViewLocator: cara aplikasi menemukan layar yang tepat

`ViewLocator.cs` adalah pembantu kecil yang menjawab satu pertanyaan:
**"Saya punya ViewModel ini. Layar mana yang harus ditampilkan?"**

Jawabannya **dicari lewat nama**. Kata `ViewModel` diganti menjadi `View`:

```
SIKOPY.ViewModels.Profil.ProfileViewModel   →   SIKOPY.Views.Profil.ProfileView
       ^^^^^^^^^               ^^^^^^^^^                ^^^^^             ^^^^
```

Seperti **sistem papan nama**: kalau namanya cocok, layarnya ketemu; kalau tidak, tidak ketemu.

Karena itu nama **wajib** mengikuti aturan ini:

| ✅ Berhasil | ❌ Gagal |
|---|---|
| `ProfileViewModel` + `ProfileView` | `ProfileViewModel` + `ProfilePage` |
| `ViewModels/Akun/AccountViewModel` + `Views/Akun/AccountView` | Subfolder berbeda, mis. `ViewModels/Akun/` + `Views/Profil/` |

**Kalau muncul tulisan `Not Found: SIKOPY.Views.Xxx.SomethingView` di aplikasi**, nama atau foldernya tidak cocok. Cek ejaannya.

> ⚠️ **Catatan untuk nanti (build release):** ViewLocator mencari layar lewat nama saat aplikasi berjalan. Saat membuat build release untuk iOS, Android atau Browser, alat build bisa membuang kode yang dianggap tidak terpakai, termasuk layar-layarmu. Kalau build release menampilkan `Not Found` padahal Debug berjalan normal, inilah penyebabnya. Solusinya: daftarkan setiap pasangan ViewModel → View secara manual di `ViewLocator.cs`, bukan dengan mencocokkan nama.

---

## 5. Package (dependency)

Package adalah library siap pakai (seperti Avalonia) yang diunduh oleh aplikasi.

**Semua versi package ditulis di satu tempat: `Directory.Packages.props`** (di root repo).
Dengan begitu semua project memakai versi yang sama.

### Aturan

- Semua package `Avalonia.*` **wajib punya nomor versi yang sama**. Kalau satu di-upgrade, upgrade semuanya bersamaan, atau aplikasi bisa gagal di-build atau berperilaku aneh.
- `AvaloniaUI.DiagnosticsSupport` (DevTools F12) hanya ikut di build **Debug**, jadi pengguna tidak pernah melihatnya.

---

## Ringkasan singkat

1. Tulis kode di **`SIKOPY/`**, bukan di empat project peluncur.
2. Letakkan UI di **`MainView`** (atau layar di dalamnya), bukan di `MainWindow`.
3. Setiap layar adalah pasangan: **`XxxView.axaml`** + **`XxxViewModel.cs`**, dengan nama dan subfolder fitur yang cocok.
4. Tampilan di `.axaml`, logika di ViewModel, dan code-behind tetap hampir kosong.
5. Selalu tambahkan `x:DataType` di View supaya salah ketik binding ketahuan saat build.
6. Versi package hanya ditulis di **`Directory.Packages.props`**.
