using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.Utama;

/// <summary>
/// Pengatur navigasi seluruh aplikasi.
/// Tujuan: menyimpan akun yang sedang login, menentukan halaman yang tampil (CurrentPage), dan
/// memastikan tiap halaman hanya bisa dibuka oleh peran yang berhak. Menyembunyikan menu di
/// sidebar saja tidak cukup; pengecekan peran wajib ada di sini.
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    public LoginViewModel Login { get; }
    public RegisterViewModel Register { get; }
    public ForgotPasswordViewModel ForgotPassword { get; }
    public RawMaterialsViewModel RawMaterials { get; } = new();
    public RoastingViewModel Roasting { get; } = new();
    public ShopWindowViewModel Shop { get; } = new();
    public HistoryViewModel History { get; } = new();
    public DashboardViewModel Dashboard { get; } = new();
    public UsersViewModel Users { get; } = new();

    private UserAccount? _currentUser;
    public UserAccount? CurrentUser
    {
        get => _currentUser;
        private set
        {
            if (SetProperty(ref _currentUser, value))
            {
                Roasting.CurrentUserId = value?.Id;
                Shop.CurrentUserId = value?.Id;
                Users.CurrentUserId = value?.Id;
                Shop.CustomerName = value?.FullName;
                OnPropertyChanged(nameof(IsAuthenticated));
                OnPropertyChanged(nameof(IsStaff));
                OnPropertyChanged(nameof(IsAdmin));
                OnPropertyChanged(nameof(CurrentUserName));
                OnPropertyChanged(nameof(CurrentUserRole));
                OnPropertyChanged(nameof(CurrentUserInitial));
            }
        }
    }

    public bool IsAuthenticated => CurrentUser is not null;
    public bool IsStaff => CurrentUser is { IsCustomer: false };
    public bool IsAdmin => CurrentUser is { IsAdmin: true };
    public string CurrentUserName => CurrentUser?.FullName ?? "Admin Roastery";
    public string CurrentUserRole => CurrentUser?.Role ?? "Admin";
    public string CurrentUserInitial => CurrentUser?.Initial ?? "A";

    private ViewModelBase _currentPage;
    public ViewModelBase CurrentPage
    {
        get => _currentPage;
        set
        {
            if (SetProperty(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(IsRawMaterialsPage));
                OnPropertyChanged(nameof(IsRoastingPage));
                OnPropertyChanged(nameof(IsShopPage));
                OnPropertyChanged(nameof(IsHistoryPage));
                OnPropertyChanged(nameof(IsDashboardPage));
                OnPropertyChanged(nameof(IsUsersPage));
            }
        }
    }

    public bool IsRawMaterialsPage => CurrentPage == RawMaterials;
    public bool IsRoastingPage => CurrentPage == Roasting;
    public bool IsShopPage => CurrentPage == Shop;
    public bool IsHistoryPage => CurrentPage == History;
    public bool IsDashboardPage => CurrentPage == Dashboard;
    public bool IsUsersPage => CurrentPage == Users;

    /// <summary>
    /// Menyiapkan halaman Masuk, Daftar dan Lupa Password beserta aksi perpindahannya, lalu
    /// menampilkan halaman Masuk.
    /// </summary>
    public MainViewModel()
    {
        Login = new LoginViewModel(OnLoginSucceeded, ShowRegister, ShowForgotPassword);
        Register = new RegisterViewModel(
            username => ShowLogin(username, "Akun berhasil dibuat. Silakan masuk."),
            () => ShowLogin());
        ForgotPassword = new ForgotPasswordViewModel(() => ShowLogin());
        _currentPage = Login;
    }

    /// <summary>
    /// Membuka Bahan Baku (khusus staf). Data dimuat ulang setiap kali dibuka supaya stok yang
    /// berubah di halaman lain tidak basi.
    /// </summary>
    public void ShowRawMaterials()
    {
        if (!IsStaff) return;
        CurrentPage = RawMaterials;
        _ = RawMaterials.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>Membuka Batch Roasting (khusus staf) dan memuat ulang datanya.</summary>
    public void ShowRoasting()
    {
        if (!IsStaff) return;
        CurrentPage = Roasting;
        _ = Roasting.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>Membuka Dashboard (khusus staf) dan memuat ulang angka ringkasannya.</summary>
    public void ShowDashboard()
    {
        if (!IsStaff) return;
        CurrentPage = Dashboard;
        _ = Dashboard.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>Membuka Pengguna (khusus admin) dan memuat ulang daftar akun.</summary>
    public void ShowUsers()
    {
        if (!IsAdmin) return;
        CurrentPage = Users;
        _ = Users.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>
    /// Membuka Riwayat (khusus staf) dan memuat ulang mutasi stok serta penjualan.
    /// </summary>
    public void ShowHistory()
    {
        if (!IsStaff) return;
        CurrentPage = History;
        _ = History.LoadCommand.ExecuteAsync(null);
    }

    /// <summary>Membuka halaman Masuk, opsional dengan username terisi dan pesan status.</summary>
    private void ShowLogin(string? prefillUsername = null, string? statusMessage = null)
    {
        Login.Reset(prefillUsername, statusMessage);
        CurrentPage = Login;
    }

    /// <summary>Membuka halaman Daftar dalam keadaan kosong.</summary>
    private void ShowRegister()
    {
        Register.Reset();
        CurrentPage = Register;
    }

    /// <summary>Membuka halaman Lupa Password.</summary>
    private void ShowForgotPassword() => CurrentPage = ForgotPassword;

    /// <summary>Keluar: menghapus akun yang login lalu kembali ke halaman Masuk.</summary>
    [RelayCommand]
    private void Logout()
    {
        CurrentUser = null;
        ShowLogin();
    }

    /// <summary>
    /// Dipanggil setelah login berhasil. Staf diarahkan ke Dashboard, pelanggan ke Etalase.
    /// </summary>
    private void OnLoginSucceeded(UserAccount user)
    {
        CurrentUser = user;
        // Pelanggan hanya boleh ke Etalase.
        if (IsStaff) ShowDashboard();
        else ShowShop();
    }
    
    /// <summary>Membuka Etalase (semua peran) dan memuat produk yang sedang dijual.</summary>
    public void ShowShop()
    {
        CurrentPage = Shop;
        _ = Shop.LoadAsync();
    }

    
}
