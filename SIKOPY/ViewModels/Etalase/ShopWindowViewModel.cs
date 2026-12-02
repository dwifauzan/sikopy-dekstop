using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SIKOPY.ViewModels.Etalase;

/// <summary>
/// Salinan sederhana isi keranjang (id produk, kode batch, gram) untuk disimpan ke file dan
/// dipulihkan saat aplikasi dibuka lagi.
/// </summary>
public sealed record CartItemSnapshot(int ProductId, string Code, decimal SavedGram);

/// <summary>
/// Pembungkus command per item: bila tombol di XAML tidak mengirim CommandParameter, item
/// pemilik tombol dipakai sebagai parameternya.
/// </summary>
internal sealed class BoundItemCommand<T> : ICommand
{
    private readonly ICommand _inner;
    private readonly T _fallbackItem;

    /// <summary>Membungkus command asli dengan item cadangan sebagai parameter.</summary>
    public BoundItemCommand(ICommand inner, T fallbackItem)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _fallbackItem = fallbackItem;
    }

    public event EventHandler? CanExecuteChanged
    {
        add => _inner.CanExecuteChanged += value;
        remove => _inner.CanExecuteChanged -= value;
    }

    /// <summary>
    /// Mengecek apakah command boleh dijalankan untuk parameter (atau item cadangan).
    /// </summary>
    public bool CanExecute(object? parameter)
        => _inner.CanExecute(ResolveParameter(parameter));

    /// <summary>Menjalankan command untuk parameter (atau item cadangan).</summary>
    public void Execute(object? parameter)
        => _inner.Execute(ResolveParameter(parameter));

    /// <summary>
    /// Memakai parameter dari XAML bila tipenya cocok; selain itu memakai item cadangan.
    /// </summary>
    private object? ResolveParameter(object? parameter)
        => parameter is T ? parameter : _fallbackItem;
}

/// <summary>
/// Satu kartu produk di Etalase: data batch, asal, harga per gram, stok, dan jumlah yang sudah
/// masuk keranjang.
/// </summary>
public sealed class ShopProductItem : ObservableObject
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    private decimal _inCartGram;
    private ICommand? _buyCommand;

    /// <summary>Membuat kartu produk dari data batch, asal daerah, dan harga per gram.</summary>
    public ShopProductItem(
        RoastingBatch batch,
        string origin = "-",
        decimal pricePerGram = 0m,
        ICommand? buyCommand = null)
    {
        Batch = batch ?? throw new ArgumentNullException(nameof(batch));
        Origin = string.IsNullOrWhiteSpace(origin) ? "-" : origin.Trim();
        PricePerGram = Math.Max(0m, pricePerGram);
        BuyCommand = buyCommand;
    }

    public RoastingBatch Batch { get; }
    public int Id => Batch.Id;
    public string Code => Batch.Code;
    public string MaterialName => Batch.MaterialName;
    public string? RoastLevel => Batch.RoastLevel;
    public DateTime BatchDate => Batch.BatchDate;
    public string? Notes => Batch.Notes;
    public decimal? RoastedGram => Batch.RoastedGram;

    public string Origin { get; }
    public decimal PricePerGram { get; }

    public ICommand? BuyCommand
    {
        get => _buyCommand;
        internal set
        {
            var wrapped = value is null or BoundItemCommand<ShopProductItem>
                ? value
                : new BoundItemCommand<ShopProductItem>(value, this);

            if (ReferenceEquals(_buyCommand, wrapped))
            {
                return;
            }

            _buyCommand = wrapped;
            OnPropertyChanged();
        }
    }

    /// <summary>Stok gram tersedia (0 g apabila RoastedGram bernilai null atau <= 0).</summary>
    public decimal AvailableStockGram => Math.Max(0m, RoastedGram ?? 0m);

    public decimal InCartGram
    {
        get => _inCartGram;
        private set
        {
            var normalized = Math.Max(0m, value);
            if (_inCartGram == normalized)
            {
                return;
            }

            _inCartGram = normalized;
            OnPropertyChanged();
            OnPropertyChanged(nameof(RemainingStockGram));
            OnPropertyChanged(nameof(RemainingStockDisplay));
            OnPropertyChanged(nameof(CanBuy));
            OnPropertyChanged(nameof(IsOutOfStock));
        }
    }

    public decimal RemainingStockGram => Math.Max(0m, AvailableStockGram - InCartGram);
    public bool HasStock => AvailableStockGram > 0m;
    public bool CanBuy => AvailableStockGram > 0m && InCartGram < AvailableStockGram;
    public bool IsOutOfStock => !CanBuy;

    public string LevelDisplay => string.IsNullOrWhiteSpace(RoastLevel) ? "-" : RoastLevel;
    public string DateDisplay => BatchDate.ToString("d MMM yyyy", Indonesian);
    public string NotesDisplay => string.IsNullOrWhiteSpace(Notes) ? "-" : Notes;
    public string StockDisplay => $"Stok {AvailableStockGram.ToString("N0", Indonesian)} g";
    public string RemainingStockDisplay => $"Sisa {RemainingStockGram.ToString("N0", Indonesian)} g";
    public string PricePerGramDisplay => $"Rp {PricePerGram.ToString("N0", Indonesian)}/g";

    /// <summary>
    /// Memperbarui jumlah gram produk ini di keranjang supaya sisa stok dan tombol Beli ikut
    /// berubah.
    /// </summary>
    internal void UpdateCartQuantity(decimal inCartGram)
    {
        InCartGram = inCartGram;
    }
}

