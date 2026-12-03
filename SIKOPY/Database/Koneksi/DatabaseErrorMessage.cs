using System;
using System.Net.Sockets;
using Npgsql;

namespace SIKOPY.Database.Koneksi;

/// <summary>
/// Penerjemah error database menjadi pesan singkat berbahasa Indonesia.
/// Tujuan: pengguna melihat pesan yang bisa dipahami dan ditindaklanjuti, bukan pesan teknis
/// dari PostgreSQL.
/// </summary>
public static class DatabaseErrorMessage
{
    /// <summary>
    /// Mengubah sebuah exception (koneksi gagal, database tidak ada, constraint dilanggar,
    /// dll.) menjadi kalimat untuk ditampilkan di layar.
    /// </summary>
    public static string Describe(Exception exception) => exception switch
    {
        // Dilempar PostgresConnectionFactory bila connection string belum diatur.
        InvalidOperationException { Message: var message } when message.StartsWith("No database connection is configured", StringComparison.Ordinal) =>
            $"Koneksi database belum diatur. Buat file {PostgresConnectionFactory.LocalSettingsFileName} " +
            $"(lihat database/README.md) atau isi variabel {PostgresConnectionFactory.ConnectionStringEnvironmentVariable}, lalu jalankan ulang aplikasi.",
        InvalidOperationException { Message: var message } when message.Contains(PostgresConnectionFactory.LocalSettingsFileName, StringComparison.Ordinal) =>
            $"File {PostgresConnectionFactory.LocalSettingsFileName} tidak valid. Periksa penulisan JSON-nya.",

        RawMaterialInUseException { BatchCount: var count } =>
            $"Green bean ini sudah dipakai di {count} batch roasting sehingga tidak bisa dihapus.",
        InvalidOperationException { Message: var message } when message.StartsWith("The selected raw material does not exist", StringComparison.Ordinal) =>
            "Green bean tidak ditemukan atau sudah tidak aktif. Muat ulang daftar.",

        PostgresException { SqlState: "3D000" } =>
            "Database tidak ditemukan. Periksa nama database pada koneksi.",
        PostgresException { SqlState: "28P01" or "28000" } =>
            "Login ke database gagal. Periksa username dan password pada koneksi.",
        PostgresException { SqlState: "42P01" or "42703" } =>
            "Struktur database belum sesuai. Jalankan database/schema.sql atau migrasi terbaru.",
        PostgresException { SqlState: var state, MessageText: var text } when state.StartsWith("23", StringComparison.Ordinal) =>
            $"Data ditolak oleh database: {text}",
        PostgresException { MessageText: var text } =>
            $"Terjadi kesalahan database: {text}",

        NpgsqlException { InnerException: SocketException or TimeoutException } or NpgsqlException { IsTransient: true } =>
            "Tidak dapat terhubung ke database. Pastikan PostgreSQL berjalan, lalu coba lagi.",

        _ => exception.Message
    };
}
