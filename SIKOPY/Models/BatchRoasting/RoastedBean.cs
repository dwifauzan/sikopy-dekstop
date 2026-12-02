using System.Globalization;

namespace SIKOPY.Models.BatchRoasting;

/// <summary>
/// Satu produk roast bean hasil sebuah batch (tabel biji_kopi_roasted).
/// Tujuan: dipakai di kartu Roast Bean (Bahan Baku) dan detail batch. Harga disimpan per gram;
/// ditampilkan per kg.
/// </summary>
public sealed class RoastedBean
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    public int Id { get; init; }
    public string BatchCode { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public decimal StockGram { get; init; }
    public decimal PricePerGram { get; init; }

    public bool HasPrice => PricePerGram > 0;
    public decimal PricePerKilogram => PricePerGram * 1000m;

    public string StockDisplay => $"{(StockGram / 1000m).ToString("0.00", Indonesian)} kg";
    public string PriceDisplay => HasPrice
        ? $"Rp {PricePerKilogram.ToString("N0", Indonesian)} / kg"
        : "Belum diatur";
}
