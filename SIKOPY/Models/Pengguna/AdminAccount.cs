namespace SIKOPY.Models.Pengguna;

/// <summary>Akun admin: boleh membuka semua menu termasuk Pengguna.</summary>
public sealed class AdminAccount : UserAccount
{
    public override bool IsAdmin => true;
    public override bool IsCustomer => false;
}
