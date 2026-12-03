using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Npgsql;

namespace SIKOPY.Database.Koneksi;

/// <summary>
/// Pembuka koneksi ke PostgreSQL.
/// Tujuan: semua repository memakai satu cara yang sama untuk terhubung. Connection string
/// dibaca berurutan dari: (1) variabel lingkungan SIKOPY_DATABASE_CONNECTION_STRING; (2) file
/// database.local.json di samping aplikasi (tidak ikut di-commit).
/// </summary>
public static class PostgresConnectionFactory
{
    public const string ConnectionStringEnvironmentVariable =
        "SIKOPY_DATABASE_CONNECTION_STRING";

    public const string LocalSettingsFileName = "database.local.json";

    /// <summary>
    /// Membuat objek koneksi baru (belum dibuka) memakai connection string yang ditemukan.
    /// </summary>
    public static NpgsqlConnection Create() => new(GetConnectionString());

    /// <summary>
    /// Mencari connection string dari variabel lingkungan lalu dari database.local.json.
    /// Melempar error yang jelas bila keduanya tidak ada atau file JSON-nya rusak.
    /// </summary>
    private static string GetConnectionString()
    {
        var fromEnvironment = Environment.GetEnvironmentVariable(
            ConnectionStringEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(fromEnvironment))
            return fromEnvironment;

        var settingsPath = Path.Combine(AppContext.BaseDirectory, LocalSettingsFileName);
        if (File.Exists(settingsPath))
        {
            try
            {
                using var stream = File.OpenRead(settingsPath);
                using var document = JsonDocument.Parse(stream);
                if (document.RootElement.TryGetProperty("ConnectionString", out var value) &&
                    value.GetString() is { Length: > 0 } fromFile &&
                    !string.IsNullOrWhiteSpace(fromFile))
                {
                    return fromFile;
                }
            }
            catch (JsonException exception)
            {
                throw new InvalidOperationException(
                    $"{LocalSettingsFileName} is not valid JSON: {exception.Message}", exception);
            }
        }

        throw new InvalidOperationException(
            $"No database connection is configured. Set the {ConnectionStringEnvironmentVariable} " +
            $"environment variable or create {LocalSettingsFileName}.");
    }

    /// <summary>
    /// Membuat dan membuka koneksi. Bila gagal dibuka, koneksi langsung dibuang supaya tidak
    /// bocor. Pemanggil wajib memakai "await using".
    /// </summary>
    public static async Task<NpgsqlConnection> OpenAsync(
        CancellationToken cancellationToken = default)
    {
        var connection = Create();

        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
