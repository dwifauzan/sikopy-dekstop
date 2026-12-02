using System;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.Autentikasi;

/// <summary>
/// Logika halaman Masuk (login).
/// Tujuan: memvalidasi isian, mengecek akun ke database, lalu memberi tahu MainViewModel bahwa
/// login berhasil.
/// </summary>
public partial class LoginViewModel : ViewModelBase
{
    private readonly AuthRepository _repository = new();
    private readonly Action<UserAccount> _onLoginSuccess;
    private readonly Action _onNavigateToRegister;
    private readonly Action _onNavigateToForgotPassword;

    /// <summary>Konstruktor kosong khusus untuk pratinjau desain di IDE.</summary>
    public LoginViewModel()
        : this(_ => { }, () => { }, () => { })
    {
    }

    /// <summary>
    /// Membuat halaman login dengan aksi yang dijalankan saat login berhasil, saat pindah ke
    /// Daftar, dan saat pindah ke Lupa Password.
    /// </summary>
    public LoginViewModel(
        Action<UserAccount> onLoginSuccess,
        Action onNavigateToRegister,
        Action onNavigateToForgotPassword)
    {
        _onLoginSuccess = onLoginSuccess;
        _onNavigateToRegister = onNavigateToRegister;
        _onNavigateToForgotPassword = onNavigateToForgotPassword;
    }

    [ObservableProperty] public partial string Username { get; set; } = string.Empty;
    [ObservableProperty] public partial string Password { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsPasswordVisible { get; set; }
    [ObservableProperty] public partial string ErrorMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial bool IsLoading { get; set; }

    public char PasswordChar => IsPasswordVisible ? '\0' : '•';
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    /// <summary>Menghapus pesan error/status lama begitu username diketik ulang.</summary>
    partial void OnUsernameChanged(string value)
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }

    /// <summary>Menghapus pesan error/status lama begitu password diketik ulang.</summary>
    partial void OnPasswordChanged(string value)
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
    }

    // Memberi tahu tampilan agar kotak pesan muncul/hilang mengikuti isi pesan.
    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasError));
    partial void OnStatusMessageChanged(string value) => OnPropertyChanged(nameof(HasStatus));

    /// <summary>Memperbarui karakter penyamar password saat tombol mata ditekan.</summary>
    partial void OnIsPasswordVisibleChanged(bool value)
    {
        OnPropertyChanged(nameof(PasswordChar));
    }

    /// <summary>Menampilkan atau menyembunyikan password yang diketik.</summary>
    [RelayCommand]
    private void TogglePasswordVisibility()
    {
        IsPasswordVisible = !IsPasswordVisible;
    }

    /// <summary>Pindah ke halaman Daftar.</summary>
    [RelayCommand]
    private void NavigateToRegister()
    {
        _onNavigateToRegister();
    }

    /// <summary>Pindah ke halaman Lupa Password.</summary>
    [RelayCommand]
    private void NavigateToForgotPassword()
    {
        _onNavigateToForgotPassword();
    }

    /// <summary>
    /// Memvalidasi isian lalu mencoba masuk. Bila berhasil, password dikosongkan dan
    /// MainViewModel membuka halaman sesuai peran; bila gagal, pesan error ditampilkan.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync(CancellationToken cancellationToken = default)
    {
        var username = Username.Trim();
        if (username.Length == 0)
        {
            ErrorMessage = "Username wajib diisi.";
            return;
        }

        if (username.Length > 50)
        {
            ErrorMessage = "Username maksimal 50 karakter.";
            return;
        }

        if (string.IsNullOrEmpty(Password))
        {
            ErrorMessage = "Password wajib diisi.";
            return;
        }

        IsLoading = true;
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;
        try
        {
            var user = await _repository.AuthenticateAsync(username, Password, cancellationToken);
            if (user is null)
            {
                ErrorMessage = "Username atau password salah.";
                return;
            }

            Password = string.Empty;
            IsPasswordVisible = false;
            _onLoginSuccess(user);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            ErrorMessage = $"Gagal masuk: {DatabaseErrorMessage.Describe(exception)}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>Tombol Masuk hanya aktif saat tidak sedang memproses login.</summary>
    private bool CanLogin() => !IsLoading;

    /// <summary>
    /// Mengosongkan form login, opsional mengisi username dan pesan status (mis. setelah daftar
    /// berhasil).
    /// </summary>
    public void Reset(string? prefillUsername = null, string? statusMessage = null)
    {
        Username = prefillUsername ?? string.Empty;
        Password = string.Empty;
        IsPasswordVisible = false;
        ErrorMessage = string.Empty;
        StatusMessage = statusMessage ?? string.Empty;
        IsLoading = false;
    }
}
