using System;
using System.Globalization;

namespace SIKOPY.Models.BatchRoasting;

/// <summary>
/// Isian form Tambah / Edit Batch: green bean, pemakaian (kg), hasil (g), level roasting,
/// tanggal dan catatan.
/// </summary>
public sealed record RoastingBatchDraft(
    int RawMaterialId,
    decimal UsedKilograms,
    decimal RoastedGram,
    string RoastLevel,
    DateTime BatchDate,
    string? Notes);

/// <summary>
/// Satu batch roasting (tabel batch_roasting) yang ditampilkan sebagai kartu, beserta teks siap
/// tampil seperti susut (%).
/// </summary>
public sealed class RoastingBatch
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    public int Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public int RawMaterialId { get; init; }
    public string MaterialName { get; init; } = string.Empty;
    public decimal UsedGram { get; init; }
    public decimal? RoastedGram { get; init; }
    public string? RoastLevel { get; init; }
    public DateTime BatchDate { get; init; }
    public string? Notes { get; init; }

    public string LevelDisplay => string.IsNullOrWhiteSpace(RoastLevel) ? "-" : RoastLevel;
    public string DateDisplay => BatchDate.ToString("d MMM yyyy", Indonesian);
    public string NotesDisplay => string.IsNullOrWhiteSpace(Notes) ? "-" : Notes;

    public string UsedDisplay => $"{(UsedGram / 1000m).ToString("0.00", Indonesian)} kg";
    public string RoastedDisplay => RoastedGram is null
        ? "-"
        : $"{(RoastedGram.Value / 1000m).ToString("0.00", Indonesian)} kg";
    public string LossDisplay => RoastedGram is null || UsedGram <= 0
        ? "-"
        : $"{((UsedGram - RoastedGram.Value) / UsedGram * 100m).ToString("0.0", Indonesian)}%";
}