/// <summary>
/// Satu baris di keranjang: produk, gram yang dipesan (dibatasi stok), dan subtotalnya.
/// </summary>
public sealed class CartItemViewModel : ObservableObject
{
    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    private decimal _savedGram;

    /// <summary>
    /// Membuat baris keranjang untuk sebuah produk dengan jumlah awal dan langkah tambah/kurang
    /// (gram).
    /// </summary>
    public CartItemViewModel(
        ShopProductItem product,
        decimal initialSavedGram,
        decimal gramStep = 50m,
        ICommand? increaseCommand = null,
        ICommand? decreaseCommand = null,
        ICommand? removeCommand = null)
    {
        Product = product ?? throw new ArgumentNullException(nameof(product));
        GramStep = gramStep > 0m ? gramStep : 50m;
        MaxStockGram = product.AvailableStockGram;
        _savedGram = Math.Clamp(initialSavedGram, 0m, MaxStockGram);

        IncreaseCommand = WrapCommand(increaseCommand);
        DecreaseCommand = WrapCommand(decreaseCommand);
        RemoveCommand = WrapCommand(removeCommand);
    }

    public ShopProductItem Product { get; private set; }
    public int ProductId => Product.Id;
    public string Code => Product.Code;
    public string MaterialName => Product.MaterialName;
    public string LevelDisplay => Product.LevelDisplay;
    public string Origin => Product.Origin;
    public decimal PricePerGram => Product.PricePerGram;
    public decimal MaxStockGram { get; private set; }
    public decimal GramStep { get; }

    public ICommand? IncreaseCommand { get; }
    public ICommand? DecreaseCommand { get; }
    public ICommand? RemoveCommand { get; }

    public decimal SavedGram
    {
        get => _savedGram;
        set
        {
            var clamped = Math.Clamp(value, 0m, MaxStockGram);
            if (_savedGram == clamped)
            {
                return;
            }

            _savedGram = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SavedGramDisplay));
            OnPropertyChanged(nameof(SubtotalPrice));
            OnPropertyChanged(nameof(SubtotalPriceDisplay));
            OnPropertyChanged(nameof(CanIncrease));
            OnPropertyChanged(nameof(CanDecrease));
            OnPropertyChanged(nameof(IsAtMaxStock));
        }
    }

    public bool CanIncrease => SavedGram < MaxStockGram;
    public bool CanDecrease => SavedGram > 0m;
    public bool IsAtMaxStock => SavedGram >= MaxStockGram;

    public string SavedGramDisplay => $"{SavedGram.ToString("N0", Indonesian)} g";
    public string MaxStockDisplay => $"Maks {MaxStockGram.ToString("N0", Indonesian)} g";
    public decimal SubtotalPrice => SavedGram * PricePerGram;
    public string SubtotalPriceDisplay => $"Rp {SubtotalPrice.ToString("N0", Indonesian)}";

    /// <summary>
    /// Mengganti data produk dengan versi terbaru dari database; jumlah gram dipotong bila stok
    /// sekarang lebih sedikit.
    /// </summary>
    internal void UpdateProduct(ShopProductItem latestProduct)
    {
        ArgumentNullException.ThrowIfNull(latestProduct);

        Product = latestProduct;
        MaxStockGram = latestProduct.AvailableStockGram;

        var clamped = Math.Clamp(_savedGram, 0m, MaxStockGram);
        var savedGramChanged = _savedGram != clamped;
        _savedGram = clamped;

        OnPropertyChanged(nameof(Product));
        OnPropertyChanged(nameof(ProductId));
        OnPropertyChanged(nameof(Code));
        OnPropertyChanged(nameof(MaterialName));
        OnPropertyChanged(nameof(LevelDisplay));
        OnPropertyChanged(nameof(Origin));
        OnPropertyChanged(nameof(PricePerGram));
        OnPropertyChanged(nameof(MaxStockGram));
        OnPropertyChanged(nameof(MaxStockDisplay));

        if (savedGramChanged)
        {
            OnPropertyChanged(nameof(SavedGram));
            OnPropertyChanged(nameof(SavedGramDisplay));
        }

        OnPropertyChanged(nameof(SubtotalPrice));
        OnPropertyChanged(nameof(SubtotalPriceDisplay));
        OnPropertyChanged(nameof(CanIncrease));
        OnPropertyChanged(nameof(CanDecrease));
        OnPropertyChanged(nameof(IsAtMaxStock));
    }

    /// <summary>
    /// Membungkus command supaya otomatis memakai baris keranjang ini sebagai parameter.
    /// </summary>
    private ICommand? WrapCommand(ICommand? command)
        => command is null or BoundItemCommand<CartItemViewModel>
            ? command
            : new BoundItemCommand<CartItemViewModel>(command, this);
}

