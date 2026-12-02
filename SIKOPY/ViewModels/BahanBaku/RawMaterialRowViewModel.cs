using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.BahanBaku;

/// <summary>
/// Satu baris tabel green bean beserta aksi yang bisa dijalankan dari baris itu (ubah, tambah
/// stok, nonaktifkan, hapus).
/// </summary>
public partial class RawMaterialRowViewModel : ViewModelBase
{
    private readonly Func<RawMaterial, Task> _edit;
    private readonly Action<RawMaterial> _addStock;
    private readonly Action<RawMaterial> _deactivate;
    private readonly Action<RawMaterial> _delete;

    /// <summary>
    /// Membuat baris untuk satu green bean; setiap aksi diteruskan ke RawMaterialsViewModel.
    /// </summary>
    public RawMaterialRowViewModel(
        RawMaterial material,
        Func<RawMaterial, Task> edit,
        Action<RawMaterial> addStock,
        Action<RawMaterial> deactivate,
        Action<RawMaterial> delete)
    {
        Material = material;
        _edit = edit;
        _addStock = addStock;
        _deactivate = deactivate;
        _delete = delete;
    }

    public RawMaterial Material { get; }

    /// <summary>Membuka form ubah untuk green bean ini.</summary>
    [RelayCommand]
    private Task EditAsync() => _edit(Material);

    /// <summary>Membuka dialog tambah stok masuk untuk green bean ini.</summary>
    [RelayCommand]
    private void AddStock() => _addStock(Material);

    /// <summary>Meminta konfirmasi untuk menonaktifkan green bean ini.</summary>
    [RelayCommand]
    private void Deactivate() => _deactivate(Material);

    /// <summary>Meminta konfirmasi untuk menghapus permanen green bean ini.</summary>
    [RelayCommand]
    private void Delete() => _delete(Material);
}
