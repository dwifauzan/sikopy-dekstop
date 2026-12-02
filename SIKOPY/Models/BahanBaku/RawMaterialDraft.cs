using System;

namespace SIKOPY.Models.BahanBaku;

/// <summary>
/// Isian form tambah/ubah green bean.
/// Jenis dan metode proses dikirim sebagai nama; nama yang belum ada akan dibuat otomatis saat
/// disimpan.
/// </summary>
public sealed record RawMaterialDraft(
    string Name,
    string TypeName,
    string ProcessingMethodName,
    string? Origin,
    int? AltitudeMeters,
    string? Quality,
    decimal PricePerKilogram,
    DateOnly? HarvestDate);
