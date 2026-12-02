using System.Collections.Generic;

namespace SIKOPY.Models.BatchRoasting;

/// <summary>
/// Data tambahan untuk dialog "Detail batch": pembuat batch, produk roast bean-nya, dan riwayat
/// stok yang berkaitan dengan batch itu.
/// </summary>
public sealed class RoastingBatchDetail
{
    public string CreatedBy { get; init; } = string.Empty;
    public RoastedBean? Product { get; init; }
    public IReadOnlyList<StockHistoryEntry> History { get; init; } = [];

    public string ProductStockDisplay => Product?.StockDisplay ?? "-";
    public string ProductPriceDisplay => Product?.PriceDisplay ?? "-";
}
