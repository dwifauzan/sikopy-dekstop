namespace SIKOPY.ViewModels.BahanBaku;

/// <summary>
/// Satu tombol nomor halaman di bawah tabel green bean; IsCurrent menandai halaman yang sedang
/// dibuka.
/// </summary>
public sealed record PageItem(int Number, bool IsCurrent);