/// <summary>
/// Logika halaman Etalase dan popup keranjang.
/// Tujuan: menampilkan produk yang dijual (cari dan urutkan), mengelola keranjang (tambah,
/// kurangi, hapus, simpan), dan memproses pembayaran.
/// </summary>
public class ShopWindowViewModel : ViewModelBase
{
    public const decimal DefaultBuyGramStep = 100m;
    public const decimal DefaultCartGramStep = 50m;

    private static readonly CultureInfo Indonesian = CultureInfo.GetCultureInfo("id-ID");

    private static readonly IReadOnlyList<string> DefaultSortOptions =
    [
        "Terbaru",
        "Terlama",
        "Stok Terbanyak",
        "Harga Terendah",
        "Harga Tertinggi",
        "Nama A–Z"
    ];

    private readonly Action<IReadOnlyList<CartItemSnapshot>>? _persistCartAction;
    private readonly Func<IReadOnlyList<CartItemSnapshot>>? _loadPersistedCartFunc;
    private readonly HashSet<CartItemViewModel> _subscribedCartItems = [];
    private readonly RelayCommand _openCartCommand;
    private readonly RelayCommand _closeCartCommand;
    private readonly RelayCommand<ShopProductItem> _buyCommand;
    private readonly RelayCommand<CartItemViewModel> _increaseCartItemCommand;
    private readonly RelayCommand<CartItemViewModel> _decreaseCartItemCommand;
    private readonly RelayCommand<CartItemViewModel> _removeCartItemCommand;
    private readonly RelayCommand _saveCartCommand;
    private readonly RelayCommand _clearStatusMessageCommand;
    private readonly CommunityToolkit.Mvvm.Input.AsyncRelayCommand _checkoutCommand;
    private readonly SalesRepository _sales = new();
    private bool _isLoading;

    private string _searchQuery = string.Empty;
    private string _selectedSortOption = "Terbaru";
    private bool _isCartPopupVisible;
    private string? _statusMessage;
    private IReadOnlyList<CartItemSnapshot> _savedCartSnapshot = Array.Empty<CartItemSnapshot>();

    /// <summary>Konstruktor kosong: etalase tanpa produk; produk dimuat lewat LoadAsync.</summary>
    public ShopWindowViewModel()
        : this(Array.Empty<ShopProductItem>(), null, null)
    {
    }

    /// <summary>
    /// Membuat etalase dari daftar batch, opsional dengan penentu asal/harga dan cara
    /// menyimpan/memuat keranjang (berguna untuk pengujian).
    /// </summary>
    public ShopWindowViewModel(
        IEnumerable<RoastingBatch> batches,
        Func<RoastingBatch, (string Origin, decimal PricePerGram)>? metadataSelector = null,
        Action<IReadOnlyList<CartItemSnapshot>>? persistCartAction = null,
        Func<IReadOnlyList<CartItemSnapshot>>? loadPersistedCartFunc = null)
        : this(
            MapBatches(batches, metadataSelector),
            persistCartAction,
            loadPersistedCartFunc)
    {
    }

    /// <summary>
    /// Konstruktor utama: menyiapkan semua command dan koleksi, memulihkan keranjang tersimpan,
    /// lalu memuat produk awal.
    /// </summary>
    public ShopWindowViewModel(
        IEnumerable<ShopProductItem> products,
        Action<IReadOnlyList<CartItemSnapshot>>? persistCartAction = null,
        Func<IReadOnlyList<CartItemSnapshot>>? loadPersistedCartFunc = null)
    {
        _persistCartAction = persistCartAction;
        _loadPersistedCartFunc = loadPersistedCartFunc;

        _openCartCommand = new RelayCommand(OpenCart);
        _closeCartCommand = new RelayCommand(CloseCart);
        _buyCommand = new RelayCommand<ShopProductItem>(BuyProduct, CanBuyProduct);
        _increaseCartItemCommand = new RelayCommand<CartItemViewModel>(IncreaseCartItem, CanIncreaseCartItem);
        _decreaseCartItemCommand = new RelayCommand<CartItemViewModel>(DecreaseCartItem, CanDecreaseCartItem);
        _removeCartItemCommand = new RelayCommand<CartItemViewModel>(RemoveCartItem, item => item is not null);
        _saveCartCommand = new RelayCommand(SaveCart);
        _clearStatusMessageCommand = new RelayCommand(() => StatusMessage = null);
        _checkoutCommand = new CommunityToolkit.Mvvm.Input.AsyncRelayCommand(CheckoutAsync, () => HasCartItems);

        AllProducts = new ObservableCollection<ShopProductItem>();
        FilteredProducts = new ObservableCollection<ShopProductItem>();
        CartItems = new ObservableCollection<CartItemViewModel>();

        AllProducts.CollectionChanged += OnAllProductsCollectionChanged;
        CartItems.CollectionChanged += OnCartItemsCollectionChanged;

        _savedCartSnapshot = LoadPersistedSnapshot();

        if (products is not null)
        {
            LoadProducts(products);
        }
    }

    // -------------------------------------------------------------------------
    // State utama (properti yang bisa berubah)
    // -------------------------------------------------------------------------

