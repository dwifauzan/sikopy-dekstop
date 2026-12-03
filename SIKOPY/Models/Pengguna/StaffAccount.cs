namespace SIKOPY.Models.Pengguna;

/// <summary>Akun staf: boleh membuka semua menu kecuali Pengguna.</summary>
public sealed class StaffAccount : UserAccount
{
    public override bool IsAdmin => false;
    public override bool IsCustomer => false;
}
