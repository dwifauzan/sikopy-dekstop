using System;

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
