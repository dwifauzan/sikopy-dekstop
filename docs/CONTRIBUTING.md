# Panduan Kontribusi

### Pesan commit

Pakai format [Conventional Commits](https://www.conventionalcommits.org/):

```
feat: add login screen
fix: crash when list is empty on Android
docs: explain ViewLocator naming rule
refactor: extract navigation into service
chore: bump Avalonia to 12.1.5
```

## Aturan penulisan kode

### C#
- Ikuti penamaan standar .NET: `PascalCase` untuk tipe, method dan properti, `_camelCase` untuk field private, `camelCase` untuk variabel lokal dan parameter.
- Satu tipe public per file, dan nama file sama dengan nama tipenya.
- Pakai file-scoped namespace (`namespace SIKOPY.ViewModels.Etalase;`). Namespace sama dengan folder: `SIKOPY.<Layer>.<Fitur>`, mis. `SIKOPY.Database.Etalase`.
- Setiap class dan method diberi komentar `/// <summary>` berbahasa Indonesia: apa yang dilakukan dan tujuannya.
- Nullable reference types **aktif**. Jangan membungkam warning dengan `!` kecuali kamu yakin.
- Pakai `async`/`await` untuk I/O dan jangan pernah memblokir dengan `.Result` / `.Wait()` di UI thread.

### Letak kode
- Fitur, UI dan logika ditulis di **`SIKOPY/`** (bersama).
- API native platform ditulis di project platformnya, di balik interface yang didefinisikan di `SIKOPY/`.
- Jangan menaruh kode fitur di `SIKOPY.Desktop`, `.Android`, `.iOS` atau `.Browser`.

## Dependency

- Tambahkan versi package di **`Directory.Packages.props`** dulu, lalu referensikan di `.csproj` **tanpa** `Version`.
- Semua package `Avalonia.*` harus di **versi yang sama**.
- Jelaskan di PR kenapa dependency baru itu dibutuhkan.

## Jangan pernah di-commit

- `bin/`, `obj/`, `.idea/`, `*.user` (sudah diatur di `.gitignore`)
- API key, password, signing key (`*.keystore`, `*.p12`, provisioning profile)
- Path khusus komputer sendiri di file `.csproj` (misalnya path JDK lokal). Atur itu di IDE saja.

## Pemecahan masalah

| Error | Penyebab | Solusi |
|---|---|---|
| `XA0030: Building with JDK version 26... is not supported` | Versi JDK salah | Pakai JDK 21 (lihat [Platform lain](PANDUAN-DEVELOPER.md#platform-lain)) |
| `XA5207: Could not find android.jar for API level 36` | SDK platform belum ada | Jalankan perintah `InstallAndroidDependencies` di [Platform lain](PANDUAN-DEVELOPER.md#platform-lain) |
| `Could not find a valid Xcode developer path` | `xcode-select` mengarah ke Command Line Tools | `sudo xcode-select -s /Applications/Xcode.app/Contents/Developer` |
| `You have not agreed to the Xcode license agreements` | Lisensi belum disetujui | `sudo xcodebuild -license accept` |
| `SupportedOSPlatformVersion ... lower than the minimum` | Versi minimum iOS terlalu rendah untuk SDK | Samakan `SupportedOSPlatformVersion` di `SIKOPY.iOS.csproj` dan `MinimumOSVersion` di `Info.plist`, dan minimal 15.0 |
| Warning build Browser: `NativeFileReference is not empty...` | Library native SkiaSharp tidak di-relink | Tidak berbahaya, boleh diabaikan |
| IDE menampilkan error merah di project Android/iOS padahal kode tidak diubah | IDE gagal restore/build target itu (biasanya salah satu masalah setup di atas) | Perbaiki setup-nya, lalu **Reload All Projects** atau **File → Invalidate Caches** |
