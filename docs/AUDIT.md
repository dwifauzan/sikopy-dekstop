# Code audit — 2026-11-29

Audit of the whole repo at commit `13ac475`. Findings are numbered so they can be
referred to as "fix 2 and 5". Tick them off or delete them as they get fixed.

**What this repo does:** SIKOPY is a desktop app (Avalonia, .NET 10) for a coffee
roastery. Staff track green bean stock, record roasting batches and set prices.
Customers buy roast beans in the Etalase (shop). Every copy of the app talks
straight to one PostgreSQL database; there is no server in between.

**Load assumed:** one roastery, a few staff and some customers, maybe two or three
copies of the app running at once against one local or office database.

The core stock and money code is solid. Every stock change runs in one transaction
(a group of database writes that all succeed or all fail), and checkout locks the
rows it changes, so two people paying at once cannot oversell. The most serious
problem is how the app logs in to the database.

---

## Must fix

### 1. Every copy of the app logs in to the database as `postgres`, the superuser

`SIKOPY.Desktop/database.local.json` (checked: `rolsuper = t`)

- **What this is:** The connection string is saved as plain text in a file next to
  the app. A superuser is a database account with no limits.
- **Problem:** Anyone who can open that file gets full database rights. A superuser
  can even run shell commands on the database machine, with `COPY … TO PROGRAM`.
  If a customer runs the app on a shop PC, they can read the file.
- **Fix:** Create a normal role (`CREATE ROLE sikopy_app LOGIN PASSWORD '…'`). Give
  it `SELECT, INSERT, UPDATE, DELETE` on the 9 tables and `USAGE` on their sequences
  (the counters that make new ids). Put that role in the connection string. That is
  about 5 lines of SQL plus a step in `database/README.md`.
- **If we skip it:** One leaked file means full control of the database and the
  machine it runs on. The role checks inside the app stay a known limit either way;
  this fix keeps the damage inside SIKOPY's own tables.

---

## Should fix

### 2. The sales total in Riwayat is wrong after 200 sales

`SIKOPY/ViewModels/Riwayat/HistoryViewModel.cs`, `SIKOPY/Database/Etalase/SalesRepository.cs`

- **What this is:** The Penjualan tab shows "N penjualan · Rp total".
- **Problem:** `GetSalesAsync` returns only the 200 newest sales, and the total adds
  up only those. From the 201st sale on, the screen shows "200 penjualan" and a total
  that is too low, with nothing saying it was cut off. The stock tab already says
  "500 transaksi terbaru"; this tab doesn't.
- **Fix:** Copy the stock tab's pattern:
  `sales.Count >= 200 ? "200 penjualan terbaru · …" : …`. One line.
- **If we skip it:** Someone reads the total as all sales and gets the money wrong.

### 3. The cart stays after logout

`SIKOPY/ViewModels/Utama/MainViewModel.cs`

- **What this is:** `Logout` clears the logged-in user but not `Shop.CartItems`.
- **Problem:** Customer A fills the cart and logs out. Customer B logs in on the same
  PC, sees A's cart, and can pay for it in B's name.
- **Fix:** In `Logout`, clear the in-memory cart before `ShowLogin()`. If carts should
  survive logout, save them per user instead (`shop_cart_{userId}.json`).
- **If we skip it:** On a shared shop PC, one customer's order ends up under another
  customer's name.

### 4. A green bean that a batch used can't be removed or hidden

`SIKOPY/Views/BahanBaku/RawMaterialsView.axaml`

- **What this is:** This is left over from the earlier docs review.
- **Problem:** **Hapus permanen** refuses the bean, and **Nonaktifkan** is commented
  out, so the bean stays in the list for good. The delete dialog (line 801) still
  tells users to press the hidden **Nonaktifkan** button.
- **Fix:** Uncomment those 3 lines. The code behind them (`ConfirmDeactivateAsync`,
  `RawMaterialRepository.DeactivateAsync`) still works.
- **If we skip it:** Old beans pile up in the list.

### 5. No tests for the money and stock code

`SalesRepository.CheckoutAsync`, `RoastingRepository.UpdateAsync` / `DeactivateAsync`

- **What this is:** This code moves stock and money, and nothing checks it
  automatically.
- **Problem:** A small change, such as dropping `FOR UPDATE` (the row lock) or
  flipping a `>=`, would let people sell more than is in stock or lose green bean
  when a batch is deleted. Nothing would fail to warn you.
- **Fix:** Add one xUnit (a .NET test framework) project that runs against a
  throwaway database. Write one test: make a batch, sell part of it, and check that a
  second checkout for more than what's left fails and that stock and history still
  match.
- **If we skip it:** Stock bugs show up as wrong numbers weeks later.

### 6. Dead code and a home-made copy of a library class in the shop view model

`SIKOPY/ViewModels/Etalase/ShopWindowViewModel.cs`

- **What this is:** Several pieces exist that nothing uses or that the toolkit
  already provides:
  - The only caller is `new()` in `MainViewModel:16`, so the batches constructor
    (295-305), the `LoadProducts(batches…)` overload (464-469) and `MapBatches`
    (704-715) are unused.
  - The `persistCartAction` and `loadPersistedCartFunc` hooks are never passed in.
  - The two private `RelayCommand` classes (1020-1076) copy what
    CommunityToolkit.Mvvm already gives you.
- **Problem:** That's about 100 lines that someone has to read and keep working, in
  the biggest file in the repo.
- **Fix:** Delete the unused constructor, overload, `MapBatches` and the two hooks.
  Replace the private classes with `CommunityToolkit.Mvvm.Input.RelayCommand` /
  `RelayCommand<T>`. The calls stay the same, except `RaiseCanExecuteChanged()`
  becomes `NotifyCanExecuteChanged()`.
- **If we skip it:** The next person editing the cart reads code that does nothing.

---

## Nice to have

### 7. The same helper exists twice

`SIKOPY/Database/BahanBaku/RawMaterialRepository.cs` `Nullable(...)` and
`SIKOPY/Database/BatchRoasting/RoastingRepository.cs` `Typed(...)`

- **What this is:** Both make a typed SQL parameter that can be NULL.
- **Problem:** They are the same code. `SalesRepository` already uses
  `RoastingRepository.Typed`.
- **Fix:** Delete `Nullable` and call `RoastingRepository.Typed`. Saves 3 lines.
- **If we skip it:** Nothing breaks.

### Smaller items left out

- Usernames treat upper and lower case as different, so `Admin` and `admin` can
  both exist.
- A per-kg price that isn't a whole multiple of 10 is rounded when stored per gram.
- `GetBatchesAsync` has an unused default limit of 50.

---

**Verdict:** fix 1 first, then 2 and 3. Both are one or two lines.

**Lean:** about -105 lines and 0 dependencies possible (items 6 and 7).

**Not checked:** most `.axaml` screens beyond the ones above, `RawMaterialsViewModel`
and `RoastingViewModel` input checks in full, `LoginViewModel`, and the
Android/iOS/Browser launchers. The app was not run, and there are no tests to run.
