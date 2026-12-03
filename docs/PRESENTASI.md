# SIKOPY — Bahan Presentasi: MVVM & OOP

Dokumen ini dipakai saat presentasi atau saat dosen membaca kode. Isinya: peta folder MVVM,
urutan membaca file, konsep OOP di tiap file, class diagram, dan satu alur lengkap (login)
dari layar sampai database.

---

## 1. Peta folder dalam satu tabel

Semua kode aplikasi ada di `SIKOPY/`. Folder teratas adalah **layer MVVM**, isi tiap layer
dibagi per **fitur** dengan nama subfolder yang sama.

```
SIKOPY/
├── Views/        V  → tampilan (.axaml), yang dilihat pengguna
├── ViewModels/   VM → data + aksi tombol untuk tiap View
├── Models/       M  → kelas data (akun, green bean, batch, penjualan, riwayat)
├── Database/     M  → repository: semua SQL ke PostgreSQL
│   └── Koneksi/      koneksi + RepositoryBase (induk semua repository)
├── Helpers/          hash password, membaca angka
├── Behaviors/        penyaring input di layar
└── Styles/, Assets/  ikon dan gambar
```

| Layer | Folder | Boleh tahu tentang | Tidak boleh tahu tentang |
|---|---|---|---|
| **View** | `Views/<Fitur>/` | ViewModel-nya (lewat binding) | SQL, database |
| **ViewModel** | `ViewModels/<Fitur>/` | Model, Repository | Tombol/kontrol di layar |
| **Model** | `Models/<Fitur>/`, `Database/<Fitur>/` | Database | View, ViewModel |

| Fitur | View | ViewModel | Model | Repository |
|---|---|---|---|---|
| Autentikasi | `LoginView`, `RegisterView`, `ForgotPasswordView` | `LoginViewModel`, `RegisterViewModel`, `ForgotPasswordViewModel` | (memakai `Pengguna/UserAccount`) | `AuthRepository` |
| Utama | `MainWindow`, `MainView` (sidebar) | `MainViewModel` (navigasi) | – | – |
| Dashboard | `DashboardView` | `DashboardViewModel` | `DashboardStats` | `DashboardRepository` |
| BahanBaku | `RawMaterialsView` | `RawMaterialsViewModel`, `RawMaterialRowViewModel` | `RawMaterial`, `RawMaterialDraft`, `LookupItem` | `RawMaterialRepository` |
| BatchRoasting | `RoastingView` | `RoastingViewModel` | `RoastingBatch`, `RoastingBatchDraft`, `RoastingBatchDetail`, `RoastedBean` | `RoastingRepository` |
| Etalase | `ShopWindowView` | `ShopWindowViewModel` | `SaleSummary` | `SalesRepository` |
| Riwayat | `HistoryView` | `HistoryViewModel` | `StockHistoryEntry` | `HistoryRepository` |
| Pengguna | `UsersView` | `UsersViewModel` | `UserAccount` → `AdminAccount`, `StaffAccount`, `CustomerAccount` | `UserRepository` |

**Aturan pasangan:** `Views/X/FooView` selalu berpasangan dengan `ViewModels/X/FooViewModel`.
`ViewLocator.cs` mencari View dengan mengganti kata `ViewModel` menjadi `View` pada nama kelas.

---

## 2. Urutan membaca file

Dari yang paling sederhana dan tidak bergantung ke kelas lain, naik ke yang merakit semuanya.

| No | File | Kenapa di urutan ini | Konsep OOP |
|---|---|---|---|
| 1 | `SIKOPY.Desktop/Program.cs` | Titik masuk aplikasi desktop | – |
| 2 | `App.axaml.cs` | Membuka layar pertama (`MainView`) | **Pewarisan** dari `Application`, override |
| 3 | `Models/Pengguna/UserAccount.cs` | Data akun yang login | **Abstraksi** (abstract class), **Enkapsulasi** (`private set`), factory `Create()` |
| 4 | `Models/Pengguna/AdminAccount.cs`, `StaffAccount.cs`, `CustomerAccount.cs` | Hak akses tiap peran | **Pewarisan** + **Polimorfisme** (override `IsAdmin`, `IsCustomer`) |
| 5 | `Models/BahanBaku/RawMaterial.cs` | Contoh model data + teks siap tampil | **Enkapsulasi** (`init`, properti hitungan) |
| 6 | `Helpers/PasswordHasher.cs` | Password disimpan sebagai hash | static class |
| 7 | `Database/Koneksi/PostgresConnectionFactory.cs` | Dari mana connection string dibaca | static class |
| 8 | `Database/Koneksi/RepositoryBase.cs` | Induk semua repository | **Abstraksi**, **Enkapsulasi** (`protected`) |
| 9 | `Database/Autentikasi/AuthRepository.cs` | SQL login & daftar | **Pewarisan** dari `RepositoryBase` |
| 10 | `Database/BahanBaku/RawMaterialInUseException.cs` | Error khusus aplikasi | **Pewarisan** dari `InvalidOperationException` |
| 11 | `ViewModels/ViewModelBase.cs` | Induk semua ViewModel | **Abstraksi**, **Pewarisan** dari `ObservableObject` |
| 12 | `ViewModels/Autentikasi/LoginViewModel.cs` | Logika halaman login | **Pewarisan**, **Enkapsulasi** (field `private readonly`) |
| 13 | `Views/Autentikasi/LoginView.axaml` | Tampilan login, binding ke ViewModel | – |
| 14 | `ViewLocator.cs` | Mencari View untuk ViewModel | **Interface** (`IDataTemplate`), **Polimorfisme** |
| 15 | `ViewModels/Utama/MainViewModel.cs` | Navigasi + cek peran | **Komposisi** (memegang semua ViewModel halaman), **Polimorfisme** (`CurrentUser.IsAdmin`) |
| 16 | `Views/Utama/MainView.axaml` | Sidebar, menu disembunyikan per peran | – |

