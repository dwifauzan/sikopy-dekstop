using System;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;
using NpgsqlTypes;

namespace SIKOPY.Database.Koneksi;

/// <summary>
/// Kelas induk semua repository (pewarisan).
/// Tujuan: cara membuka koneksi dan membuat parameter SQL ditulis sekali di sini. Method-nya
/// protected, jadi hanya bisa dipakai kelas turunan (repository), bukan oleh ViewModel.
/// </summary>
public abstract class RepositoryBase
{
    /// <summary>
    /// Membuka koneksi ke PostgreSQL. Pemanggil wajib memakai "await using".
    /// </summary>
    protected static Task<NpgsqlConnection> OpenConnectionAsync(
        CancellationToken cancellationToken = default) =>
        PostgresConnectionFactory.OpenAsync(cancellationToken);

    /// <summary>
    /// Membuat parameter bertipe jelas yang boleh NULL (Npgsql tidak bisa menebak tipe dari
    /// null).
    /// </summary>
    protected static NpgsqlParameter Typed(NpgsqlDbType type, object? value) =>
        new() { NpgsqlDbType = type, Value = value ?? DBNull.Value };
}
