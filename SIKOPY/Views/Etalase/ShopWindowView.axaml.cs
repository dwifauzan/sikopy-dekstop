using Avalonia.Controls;
using Avalonia.Input;

namespace SIKOPY.Views.Etalase;

/// <summary>Kode belakang halaman Etalase. Logikanya ada di ShopWindowViewModel.</summary>
public partial class ShopWindowView : UserControl
{
    /// <summary>Memuat tampilan dari file .axaml.</summary>
    public ShopWindowView()
    {
        InitializeComponent();
    }

    /// <summary>Menutup popup keranjang saat area gelap di luar popup diklik.</summary>
    private void Backdrop_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (DataContext is ShopWindowViewModel vm)
        {
            vm.CloseCart();
        }
    }
}
