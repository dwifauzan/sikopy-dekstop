using System;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.Autentikasi;

/// <summary>
/// Logika halaman Lupa Password.
/// Tujuan: hanya memberi tahu pengguna untuk menghubungi admin. Reset mandiri sengaja dihapus
/// karena dulu siapa pun bisa mengganti password akun lain hanya dengan tahu username-nya.
/// </summary>
public partial class ForgotPasswordViewModel : ViewModelBase
{
    private readonly Action _onNavigateToLogin;

    /// <summary>Konstruktor kosong khusus untuk pratinjau desain di IDE.</summary>
    public ForgotPasswordViewModel()
        : this(() => { })
    {
    }

    /// <summary>Membuat halaman dengan aksi untuk kembali ke halaman Masuk.</summary>
    public ForgotPasswordViewModel(Action onNavigateToLogin)
    {
        _onNavigateToLogin = onNavigateToLogin;
    }

    /// <summary>Kembali ke halaman Masuk.</summary>
    [RelayCommand]
    private void NavigateToLogin() => _onNavigateToLogin();
}
