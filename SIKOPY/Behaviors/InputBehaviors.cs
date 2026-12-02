using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SIKOPY.Behaviors;

/// <summary>
/// Perilaku tambahan (attached behavior) untuk input teks.
/// Tujuan: AllowedCharacters="0123456789,." membuat pengguna hanya bisa mengetik atau menempel
/// karakter tersebut. Bekerja pada TextBox dan kontrol yang berisi TextBox, misalnya
/// CalendarDatePicker.
/// </summary>
public static class InputBehaviors
{
    public static readonly AttachedProperty<string?> AllowedCharactersProperty =
        AvaloniaProperty.RegisterAttached<Control, string?>(
            "AllowedCharacters", typeof(InputBehaviors));

    /// <summary>
    /// Mendaftarkan handler yang dipanggil setiap kali nilai AllowedCharacters berubah.
    /// </summary>
    static InputBehaviors()
    {
        AllowedCharactersProperty.Changed.AddClassHandler<Control>(OnAllowedCharactersChanged);
    }

    /// <summary>
    /// Membaca daftar karakter yang diizinkan dari sebuah kontrol (dipakai oleh XAML).
    /// </summary>
    public static string? GetAllowedCharacters(Control control) =>
        control.GetValue(AllowedCharactersProperty);

    /// <summary>
    /// Mengisi daftar karakter yang diizinkan pada sebuah kontrol (dipakai oleh XAML).
    /// </summary>
    public static void SetAllowedCharacters(Control control, string? value) =>
        control.SetValue(AllowedCharactersProperty, value);

    /// <summary>
    /// Memasang atau melepas penyaring ketikan dan penyaring teks tempelan sesuai nilai baru
    /// AllowedCharacters.
    /// </summary>
    private static void OnAllowedCharactersChanged(Control control, AvaloniaPropertyChangedEventArgs e)
    {
        control.RemoveHandler(InputElement.TextInputEvent, OnTextInput);
        control.RemoveHandler(TextBox.TextChangedEvent, OnTextChanged);
        if (e.NewValue is string { Length: > 0 })
        {
            // Mode Tunnel: ketikan ditolak sebelum TextBox di dalamnya sempat memasukkannya.
            control.AddHandler(InputElement.TextInputEvent, OnTextInput, RoutingStrategies.Tunnel);
            // Menangkap teks tempelan / drop, yang tidak memicu event TextInput.
            control.AddHandler(TextBox.TextChangedEvent, OnTextChanged, RoutingStrategies.Bubble);
        }
    }

    /// <summary>
    /// Menolak ketikan yang berisi karakter di luar daftar yang diizinkan, sebelum karakter itu
    /// masuk ke TextBox.
    /// </summary>
    private static void OnTextInput(object? sender, TextInputEventArgs e)
    {
        if (sender is Control control &&
            GetAllowedCharacters(control) is { } allowed &&
            e.Text is { Length: > 0 } text &&
            text.Any(c => !allowed.Contains(c)))
        {
            e.Handled = true;
        }
    }

    /// <summary>
    /// Membuang karakter yang tidak diizinkan dari teks yang ditempel atau di-drop, lalu
    /// menjaga posisi kursor tetap di tempat yang benar.
    /// </summary>
    private static void OnTextChanged(object? sender, TextChangedEventArgs e)
    {
        if (sender is not Control control ||
            GetAllowedCharacters(control) is not { } allowed ||
            e.Source is not TextBox { Text: { Length: > 0 } text } textBox ||
            text.All(allowed.Contains))
            return;

        var caret = textBox.CaretIndex;
        var removedBeforeCaret = text.Take(caret).Count(c => !allowed.Contains(c));
        textBox.Text = new string(text.Where(allowed.Contains).ToArray());
        textBox.CaretIndex = caret - removedBeforeCaret;
    }
}
