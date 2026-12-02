using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.Autentikasi;

/// <summary>
/// Logika halaman Daftar (registrasi akun pelanggan).
/// Tujuan: memvalidasi isian lalu membuat akun baru dengan peran Pelanggan.
/// </summary>
public partial class RegisterViewModel : ViewModelBase
{
    private readonly AuthRepository _repository = new();
    private readonly Action<string> _onRegisterSuccess;
    private readonly Action _onNavigateToLogin;

    /// <summary>Konstruktor kosong khusus untuk pratinjau desain di IDE.</summary>
    public RegisterViewModel()
        : this(_ => { }, () => { })
    {
    }

    /// <summary>
    /// Membuat halaman daftar dengan aksi saat pendaftaran berhasil (username dikirim ke
    /// halaman login) dan saat kembali ke login.
    /// </summary>
    public RegisterViewModel(Action<string> onRegisterSuccess, Action onNavigateToLogin)
    {
        _onRegisterSuccess = onRegisterSuccess;
        _onNavigateToLogin = onNavigateToLogin;
    }

    [ObservableProperty] public partial string FullName { get; set; } = string.Empty;
    [ObservableProperty] public partial string Username { get; set; } = string.Empty;
    [ObservableProperty] public partial string Password { get; set; } = string.Empty;
    [ObservableProperty] public partial string ConfirmPassword { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsPasswordVisible { get; set; }
    [ObservableProperty] public partial bool IsConfirmPasswordVisible { get; set; }
    [ObservableProperty] public partial string ErrorMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RegisterCommand))]
    public partial bool IsLoading { get; set; }

    public char PasswordChar => IsPasswordVisible ? '\0' : '•';
    public char ConfirmPasswordChar => IsConfirmPasswordVisible ? '\0' : '•';
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);

    // Setiap isian diubah, pesan error lama dihapus.
    partial void OnFullNameChanged(string value) => ErrorMessage = string.Empty;
    partial void OnUsernameChanged(string value) => ErrorMessage = string.Empty;
    partial void OnPasswordChanged(string value) => ErrorMessage = string.Empty;
    partial void OnConfirmPasswordChanged(string value) => ErrorMessage = string.Empty;
    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));

    /// <summary>Memperbarui karakter penyamar password.</summary>
    partial void OnIsPasswordVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(PasswordChar));
    }

    /// <summary>Memperbarui karakter penyamar konfirmasi password.</summary>
    partial void OnIsConfirmPasswordVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(ConfirmPasswordChar));
    }

    /// <summary>Menampilkan atau menyembunyikan password.</summary>
    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordVisible = !IsPasswordVisible;
    }

    /// <summary>Menampilkan atau menyembunyikan konfirmasi password.</summary>
    [RelayCommand]
    private void ToggleConfirmPasswordVisibility()
    {
        IsConfirmPasswordVisible = !IsConfirmPasswordVisible;
    }

    /// <summary>Kembali ke halaman Masuk.</summary>
    [RelayCommand]
    private void NavigateToLogin()
    {
        _onNavigateToLogin();
    }

    /// <summary>
    /// Memvalidasi nama, username (3-50 karakter, tanpa spasi, belum dipakai) dan password
    /// (minimal 6 karakter, konfirmasi sama), lalu menyimpan akun baru berperan Pelanggan.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanRegister))]
    private async Task RegisterAsync(CancellationToken cancellationToken = default)
    {
        var fullName = FullName.Trim();
        var username = Username.Trim();

        if (fullName.Length == 0)
        {
            ErrorMessage = "Nama lengkap wajib diisi.";
            return;
        }

        if (fullName.Length > 100)
        {
            ErrorMessage = "Nama lengkap maksimal 100 karakter.";
            return;
        }

        if (username.Length == 0)
        {
            ErrorMessage = "Username wajib diisi.";
            return;
        }

        if (username.Length < 3)
        {
            ErrorMessage = "Username minimal 3 karakter.";
            return;
        }

        if (username.Length > 50)
        {
            ErrorMessage = "Username maksimal 50 karakter.";
            return;
        }

        if (username.Any(char.IsWhiteSpace))
        {
            ErrorMessage = "Username tidak boleh mengandung spasi.";
            return;
        }

        if (string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Password wajib diisi.";
            return;
        }

        if (Password.Length < 6)
        {
            ErrorMessage = "Password minimal 6 karakter.";
            return;
        }

        if (!string.Equals(Password, ConfirmPassword, StringComparison.Ordinal))
        {
            ErrorMessage = "Konfirmasi password tidak cocok.";
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;
        try
        {
            if (await _repository.UsernameExistsAsync(username, cancellationToken))
            {
                ErrorMessage = "Username sudah digunakan.";
                return;
            }

            var createdUser = await _repository.CreateUserAsync(
                username,
                Password,
                fullName,
                UserAccount.CustomerRole,
                cancellationToken);

            Reset();
            _onRegisterSuccess(createdUser.Username);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Gagal mendaftar: {DatabaseErrorMessage.Describe(exception)}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>Tombol Daftar hanya aktif saat tidak sedang memproses pendaftaran.</summary>
    private bool CanRegister() => !IsLoading;

    /// <summary>Mengosongkan seluruh isian form daftar.</summary>
    public void Reset()
    {
        FullName = string.Empty;
        Username = string.Empty;
        Password = string.Empty;
        ConfirmPassword = string.Empty;
        IsPasswordVisible = false;
        IsConfirmPasswordVisible = false;
        ErrorMessage = string.Empty;
        IsLoading = false;
    }
}
