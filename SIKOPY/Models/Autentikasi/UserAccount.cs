using System;

namespace SIKOPY.Models.Autentikasi;

/// <summary>
/// Data satu akun pengguna (tabel pengguna) beserta perannya.
/// Tujuan: dipakai saat login untuk menentukan menu yang boleh dibuka, dan di halaman Pengguna
/// untuk dikelola admin.
/// </summary>
public sealed class UserAccount
{
    /// <summary>Peran untuk akun yang mendaftar sendiri; hanya boleh membuka Etalase.</summary>
    public const string CustomerRole = "Pelanggan";
    /// <summary>Peran staf: boleh membuka semua menu kecuali Pengguna.</summary>
    public const string StaffRole = "Staf";
    /// <summary>Peran admin: boleh membuka semua menu termasuk Pengguna.</summary>
    public const string AdminRole = "Admin";
    /// <summary>Daftar semua peran yang sah, urut dari hak paling sedikit.</summary>
    public static readonly string[] Roles = { CustomerRole, StaffRole, AdminRole };

    public int Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string FullName { get; init; } = string.Empty;
    public string Role { get; init; } = string.Empty;
    public bool IsActive { get; init; } = true;

    public bool IsAdmin => string.Equals(Role.Trim(), AdminRole, StringComparison.OrdinalIgnoreCase);
    public bool IsCustomer => string.Equals(Role.Trim(), CustomerRole, StringComparison.OrdinalIgnoreCase);

    public string StatusDisplay => IsActive ? "Aktif" : "Nonaktif";
    public string ToggleActiveText => IsActive ? "Nonaktifkan" : "Aktifkan";

    public string Initial => string.IsNullOrWhiteSpace(FullName)
        ? "?"
        : FullName.Trim()[0].ToString().ToUpperInvariant();
}