    public ObservableCollection<ShopProductItem> AllProducts { get; }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            var normalized = value ?? string.Empty;
            if (string.Equals(_searchQuery, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _searchQuery = normalized;
            OnPropertyChanged();
            RefreshFilteredProducts();
        }
    }

    public IReadOnlyList<string> SortOptions => DefaultSortOptions;

    public string SelectedSortOption
    {
        get => _selectedSortOption;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? "Terbaru" : value;
            if (string.Equals(_selectedSortOption, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _selectedSortOption = normalized;
            OnPropertyChanged();
            RefreshFilteredProducts();
        }
    }

    public ObservableCollection<CartItemViewModel> CartItems { get; }

    public bool IsCartPopupVisible
    {
        get => _isCartPopupVisible;
        set
        {
            if (_isCartPopupVisible == value)
            {
                return;
            }

            _isCartPopupVisible = value;
            OnPropertyChanged();
        }
    }

    public string? StatusMessage
    {
        get => _statusMessage;
        set
        {
            var normalized = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            if (string.Equals(_statusMessage, normalized, StringComparison.Ordinal))
            {
                return;
            }

            _statusMessage = normalized;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    public IReadOnlyList<CartItemSnapshot> SavedCartSnapshot => _savedCartSnapshot;

    // -------------------------------------------------------------------------
    // Properti turunan (dihitung dari state)
    // -------------------------------------------------------------------------

    public ObservableCollection<ShopProductItem> FilteredProducts { get; }

    public int FilteredProductCount => FilteredProducts.Count;
    public string FilteredProductCountText => $"{FilteredProducts.Count} produk";
    public string CatalogSubheaderText => $"Roast bean · {FilteredProducts.Count} produk";
    public bool IsFilteredProductsEmpty => FilteredProducts.Count == 0;

    public int CartBadgeCount => CartItems.Count;
    public string CartHeaderSummaryText => $"{CartItems.Count} produk dalam keranjang";
    public decimal TotalSavedGram => CartItems.Sum(item => item.SavedGram);
    public string CartFooterSummaryText =>
        $"{CartItems.Count} produk · {TotalSavedGram.ToString("N0", Indonesian)} g tersimpan";

    public decimal TotalCartPrice => CartItems.Sum(item => item.SubtotalPrice);
    public string TotalCartPriceDisplay => $"Rp {TotalCartPrice.ToString("N0", Indonesian)}";

    public bool IsCartEmpty => CartItems.Count == 0;
    public bool HasCartItems => CartItems.Count > 0;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    // -------------------------------------------------------------------------
    // Command untuk tombol
    // -------------------------------------------------------------------------

    public ICommand OpenCartCommand => _openCartCommand;
    public ICommand CloseCartCommand => _closeCartCommand;
    public ICommand BuyCommand => _buyCommand;
    public ICommand IncreaseCartItemCommand => _increaseCartItemCommand;
    public ICommand DecreaseCartItemCommand => _decreaseCartItemCommand;
    public ICommand RemoveCartItemCommand => _removeCartItemCommand;
    public ICommand SaveCartCommand => _saveCartCommand;
    public ICommand ClearStatusMessageCommand => _clearStatusMessageCommand;
    public ICommand CheckoutCommand => _checkoutCommand;

    /// <summary>Diisi MainViewModel saat login; pembeli yang dicatat di penjualan.</summary>
    public int? CurrentUserId { get; set; }
    public string? CustomerName { get; set; }

    // -------------------------------------------------------------------------
    // Operasi publik
    // -------------------------------------------------------------------------

    /// <summary>Mengganti daftar produk dari data batch (dipetakan menjadi kartu produk).</summary>
    public void LoadProducts(
        IEnumerable<RoastingBatch> batches,
        Func<RoastingBatch, (string Origin, decimal PricePerGram)>? metadataSelector = null)
    {
        LoadProducts(MapBatches(batches, metadataSelector));
    }

    /// <summary>
    /// Mengganti daftar produk, lalu mencocokkan isi keranjang dengan stok terbaru (atau
    /// memulihkan keranjang tersimpan).
    /// </summary>
    public void LoadProducts(IEnumerable<ShopProductItem> products)
    {
        ArgumentNullException.ThrowIfNull(products);

        AllProducts.CollectionChanged -= OnAllProductsCollectionChanged;
        AllProducts.Clear();
        foreach (var product in products)
        {
            product.BuyCommand ??= _buyCommand;
            AllProducts.Add(product);
        }
        AllProducts.CollectionChanged += OnAllProductsCollectionChanged;

        if (CartItems.Count > 0)
        {
            ReconcileCartWithProducts();
        }
        else
        {
            RestoreCartFromSnapshotIfNeeded();
        }

        RefreshFilteredProducts();
        NotifyCartStateChanged();
    }

    /// <summary>Memuat produk yang dijual (aktif dan sudah ada harga) dari database.</summary>
    public async Task LoadAsync()
    {
        if (_isLoading)
            return;

        _isLoading = true;
        try
        {
            var products = await _sales.GetShopProductsAsync();
            LoadProducts(products.Select(p => new ShopProductItem(p.Batch, p.Origin, p.PricePerGram)));
        }
        catch (Exception ex)
        {
            StatusMessage = $"Gagal memuat produk etalase: {DatabaseErrorMessage.Describe(ex)}";
        }
        finally
        {
            _isLoading = false;
        }
    }

    /// <summary>
    /// Membayar isi keranjang. Stok dan harga dicek ulang di database dalam satu transaksi.
    /// Bila berhasil, keranjang dikosongkan dan produk dimuat ulang; bila gagal, keranjang
    /// dibiarkan utuh.
    /// </summary>
    public async Task CheckoutAsync()
    {
        if (CurrentUserId is not int userId)
        {
            StatusMessage = "Sesi login berakhir. Silakan masuk lagi.";
            return;
        }

        var items = CartItems
            .Where(item => item.SavedGram > 0m)
            .Select(item => (item.ProductId, item.SavedGram))
            .ToList();
        if (items.Count == 0)
            return;

        var total = TotalCartPrice;
        try
        {
            var invoice = await _sales.CheckoutAsync(userId, CustomerName, items);
            CartItems.Clear();
            _savedCartSnapshot = Array.Empty<CartItemSnapshot>();
            PersistSnapshot(_savedCartSnapshot);
            IsCartPopupVisible = false;
            await LoadAsync();
            StatusMessage = $"Pesanan {invoice} berhasil · Rp {total.ToString("N0", Indonesian)}.";
        }
        catch (Exception ex)
        {
            // Keranjang dibiarkan utuh supaya pembeli bisa menyesuaikan lalu coba lagi.
            StatusMessage = $"Pembayaran gagal: {DatabaseErrorMessage.Describe(ex)}";
        }
    }

    /// <summary>Membuka popup keranjang.</summary>
    public void OpenCart()
    {
        IsCartPopupVisible = true;
    }

    /// <summary>Menutup popup keranjang.</summary>
    public void CloseCart()
    {
        IsCartPopupVisible = false;
    }

    /// <summary>
    /// Tombol Beli aktif bila produk masih punya stok yang belum masuk keranjang.
    /// </summary>
    public bool CanBuyProduct(ShopProductItem? product)
    {
        if (product is null || product.AvailableStockGram <= 0m)
        {
            return false;
        }

        var existingItem = FindCartItem(product);
        var currentInCart = existingItem?.SavedGram ?? 0m;
        return currentInCart < product.AvailableStockGram;
    }

    /// <summary>
    /// Menambah produk ke keranjang sebanyak 100 g (atau sisa stok bila kurang dari itu).
    /// </summary>
    public void BuyProduct(ShopProductItem? product)
    {
        if (product is null)
        {
            return;
        }

        if (product.AvailableStockGram <= 0m)
        {
            StatusMessage = $"Stok {product.MaterialName} kosong (0 g).";
            return;
        }

        var existingItem = FindCartItem(product);
        var currentInCart = existingItem?.SavedGram ?? 0m;
        var remaining = product.AvailableStockGram - currentInCart;

        if (remaining <= 0m)
        {
            StatusMessage =
                $"Batas stok {product.MaterialName} ({product.AvailableStockGram.ToString("N0", Indonesian)} g) telah tercapai.";
            return;
        }

        var gramToAdd = Math.Min(DefaultBuyGramStep, remaining);

        if (existingItem is null)
        {
            var newItem = CreateCartItem(product, gramToAdd);
            CartItems.Add(newItem);
        }
        else
        {
            existingItem.SavedGram += gramToAdd;
        }

        StatusMessage = gramToAdd < DefaultBuyGramStep
            ? $"{product.MaterialName} ditambahkan {gramToAdd.ToString("N0", Indonesian)} g (menyesuaikan sisa stok maksimal)."
            : $"{product.MaterialName} (+{gramToAdd.ToString("N0", Indonesian)} g) ditambahkan ke keranjang.";
    }

    /// <summary>Tombol + aktif bila jumlah belum mencapai stok.</summary>
    public bool CanIncreaseCartItem(CartItemViewModel? item)
        => item is not null && item.CanIncrease;

    /// <summary>
    /// Menambah gram satu baris keranjang sebesar langkahnya (50 g), tidak melebihi stok.
    /// </summary>
    public void IncreaseCartItem(CartItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        if (item.SavedGram >= item.MaxStockGram)
        {
            StatusMessage =
                $"Batas stok {item.MaterialName} ({item.MaxStockGram.ToString("N0", Indonesian)} g) telah tercapai.";
            return;
        }

        var nextGram = Math.Min(item.SavedGram + item.GramStep, item.MaxStockGram);
        item.SavedGram = nextGram;

        if (item.SavedGram >= item.MaxStockGram)
        {
            StatusMessage =
                $"Batas maksimal stok {item.MaterialName} ({item.MaxStockGram.ToString("N0", Indonesian)} g) tercapai.";
        }
    }

    /// <summary>Tombol - aktif bila jumlah masih di atas nol.</summary>
    public bool CanDecreaseCartItem(CartItemViewModel? item)
        => item is not null && item.CanDecrease;

    /// <summary>Mengurangi gram satu baris keranjang; baris dihapus bila jumlahnya habis.</summary>
    public void DecreaseCartItem(CartItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        var nextGram = item.SavedGram - item.GramStep;
        if (nextGram <= 0m)
        {
            CartItems.Remove(item);
            StatusMessage = $"{item.MaterialName} dihapus dari keranjang.";
            return;
        }

        item.SavedGram = nextGram;
    }

    /// <summary>Menghapus satu baris dari keranjang.</summary>
    public void RemoveCartItem(CartItemViewModel? item)
    {
        if (item is null)
        {
            return;
        }

        if (CartItems.Remove(item))
        {
            StatusMessage = $"{item.MaterialName} dihapus dari keranjang.";
        }
    }

    /// <summary>
    /// Menyimpan isi keranjang ke file di komputer ini supaya bisa dilanjutkan nanti (bukan
    /// pesanan).
    /// </summary>
    public void SaveCart()
    {
        var snapshot = CartItems
            .Select(item => new CartItemSnapshot(item.ProductId, item.Code, item.SavedGram))
            .ToList();

        if (!PersistSnapshot(snapshot))
        {
            StatusMessage = "Gagal menyimpan keranjang. Periksa akses penyimpanan lalu coba lagi.";
            return;
        }

        _savedCartSnapshot = snapshot;
        OnPropertyChanged(nameof(SavedCartSnapshot));
        NotifyCartStateChanged();

        StatusMessage = CartItems.Count > 0
            ? $"Keranjang berhasil disimpan ({CartItems.Count} produk · {TotalSavedGram.ToString("N0", Indonesian)} g)."
            : "Keranjang kosong berhasil disimpan.";

        IsCartPopupVisible = false;
    }

    // -------------------------------------------------------------------------
    // Pembantu internal
    // -------------------------------------------------------------------------

    /// <summary>
    /// Mengubah daftar batch menjadi kartu produk, memakai penentu asal/harga bila diberikan.
    /// </summary>
    private static IEnumerable<ShopProductItem> MapBatches(
        IEnumerable<RoastingBatch> batches,
        Func<RoastingBatch, (string Origin, decimal PricePerGram)>? metadataSelector)
    {
        ArgumentNullException.ThrowIfNull(batches);

        foreach (var batch in batches)
        {
            var (origin, pricePerGram) = metadataSelector?.Invoke(batch) ?? ("-", 0m);
            yield return new ShopProductItem(batch, origin, pricePerGram);
        }
    }

    /// <summary>Membuat baris keranjang baru untuk produk dengan jumlah awal tertentu.</summary>
    private CartItemViewModel CreateCartItem(ShopProductItem product, decimal initialGram)
        => new(
            product,
            initialGram,
            DefaultCartGramStep,
            _increaseCartItemCommand,
            _decreaseCartItemCommand,
            _removeCartItemCommand);

    /// <summary>
    /// Mencari baris keranjang milik produk tertentu (berdasarkan objek, id atau kode batch).
    /// </summary>
    private CartItemViewModel? FindCartItem(ShopProductItem product)
    {
        return CartItems.FirstOrDefault(item =>
            ReferenceEquals(item.Product, product) ||
            (product.Id > 0 && item.ProductId == product.Id) ||
            (!string.IsNullOrWhiteSpace(product.Code) &&
             string.Equals(item.Code, product.Code, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Mencari produk berdasarkan id atau kode batch (dipakai saat memulihkan keranjang).
    /// </summary>
    private ShopProductItem? FindMatchingProduct(int productId, string? code)
    {
        return AllProducts.FirstOrDefault(p =>
            (productId > 0 && p.Id == productId) ||
            (!string.IsNullOrWhiteSpace(code) &&
             string.Equals(p.Code, code, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Saat daftar produk berubah: pasang command Beli, saring ulang, dan sinkronkan jumlah di
    /// keranjang.
    /// </summary>
    private void OnAllProductsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null)
        {
            foreach (ShopProductItem item in e.NewItems)
            {
                item.BuyCommand ??= _buyCommand;
            }
        }

        RefreshFilteredProducts();
        SyncProductsWithCart();
    }

    /// <summary>
    /// Saat isi keranjang berubah: pasang/lepas pendengar perubahan di setiap baris, lalu
    /// perbarui ringkasan keranjang.
    /// </summary>
    private void OnCartItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.Action == NotifyCollectionChangedAction.Reset)
        {
            foreach (var tracked in _subscribedCartItems)
            {
                tracked.PropertyChanged -= OnCartItemPropertyChanged;
            }

            _subscribedCartItems.Clear();

            foreach (var item in CartItems)
            {
                if (_subscribedCartItems.Add(item))
                {
                    item.PropertyChanged += OnCartItemPropertyChanged;
                }
            }
        }
        else
        {
            if (e.OldItems is not null)
            {
                foreach (CartItemViewModel item in e.OldItems)
                {
                    if (_subscribedCartItems.Remove(item))
                    {
                        item.PropertyChanged -= OnCartItemPropertyChanged;
                    }
                }
            }

            if (e.NewItems is not null)
            {
                foreach (CartItemViewModel item in e.NewItems)
                {
                    if (_subscribedCartItems.Add(item))
                    {
                        item.PropertyChanged += OnCartItemPropertyChanged;
                    }
                }
            }
        }

        NotifyCartStateChanged();
    }

    /// <summary>Saat gram sebuah baris berubah, ringkasan dan total keranjang diperbarui.</summary>
    private void OnCartItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(CartItemViewModel.SavedGram))
        {
            NotifyCartStateChanged();
        }
    }

    /// <summary>
    /// Menyusun ulang daftar produk yang tampil sesuai kata cari dan urutan terpilih.
    /// </summary>
    private void RefreshFilteredProducts()
    {
        var query = SearchQuery.Trim();

        IEnumerable<ShopProductItem> filtered = string.IsNullOrEmpty(query)
            ? AllProducts
            : AllProducts.Where(item => MatchesSearch(item, query));

        filtered = ApplySort(filtered, SelectedSortOption);

        FilteredProducts.Clear();
        foreach (var item in filtered)
        {
            FilteredProducts.Add(item);
        }

        OnPropertyChanged(nameof(FilteredProductCount));
        OnPropertyChanged(nameof(FilteredProductCountText));
        OnPropertyChanged(nameof(CatalogSubheaderText));
        OnPropertyChanged(nameof(IsFilteredProductsEmpty));
    }

    /// <summary>
    /// Mengecek apakah produk cocok dengan kata cari (nama, kode, level, asal atau catatan).
    /// </summary>
    private static bool MatchesSearch(ShopProductItem item, string query)
    {
        return ContainsIgnoreCase(item.MaterialName, query)
            || ContainsIgnoreCase(item.Code, query)
            || ContainsIgnoreCase(item.RoastLevel, query)
            || ContainsIgnoreCase(item.Origin, query)
            || ContainsIgnoreCase(item.Notes, query);
    }

    /// <summary>Mengecek isi teks tanpa membedakan huruf besar/kecil.</summary>
    private static bool ContainsIgnoreCase(string? source, string query)
        => !string.IsNullOrEmpty(source) &&
           source.Contains(query, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Mengurutkan produk sesuai pilihan: terbaru, terlama, stok terbanyak, harga, atau nama.
    /// </summary>
    private static IEnumerable<ShopProductItem> ApplySort(
        IEnumerable<ShopProductItem> items,
        string sortOption)
    {
        return sortOption switch
        {
            "Terlama" => items
                .OrderBy(p => p.BatchDate)
                .ThenBy(p => p.Id),
            "Stok Terbanyak" => items
                .OrderByDescending(p => p.AvailableStockGram)
                .ThenByDescending(p => p.BatchDate)
                .ThenByDescending(p => p.Id),
            "Harga Terendah" => items
                .OrderBy(p => p.PricePerGram)
                .ThenBy(p => p.MaterialName, StringComparer.OrdinalIgnoreCase),
            "Harga Tertinggi" => items
                .OrderByDescending(p => p.PricePerGram)
                .ThenBy(p => p.MaterialName, StringComparer.OrdinalIgnoreCase),
            "Nama A–Z" or "Nama A-Z" => items
                .OrderBy(p => p.MaterialName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Code, StringComparer.OrdinalIgnoreCase),
            _ => items
                .OrderByDescending(p => p.BatchDate)
                .ThenByDescending(p => p.Id)
        };
    }

    /// <summary>
    /// Menyalin jumlah gram di keranjang ke setiap kartu produk supaya sisa stoknya benar.
    /// </summary>
    private void SyncProductsWithCart()
    {
        foreach (var product in AllProducts)
        {
            var cartItem = FindCartItem(product);
            product.UpdateCartQuantity(cartItem?.SavedGram ?? 0m);
        }
    }

    /// <summary>
    /// Memberi tahu tampilan bahwa isi/total keranjang berubah dan memperbarui status tombol-
    /// tombol.
    /// </summary>
    private void NotifyCartStateChanged()
    {
        SyncProductsWithCart();

        OnPropertyChanged(nameof(CartBadgeCount));
        OnPropertyChanged(nameof(CartHeaderSummaryText));
        OnPropertyChanged(nameof(TotalSavedGram));
        OnPropertyChanged(nameof(CartFooterSummaryText));
        OnPropertyChanged(nameof(TotalCartPrice));
        OnPropertyChanged(nameof(TotalCartPriceDisplay));
        OnPropertyChanged(nameof(IsCartEmpty));
        OnPropertyChanged(nameof(HasCartItems));

        _buyCommand.RaiseCanExecuteChanged();
        _increaseCartItemCommand.RaiseCanExecuteChanged();
        _decreaseCartItemCommand.RaiseCanExecuteChanged();
        _removeCartItemCommand.RaiseCanExecuteChanged();
        _saveCartCommand.RaiseCanExecuteChanged();
        _checkoutCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Mencocokkan keranjang dengan produk terbaru: produk yang hilang atau habis dihapus,
    /// jumlah dipotong bila stok berkurang.
    /// </summary>
    private void ReconcileCartWithProducts()
    {
        for (var i = CartItems.Count - 1; i >= 0; i--)
        {
            var cartItem = CartItems[i];
            var matchedProduct = FindMatchingProduct(cartItem.ProductId, cartItem.Code);

            if (matchedProduct is null || matchedProduct.AvailableStockGram <= 0m)
            {
                CartItems.RemoveAt(i);
                continue;
            }

            cartItem.UpdateProduct(matchedProduct);

            if (cartItem.SavedGram <= 0m)
            {
                CartItems.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Memulihkan keranjang dari salinan tersimpan saat keranjang masih kosong dan produk sudah
    /// dimuat.
    /// </summary>
    private void RestoreCartFromSnapshotIfNeeded()
    {
        if (CartItems.Count > 0 || _savedCartSnapshot.Count == 0 || AllProducts.Count == 0)
        {
            return;
        }

        foreach (var entry in _savedCartSnapshot)
        {
            if (entry.SavedGram <= 0m)
            {
                continue;
            }

            var product = FindMatchingProduct(entry.ProductId, entry.Code);
            if (product is null || product.AvailableStockGram <= 0m)
            {
                continue;
            }

            var clampedGram = Math.Min(entry.SavedGram, product.AvailableStockGram);
            if (clampedGram > 0m)
            {
                CartItems.Add(CreateCartItem(product, clampedGram));
            }
        }
    }

    /// <summary>
    /// Menulis salinan keranjang ke penyimpanan (file JSON atau aksi khusus). Mengembalikan
    /// false bila gagal.
    /// </summary>
    private bool PersistSnapshot(IReadOnlyList<CartItemSnapshot> snapshot)
    {
        if (_persistCartAction is not null)
        {
            try
            {
                _persistCartAction(snapshot);
                return true;
            }
            catch
            {
                return false;
            }
        }

        try
        {
            var path = GetDefaultCartFilePath();
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(snapshot);
            File.WriteAllText(path, json);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Membaca salinan keranjang yang tersimpan; mengembalikan daftar kosong bila tidak ada
    /// atau rusak.
    /// </summary>
    private IReadOnlyList<CartItemSnapshot> LoadPersistedSnapshot()
    {
        if (_loadPersistedCartFunc is not null)
        {
            return _loadPersistedCartFunc() ?? Array.Empty<CartItemSnapshot>();
        }

        try
        {
            var path = GetDefaultCartFilePath();
            if (!File.Exists(path))
            {
                return Array.Empty<CartItemSnapshot>();
            }

            var json = File.ReadAllText(path);
            var items = JsonSerializer.Deserialize<List<CartItemSnapshot>>(json);
            return items ?? (IReadOnlyList<CartItemSnapshot>)Array.Empty<CartItemSnapshot>();
        }
        catch
        {
            return Array.Empty<CartItemSnapshot>();
        }
    }

    /// <summary>
    /// Lokasi file keranjang: <LocalAppData>/SIKOPY/shop_cart.json (satu per komputer, bukan
    /// per akun).
    /// </summary>
    private static string GetDefaultCartFilePath()
    {
        var baseDir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return Path.Combine(baseDir, "SIKOPY", "shop_cart.json");
    }

    /// <summary>Command sederhana tanpa parameter, khusus untuk halaman ini.</summary>
    private sealed class RelayCommand : ICommand
    {
        private readonly Action _execute;
        private readonly Func<bool>? _canExecute;

        /// <summary>Membuat command dengan aksi dan syarat boleh-jalan (opsional).</summary>
        public RelayCommand(Action execute, Func<bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        /// <summary>Mengecek syarat boleh-jalan.</summary>
        public bool CanExecute(object? parameter) => _canExecute?.Invoke() ?? true;

        /// <summary>Menjalankan aksi bila syaratnya terpenuhi.</summary>
        public void Execute(object? parameter)
        {
            if (CanExecute(parameter))
            {
                _execute();
            }
        }

        /// <summary>Meminta tombol mengecek ulang apakah command boleh dijalankan.</summary>
        public void RaiseCanExecuteChanged()
            => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Command sederhana dengan parameter bertipe T, khusus untuk halaman ini.</summary>
    private sealed class RelayCommand<T> : ICommand
    {
        private readonly Action<T?> _execute;
        private readonly Func<T?, bool>? _canExecute;

        /// <summary>Membuat command dengan aksi dan syarat boleh-jalan (opsional).</summary>
        public RelayCommand(Action<T?> execute, Func<T?, bool>? canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        public event EventHandler? CanExecuteChanged;

        /// <summary>Mengecek syarat boleh-jalan untuk parameter yang diberikan.</summary>
        public bool CanExecute(object? parameter)
        {
            var typed = parameter is T value ? value : default;
            return _canExecute?.Invoke(typed) ?? true;
        }

        /// <summary>Menjalankan aksi dengan parameter bila syaratnya terpenuhi.</summary>
        public void Execute(object? parameter)
        {
            var typed = parameter is T value ? value : default;
            if (_canExecute is null || _canExecute(typed))
            {
                _execute(typed);
            }
        }

        /// <summary>Meminta tombol mengecek ulang apakah command boleh dijalankan.</summary>
        public void RaiseCanExecuteChanged()
            => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
