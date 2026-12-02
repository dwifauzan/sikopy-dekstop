using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.Dashboard;

/// <summary>Satu baris daftar stok menipis di Dashboard (nama green bean dan stoknya).</summary>
public sealed record LowStockItem(string Name, string StockDisplay);

/// <summary>
/// Logika halaman Dashboard (khusus staf).
/// Tujuan: menampilkan ringkasan stok, produksi minggu ini, penjualan, green bean yang menipis,
/// dan penjualan terbaru.
/// </summary>
public partial class DashboardViewModel : ViewModelBase
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    private readonly DashboardRepository _dashboard = new();
    private readonly SalesRepository _sales = new();

    [ObservableProperty] public partial DashboardStats Stats { get; set; } = new();
    [ObservableProperty] public partial string? StatusMessage { get; set; }

    public ObservableCollection<LowStockItem> LowStock { get; } = new();
    public ObservableCollection<SaleSummary> RecentSales { get; } = new();

    public bool HasLowStock => LowStock.Count > 0;
    public bool HasRecentSales => RecentSales.Count > 0;
    public string LowStockTitle => $"Stok Menipis (di bawah {RawMaterial.LowStockThresholdKilograms:0} kg)";

    /// <summary>
    /// Memuat angka ringkasan, daftar stok menipis, dan 5 penjualan terbaru dari database.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        StatusMessage = null;
        try
        {
            Stats = await _dashboard.GetStatsAsync();

            LowStock.Clear();
            foreach (var (name, kg) in await _dashboard.GetLowStockAsync())
                LowStock.Add(new LowStockItem(name, $"{kg.ToString("N2", Indonesian)} kg"));

            RecentSales.Clear();
            foreach (var sale in await _sales.GetSalesAsync(5))
                RecentSales.Add(sale);
        }
        catch (Exception exception)
        {
            StatusMessage = $"Gagal memuat dashboard: {DatabaseErrorMessage.Describe(exception)}";
        }

        OnPropertyChanged(nameof(HasLowStock));
        OnPropertyChanged(nameof(HasRecentSales));
    }
}
