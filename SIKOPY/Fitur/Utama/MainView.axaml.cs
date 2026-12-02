using Avalonia.Controls;
using Avalonia.Input;

namespace SIKOPY.Fitur.Utama;

/// <summary>
/// Kode belakang tampilan utama (sidebar + area halaman).
/// Tujuan: meneruskan klik menu sidebar ke MainViewModel. Pengecekan peran dilakukan di
/// MainViewModel, bukan di sini.
/// </summary>
public partial class MainView : UserControl
{
    /// <summary>Memuat tampilan dari file .axaml.</summary>
    public MainView()
    {
        InitializeComponent();
    }

    /// <summary>Menu Bahan Baku diklik.</summary>
    private void NavRawMaterials_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowRawMaterials();
    }

    /// <summary>Menu Batch Roasting diklik.</summary>
    private void NavRoasting_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowRoasting();
    }

    /// <summary>Menu Etalase diklik.</summary>
    private void NavShop_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowShop();
    }

    /// <summary>Menu Riwayat diklik.</summary>
    private void NavHistory_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowHistory();
    }

    /// <summary>Menu Dashboard diklik.</summary>
    private void NavDashboard_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowDashboard();
    }

    /// <summary>Menu Pengguna diklik.</summary>
    private void NavUsers_Tapped(object? sender, TappedEventArgs e)
    {
        if (DataContext is MainViewModel vm) vm.ShowUsers();
    }
}
