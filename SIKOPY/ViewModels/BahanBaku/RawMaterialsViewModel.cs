using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace SIKOPY.ViewModels.BahanBaku;

/// <summary>
/// Logika halaman Bahan Baku.
/// Tujuan: menampilkan, mencari, memfilter dan mengelola green bean (tambah, ubah, hapus),
/// serta mengatur harga jual roast bean.
/// </summary>
public partial class RawMaterialsViewModel : ViewModelBase
{
    private const int PageSize = 10;
    private const int HistoryLimit = 10;
    private const decimal MaxStockKilograms = 99_999_999.99m;
    private const decimal MaxPricePerKilogram = 9_999_999_999.99m;

    private static readonly LookupItem AllTypes = new(0, "Semua jenis");
    private static readonly LookupItem AllProcesses = new(0, "Semua proses");
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    private readonly RawMaterialRepository _repository = new();
    private readonly RoastingRepository _roasting = new();
    private readonly List<RawMaterial> _materials = new();
    private List<RawMaterial> _filteredMaterials = new();
    private int? _editingMaterialId;
    private bool _isRefreshingFilters;

    /// <summary>
    /// Menyiapkan pilihan filter awal ("Semua jenis", "Semua proses"). Data baru dimuat saat
    /// halaman dibuka (LoadCommand).
    /// </summary>
    public RawMaterialsViewModel()
    {
        SelectedTypeFilter = AllTypes;
        SelectedProcessFilter = AllProcesses;
    }

    public ObservableCollection<RawMaterialRowViewModel> PageRows { get; } = new();
    public ObservableCollection<PageItem> Pages { get; } = new();
    public ObservableCollection<StockHistoryEntry> StockHistory { get; } = new();
    public ObservableCollection<RoastedBean> RoastedBeans { get; } = new();
    public ObservableCollection<LookupItem> Types { get; } = new();
    public ObservableCollection<LookupItem> ProcessingMethods { get; } = new();
    public ObservableCollection<LookupItem> TypeFilterOptions { get; } = new() { AllTypes };
    public ObservableCollection<LookupItem> ProcessFilterOptions { get; } = new() { AllProcesses };

    // ---------- Daftar, pencarian dan filter ----------

