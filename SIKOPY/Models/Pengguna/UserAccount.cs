using System;

namespace SIKOPY.Models.Pengguna;

/// <summary>
/// Kelas induk (abstract) untuk satu akun pengguna (tabel pengguna).
/// Tujuan: dipakai saat login untuk menentukan menu yang boleh dibuka, dan di halaman Pengguna
/// untuk dikelola admin. Hak akses tiap peran ditentukan oleh kelas turunannya
/// (AdminAccount, StaffAccount, CustomerAccount) lewat override IsAdmin dan IsCustomer.
/// Objek dibuat lewat Create(), yang memilih kelas turunan sesuai kolom peran.
/// </summary>
public abstract class UserAccount
{
    /// <summary>Peran untuk akun yang mendaftar sendiri; hanya boleh membuka Etalase.</summary>
    public const string CustomerRole = "Pelanggan";
    /// <summary>Peran staf: boleh membuka semua menu kecuali Pengguna.</summary>
    public const string StaffRole = "Staf";
    /// <summary>Peran admin: boleh membuka semua menu termasuk Pengguna.</summary>
    public const string AdminRole = "Admin";
    /// <summary>Daftar semua peran yang sah, urut dari hak paling sedikit.</summary>
    public static readonly string[] Roles = { CustomerRole, StaffRole, AdminRole };

    public int Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public bool IsActive { get; private set; } = true;

    /// <summary>Boleh membuka halaman Pengguna. Diisi oleh kelas turunan.</summary>
    public abstract bool IsAdmin { get; }
    /// <summary>Hanya boleh membuka Etalase. Diisi oleh kelas turunan.</summary>
    public abstract bool IsCustomer { get; }

    /// <summary>
    /// Membuat akun dengan kelas turunan yang sesuai peran (tanpa beda huruf besar/kecil).
    /// Peran yang tidak dikenal diperlakukan sebagai staf.
    /// </summary>
    public static UserAccount Create(
        int id, string username, string fullName, string role, bool isActive = true)
    {
        UserAccount account = role.Trim() switch
        {
            var r when string.Equals(r, AdminRole, StringComparison.OrdinalIgnoreCase) => new AdminAccount(),
            var r when string.Equals(r, CustomerRole, StringComparison.OrdinalIgnoreCase) => new CustomerAccount(),
            _ => new StaffAccount()
        };
        account.Id = id;
        account.Username = username;
        account.FullName = fullName;
        account.Role = role;
        account.IsActive = isActive;
        return account;
    }

    public string StatusDisplay => IsActive ? "Aktif" : "Nonaktif";
    public string ToggleActiveText => IsActive ? "Nonaktifkan" : "Aktifkan";

    public string Initial => string.IsNullOrWhiteSpace(FullName)
        ? "?"
        : FullName.Trim()[0].ToString().ToUpperInvariant();
}
