using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;

namespace SIKOPY;

/// <summary>
/// Pencari tampilan (View) untuk sebuah ViewModel.
/// Tujuan: halaman cukup diganti lewat ViewModel; tampilan dicari otomatis dengan mengganti
/// kata "ViewModel" menjadi "View" pada nama lengkap kelas, mis.
/// SIKOPY.Fitur.Etalase.ShopWindowViewModel -> SIKOPY.Fitur.Etalase.ShopWindowView. Karena itu
/// View dan ViewModel harus berada di namespace (folder) yang sama.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    /// <summary>
    /// Membuat View pasangan dari ViewModel yang diberikan. Bila tidak ditemukan, menampilkan
    /// teks "Not Found" berisi nama yang dicari.
    /// </summary>
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type != null)
        {
            return (Control)Activator.CreateInstance(type)!;
        }

        return new TextBlock { Text = "Not Found: " + name };
    }

    /// <summary>
    /// Menentukan objek mana yang ditangani ViewLocator: semua turunan ViewModelBase.
    /// </summary>
    public bool Match(object? data)
    {
        return data is ViewModelBase;
    }
}