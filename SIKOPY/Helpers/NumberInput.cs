using System.Globalization;
using System.Text.RegularExpressions;

namespace SIKOPY.Helpers;

/// <summary>
/// Pengurai angka yang diketik pengguna.
/// Tujuan: menerima penulisan Indonesia ("1.000" = seribu, "25,5" = dua puluh lima koma lima)
/// sekaligus tetap menerima "25.5" atau "40.25" (satu titik yang tidak diikuti tepat tiga digit
/// dianggap desimal).
/// </summary>
public static partial class NumberInput
{
    /// <summary>
    /// Mengubah teks menjadi angka desimal. Mengembalikan false bila teks kosong atau formatnya
    /// tidak dikenali.
    /// </summary>
    public static bool TryParseDecimal(string? text, out decimal value)
    {
        value = 0;
        var normalized = (text ?? string.Empty).Trim().Replace(" ", string.Empty);
        if (normalized.Length == 0)
            return false;

        if (normalized.Contains(','))
        {
            // "1.250,5" → titik pemisah ribuan, koma pemisah desimal.
            if (normalized.IndexOf(',') != normalized.LastIndexOf(',') ||
                (normalized.Contains('.') && !IndonesianGroupedWithDecimal().IsMatch(normalized)))
                return false;
            normalized = normalized.Replace(".", string.Empty).Replace(',', '.');
        }
        else if (ThousandsGroupedOnly().IsMatch(normalized))
        {
            // "1.000" or "12.500.000" → thousands separators.
            normalized = normalized.Replace(".", string.Empty);
        }

        return decimal.TryParse(
            normalized,
            NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture,
            out value);
    }

    /// <summary>
    /// Mengubah nominal Rupiah seperti "200000", "200.000" atau "Rp 200.000" menjadi angka.
    /// </summary>
    public static bool TryParseRupiah(string? text, out decimal value) =>
        TryParseDecimal(
            (text ?? string.Empty).Replace("Rp", string.Empty, System.StringComparison.OrdinalIgnoreCase),
            out value);

    /// <summary>
    /// Mengubah teks menjadi bilangan bulat. Gagal bila ada pecahan atau angkanya melebihi
    /// batas int.
    /// </summary>
    public static bool TryParseInteger(string? text, out int value)
    {
        value = 0;
        return TryParseDecimal(text, out var number) &&
               decimal.Truncate(number) == number &&
               number <= int.MaxValue &&
               int.TryParse(number.ToString(CultureInfo.InvariantCulture), out value);
    }

    /// <summary>
    /// Pola angka yang hanya memakai titik sebagai pemisah ribuan, mis. "12.500.000".
    /// </summary>
    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")]
    private static partial Regex ThousandsGroupedOnly();

    /// <summary>
    /// Pola angka Indonesia dengan pemisah ribuan dan koma desimal, mis. "1.250,5".
    /// </summary>
    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+,\d+$")]
    private static partial Regex IndonesianGroupedWithDecimal();
}
