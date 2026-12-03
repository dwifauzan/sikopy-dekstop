namespace SIKOPY.Models.Pengguna;

/// <summary>Akun pelanggan: hanya boleh membuka Etalase.</summary>
public sealed class CustomerAccount : UserAccount
{
    public override bool IsAdmin => false;
    public override bool IsCustomer => true;
}
