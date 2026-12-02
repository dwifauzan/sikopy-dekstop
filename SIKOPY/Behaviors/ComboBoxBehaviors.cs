using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace SIKOPY.Behaviors;

/// <summary>
/// Perilaku tambahan (attached behavior) untuk ComboBox.
/// Tujuan: dengan OpenDropDownOnClick="True", daftar pilihan ComboBox yang bisa diketik
/// langsung terbuka saat area teksnya diklik, bukan hanya saat panahnya diklik, supaya pengguna
/// mudah menemukan pilihan.
/// </summary>
public static class ComboBoxBehaviors
{
    public static readonly AttachedProperty<bool> OpenDropDownOnClickProperty =
        AvaloniaProperty.RegisterAttached<ComboBox, bool>(
            "OpenDropDownOnClick", typeof(ComboBoxBehaviors));

    /// <summary>
    /// Mendaftarkan handler yang dipanggil setiap kali nilai OpenDropDownOnClick berubah.
    /// </summary>
    static ComboBoxBehaviors()
    {
        OpenDropDownOnClickProperty.Changed.AddClassHandler<ComboBox>(OnOpenDropDownOnClickChanged);
    }

    /// <summary>
    /// Membaca nilai OpenDropDownOnClick dari sebuah ComboBox (dipakai oleh XAML).
    /// </summary>
    public static bool GetOpenDropDownOnClick(ComboBox comboBox) =>
        comboBox.GetValue(OpenDropDownOnClickProperty);

    /// <summary>
    /// Mengisi nilai OpenDropDownOnClick pada sebuah ComboBox (dipakai oleh XAML).
    /// </summary>
    public static void SetOpenDropDownOnClick(ComboBox comboBox, bool value) =>
        comboBox.SetValue(OpenDropDownOnClickProperty, value);

    /// <summary>
    /// Memasang atau melepas pendengar klik mouse sesuai nilai baru OpenDropDownOnClick. Event
    /// yang sudah "handled" ikut didengar karena TextBox di dalam ComboBox menandai klik
    /// sebagai handled.
    /// </summary>
    private static void OnOpenDropDownOnClickChanged(ComboBox comboBox, AvaloniaPropertyChangedEventArgs e)
    {
        // TextBox di dalam ComboBox menandai klik sebagai handled, jadi event handled juga didengar.
        comboBox.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
        if (e.NewValue is true)
        {
            comboBox.AddHandler(
                InputElement.PointerReleasedEvent,
                OnPointerReleased,
                RoutingStrategies.Bubble,
                handledEventsToo: true);
        }
    }

    /// <summary>
    /// Membuka daftar pilihan saat klik kiri dilepas di area teks ComboBox. Klik pada panah
    /// diabaikan karena panah sudah membuka daftar sendiri.
    /// </summary>
    private static void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (sender is not ComboBox { IsEnabled: true, IsDropDownOpen: false } comboBox ||
            e.InitialPressMouseButton != MouseButton.Left)
            return;

        // Hanya bereaksi pada klik di area teks; panah sudah membuka daftar sendiri.
        if (e.Source is Visual source && source.FindAncestorOfType<TextBox>(includeSelf: true) is not null)
            comboBox.IsDropDownOpen = true;
    }
}
