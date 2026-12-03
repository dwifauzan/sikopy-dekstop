using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using NpgsqlTypes;

namespace SIKOPY.Database.Riwayat;

/// <summary>
/// Akses database untuk halaman Riwayat.
/// Tujuan: membaca tabel riwayat_stok (mutasi green bean dan roast bean) dengan filter.
/// </summary>
public sealed class HistoryRepository : RepositoryBase
{
    /// <summary>
    /// Mengambil riwayat stok green bean dan roast bean, terbaru dulu, maksimal 500 baris.
    /// Filter tanggal, arah (MASUK/KELUAR) dan kata cari boleh null (= semua).
    /// </summary>
    public async Task<IReadOnlyList<StockHistoryEntry>> GetStockHistoryAsync(
        DateTime? from,
        DateTime? to,
        string? direction,
        string? search,
        int limit = 500,
        CancellationToken cancellationToken = default)
    {
        await using var connection =
            await OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT r.id_riwayat_stok, COALESCE(m.nama_biji, p.nama_produk, '-'),
                   r.arah, r.jumlah, r.satuan, r.referensi, r.tanggal_riwayat, r.kategori
            FROM riwayat_stok r
            LEFT JOIN biji_kopi_mentah m ON m.id_biji_mentah = r.id_biji_mentah
            LEFT JOIN biji_kopi_roasted p ON p.id_roasted = r.id_roasted
            WHERE ($1::date IS NULL OR r.tanggal_riwayat >= $1)
              AND ($2::date IS NULL OR r.tanggal_riwayat < $2 + 1)
              AND ($3::text IS NULL OR r.arah = $3)
              AND ($4::text IS NULL
                   OR COALESCE(m.nama_biji, p.nama_produk) ILIKE '%' || $4 || '%'
                   OR r.referensi ILIKE '%' || $4 || '%')
            ORDER BY r.tanggal_riwayat DESC, r.id_riwayat_stok DESC
            LIMIT $5;
            """;
        command.Parameters.Add(Typed(NpgsqlDbType.Date, from?.Date));
        command.Parameters.Add(Typed(NpgsqlDbType.Date, to?.Date));
        command.Parameters.Add(Typed(NpgsqlDbType.Text, direction));
        command.Parameters.Add(Typed(
            NpgsqlDbType.Text, string.IsNullOrWhiteSpace(search) ? null : search.Trim()));
        command.Parameters.AddWithValue(limit);

        var history = new List<StockHistoryEntry>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            history.Add(new StockHistoryEntry
            {
                Id = reader.GetInt32(0),
                MaterialName = reader.GetString(1),
                Direction = reader.GetString(2),
                Quantity = reader.GetDecimal(3),
                Unit = reader.GetString(4),
                Reference = reader.IsDBNull(5) ? null : reader.GetString(5),
                OccurredAt = reader.GetDateTime(6),
                Category = reader.GetString(7)
            });
        }

        return history;
    }
}
