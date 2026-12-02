using System;

namespace SIKOPY.Database.BahanBaku;

/// <summary>
/// Error saat green bean mau dihapus permanen padahal sudah dipakai batch roasting.
/// Tujuan: mencegah batch kehilangan data green bean-nya.
/// </summary>
public sealed class RawMaterialInUseException : InvalidOperationException
{
    /// <summary>Membuat error dengan jumlah batch yang memakai green bean tersebut.</summary>
    public RawMaterialInUseException(long batchCount)
        : base($"The raw material is used by {batchCount} roasting batch(es) and cannot be deleted.")
    {
        BatchCount = batchCount;
    }

    public long BatchCount { get; }
}
