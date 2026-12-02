using CommunityToolkit.Mvvm.ComponentModel;

namespace SIKOPY.ViewModels;

/// <summary>
/// Kelas dasar semua ViewModel halaman.
/// Tujuan: memberi fitur notifikasi perubahan properti (ObservableObject) dan menjadi penanda
/// bagi ViewLocator bahwa objek ini punya tampilan (View) pasangan.
/// </summary>
public abstract class ViewModelBase : ObservableObject
{
}