    [ObservableProperty] public partial bool IsLoading { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial LookupItem? SelectedTypeFilter { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProcessFilter { get; set; }
    [ObservableProperty] public partial bool ShowLowStockOnly { get; set; }
    [ObservableProperty] public partial string TotalCountText { get; set; } = "0 jenis biji";
    [ObservableProperty] public partial string ResultSummary { get; set; } = string.Empty;
    [ObservableProperty] public partial bool HasMaterials { get; set; }
    [ObservableProperty] public partial bool HasNoResults { get; set; }
    [ObservableProperty] public partial string EmptyMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial bool HasHistory { get; set; }
    [ObservableProperty] public partial bool HasRoastedBeans { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    public partial int CurrentPage { get; set; } = 1;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(PreviousPageCommand), nameof(NextPageCommand))]
    public partial int PageCount { get; set; } = 1;

    // ---------- Pesan status ----------

    [ObservableProperty] public partial string StatusMessage { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsStatusError { get; set; }
    public bool HasStatus => !string.IsNullOrEmpty(StatusMessage);

    // ---------- Form tambah / ubah green bean ----------

    [ObservableProperty] public partial bool IsFormOpen { get; set; }
    [ObservableProperty] public partial bool IsEditing { get; set; }
    [ObservableProperty] public partial string FormTitle { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormName { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormTypeName { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormProcessingMethodName { get; set; } = string.Empty;
    [ObservableProperty] public partial LookupItem? SelectedFormType { get; set; }
    [ObservableProperty] public partial bool HasTypes { get; set; }
    [ObservableProperty] public partial bool HasProcessingMethods { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedFormProcessingMethod { get; set; }
    [ObservableProperty] public partial string FormOrigin { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormAltitude { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormGrade { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormPrice { get; set; } = string.Empty;
    [ObservableProperty] public partial DateTime? FormHarvestDate { get; set; }
    [ObservableProperty] public partial string FormInitialStock { get; set; } = string.Empty;
    [ObservableProperty] public partial string FormError { get; set; } = string.Empty;

    // ---------- Dialog stok masuk ----------

    [ObservableProperty] public partial RawMaterial? StockTarget { get; set; }
    [ObservableProperty] public partial string StockQuantity { get; set; } = string.Empty;
    [ObservableProperty] public partial string StockReference { get; set; } = string.Empty;
    [ObservableProperty] public partial string StockError { get; set; } = string.Empty;
    public bool IsStockDialogOpen => StockTarget is not null;

    // ---------- Dialog harga roast bean ----------

    [ObservableProperty] public partial RoastedBean? PriceTarget { get; set; }
    [ObservableProperty] public partial string PriceInput { get; set; } = string.Empty;
    [ObservableProperty] public partial string PriceError { get; set; } = string.Empty;
    public bool IsPriceDialogOpen => PriceTarget is not null;

    // ---------- Konfirmasi nonaktifkan ----------

    [ObservableProperty] public partial RawMaterial? DeactivationTarget { get; set; }
    public bool IsDeactivateDialogOpen => DeactivationTarget is not null;

    // ---------- Konfirmasi hapus ----------

    [ObservableProperty] public partial RawMaterial? DeletionTarget { get; set; }
    [ObservableProperty] public partial string DeleteError { get; set; } = string.Empty;
    public bool IsDeleteDialogOpen => DeletionTarget is not null;

    // Hook perubahan properti: membuka/menutup dialog sesuai target, menghapus pesan error
    // saat isian diubah.
    partial void OnStatusMessageChanged(string value) => OnPropertyChanged(nameof(HasStatus));
    partial void OnStockTargetChanged(RawMaterial? value) => OnPropertyChanged(nameof(IsStockDialogOpen));
    partial void OnPriceTargetChanged(RoastedBean? value) => OnPropertyChanged(nameof(IsPriceDialogOpen));
    partial void OnPriceInputChanged(string value) => PriceError = string.Empty;
    partial void OnDeactivationTargetChanged(RawMaterial? value) => OnPropertyChanged(nameof(IsDeactivateDialogOpen));
    partial void OnDeletionTargetChanged(RawMaterial? value) => OnPropertyChanged(nameof(IsDeleteDialogOpen));

    partial void OnStockQuantityChanged(string value) => StockError = string.Empty;
    partial void OnFormNameChanged(string value) => FormError = string.Empty;
    partial void OnFormPriceChanged(string value) => FormError = string.Empty;
    /// <summary>Saat jenis dipilih dari daftar, namanya disalin ke kotak teks jenis.</summary>
    partial void OnSelectedFormTypeChanged(LookupItem? value)
    {
        if (value is not null)
            FormTypeName = value.Name;
    }

    /// <summary>
    /// Saat metode proses dipilih dari daftar, namanya disalin ke kotak teks metode.
    /// </summary>
    partial void OnSelectedFormProcessingMethodChanged(LookupItem? value)
    {
        if (value is not null)
            FormProcessingMethodName = value.Name;
    }

    // Setiap kata cari atau filter berubah, tabel disaring ulang.
    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnShowLowStockOnlyChanged(bool value) => ApplyFilter();
    partial void OnSelectedTypeFilterChanged(LookupItem? value) => ApplyFilter();
    partial void OnSelectedProcessFilterChanged(LookupItem? value) => ApplyFilter();

    /// <summary>
    /// Memuat green bean, data master, roast bean dan riwayat stok terbaru dari database, lalu
    /// menyaring tabel.
    /// </summary>
    [RelayCommand]
    private async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        try
        {
            var types = await _repository.GetTypesAsync(cancellationToken);
            var methods = await _repository.GetProcessingMethodsAsync(cancellationToken);
            var materials = await _repository.GetActiveAsync(cancellationToken);
            var history = await _repository.GetHistoryAsync(HistoryLimit, cancellationToken);
            var roastedBeans = await _roasting.GetRoastedBeansAsync(cancellationToken);

            ReplaceLookups(types, methods);
            SyncFormLookupSelections();

            _materials.Clear();
            _materials.AddRange(materials);
            TotalCountText = $"{_materials.Count} jenis biji";
            HasMaterials = _materials.Count > 0;
            ApplyFilter(resetPage: false);

            StockHistory.Clear();
            foreach (var entry in history)
                StockHistory.Add(entry);
            HasHistory = StockHistory.Count > 0;

            RoastedBeans.Clear();
            foreach (var bean in roastedBeans)
                RoastedBeans.Add(bean);
            HasRoastedBeans = RoastedBeans.Count > 0;
        }
        catch (Exception exception)
        {
            ShowError($"Gagal memuat bahan baku: {DatabaseErrorMessage.Describe(exception)}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>Mengembalikan pencarian dan semua filter ke kondisi awal.</summary>
    [RelayCommand]
    private void ClearFilters()
    {
        _isRefreshingFilters = true;
        SearchText = string.Empty;
        SelectedTypeFilter = AllTypes;
        SelectedProcessFilter = AllProcesses;
        ShowLowStockOnly = false;
        _isRefreshingFilters = false;
        ApplyFilter();
    }

    /// <summary>Pindah ke halaman tabel sebelumnya.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToPreviousPage))]
    private void PreviousPage() => GoToPage(CurrentPage - 1);

    /// <summary>Tombol sebelumnya aktif bila bukan di halaman pertama.</summary>
    private bool CanGoToPreviousPage() => CurrentPage > 1;

    /// <summary>Pindah ke halaman tabel berikutnya.</summary>
    [RelayCommand(CanExecute = nameof(CanGoToNextPage))]
    private void NextPage() => GoToPage(CurrentPage + 1);

    /// <summary>Tombol berikutnya aktif bila bukan di halaman terakhir.</summary>
    private bool CanGoToNextPage() => CurrentPage < PageCount;

    /// <summary>
    /// Pindah ke nomor halaman tertentu (dibatasi antara halaman pertama dan terakhir).
    /// </summary>
    [RelayCommand]
    private void GoToPage(int page)
    {
        CurrentPage = Math.Clamp(page, 1, PageCount);
        RefreshPage();
    }

    /// <summary>Menutup pesan status di atas tabel.</summary>
    [RelayCommand]
    private void DismissStatus() => StatusMessage = string.Empty;

    // ---------- Tambah / ubah ----------

    /// <summary>
    /// Membuka form tambah green bean dalam keadaan kosong, setelah memuat ulang jenis dan
    /// metode proses.
    /// </summary>
    [RelayCommand]
    private async Task OpenCreateFormAsync(CancellationToken cancellationToken = default)
    {
        if (!await RefreshLookupsAsync(cancellationToken))
            return;

        _editingMaterialId = null;
        IsEditing = false;
        FormTitle = "Tambah Green Bean";
        FormName = string.Empty;
        FormTypeName = string.Empty;
        FormProcessingMethodName = string.Empty;
        SelectedFormType = null;
        SelectedFormProcessingMethod = null;
        FormOrigin = string.Empty;
        FormAltitude = string.Empty;
        FormGrade = string.Empty;
        FormPrice = string.Empty;
        FormHarvestDate = null;
        FormInitialStock = string.Empty;
        FormError = string.Empty;
        IsFormOpen = true;
    }

    /// <summary>Membuka form ubah yang terisi data green bean terpilih.</summary>
    private async Task OpenEditFormAsync(RawMaterial material)
    {
        if (!await RefreshLookupsAsync())
            return;

        _editingMaterialId = material.Id;
        IsEditing = true;
        FormTitle = "Ubah Green Bean";
        FormName = material.Name;
        FormTypeName = material.TypeName;
        FormProcessingMethodName = material.ProcessingMethodName;
        SelectedFormType = Types.FirstOrDefault(item =>
            string.Equals(item.Name, material.TypeName, StringComparison.OrdinalIgnoreCase));
        SelectedFormProcessingMethod = ProcessingMethods.FirstOrDefault(item =>
            string.Equals(item.Name, material.ProcessingMethodName, StringComparison.OrdinalIgnoreCase));
        FormOrigin = material.Origin ?? string.Empty;
        FormAltitude = material.AltitudeMeters?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        FormGrade = material.Quality ?? string.Empty;
        FormPrice = material.PricePerKilogram.ToString("N0", Indonesian);
        FormHarvestDate = material.HarvestDate?.ToDateTime(TimeOnly.MinValue);
        FormInitialStock = string.Empty;
        FormError = string.Empty;
        IsFormOpen = true;
    }

    /// <summary>Menutup form tanpa menyimpan.</summary>
    [RelayCommand]
    private void CancelForm() => IsFormOpen = false;

    /// <summary>
    /// Memvalidasi form lalu menyimpan green bean baru atau perubahan, kemudian memuat ulang
    /// daftar.
    /// </summary>
    [RelayCommand]
    private async Task SaveFormAsync(CancellationToken cancellationToken = default)
    {
        if (!TryBuildDraft(out var draft, out var initialStock, out var error))
        {
            FormError = error;
            return;
        }

        try
        {
            if (_editingMaterialId is { } id)
            {
                await _repository.UpdateAsync(id, draft, cancellationToken);
                ShowSuccess($"{draft.Name} berhasil diperbarui.");
            }
            else
            {
                await _repository.CreateAsync(draft, initialStock, cancellationToken);
                ShowSuccess($"{draft.Name} berhasil ditambahkan.");
            }

            FormError = string.Empty;
            IsFormOpen = false;
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            FormError = $"Gagal menyimpan: {DatabaseErrorMessage.Describe(exception)}";
        }
    }

    /// <summary>
    /// Memeriksa setiap isian form (nama, jenis, proses, ketinggian, harga, tanggal panen, stok
    /// awal) dan mengubahnya menjadi RawMaterialDraft. Mengembalikan false beserta pesan error
    /// bila ada isian tidak valid.
    /// </summary>
    private bool TryBuildDraft(out RawMaterialDraft draft, out decimal initialStock, out string error)
    {
        draft = null!;
        initialStock = 0;

        var name = FormName.Trim();
        var origin = FormOrigin.Trim();
        var grade = FormGrade.Trim();
        var typeName = FormTypeName.Trim();
        var methodName = FormProcessingMethodName.Trim();

        if (name.Length == 0)
            return Fail("Nama green bean wajib diisi.", out error);
        if (name.Length > 100)
            return Fail("Nama green bean maksimal 100 karakter.", out error);
        if (typeName.Length == 0)
            return Fail("Pilih atau ketik jenis biji.", out error);
        if (typeName.Length > 100)
            return Fail("Jenis biji maksimal 100 karakter.", out error);
        if (methodName.Length == 0)
            return Fail("Pilih atau ketik metode proses.", out error);
        if (methodName.Length > 100)
            return Fail("Metode proses maksimal 100 karakter.", out error);
        if (origin.Length > 100)
            return Fail("Asal daerah maksimal 100 karakter.", out error);
        if (grade.Length > 50)
            return Fail("Grade maksimal 50 karakter.", out error);

        int? altitude = null;
        if (!string.IsNullOrWhiteSpace(FormAltitude))
        {
            if (!NumberInput.TryParseInteger(FormAltitude, out var parsedAltitude) || parsedAltitude > 9000)
                return Fail("Ketinggian harus berupa angka 0–9000 mdpl.", out error);
            altitude = parsedAltitude;
        }

        if (!NumberInput.TryParseRupiah(FormPrice, out var price) || price > MaxPricePerKilogram)
            return Fail("Harga per kg wajib diisi dengan angka, contoh: 200.000.", out error);

        if (!IsEditing && !string.IsNullOrWhiteSpace(FormInitialStock))
        {
            if (!NumberInput.TryParseDecimal(FormInitialStock, out initialStock) || initialStock > MaxStockKilograms)
                return Fail("Stok awal harus berupa angka, contoh: 25,5.", out error);
        }

        draft = new RawMaterialDraft(
            name,
            typeName,
            methodName,
            origin.Length == 0 ? null : origin,
            altitude,
            grade.Length == 0 ? null : grade,
            decimal.Round(price, 2),
            FormHarvestDate is { } harvest ? DateOnly.FromDateTime(harvest) : null);
        initialStock = decimal.Round(initialStock, 2);
        error = string.Empty;
        return true;
    }

    /// <summary>Pembantu kecil: mengisi pesan error lalu mengembalikan false.</summary>
    private static bool Fail(string message, out string error)
    {
        error = message;
        return false;
    }

    // ---------- Stok masuk ----------

    /// <summary>Membuka dialog tambah stok masuk untuk green bean terpilih.</summary>
    private void OpenStockDialog(RawMaterial material)
    {
        StockQuantity = string.Empty;
        StockReference = string.Empty;
        StockError = string.Empty;
        StockTarget = material;
    }

    /// <summary>Menutup dialog tambah stok.</summary>
    [RelayCommand]
    private void CancelStock() => StockTarget = null;

    /// <summary>Memvalidasi jumlah kg lalu menambah stok green bean beserta riwayatnya.</summary>
    [RelayCommand]
    private async Task SaveStockAsync(CancellationToken cancellationToken = default)
    {
        if (StockTarget is not { } material)
            return;

        if (!NumberInput.TryParseDecimal(StockQuantity, out var quantity) ||
            quantity <= 0 ||
            material.StockKilograms + quantity > MaxStockKilograms)
        {
            StockError = "Masukkan jumlah lebih dari nol, contoh: 25,5.";
            return;
        }

        var reference = StockReference.Trim();
        if (reference.Length > 100)
        {
            StockError = "Referensi maksimal 100 karakter.";
            return;
        }

        quantity = decimal.Round(quantity, 2);
        try
        {
            await _repository.AddIncomingStockAsync(
                material.Id,
                quantity,
                reference.Length == 0 ? null : reference,
                cancellationToken);

            StockTarget = null;
            ShowSuccess($"Stok {material.Name} bertambah {quantity.ToString("0.##", Indonesian)} kg.");
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            StockError = $"Gagal menambah stok: {DatabaseErrorMessage.Describe(exception)}";
        }
    }

    // ---------- Harga roast bean ----------

    /// <summary>
    /// Membuka dialog harga jual untuk roast bean terpilih, terisi harga per kg saat ini.
    /// </summary>
    [RelayCommand]
    private void OpenPriceDialog(RoastedBean? bean)
    {
        if (bean is null)
            return;

        PriceInput = bean.HasPrice ? bean.PricePerKilogram.ToString("N0", Indonesian) : string.Empty;
        PriceError = string.Empty;
        PriceTarget = bean;
    }

    /// <summary>Menutup dialog harga tanpa menyimpan.</summary>
    [RelayCommand]
    private void CancelPrice() => PriceTarget = null;

    /// <summary>
    /// Memvalidasi harga per kg (lebih dari 0 dan masuk akal), lalu menyimpannya sebagai harga
    /// per gram.
    /// </summary>
    [RelayCommand]
    private async Task SavePriceAsync(CancellationToken cancellationToken = default)
    {
        if (PriceTarget is not { } bean)
            return;

        if (!NumberInput.TryParseRupiah(PriceInput, out var pricePerKilogram) ||
            pricePerKilogram <= 0 ||
            pricePerKilogram > MaxPricePerKilogram)
        {
            PriceError = "Harga per kg wajib diisi dengan angka lebih dari nol, contoh: 350.000.";
            return;
        }

        try
        {
            // shortcut: disimpan per gram dengan 2 desimal (kolom DB), jadi harga per kg terbulatkan ke Rp 10; cukup untuk Rupiah.
            await _roasting.UpdateRoastedPriceAsync(bean.Id, pricePerKilogram / 1000m, cancellationToken);
            PriceTarget = null;
            ShowSuccess($"Harga {bean.Name} diperbarui.");
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            PriceError = $"Gagal menyimpan harga: {DatabaseErrorMessage.Describe(exception)}";
        }
    }

    // ---------- Nonaktifkan ----------

    /// <summary>Meminta konfirmasi sebelum menonaktifkan green bean.</summary>
    private void RequestDeactivation(RawMaterial material) => DeactivationTarget = material;

    /// <summary>Membatalkan penonaktifan.</summary>
    [RelayCommand]
    private void CancelDeactivate() => DeactivationTarget = null;

    /// <summary>Menonaktifkan green bean setelah dikonfirmasi, lalu memuat ulang daftar.</summary>
    [RelayCommand]
    private async Task ConfirmDeactivateAsync(CancellationToken cancellationToken = default)
    {
        if (DeactivationTarget is not { } material)
            return;

        try
        {
            await _repository.DeactivateAsync(material.Id, cancellationToken);
            DeactivationTarget = null;
            ShowSuccess($"{material.Name} dinonaktifkan.");
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            DeactivationTarget = null;
            ShowError($"Gagal menonaktifkan: {DatabaseErrorMessage.Describe(exception)}");
        }
    }

    // ---------- Hapus ----------

    /// <summary>Meminta konfirmasi sebelum menghapus permanen green bean.</summary>
    private void RequestDeletion(RawMaterial material)
    {
        DeleteError = string.Empty;
        DeletionTarget = material;
    }

    /// <summary>Membatalkan penghapusan.</summary>
    [RelayCommand]
    private void CancelDelete() => DeletionTarget = null;

    /// <summary>
    /// Menghapus permanen green bean setelah dikonfirmasi. Bila ditolak (sudah dipakai batch),
    /// dialog tetap terbuka supaya alasannya terbaca.
    /// </summary>
    [RelayCommand]
    private async Task ConfirmDeleteAsync(CancellationToken cancellationToken = default)
    {
        if (DeletionTarget is not { } material)
            return;

        try
        {
            await _repository.DeleteAsync(material.Id, cancellationToken);
            DeletionTarget = null;
            ShowSuccess($"{material.Name} berhasil dihapus.");
            await LoadAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            // Dialog tetap terbuka supaya alasannya terbaca.
            DeleteError = $"Gagal menghapus: {DatabaseErrorMessage.Describe(exception)}";
        }
    }

    // ---------- Pembantu ----------

    /// <summary>
    /// Mengganti isi daftar jenis/metode di form dan filter dengan data terbaru, sambil
    /// mempertahankan filter yang sedang dipilih.
    /// </summary>
    private void ReplaceLookups(IReadOnlyList<LookupItem> types, IReadOnlyList<LookupItem> methods)
    {
        var selectedTypeId = SelectedTypeFilter?.Id ?? 0;
        var selectedProcessId = SelectedProcessFilter?.Id ?? 0;

        _isRefreshingFilters = true;
        Types.Clear();
        ProcessingMethods.Clear();
        TypeFilterOptions.Clear();
        ProcessFilterOptions.Clear();
        TypeFilterOptions.Add(AllTypes);
        ProcessFilterOptions.Add(AllProcesses);
        foreach (var type in types)
        {
            Types.Add(type);
            TypeFilterOptions.Add(type);
        }
        foreach (var method in methods)
        {
            ProcessingMethods.Add(method);
            ProcessFilterOptions.Add(method);
        }

        SelectedTypeFilter = TypeFilterOptions.FirstOrDefault(item => item.Id == selectedTypeId) ?? AllTypes;
        SelectedProcessFilter = ProcessFilterOptions.FirstOrDefault(item => item.Id == selectedProcessId) ?? AllProcesses;
        _isRefreshingFilters = false;

        HasTypes = Types.Count > 0;
        HasProcessingMethods = ProcessingMethods.Count > 0;
    }

    /// <summary>
    /// Memuat ulang jenis biji dan metode proses dari database supaya pilihan di form ikut
    /// menampilkan data yang baru ditambahkan.
    /// </summary>
    private async Task<bool> RefreshLookupsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var types = await _repository.GetTypesAsync(cancellationToken);
            var methods = await _repository.GetProcessingMethodsAsync(cancellationToken);
            ReplaceLookups(types, methods);
            return true;
        }
        catch (Exception exception)
        {
            ShowError($"Gagal memuat jenis biji dan metode proses: {DatabaseErrorMessage.Describe(exception)}");
            return false;
        }
    }

    /// <summary>
    /// Menyamakan pilihan jenis/metode di form dengan teks yang sedang diketik setelah
    /// daftarnya dimuat ulang.
    /// </summary>
    private void SyncFormLookupSelections()
    {
        if (IsFormOpen)
        {
            SelectedFormType = Types.FirstOrDefault(item =>
                string.Equals(item.Name, FormTypeName, StringComparison.OrdinalIgnoreCase));
            SelectedFormProcessingMethod = ProcessingMethods.FirstOrDefault(item =>
                string.Equals(item.Name, FormProcessingMethodName, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>Menyaring ulang tabel lalu kembali ke halaman 1.</summary>
    private void ApplyFilter() => ApplyFilter(resetPage: true);

    /// <summary>
    /// Menyaring green bean berdasarkan kata cari (nama/asal), jenis, metode proses dan "stok
    /// menipis".
    /// </summary>
    private void ApplyFilter(bool resetPage)
    {
        if (_isRefreshingFilters)
            return;

        var search = SearchText.Trim();
        var typeId = SelectedTypeFilter?.Id ?? 0;
        var processId = SelectedProcessFilter?.Id ?? 0;

        _filteredMaterials = _materials
            .Where(material =>
                search.Length == 0 ||
                material.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                (material.Origin?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false))
            .Where(material => typeId == 0 || material.TypeId == typeId)
            .Where(material => processId == 0 || material.ProcessingMethodId == processId)
            .Where(material => !ShowLowStockOnly || material.IsLowStock)
            .ToList();

        if (resetPage)
            CurrentPage = 1;
        RefreshPage();
    }

    /// <summary>
    /// Mengisi baris tabel untuk halaman yang sedang dibuka (10 per halaman) dan memperbarui
    /// tombol nomor halaman.
    /// </summary>
    private void RefreshPage()
    {
        var total = _filteredMaterials.Count;
        PageCount = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        CurrentPage = Math.Clamp(CurrentPage, 1, PageCount);

        PageRows.Clear();
        foreach (var material in _filteredMaterials.Skip((CurrentPage - 1) * PageSize).Take(PageSize))
            PageRows.Add(new RawMaterialRowViewModel(
                material, OpenEditFormAsync, OpenStockDialog, RequestDeactivation, RequestDeletion));

        Pages.Clear();
        for (var page = 1; page <= PageCount; page++)
            Pages.Add(new PageItem(page, page == CurrentPage));

        HasNoResults = total == 0;
        EmptyMessage = _materials.Count == 0
            ? "Belum ada green bean. Klik \"Tambah Green Bean\" untuk menambahkan."
            : "Tidak ada green bean yang cocok dengan pencarian atau filter.";

        var first = (CurrentPage - 1) * PageSize + 1;
        var last = first + PageRows.Count - 1;
        ResultSummary = total == 0
            ? "Menampilkan 0 dari 0 green bean"
            : $"Menampilkan {first}–{last} dari {total} green bean";
    }

    /// <summary>Menampilkan pesan berhasil (hijau).</summary>
    private void ShowSuccess(string message)
    {
        IsStatusError = false;
        StatusMessage = message;
    }

    /// <summary>Menampilkan pesan gagal (merah).</summary>
    private void ShowError(string message)
    {
        IsStatusError = true;
        StatusMessage = message;
    }
}