> Setelah nomor 16, baca bagian **5. Alur login** sambil membuka file-file di atas.

---

## 3. Empat pilar OOP: di mana contohnya

| Pilar | Contoh di SIKOPY | Penjelasan singkat |
|---|---|---|
| **Enkapsulasi** | `UserAccount` (`private set`), `RepositoryBase` (`protected`), field `private readonly` di ViewModel | Data akun hanya bisa diisi lewat `UserAccount.Create()`. Cara membuka koneksi hanya bisa dipakai repository, bukan ViewModel. |
| **Pewarisan** | `AuthRepository : RepositoryBase`, `AdminAccount : UserAccount`, `LoginViewModel : ViewModelBase`, `RawMaterialInUseException : InvalidOperationException` | Kode bersama ditulis sekali di kelas induk. |
| **Polimorfisme** | `UserAccount.IsAdmin` / `IsCustomer` di-override oleh tiap peran; `MainViewModel` cukup bertanya `CurrentUser.IsAdmin` tanpa tahu kelas aslinya | Satu pertanyaan, jawaban berbeda per kelas turunan. |
| **Abstraksi** | `abstract class UserAccount`, `abstract class RepositoryBase`, `abstract class ViewModelBase`, interface `IDataTemplate` | Kelas induk tidak bisa dibuat langsung; hanya mendefinisikan kontrak. |

---

## 4. Class diagram

Bisa dilihat langsung di GitHub, VS Code (ekstensi *Markdown Preview Mermaid Support*), atau
ditempel ke https://mermaid.live.

### 4.1 Model: akun dan peran

```mermaid
classDiagram
    direction TB
    class UserAccount {
        <<abstract>>
        +Id int
        +Username string
        +FullName string
        +Role string
        +IsActive bool
        +IsAdmin bool*
        +IsCustomer bool*
        +Create(id, username, fullName, role, isActive)$ UserAccount
    }
    class AdminAccount {
        +IsAdmin = true
        +IsCustomer = false
    }
    class StaffAccount {
        +IsAdmin = false
        +IsCustomer = false
    }
    class CustomerAccount {
        +IsAdmin = false
        +IsCustomer = true
    }
    UserAccount <|-- AdminAccount
    UserAccount <|-- StaffAccount
    UserAccount <|-- CustomerAccount
```

### 4.2 Repository (akses database)

```mermaid
classDiagram
    direction TB
    class RepositoryBase {
        <<abstract>>
        #OpenConnectionAsync(ct)$ NpgsqlConnection
        #Typed(type, value)$ NpgsqlParameter
    }
    class PostgresConnectionFactory {
        <<static>>
        +OpenAsync(ct) NpgsqlConnection
    }
    RepositoryBase ..> PostgresConnectionFactory : memakai
    RepositoryBase <|-- AuthRepository
    RepositoryBase <|-- UserRepository
    RepositoryBase <|-- RawMaterialRepository
    RepositoryBase <|-- RoastingRepository
    RepositoryBase <|-- SalesRepository
    RepositoryBase <|-- HistoryRepository
    RepositoryBase <|-- DashboardRepository
```

### 4.3 ViewModel dan View

