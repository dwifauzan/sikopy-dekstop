namespace SIKOPY.Models.BahanBaku;

/// <summary>
/// Satu data master (jenis biji atau metode proses) untuk pilihan di form dan filter.
/// </summary>
public sealed record LookupItem(int Id, string Name)
{
    /// <summary>
    /// ComboBox yang bisa diketik menampilkan ToString() sebagai teksnya, jadi yang tampil
    /// adalah nama.
    /// </summary>
    public override string ToString() => Name;
}