```mermaid
classDiagram
    direction TB
    class ObservableObject {
        <<CommunityToolkit.Mvvm>>
    }
    class ViewModelBase {
        <<abstract>>
    }
    class MainViewModel {
        +CurrentUser UserAccount
        +CurrentPage ViewModelBase
        +ShowDashboard()
        +ShowUsers()
        +Logout()
    }
    class ViewLocator {
        +Build(vm) Control
        +Match(data) bool
    }
    class IDataTemplate {
        <<interface>>
    }
    ObservableObject <|-- ViewModelBase
    ViewModelBase <|-- MainViewModel
    ViewModelBase <|-- LoginViewModel
    ViewModelBase <|-- DashboardViewModel
    ViewModelBase <|-- RawMaterialsViewModel
    ViewModelBase <|-- RoastingViewModel
    ViewModelBase <|-- ShopWindowViewModel
    ViewModelBase <|-- HistoryViewModel
    ViewModelBase <|-- UsersViewModel
    IDataTemplate <|.. ViewLocator
    MainViewModel o-- ViewModelBase : CurrentPage
    MainViewModel --> UserAccount : CurrentUser
    LoginViewModel --> AuthRepository : memakai
```

### 4.4 Layer MVVM

```mermaid
flowchart LR
    V["View<br/>LoginView.axaml"] -- "binding<br/>{Binding LoginCommand}" --> VM["ViewModel<br/>LoginViewModel"]
    VM -- "memanggil" --> R["Repository<br/>AuthRepository"]
    R -- "SQL" --> DB[("PostgreSQL<br/>tabel pengguna")]
    R -- "mengembalikan" --> M["Model<br/>UserAccount"]
    M --> VM
    VM -- "properti berubah,<br/>layar ikut berubah" --> V
```

---

## 5. Alur login: dari layar sampai database

| Langkah | File | Yang terjadi |
|---|---|---|
| 1 | `Views/Autentikasi/LoginView.axaml` | Pengguna mengetik username/password. `TextBox` di-binding ke `Username` dan `Password` di ViewModel. Tombol **Masuk** di-binding ke `LoginCommand`. |
| 2 | `ViewModels/Autentikasi/LoginViewModel.cs` | `LoginAsync()` dijalankan (dibuat otomatis jadi `LoginCommand` oleh `[RelayCommand]`). Memvalidasi isian, lalu memanggil repository. |
| 3 | `Database/Autentikasi/AuthRepository.cs` | `AuthenticateAsync()` membuka koneksi lewat `OpenConnectionAsync()` (warisan `RepositoryBase`), mengambil baris dari tabel `pengguna`. |
| 4 | `Helpers/PasswordHasher.cs` | `Verify()` mencocokkan password dengan hash PBKDF2 yang tersimpan. |
| 5 | `Models/Pengguna/UserAccount.cs` | `UserAccount.Create()` membuat `AdminAccount`, `StaffAccount` atau `CustomerAccount` sesuai kolom `peran`. |
| 6 | `ViewModels/Utama/MainViewModel.cs` | `OnLoginSucceeded()` menyimpan `CurrentUser`. Staf/admin dibawa ke Dashboard, pelanggan ke Etalase. |
| 7 | `ViewLocator.cs` | `CurrentPage` berganti ViewModel; ViewLocator menampilkan View pasangannya. |
| 8 | `Views/Utama/MainView.axaml` | Menu sidebar tampil/sembunyi lewat `IsStaff` dan `IsAdmin`, yang membaca `CurrentUser.IsCustomer` / `IsAdmin` (polimorfisme). |

---

## 6. Pertanyaan yang sering muncul

**Kenapa ada folder `Database/` padahal MVVM cuma M, V, VM?**
Repository adalah bagian dari **Model**: Model = data + cara mengambil/menyimpannya. Dipisah
ke folder sendiri supaya semua SQL ada di satu tempat dan kelas data di `Models/` tetap
sederhana.

**Di mana Controller?**
MVVM tidak punya Controller. Perannya (menerima aksi pengguna) diambil ViewModel lewat
**command** (`[RelayCommand]`) dan **binding**, jadi View tidak perlu kode untuk memanggil logika.

**Kenapa file `.axaml.cs` hampir kosong?**
Itu aturan MVVM: tampilan tidak berisi logika. Semua logika ada di ViewModel supaya bisa diuji
tanpa membuka layar.

**Bagaimana halaman berpindah?**
`MainViewModel.CurrentPage` diisi ViewModel halaman tujuan (`ShowDashboard()`, `ShowUsers()`,
dan lain-lain). Setiap method `ShowXxx()` mengecek peran lebih dulu, jadi menyembunyikan menu
saja tidak cukup untuk membobol halaman.

**Kenapa peran dibuat kelas turunan, bukan cukup string?**
Supaya aturan hak akses ada di kelas perannya masing-masing (polimorfisme). `MainViewModel`
tidak perlu membandingkan string peran; ia cukup bertanya `CurrentUser.IsAdmin`.
