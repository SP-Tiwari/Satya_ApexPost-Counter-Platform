# ApexPost Branch App: Week 9 design (Branch Operations Toolkit)

Week 9 extends the Weeks 7–8 Branch App ([MAUI-DESIGN.md](MAUI-DESIGN.md)) into the branch team's daily tool. This document covers what Week 9 changed and added: the CommunityToolkit migration, compiled bindings, Shell routes with query parameters, the theme system, the device use cases, and the API gaps. It is written section by section as each part is built; a section's **Status** line says what has been verified so far.

The app is still a client of the live ApexPost API through the Week 4 typed client. **No API code was changed in Week 9.**

## Contents

1. [Status by requirement](#1-status-by-requirement)
2. [Packages](#2-packages)
3. [CommunityToolkit.Mvvm migration](#3-communitytoolkitmvvm-migration)
4. [Compiled bindings](#4-compiled-bindings)
5. [Shell routes and query parameters](#5-shell-routes-and-query-parameters)
6. [Converters and behaviors](#6-converters-and-behaviors)
7. [Theme system and resources](#7-theme-system-and-resources)
8. [Settings and Preferences](#8-settings-and-preferences)
9. [Device use cases UC1–UC7](#9-device-use-cases-uc1uc7)
10. [Running on an Android phone](#10-running-on-an-android-phone)
11. [API gaps](#11-api-gaps)
12. [Verification log](#12-verification-log)
13. [Evidence](#13-evidence)
14. [Submission checklist](#14-submission-checklist)

## 1. Status by requirement

Each column is recorded separately: code written is not the same as built, and built is not the same as tested. "Device" means a physical Android phone. "Windows" under Runtime tested means tested on Windows against the live API; Device tests started on 2026-12-27 on the owner's Samsung Galaxy M35 (§10, §12); "Pending" under Device means not tested on the phone.

| Requirement | Where | Implemented | Built (Android + Windows, 0 warnings) | Runtime tested | Device | Evidence |
|---|---|---|---|---|---|---|
| A1 `x:DataType` everywhere, XC0022/XC0025 as errors | every file in `Views/`, `Controls/`, `AppShell.xaml`; [ApexPost.Branch.csproj](src/ApexPost.Branch/ApexPost.Branch.csproj) | Yes | Yes | n/a (build-time check) | n/a | [build log](docs/week9/logs/build-week9-clean.txt) |
| A2 Two-way binding (forms, Settings, intake, import) | `ShipmentEditPage`, `SignInPage`, `ShipmentsPage`, `SettingsPage`, `ScanPanel` (manual entry), `IntakePage` (condition, notes), `BranchFinderPage` (city); the import screen has no input field besides the file picker | Yes | Yes | Windows | Samsung M35 (search, manual entry, theme, bag limit, condition, notes) | §12, §13 |
| A4 Toolkit converters | `IsStringNotNullOrWhiteSpaceConverter`, `InvertedBoolConverter`, `IsNotNullConverter` ([App.xaml](src/ApexPost.Branch/App.xaml)); `BoolToObjectConverter` (`ScanPanel`, `DayReportPage`) | Yes (4) | Yes | Windows | Samsung M35 (messages, torch text, photo text) | — |
| B1 Routes registered | [AppShell.xaml.cs](src/ApexPost.Branch/AppShell.xaml.cs): `shipment-details`, `shipment-edit`, `scanner`, `intake`, `dispatch-bag`, `bag-summary`, `csv-import`, `branch-finder`, `day-report`, `label`, and `branch-details` | Yes: all 10 routes the brief lists, plus `branch-details` | Yes | Windows | Samsung M35 (all 11 opened) | — |
| B2 Simple query parameters | `shipment-details?trackingNumber=`, `shipment-edit?trackingNumber=`, `shipment-edit?newTrackingNumber=`, `scanner?purpose=` | Yes | Yes | Windows | Samsung M35, except the edit form (`shipment-edit?trackingNumber=`), not opened there | §12 |
| B4 Result returned with `GoToAsync("..", parameters)`: one scanner page for `purpose=find`, `purpose=intake` and `purpose=bag` | `ScannerViewModel` → `ShipmentsViewModel` (find), `IntakeViewModel` (intake), `DispatchBagViewModel` (bag) | Yes | Yes | Windows: all three (§12, 2026-12-28) | Samsung M35: `find` (typed number returned to the list). `intake` and `bag`: **pending** on the phone | §5 "One scanner page, three purposes"; `windows-light-scanner-purpose-bag-counter.png`, `windows-light-uc3-scanner-page-*.png`, `windows-light-uc2-label-check-*.png` |
| B5 `IQueryAttributable`; ViewModels never reach into pages | `ShipmentDetailsViewModel`, `ShipmentEditViewModel`, `ScannerViewModel`, `ShipmentsViewModel`, `BagSummaryViewModel`, `IntakeViewModel`, `BranchDetailsViewModel`, `LabelViewModel` | Yes | Yes | Windows | Samsung M35 | — |
| B6 Relative routes | `..` (save, cancel, scanner), `../..` (after delete), `../shipment-details?...` (after a create from a scan) | Yes | Yes | Windows | Samsung M35: `..` and `../..`; `../shipment-details` after a create from a scan only on Windows | — |
| B7 Flyout and bottom bar kept; global Scan | [BottomBar.xaml](src/ApexPost.Branch/Controls/BottomBar.xaml) | Yes | Yes | Windows | Samsung M35 | §13 |
| C1 `ObservableObject`, `[ObservableProperty]` | all ViewModels | Yes | Yes | Windows (see §12) | Samsung M35 | — |
| C2 `[RelayCommand]`, CanExecute, `[NotifyCanExecuteChangedFor]`, `AllowConcurrentExecutions = false` | all ViewModels | Yes | Yes | Windows | Samsung M35 | — |
| C3 `[NotifyPropertyChangedFor]` | `ShipmentsViewModel`, `ShipmentEditViewModel`, `ScannerViewModel`, `ScanSession`, `ShipmentDetailsViewModel`, `DispatchBagViewModel`, `IntakeViewModel`, `BagSummaryViewModel`, `CsvImportViewModel` | Yes | Yes | Windows | Samsung M35 | — |
| C4 Hand-written MVVM classes removed | `Mvvm/` deleted (in Git history) | Yes | Yes | n/a | n/a | — |
| C5 `EventToCommandBehavior` | `Appearing` on Dashboard, Shipments, Details, Edit, Scanner, Dispatch bag, Label, Branch finder, Branch details and End-of-day report; `Disappearing` on Scanner, Dispatch bag and Intake; `SelectionChanged` on the shipments list | Yes | Yes | Windows | Samsung M35 | — |
| E1 Separate dictionaries merged in App.xaml | `Resources/Styles/Colors.xaml`, `Styles.xaml`, `Resources/Themes/LightTheme.xaml`, `DarkTheme.xaml` | Yes (since Weeks 7–8) | Yes | Windows | Samsung M35, Light and Dark | — |
| E2 Static vs dynamic | [Styles.xaml](src/ApexPost.Branch/Resources/Styles/Styles.xaml) | Yes | Yes | n/a | n/a | — |
| E3 Implicit, `BasedOn` and `AppThemeBinding` | Styles.xaml | Yes | Yes | Windows | Samsung M35, Light and Dark | — |
| E4 Light/Dark/System, remembered, System live | [App.xaml.cs](src/ApexPost.Branch/App.xaml.cs), `SettingsViewModel`, [BranchPreferences.cs](src/ApexPost.Branch/BranchPreferences.cs) | Yes | Yes | Windows (including both settings after a restart) | Samsung M35: Light, Dark and System; System followed the phone's own dark setting while the app was open; Dark kept after a restart | `windows-*-settings-*.png`, `android-*-settings-*.png` |
| Phone connection over USB | [ApiEndpoints.cs](src/ApexPost.Branch/ApiEndpoints.cs), `network_security_config.xml` | Yes | Yes | Android (see §12) | Samsung M35: signed in and read shipments through `adb reverse` | §12 |
| UC1 Scan to find: found → details by route; not found → "Create shipment" pre-filled by a query parameter; manual entry | `ScannerViewModel`, `ShipmentsViewModel`, `ShipmentEditViewModel` | Yes | Yes | Windows (manual entry) and Android (found by camera, not found by manual entry, see §12) | Samsung M35, Light theme: found by camera, and an unknown label by camera with the "Create shipment" offer (§12, 20:50) | Windows screenshots; `docs/week9/android/android-light-uc1-*.png` |
| UC1 camera preview, overlay frame, torch, Android camera permission flow | `ScannerPage` (+ code-behind), `DevicePermissions` | Yes | Yes | n/a on Windows (D8) | Samsung M35: preview, frame, torch, camera refused once and permanently | `android-dark-uc1-scanner*.png`, `android-*-uc1-camera-refused*.png` |
| UC4 Label: QR and Code 128, tracking number, city, weight, on its own page (route `label`) | `LabelPage`, `LabelViewModel`, `LabelImages` | Yes | Yes | Windows (opened by route; both codes decoded, light and dark) | Samsung M35, Light and Dark; both codes read by the phone from a screen; a printed label is blocked (no printer) | Windows screenshots; `android-light-uc4-label.png`, `android-dark-uc4-label.png` |
| F Scan feedback: colour flash; vibration on Android | `ScannerViewModel`, `ScannerPage` | Yes | Yes | n/a on Windows (no camera); manual entry has no flash | Samsung M35: green and red flash (§13), vibration in the phone's log (§12) | `android-light-uc3-camera-*.png` |
| F Platform-specific style (OnPlatform) | `LabelSheetStyle` | Yes | Yes | Windows (dashed line) | Samsung M35 (shadow, no dashed line) | Windows screenshot |
| C Own behavior 1: upper-cases, allows only APX- followed by 8 digits, marks the field invalid until it matches | `TrackingNumberBehavior` | Yes | Yes | Windows (wrong characters refused, 12-character limit, red until complete; see §12) | Samsung M35: `apx-9x` became `APX-9`, a 13th character refused | `windows-light-behavior-tracking-number.png`, `android-dark-behavior-tracking-number.png` |
| D8 Windows fallback: scanner | `ScanSession.StartAsync` | Yes | Yes | Windows | n/a | Windows screenshots |
| UC3 Dispatch bag: continuous scan, duplicate / unknown / full refused, live count, limit from Settings, Close bag → summary with the `DispatchBag` object | `DispatchBagViewModel`, `BagSummaryViewModel`, `DispatchBag` | Yes | Yes | Windows (manual entry) and Android (manual entry and camera, see §12) | Samsung M35: Light theme with the camera (labels on a screen), Dark theme with manual entry (§13); printed labels blocked (no printer) | Windows screenshots; `docs/week9/android/android-light-uc3-*.png` |
| UC2 Counter intake: photo (retake, remove) under AppDataDirectory, condition, notes, record on the device, shown on details | `IntakeViewModel`, `IntakeStore`, `ShipmentOverviewView` | Yes | Yes | Windows (photo from a file) and Android (camera), see §12 | Samsung M35: photo and save in Light, the page without a photo in Dark. Black boxes behind the condition options in Dark fixed (§12) | Windows screenshots; `docs/week9/android/android-light-uc2-own-label-*.png`, `android-dark-uc2-intake-fixed.png` |
| UC2 "Mark received here": GPS with timeout, coordinates, accuracy, time; location permission flow | `IntakeViewModel.MarkReceivedHereAsync` | Yes | Yes | n/a on Windows (D8) | Samsung M35: location recorded; the time of the fix was shown in UTC, corrected to local time and checked on the phone (§12); refused once and permanently, with Open settings fixed (§12) | `docs/week9/android/android-light-uc2-location-time-local-redacted.png` (coordinates covered for privacy), `android-light-uc2-*-refused*.png` |
| D8 Windows fallback: camera → image file; GPS → not available, intake saved without a location | `IntakeViewModel` | Yes | Yes | Windows | n/a | Windows screenshots |
| B3 Complex object between ViewModels | `DispatchBag` → `bag-summary` (`ShellNavigationQueryParameters`) | Yes | Yes | Windows | Samsung M35 | — |
| F Grouped CollectionView with EmptyView (dispatch bag) | `DispatchBagPage` | Yes | Yes | Windows | Samsung M35 | Windows screenshots |
| F Handler customisation for a control added this week | `HandlerCustomizations` (Editor) | Yes | Yes | Windows (rounded notes field) | Samsung M35 (notes field) | — |
| A Own converters (at least four) | Week 9: `BagFillToColorConverter`, `PhotoPathToImageConverter` (with a placeholder), `DistanceConverter`, `RowStateToColorConverter`, `CoordinatesConverter`; Weeks 7–8: `StatusToColorConverter`, `EnumToTextConverter` | Yes | Yes | Windows | Samsung M35 | — |
| C Own behavior 2 | `CharacterLimitBehavior` (intake notes) | Yes | Yes | Windows and Android (201 and 260 characters refused, §12) | Samsung M35: 210 characters typed, 200 kept | `windows-light-uc2-notes-limit.png`, `android-dark-uc2-notes-limit.png` |
| UC6 Nearest branch: branches.json (10 branches), sorted by `Location.CalculateDistance`, distance converter, tap → details | `BranchFinderViewModel`, `BranchDetailsViewModel`, `BranchCatalog`, `DistanceConverter` | Yes | Yes | Windows (city choice) and Android (GPS), see §12 | Samsung M35 (sorted from its location) | Windows screenshots; `docs/week9/android/android-light-uc6-*-redacted.png` |
| UC6 location fix and location permission flow | `BranchFinderViewModel.LocateAsync` | Yes | Yes | n/a on Windows (D8) | Samsung M35: allowed, and refused once and permanently, with Open settings fixed (§12) | `docs/week9/android/android-light-uc6-*-redacted.png` (distances redacted for privacy), `android-light-uc6-location-refused*.png` |
| D8 Windows fallback: branch finder → manual city choice | `BranchFinderViewModel` | Yes | Yes | Windows | n/a | Windows screenshots |
| UC5 CSV import: FilePicker with file types per platform, parse, grouped preview (valid / invalid with reasons), create through the API with progress and Cancel, 400 / 409 per row | `CsvImportViewModel`, `Csv`, `ImportRow`, `RowStateToColorConverter` | Yes | Yes | Windows and Android (see §12) | Samsung M35: preview, 400 / 409, progress and Cancel; a created row (201) not tested on Android. "Ready" in Dark fixed (§12) | Windows screenshots; `docs/week9/android/android-*-uc5-*.png` |
| C `[RelayCommand]` cancellation | `CsvImportViewModel.ImportAsync(CancellationToken)` with `IncludeCancelCommand` (`ImportCancelCommand`); `DayReportViewModel.ExportAsync(CancellationToken)` | Yes | Yes | Windows (import cancelled after 432 of 500 rows) | Samsung M35: 50 rows refused, 450 not sent after Cancel | Windows and Android screenshots |
| UC7 End-of-day report: summary by condition, CSV export with the Toolkit `FileSaver` | `DayReportViewModel` | Yes | Yes | Windows and Android (see §12) | Samsung M35: report with intakes, Light and Dark; CSV export, Light; empty report, Dark. The CSV starts with the UTF-8 marker (fixed, §12) | Windows screenshots; `docs/week9/android/android-light-uc7-report-exported.png`, `android-dark-uc7-report-empty.png` |
| G DECISIONS.md: D1–D8 in the owner's own words, with their own measurements and screenshots | [DECISIONS.md](DECISIONS.md) (D1–D8 filled from the owner's answers on 2026-12-27; the D1–D3 measurements taken on the phone on 2026-12-27; D1 on paper not measured) | — | — | — | — | **Done:** reviewed and approved by the owner on 2026-12-28 |
| G D1–D8 summary: a TXT file instead of the handwritten page, under the trainer's updated Week 9 guideline (reported by the owner) | `docs/week9/decisions-summary.txt` | — | — | — | — | **Pending: owner** (one line per decision with the choice, the owner's name and the date, written by the owner) |
| H AI usage note | [AI-USAGE.md](AI-USAGE.md) | — | — | — | — | **Done:** reviewed and approved by the owner, with the owner's name in the declaration, on 2026-12-28 |
| A Coordinates converter ("18.9322° N, 72.8347° E") | `CoordinatesConverter`: branch details, intake page, the details page's intake card | Yes | Yes | Windows (branch details); the intake's GPS coordinates need a fix: Android | Samsung M35 (real fix; values covered in the screenshots) | Windows screenshot |
| A StringFormat for the import progress ("16 of 500 processed") | `CsvImportPage` MultiBinding on `ProcessedCount`, `ImportTotal` | Yes | Yes | Windows | Samsung M35 | Windows screenshot |
| UC3 `DispatchBag` counts the duplicates rejected; the summary shows them | `DispatchBag.DuplicatesRejected`, `BagSummaryPage` | Yes | Yes | Windows ("2 duplicate scan(s) rejected"), Android ("1 duplicate scan(s) rejected") | Samsung M35 | Windows and Android screenshots |
| F Scanner screen: a counter in bag mode | `ScannerViewModel.BagCounterText` ("In this bag: 1 of 20"), shown on `ScannerPage` for `purpose=bag` | Yes | Yes | Windows (§12, 2026-12-28) | **Pending** on the phone | `windows-light-scanner-purpose-bag-counter.png` |
| H `samples/shipments.csv` (13 rows: 5 invalid on the device with different reasons, 2 refused 400 by the API, 1 existing → 409) | [samples/shipments.csv](samples/shipments.csv) | Yes | n/a | Windows (imported, see §12) | Samsung M35: previewed only, not imported, so that no shipments were added | — |

## 2. Packages

Only the packages the brief allows are used.

| Package | Version | Why this version |
|---|---|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | The current release; generates `[ObservableProperty]` partial properties and `[RelayCommand]` commands |
| `CommunityToolkit.Maui` | 16.0.0 | The newest release for .NET 10 and MAUI 10 (it needs MAUI 10.0.90 or later; the app uses 10.0.110). Versions 17 and 18 target .NET 11 only |
| `ZXing.Net.Maui.Controls` (decision D1) | 0.10.4 | The current release (14 Aug 2026, MIT). It targets `net10.0-android36.0` and `net10.0-windows10.0.19041` and depends on MAUI 10. It brings `ZXing.Net.Maui`, `ZXing.Net` 0.16.11 and, on Android, CameraX. The "1.0.0" listed on NuGet is an old unlisted .NET 6 build and is not used |

`MauiProgram.CreateMauiApp` calls `UseMauiCommunityToolkit()` and `UseBarcodeReader()`.

**D1 compatibility check (before integration, 2026-12-26).** Done on the package itself, before it was added: its target frameworks and dependencies were read from the NuGet package, and the platform assemblies inspected. Android has the CameraX barcode reader (torch, `BarcodesDetected`, format filter, delay between continuous scans). QR and Code 128 generation are available on Android and Windows (`BarcodeGenerator`, `BarcodeGeneratorView`). The package's README states camera scanning is not supported on Windows, which matches the Windows fallback (D8: manual entry); decoding a still image does work on Windows. The measured comparison (decode times, screen and paper, on the phone) belongs to DECISIONS.md and is still to be done on the Samsung M35.

**Found in Windows testing.** ZXing's `BarcodeGeneratorView` crashes the app on Windows when it draws a Code 128 barcode. Its Windows handler renders once at 0 x 0, before layout; for a one-dimensional code the renderer then reserves 16 pixel rows for text in a 1-pixel-high bitmap and writes past the pixel buffer. The QR code alone did not crash, which isolated it. The label therefore takes the modules that ZXing encodes, writes them into a bitmap at an explicit pixel size ([LabelImages.cs](src/ApexPost.Branch/Data/LabelImages.cs); until 2026-12-27 with `BarcodeGenerator.WriteToStreamAsync`, see §7) and shows them in plain `Image` controls, on both platforms. No other package was needed.

## 3. CommunityToolkit.Mvvm migration

The hand-written `ObservableObject`, `RelayCommand` and `AsyncRelayCommand` from Weeks 7–8 (folder `Mvvm/`) were removed; they remain in Git history (for example at commit `cb82cf2`). Every ViewModel is now a `partial` class built on the Toolkit's `ObservableObject`.

**Partial properties, not fields.** `[ObservableProperty]` is placed on `partial` properties (`public partial string StaffId { get; set; }`), not on fields. Field-based generation is reported by the Toolkit as not compatible with WinRT trimming on Windows (MVVMTK0045), and the project treats every warning as an error.

### Before and after: `SignInViewModel`

Before (Weeks 7–8, hand-written base classes):

```csharp
private string staffId = string.Empty;

public SignInViewModel(IShipmentDataService dataService, string? notice = null)
{
	this.dataService = dataService;
	Notice = notice;
	SignInCommand = new AsyncRelayCommand(SignInAsync, CanSignIn);
}

public AsyncRelayCommand SignInCommand { get; }

public string StaffId
{
	get => staffId;
	set
	{
		if (SetProperty(ref staffId, value))
			SignInCommand.RaiseCanExecuteChanged();
	}
}

protected override void OnBusyChanged() => SignInCommand.RaiseCanExecuteChanged();
```

After (Week 9, [SignInViewModel.cs](src/ApexPost.Branch/ViewModels/SignInViewModel.cs)):

```csharp
[ObservableProperty]
[NotifyCanExecuteChangedFor(nameof(SignInCommand))]
public partial string StaffId { get; set; }

protected override void OnBusyChanged() => SignInCommand.NotifyCanExecuteChanged();

[RelayCommand(CanExecute = nameof(CanSignIn), AllowConcurrentExecutions = false)]
private async Task SignInAsync() { ... }
```

The generator writes the property body, the `PropertyChanged` notification, the `SignInCommand` property (an `IAsyncRelayCommand`) and the re-check of `CanExecute` whenever `StaffId` changes.

### Where each Toolkit feature is used

| Feature | Where | Purpose |
|---|---|---|
| `[ObservableProperty]` | every ViewModel; `StatusFilterOption.IsSelected` | Generated change notification |
| `[RelayCommand]` (async) | Sign in, Load, Find, Save, Delete, Cancel, paging, navigation | Generated `IAsyncRelayCommand` |
| `[RelayCommand]` (sync) | `FilterStatus`, `ShowOverview`, `ShowScans`, `SignOut`, `ToggleTorch`, `RemovePhoto`, `OpenSettings` | Generated `IRelayCommand` |
| `CanExecute` + `[NotifyCanExecuteChangedFor]` | `SignInViewModel.StaffId/Password` → `SignInCommand`; the six form fields → `SaveCommand`; `ShipmentsViewModel.TrackingNumber` → `FindCommand`; `ShipmentDetailsViewModel.Shipment` → `EditCommand`; `ScannerViewModel.ManualEntry` → `UseManualEntryCommand` | A button is enabled only when its command can run |
| `AllowConcurrentExecutions = false` | `SignInCommand`, `SaveCommand`, `DeleteCommand` (it is also the Toolkit default for every async command) | A double tap cannot sign in twice or create two shipments |
| `[NotifyPropertyChangedFor]` | `ShipmentsViewModel.CurrentPage/TotalPages` → `PageText`; `ShipmentEditViewModel.EditingTrackingNumber` → `IsEditing`, `Heading`; `ShipmentEditViewModel.FieldErrors` → the six `*Error` properties; `ScannerViewModel.Purpose` → `Heading` | Computed properties are announced when what they depend on changes |
| Generated `On…Changed` hooks | `ViewModelBase.OnIsBusyChanged`; `SettingsViewModel.OnSelectedThemeChanged`, `OnBagLimitChanged` | Run code when a property changes |
| CancellationToken (CSV import) | `CsvImportViewModel.ImportAsync(CancellationToken)` with `IncludeCancelCommand = true`, which generates `ImportCancelCommand` (the "Cancel import" button); also `DayReportViewModel.ExportAsync(CancellationToken)`, passed to FileSaver | The import stops before the next row; the rest are marked "Not sent" |

`IsBusy` is declared in `ViewModelBase`, so a derived ViewModel cannot put `[NotifyCanExecuteChangedFor]` on it; each ViewModel whose commands depend on `IsBusy` re-checks them in `OnBusyChanged`, which the generated `OnIsBusyChanged` hook calls.

## 4. Compiled bindings

Every page, ContentView and DataTemplate declares `x:DataType`, so XamlC compiles each binding against a known type instead of resolving it by name at runtime: a misspelt property is a build error, and bindings are faster.

| File | `x:DataType` |
|---|---|
| `SignInPage`, `DashboardPage`, `ShipmentsPage`, `ShipmentDetailsPage`, `ShipmentEditPage`, `SettingsPage`, `ScannerPage`, `DispatchBagPage`, `BagSummaryPage`, `IntakePage`, `BranchFinderPage`, `BranchDetailsPage`, `CsvImportPage`, `DayReportPage`, `LabelPage` | Its ViewModel |
| `ShipmentOverviewView`, `ShipmentScansView` | `ShipmentDetailsViewModel` (they inherit the details page's BindingContext) |
| `ScanPanel` | `ScanSession` (set by the scanner and dispatch bag pages: `BindingContext="{Binding Scan}"`) |
| `AppShell` | `ApexPost.Client.StaffTokenResponse` (the flyout header shows the signed-in member of staff) |
| `BottomBar`, `StatCard`, `StatusBadge` | The control itself (their bindings use `Source={x:Reference …}`) |
| DataTemplates | `ShipmentResponse` (shipment list), `ScanResponse` (scan history), `StatusFilterOption` (status chips), `BagGroup` and `BagItem` (dispatch bag), `CityCount` and `BagItem` (bag summary), `BranchDistance` (branch finder), `ImportGroup` and `ImportRow` (CSV preview), `ConditionCount` and `IntakeRecord` (end-of-day report) |
| Bindings with their own source | `x:DataType` on the binding itself: the chip command (`RelativeSource AncestorType`), the controls' `x:Reference` bindings, the Picker `ItemDisplayBinding`s |

In [ApexPost.Branch.csproj](src/ApexPost.Branch/ApexPost.Branch.csproj):

- `XC0022` and `XC0025` are no longer in `NoWarn` (Weeks 7–8 suppressed them, because compiled bindings were out of scope then), and they are listed in `WarningsAsErrors`. `Directory.Build.props` also sets `TreatWarningsAsErrors`.
- `MauiEnableXamlCBindingWithSourceCompilation` is `true`, so bindings with an explicit `Source` are compiled as well.

**StringFormat (Part A).**

| Value | Where | Format |
|---|---|---|
| Weight | Shipments list, overview, label, dispatch bag | `{0:F2} kg` |
| Local time | Dispatch bag items (`{0:t}`), end-of-day report items (`{0:t}`), scan history (`{0:dd MMM yyyy, HH:mm}`) | Local date and time formats |
| Local date | End-of-day report heading | `Counter intakes on {0:D}` |
| Counts | Settings (`{0} parcels per bag`), bag groups (` ({0})`), CSV rows (`Line {0}`) | Text around a number |
| Distance | Branch finder | `DistanceConverter` ("850 m", "3.2 km"), not StringFormat |
| Import progress | CSV import | MultiBinding `{}{0} of {1} processed` on `ProcessedCount` and `ImportTotal` ("16 of 500 processed") |
| Coordinates and accuracy | Intake page, the details page's intake card, branch details | `CoordinatesConverter` ("18.9322° N, 72.8347° E"); accuracy `±{0:F0} m`; fix time `{0:T}` |
| Duplicates rejected | Bag summary | `{0} duplicate scan(s) rejected` |

## 5. Shell routes and query parameters

ViewModels navigate only with `Shell.Current.GoToAsync` URIs. No ViewModel creates a page or reaches into one. The route names and query parameter names are constants in [Routes.cs](src/ApexPost.Branch/Routes.cs).

**How routed pages get their ViewModels.** The Shell creates the pages through MAUI's built-in service container. [MauiProgram.cs](src/ApexPost.Branch/MauiProgram.cs) registers the data service and the session as singletons, and each page and ViewModel as transient. A page receives its ViewModel through its constructor, and the ViewModel receives the data service. The data service is still created once, and swapping in `InMemoryShipmentDataService` is still a one-line change, now in `MauiProgram`. The signed-in member of staff, which Weeks 7–8 passed to the Dashboard and Settings ViewModels by constructor, is now held by [StaffSession](src/ApexPost.Branch/Data/StaffSession.cs). The routes are registered once, in `AppShell`'s static constructor, because routes are global and a new Shell is created at every sign-in.

### Route table

| Route | Page | Parameters | Who navigates there |
|---|---|---|---|
| `//dashboard`, `//shipments`, `//newshipment`, `//settings` | Flyout pages (`DashboardPage`, `ShipmentsPage`, `ShipmentEditPage` in create mode, `SettingsPage`) | — | The flyout, the bottom bar, the dashboard's quick actions, the New shipment button |
| `shipment-details` | `ShipmentDetailsPage` | `trackingNumber` | `ShipmentsViewModel` (list tap, Find, a scanned value) |
| `shipment-edit` | `ShipmentEditPage` (edit mode) | `trackingNumber` | `ShipmentDetailsViewModel` (Edit) |
| `shipment-edit` | `ShipmentEditPage` (create mode, pre-filled) | `newTrackingNumber` | `ShipmentsViewModel`, when a scanned label has no shipment and staff choose "Create shipment" (UC1) |
| `scanner` | `ScannerPage` | `purpose=find` | The bottom bar's Scan action: `//shipments/scanner?purpose=find`; the value returns to `ShipmentsViewModel` |
| `scanner` | `ScannerPage` | `purpose=intake` | `IntakeViewModel` (Check label): `scanner?purpose=intake`; the value returns to the intake page |
| `scanner` | `ScannerPage` | `purpose=bag`, `bagCount`, `bagLimit` | `DispatchBagViewModel` (Full-screen scanner): `scanner?purpose=bag&bagCount=3&bagLimit=20`; the value returns to the bag |
| `dispatch-bag` | `DispatchBagPage` | — | `DashboardViewModel` (Dispatch bag quick action), pushed on the dashboard |
| `bag-summary` | `BagSummaryPage` | `bag`: the `DispatchBag` object (`ShellNavigationQueryParameters`) | `DispatchBagViewModel` (Close bag) |
| `intake` | `IntakePage` | `trackingNumber` | `ShipmentDetailsViewModel` (Receive at counter) |
| `branch-finder` | `BranchFinderPage` | — | `DashboardViewModel` (Nearest branch) |
| `branch-details` | `BranchDetailsPage` | `branchId` | `BranchFinderViewModel` (a tapped branch) |
| `csv-import` | `CsvImportPage` | — | `DashboardViewModel` (Import CSV) |
| `day-report` | `DayReportPage` | — | `DashboardViewModel` (End-of-day report) |
| `label` | `LabelPage` | `trackingNumber` | `ShipmentDetailsViewModel` (the Label button) |

### One scanner page, three purposes

One page, [ScannerPage](src/ApexPost.Branch/Views/ScannerPage.xaml) with [ScannerViewModel](src/ApexPost.Branch/ViewModels/ScannerViewModel.cs), serves the three purposes of the brief. It reads one tracking number (camera on Android, typed on Windows) and returns it to the page below it with `GoToAsync("..", new ShellNavigationQueryParameters { ["scannedValue"] = value })`. The scanner never decides what happens to the value; the page that opened it does. The route strings are in [Routes.cs](src/ApexPost.Branch/Routes.cs) (`ScanToFind`, `ScanForIntake`, `ScanForBag`).

| Purpose | Opened by | Heading on the scanner | What the opening page does with the value |
|---|---|---|---|
| `find` | The bottom bar's Scan action (UC1) | "Scan to find a shipment" | `ShipmentsViewModel` looks the shipment up: found → details; not found → "Create shipment" pre-filled |
| `intake` | **Check label** on the intake page (UC2) | "Scan the parcel's label" | `IntakeViewModel` compares it with the shipment being received: "Label checked: … matches this shipment." or, in red, "The label reads …, not …. Check that this is the right parcel." Saving is not blocked |
| `bag` | **Full-screen scanner** on the dispatch bag (UC3) | "Scan a parcel for the bag", with the bag's counter ("In this bag: 1 of 20") from `bagCount` and `bagLimit` | `DispatchBagViewModel` runs the value through the same checks as a scan on the bag page (full, duplicate, unknown via the API), then shows the result there |

**Design points.**
- **The bag keeps its continuous scanning.** The panel on the bag page still scans parcel after parcel without leaving the page; the full-screen scanner is a second way in for one parcel. Both pages share the scanning code (the `ScanPanel` control and its `ScanSession`: camera, torch, manual entry, feedback).
- **Returning to the intake does not reset it.** `IntakeViewModel.ApplyQueryAttributes` resets the location text only when a `trackingNumber` arrives, not for a returned `scannedValue`. The page disappearing while the scanner is open is not treated as leaving: the unsaved photo is kept (`checkingLabel`), and it is still deleted when staff leave without saving.
- **The bag adds the returned value after it has appeared again.** The value arrives before the page's `Appearing` restarts the scan panel, so `DispatchBagViewModel` keeps it and adds it at the end of `StartAsync`; the result message is then not overwritten.
- **The bag list is redrawn when the page comes back.** On Windows the grouped `CollectionView` kept a wrong empty state after the page was hidden (its EmptyView drawn over a parcel after a refused duplicate). `DispatchBagViewModel.StartAsync` gives the list a new collection with the same groups each time the page reappears.
- **A new bag is a new page.** On Windows the grouped `CollectionView` does not show its EmptyView again once it has shown parcels. **Start a new bag** on the summary therefore goes back to the dashboard and opens a new bag page, two navigations in a row (`BagSummaryViewModel.NewBagAsync`), so the empty bag shows "The bag is empty." (§12, 2026-12-28 23:22).

### The three forms of navigation

| Form | Example in the app |
|---|---|
| Simple query parameters | `shipment-details?trackingNumber=APX-12345678`, received by `ShipmentDetailsViewModel.ApplyQueryAttributes` (`IQueryAttributable`) |
| Returning a result to the previous page | `ScannerViewModel` returns the tracking number with `GoToAsync("..", new ShellNavigationQueryParameters { ["scannedValue"] = value })`. `ShipmentsViewModel.ApplyQueryAttributes` receives it, and when the page appears again it looks the shipment up (found: it opens the details page). `ShellNavigationQueryParameters` are single-use, so the value is not applied again later |
| A complex object between ViewModels | `DispatchBagViewModel` closes the bag and calls `GoToAsync("bag-summary", new ShellNavigationQueryParameters { ["bag"] = bag })`; `BagSummaryViewModel.ApplyQueryAttributes` receives the `DispatchBag` object itself. The object is passed, not an ID, because the bag exists only on the device: there is nothing to reload it from (decision D6) |

**Relative routes:** `..` goes back one page (edit → details after a save or cancel; scanner → the page below it). `../..` goes back two pages after a delete (edit → details → list), because the details page of a deleted shipment would only show "Shipment not found." `../route` replaces the current page: after a shipment is created from a scanned label, the edit page goes to `../shipment-details?trackingNumber=...`, so the new shipment's details replace the form, and Back returns to the list rather than to a filled-in form.

**What is passed.** Between the list, the details page and the edit page only the tracking number is passed, and each page reads the shipment from the API when it appears, so it never shows an out-of-date copy. The trade-off between passing an object and passing an ID is decision D6 in DECISIONS.md.

## 6. Converters and behaviors

| Kind | Name | Where | Status |
|---|---|---|---|
| Own converter | `StatusToColorConverter`, `EnumToTextConverter` (since Weeks 7–8) | Status badges, status and scan-type text | Kept |
| Own converter (new) | [BagFillToColorConverter](src/ApexPost.Branch/Converters/BagFillToColorConverter.cs) | Dispatch bag: the counter's and the progress bar's colour from how full the bag is (green, amber from 80 %, red when full) | Done |
| Own converter (new) | [PhotoPathToImageConverter](src/ApexPost.Branch/Converters/PhotoPathToImageConverter.cs) | Intake page and the details page's intake card: a saved photo's path as an image, or the placeholder image (`Resources/Images/photo_placeholder.svg`) when there is no photo | Done |
| Own converter (new) | [CoordinatesConverter](src/ApexPost.Branch/Converters/CoordinatesConverter.cs) | A `Location` as "18.9322° N, 72.8347° E": branch details, the intake page's GPS fix, the details page's intake card | Done |
| Own converter (new) | [DistanceConverter](src/ApexPost.Branch/Converters/DistanceConverter.cs) | Branch finder: kilometres as "850 m", "3.2 km" or "148 km" | Done |
| Own converter (new) | [RowStateToColorConverter](src/ApexPost.Branch/Converters/RowStateToColorConverter.cs) | CSV import: each row's state text in green (created), red (invalid, refused), purple (sending), grey (not sent) or navy (ready) | Done |
| Toolkit converter | `BoolToObjectConverter` (key `YesNo`) | End-of-day report: "photo" or "no photo" from `HasPhoto` | Done |
| Toolkit converter | `IsStringNotNullOrWhiteSpaceConverter` (key `IsNotEmpty`) | Every message label's `IsVisible`. It replaced the app's own `IsNotEmptyConverter`, which did the same and was removed | Done |
| Toolkit converter | `InvertedBoolConverter` (key `InvertedBool`) | Edit page: the tracking number field shows when **not** `IsEditing` (it replaced the `IsCreating` property) | Done |
| Toolkit converter | `IsNotNullConverter` (key `IsNotNull`) | Scanner: the Try again / Open settings row shows only after camera access was refused | Done |
| Toolkit converter | `BoolToObjectConverter` (key `TorchText`) | Scanner: the torch button reads "Torch on" or "Torch off" from `IsTorchOn` | Done |
| Toolkit behavior | `EventToCommandBehavior` | `Appearing` → `LoadCommand` on Dashboard, Shipments, Details and Edit; the shipment list's `SelectionChanged` → `OpenShipmentCommand`; the scanner's `Appearing` → `StartCommand` and `Disappearing` → `StopCommand`. It replaced the app's own `LoadOnAppearingBehavior` (removed) and the CollectionView's `SelectionChangedCommand` | Done |
| Own behavior 1 | [TrackingNumberBehavior](src/ApexPost.Branch/Behaviors/TrackingNumberBehavior.cs) | The tracking-number fields (Find, scanner manual entry, create form): upper-cases while typing; allows only text that can still become `APX-` followed by eight digits (any other character is refused, and the field holds at most 12 characters); shows the text in the error colour until it matches | Done |
| Own behavior 2 | [CharacterLimitBehavior](src/ApexPost.Branch/Behaviors/CharacterLimitBehavior.cs) | The intake notes (`Editor`): stops at 200 characters and shows the text in the error colour in the last tenth | Done |

## 7. Theme system and resources

**Dictionaries (E1).** [App.xaml](src/ApexPost.Branch/App.xaml) merges `Resources/Styles/Colors.xaml` (brand and status colours, the same in both themes), one theme dictionary (`Resources/Themes/LightTheme.xaml` or `DarkTheme.xaml`: the same keys with light or dark values) and `Resources/Styles/Styles.xaml`.

**Static vs dynamic (E2).**

| Kind of value | Used with | Examples |
|---|---|---|
| Follows the theme | `{DynamicResource}` | `PageBackgroundColor`, `SurfaceColor`, `InputBackgroundColor`, `PrimaryTextColor`, `SecondaryTextColor`, `BorderColor`, `AccentColor` |
| Fixed | `{StaticResource}` | Brand and status colours; `SpacingSmall` (8), `SpacingMedium` (12), `TouchTargetHeight` (44, the minimum height of buttons, entries and pickers), `CardPadding` (16), `PillCornerRadius` (20, the bottom bar items) |

A check of every XAML file found no theme colour used with `{StaticResource}`.

**Styles (E3).** Implicit styles for `ContentPage`, `Shell`, `Label`, `Button`, `Entry`, `Picker`, `Stepper`, `RadioButton` and `ActivityIndicator`. Explicit styles built with `BasedOn`: `TitleLabelStyle`, `SubtitleLabelStyle` and `CaptionLabelStyle` from `BaseLabelStyle`; `FieldErrorLabelStyle` and `BadgeLabelStyle` from `CaptionLabelStyle`; `SecondaryButtonStyle`, `DangerButtonStyle`, `ChipButtonStyle` and `BottomBarItemStyle` from `BaseButtonStyle`; `BottomBarActiveItemStyle` and `BottomBarScanItemStyle` from `BottomBarItemStyle`. New in Week 9: `ScanFrameStyle` (the scanner's overlay frame, fixed colours because the preview is always dark) and `LabelSheetStyle` (the UC4 label, platform-specific with OnPlatform). **AppThemeBinding:** the implicit `ActivityIndicator` style sets its colour with `{AppThemeBinding Light={StaticResource Primary}, Dark={StaticResource Secondary}}`.

**Light, Dark and System (E4).** In [App.xaml.cs](src/ApexPost.Branch/App.xaml.cs):

- `SetThemeMode(mode)` sets `Application.UserAppTheme` to `Light`, `Dark` or `Unspecified` (System). That tells MAUI, the native controls and every `AppThemeBinding` which theme to use. `Unspecified` hands the choice back to the device.
- The theme dictionary always matches `Application.RequestedTheme`, which is the chosen theme, or the device's theme in System mode.
- `App` handles `RequestedThemeChanged`, which MAUI raises when the user's choice or the device's theme changes. In System mode the app therefore follows the device when it switches to dark or light while the app is open.
- At start-up `App` applies the mode saved in Preferences.

**Layout fixes after the first phone tests (2026-12-27).** Only the views, styles and one handler customisation changed; the ViewModels did not.

| Problem on the Samsung M35 | Cause | Fix |
|---|---|---|
| Shipments in landscape showed no rows | The filters, summary and paging row (all `Auto`) are taller than the page in landscape, so the `*` row of the list got no height | [ShipmentsPage.xaml](src/ApexPost.Branch/Views/ShipmentsPage.xaml): an `AdaptiveTrigger` visual state for windows under 500 units high puts the filters, in their own ScrollView, to the left of the list |
| "Dashboard" and "Shipments" cut off in the bottom bar | Four items share the width; the side padding left about 64 units for a 67-unit word | `BottomBarItemStyle`: side padding 2 instead of 8 |
| "Torch on" hard to read in Dark | The button is always white, but its text used the theme's `AccentColor`, pale blue in Dark | [ScanPanel.xaml](src/ApexPost.Branch/Controls/ScanPanel.xaml): fixed navy text and border |
| − and + kept the old theme until a restart | Android colours the Stepper's native buttons once, when they are created | An implicit `Stepper` style with `{DynamicResource BorderColor}`, and a `StepperHandler` customisation in [HandlerCustomizations.cs](src/ApexPost.Branch/HandlerCustomizations.cs) that recolours the buttons whenever that colour changes |
| Quick actions too tall | The `FlexLayout` counted the margins twice when measuring: it reserved seven lines, drew four and stretched them | [DashboardPage.xaml](src/ApexPost.Branch/Views/DashboardPage.xaml): a Grid with the same columns as the statistic cards |

**Fixes after the refusal and Dark theme tests (2026-12-27).**

| Problem on the Samsung M35 | Cause | Fix |
|---|---|---|
| Open settings outside the screen after a refusal (intake, Nearest branch) | The message and the button shared a `HorizontalStackLayout`, which gives its children unlimited width | [IntakePage.xaml](src/ApexPost.Branch/Views/IntakePage.xaml), [BranchFinderPage.xaml](src/ApexPost.Branch/Views/BranchFinderPage.xaml): a `VerticalStackLayout`, the button under the message |
| "Ready" hard to read in Dark (CSV import) | `RowStateToColorConverter` used the fixed navy `Primary` | It uses the theme's `AccentColor`: the same navy in Light, pale blue in Dark. The converter reads the colour when the row is shown, so rows already on screen keep it until they are drawn again |
| Black boxes behind the condition options in Dark | The options had no background colour of their own | An implicit `RadioButton` style with `{DynamicResource SurfaceColor}`, the colour of the card |
| No UTF-8 marker in the exported report | `GetBytes` does not write the marker | [DayReportViewModel.cs](src/ApexPost.Branch/ViewModels/DayReportViewModel.cs): the bytes from `Encoding.UTF8.GetPreamble()` come first |

**Fixes after the final checks (2026-12-27).**

| Problem | Cause | Fix |
|---|---|---|
| UC4 on Windows: both codes missing on most openings | `BarcodeGenerator.WriteToStreamAsync` can leave the UI thread and then read a bitmap that only the UI thread may use (§12, 18:05) | [LabelImages.cs](src/ApexPost.Branch/Data/LabelImages.cs): ZXing still encodes the code; the app writes its modules into a 1-bit BMP itself, with no platform bitmap. No new package |
| `"1,5"` read as 15 kg (CSV import, New and Edit shipment) | `NumberStyles.Number` allows thousands separators | [Weights.cs](src/ApexPost.Branch/Data/Weights.cs): only a sign, digits and one decimal separator are accepted; used by the import and by the shipment form |
| An old position could be used after the 10-second timeout (intake, Nearest branch) | When the timeout passes, MAUI can return the phone's last known position, whatever its age | [LocationFix.cs](src/ApexPost.Branch/Data/LocationFix.cs): a position more than 30 seconds old, more than 30 seconds in the future or without a valid time is not used. The accuracy (Medium) and the timeout (10 s) did not change |
| "Mark received here" pressed again at the same coordinates kept the first time and accuracy | MAUI treats two positions with the same coordinates as equal, so the property did not change | [IntakeViewModel.cs](src/ApexPost.Branch/ViewModels/IntakeViewModel.cs): the earlier position is cleared before a new one is requested |
| Nearest branch after a timeout: the message cut off and "Locate again" outside the screen | They shared a `HorizontalStackLayout`, which gives its children unlimited width | [BranchFinderPage.xaml](src/ApexPost.Branch/Views/BranchFinderPage.xaml): the message has its own line and wraps; the button is under it |

**Location age check (`LocationFix.GetAsync`).** Both location features use this one method. MAUI asks the satellites and the network at the same time and returns the first position within 250 m (Medium). The age is checked after MAUI answers, so its return of a last known position is covered too. Without a current position the result is empty: the intake can be saved without a location, and Nearest branch offers the city choice. **Limits:** the 30 seconds are a judgment, not a measured value; the age comes from the time that Android reports, and Android can report earlier coordinates with a new time (§12, 20:10), so the check refuses positions reported as old but does not prove that a position is newly measured.

**Why the timeout stays at 10 seconds.** In the original D3 trials (6 indoors and 13 outdoors, [DECISIONS.md](DECISIONS.md)) the slowest position took 3.3 s. Two additional observations, which are not part of those trials, took longer: 5.4 s with satellites only (±15 m) and 7.7 s for one normal Medium request (±28 m). A 5-second timeout would have missed both. No other timeout was tested.

## 8. Settings and Preferences

[BranchPreferences.cs](src/ApexPost.Branch/BranchPreferences.cs) holds the two settings that survive a restart, through MAUI `Preferences`:

| Setting | Key | Values | Used by |
|---|---|---|---|
| Theme mode | `theme` | `Unspecified` (System, the default), `Light`, `Dark` | `App` at start-up; `SettingsViewModel` |
| Dispatch bag limit | `bagLimit` | 1–100, default 20 | `SettingsViewModel`; the dispatch bag (UC3) |

The Settings page binds a Picker (`SelectedTheme`, two-way) and a Stepper (`BagLimit`, two-way). Each change is saved immediately (`OnSelectedThemeChanged`, `OnBagLimitChanged`) and the theme is applied at once. The default bag limit (20) and what happens at the limit (further parcels are refused with a message) are the owner's decision D7.

## 9. Device use cases UC1–UC7

[ScannerPage](src/ApexPost.Branch/Views/ScannerPage.xaml) with [ScannerViewModel](src/ApexPost.Branch/ViewModels/ScannerViewModel.cs) is the one scanner page for `purpose=find`, `purpose=intake` and `purpose=bag` (§5, "One scanner page, three purposes"); the dispatch bag also scans continuously on its own page. It receives its `purpose` as a query parameter and returns the tracking number it read with `GoToAsync("..", parameters)`. It never decides what happens to the value; the page that opened it does.

The bottom bar's **Scan** item (yellow, an action rather than a page, so it is never highlighted as active) opens `//shipments/scanner?purpose=find`. That route is the Shipments list with the scanner on top, so the value returns to `ShipmentsViewModel`. When the list appears again it first loads its page (the scanner can be opened from any page, so the list may not have loaded yet), then looks the shipment up with the same `GET /api/v2/shipments/{trackingNumber}` as Find.

### UC1: scan to find

| Situation | What happens |
|---|---|
| The shipment exists | Its details open by route: `shipment-details?trackingNumber=...` |
| It does not exist (404) | "Shipment not found" with **Create shipment** / **Not now**. Create opens `shipment-edit?newTrackingNumber=...`, the form with the tracking number pre-filled. After the save (`POST` 201) the form is replaced by the new shipment's details (`../shipment-details?...`); Cancel goes back (`..`) to the list |
| The barcode is not an ApexPost label | "Not an ApexPost label: ..." with a red flash; scanning continues |
| Manual entry | Always shown. **Use this number** is enabled only for `APX-` and eight digits (after trimming and upper-casing); `TrackingNumberBehavior` colours a wrong entry red while typing |

**Scanner screen (Part F).** A Grid holds the camera preview with the overlay frame (`ScanFrameStyle`) on top of it in the same cell, and the torch button in its corner; below it the status text, the permission notice and the manual entry card. The preview is a ZXing `CameraBarcodeReaderView`, created by [ScannerPage.xaml.cs](src/ApexPost.Branch/Views/ScannerPage.xaml.cs) on Android only, reading QR and Code 128. It decodes only while `IsDetecting` is true and stops, with the torch off, when the page disappears. Its `BarcodesDetected` event arrives on a background thread and is handed to `DetectedCommand` on the main thread.

**Feedback (Part F).** An accepted label flashes the frame green, a rejected one red (DataTriggers on `Feedback`); on Android the phone also vibrates (short for accepted, long for rejected; `VIBRATE` permission). Duplicate rejection belongs to the dispatch bag (UC3).

**Camera permission (UC1, D4).** Asked when the scanner opens, never at start-up ([DevicePermissions.cs](src/ApexPost.Branch/Data/DevicePermissions.cs)). Refused once: a message with **Try again** and **Open settings**. Refused permanently (Android no longer shows its dialog, detected with `ShouldShowRationale`): a message with **Open settings** only. Manual entry stays available in both cases. Declared: `CAMERA`, `VIBRATE` and `uses-feature camera required="false"` in the Android manifest; `webcam` in the Windows package manifest.

**Windows fallback (D8).** No camera preview is created; the status reads "Camera scanning is not available on this device. Enter the tracking number below." Manual entry works as on Android.

### UC4: shipment label

The details page's **Label** button opens the label page by route, `label?trackingNumber=...` ([LabelPage.xaml](src/ApexPost.Branch/Views/LabelPage.xaml), [LabelViewModel](src/ApexPost.Branch/ViewModels/LabelViewModel.cs)); the ViewModel reads the shipment from the API when the page appears. The label shows the tracking number, "To city", the weight, a QR code (200 x 200) and a Code 128 barcode (320 x 96) of the tracking number, drawn at twice that pixel size so they stay sharp. The sheet is white with black print in both themes, because a barcode needs dark bars on a light background; `LabelSheetStyle` is the week's platform-specific style (OnPlatform): a shadow on Android, a dashed cutting line on Windows, where the label is printed. The images are drawn when the page loads (`LoadCommand`). Why they are images rather than ZXing's generator control is in §2.

**How it was checked on Windows.** Screenshots of the label page (light and dark) were decoded with ZXing.Net in a separate scratch program: the QR code and the Code 128 barcode both read `APX-90000010`. The Samsung M35 read both codes from a screen (§12). On Windows the codes were missing on most openings; fixed on 2026-12-27 (§7, §12).

### The shared scan panel

The find scanner and the dispatch bag both scan, so the camera, overlay, torch, status line, permission notice and manual entry are one control, [ScanPanel](src/ApexPost.Branch/Controls/ScanPanel.xaml), bound to a [ScanSession](src/ApexPost.Branch/ViewModels/ScanSession.cs) that each screen's ViewModel owns. The session hands every tracking number it reads (camera or typed) to the screen, which answers `AcceptAsync` or `RejectAsync`: a green or red flash on the frame and the status line, and a vibration on Android. While a label stays in front of the camera it is reported again and again; the session handles the same value once in any 3 seconds.

### UC3: dispatch bag

Opened from the dashboard's **Dispatch bag** quick action (route `dispatch-bag`). Staff scan parcel after parcel without leaving the page. Each tracking number goes through the bag rules (decision D7, chosen by the owner):

| Case | Result |
|---|---|
| The bag already holds the limit from Settings (default 20) | Refused: "The bag is full (20 parcels). Close it before adding …"; no API call |
| Already in this bag | Refused: "… is already in this bag."; no API call |
| `GET /api/v2/shipments/{trackingNumber}` answers 404 | Refused: "… is not a known shipment. It was not added." |
| Any other refusal (network, 401, …) | Not added; the reason is shown (a 401 ends the session as everywhere) |
| Known shipment | Added: "Added … (to city). 7 of 20." |

The list is a grouped CollectionView ([DispatchBagPage](src/ApexPost.Branch/Views/DispatchBagPage.xaml)), one group per destination city in alphabetical order, each item with its weight, scan time and status badge, and an EmptyView. The live counter ("7 / 20") and a progress bar take their colour from `BagFillToColorConverter`. **Close bag** passes the `DispatchBag` object to [BagSummaryPage](src/ApexPost.Branch/Views/BagSummaryPage.xaml) by route (§5): the bag's ID, opened and closed times and staff ID, count and total weight, the number of duplicate scans rejected (`DispatchBag.DuplicatesRejected`), the count by city and the parcels. "Start a new bag" goes back (`..`) to the bag page, which already holds a new, empty bag; "Done" goes back two pages (`../..`) to the dashboard.

### UC2: counter intake

From the details page's **Receive at counter** (route `intake?trackingNumber=...`), [IntakePage](src/ApexPost.Branch/Views/IntakePage.xaml):

- **Photo.** Android: `MediaPicker.CapturePhotoAsync` after asking for camera access. Windows (D8): `MediaPicker.PickPhotosAsync`, an image file. The photo is copied to `intake-photos/` under `FileSystem.AppDataDirectory` as `{trackingNumber}-{date-time}`. Retake replaces it (the old file is deleted); Remove deletes it; leaving the page without saving deletes it. The size limit and compression passed to MediaPicker (1600 px, quality 80) are **placeholders until the owner's D2 measurements**.
- **Condition** (Good, Damaged, Wet, Opened: RadioButtons, two-way through `RadioButtonGroup.SelectedValue`) and optional **notes** (an `Editor` with `CharacterLimitBehavior`, 200 characters).
- **Mark received here** (Android): asks for location access, then one `Geolocation.GetLocationAsync` with a timeout, and shows the coordinates (`CoordinatesConverter`, "18.5204° N, 73.8567° E"), the accuracy (`±{0:F0} m`) and the time of the fix, or that no fix came in time. Before a photo is taken, the photo area shows the placeholder image (`PhotoPathToImageConverter`). The accuracy (Medium) and timeout (10 s) are **placeholders until the owner's D3 measurements**. Windows (D8): the button is not shown; "Location is not available on this device. The intake can be saved without a location."
- **Save** writes an [IntakeRecord](src/ApexPost.Branch/Data/IntakeRecord.cs) to [IntakeStore](src/ApexPost.Branch/Data/IntakeStore.cs) (a JSON file in the app's data folder; no database package is allowed) and goes back to the details page, whose Overview now shows a **Received at counter** card: time, staff and condition, notes, location (or "No location recorded") and the photo.

**Permissions (D4).** Camera (photo) and location are asked for when the button is pressed. Refused: a message with **Open settings**; the intake can still be saved without a photo or location. Declared in the Android manifest: `ACCESS_COARSE_LOCATION`, `ACCESS_FINE_LOCATION`, `uses-feature gps required="false"`, and a `queries` entry for the camera app (`IMAGE_CAPTURE`); `location` in the Windows package manifest.

### UC6: nearest branch

From the dashboard's **Nearest branch** (route `branch-finder`), [BranchFinderPage](src/ApexPost.Branch/Views/BranchFinderPage.xaml). The 10 branches are fictional ApexPost branches in the cities the shipments use, in [Resources/Raw/branches.json](src/ApexPost.Branch/Resources/Raw/branches.json) (name, city, address, phone, opening hours, latitude, longitude), read from the app package once by [BranchCatalog](src/ApexPost.Branch/Data/BranchCatalog.cs).

- **Android:** location access is asked for when the page opens, then one fix (`LocationFix`, the same D3 placeholders as the intake); the branches are sorted by `Location.CalculateDistance(fix, branch, Kilometers)`, and `DistanceConverter` shows each distance. Refused or no fix in time: the message, Open settings (when refused), and the city choice below.
- **Windows (D8):** "Location is not available on this device. Choose your city…"; a Picker of the branches' cities. The reference point is the centre of the chosen city's branches.
- **Tap a branch** (a `TapGestureRecognizer` whose command is bound to the page's ViewModel): `branch-details?branchId=BR-MUM-01`. Only the ID is passed, and the details page reads the branch from the catalog (D6, the opposite case to the dispatch bag). Back keeps the list as it was, without a new fix.

### UC5: CSV bulk import

From the dashboard's **Import CSV** (route `csv-import`), [CsvImportPage](src/ApexPost.Branch/Views/CsvImportPage.xaml) with [CsvImportViewModel](src/ApexPost.Branch/ViewModels/CsvImportViewModel.cs):

1. **Choose CSV file:** `FilePicker.PickAsync` with a file type per platform: `text/csv`, `text/comma-separated-values` and `application/csv` on Android; `.csv` on Windows.
2. **Parse** ([Csv](src/ApexPost.Branch/Data/Csv.cs), quoted fields allowed). The header must be `TrackingNumber,RecipientName,RecipientPhone,RecipientAddress,RecipientCity,WeightKg`.
3. **Device checks**, each with its reason: the number of fields, the tracking-number format, a tracking number repeated in the file ("Duplicate of line N"), an empty recipient field, a weight that is not a number (a comma is refused, so `1,5` is never read as 15). The phone format, the weight range and an existing tracking number are left to the API, whose answer appears on the row.
4. **Preview:** a grouped CollectionView, "Ready to import (n)" and "Invalid, not imported (n)", with an EmptyView before a file is chosen.
5. **Import ready rows:** one `POST /api/v2/shipments` per row, in file order, with a progress bar, "Importing APX-…" and the count through StringFormat ("16 of 500 processed", a MultiBinding on `ProcessedCount` and `ImportTotal`); each row then shows "Created (201)" or "Refused (400): …" / "Refused (409): …" in the colour from `RowStateToColorConverter`. **Cancel import** is the command the Toolkit generates for a cancellable `[RelayCommand]` (`IncludeCancelCommand`, `ImportCancelCommand`): the import stops before the next row, and the rest are marked "Not sent". A 401 ends the session.

The D5 rules, accepted by the owner as the **starting position** (the owner's reasoning in DECISIONS.md D5 is still to be written), checked against [CsvImportViewModel](src/ApexPost.Branch/ViewModels/CsvImportViewModel.cs):

| Rule | Where in the code | Checked on Windows |
|---|---|---|
| Invalid rows are listed and not sent | `Check` marks them `Invalid`; `ImportAsync` sends only `Ready` rows | Yes: `samples/shipments.csv`, 5 invalid rows, none in the API log |
| The import carries on past a row the API refuses | The `catch` marks the row `Refused` and the loop continues; only a 401 (session ended) or Cancel stops it | Yes: the 400s and the 409 sit between created rows in the sample; 500-row file: 516 refused across two runs, the import kept going |
| A duplicate in the file is invalid from its second line | `firstLine` keeps the line of the first **valid** occurrence; a later one is "Duplicate of line N" (if the first occurrence was itself invalid, the next one can be ready) | Yes: sample line 13 repeats line 2 ("Duplicate of line 2") |
| At most 500 rows per file | `MaximumRows = 500`; a longer file is refused as a whole in the preview, not cut short | 500 rows: yes (imported). A file of 501 rows: refused as a whole, on Windows and on the Samsung M35 |

[samples/shipments.csv](samples/shipments.csv) has 13 rows: 5 valid, 2 the API refuses with 400 (phone format, weight 120 kg), 1 that already exists (`APX-90000010`, 409), and 5 invalid on the device, each for a different reason.

### UC7: end-of-day report

From the dashboard's **End-of-day report** (route `day-report`), [DayReportPage](src/ApexPost.Branch/Views/DayReportPage.xaml): today's intake records from the device, a summary first ("3 parcel(s) received · 2 with a photo · 1 with a location" and the count for each condition), then the list. **Export CSV** writes `Time, TrackingNumber, Condition, Latitude, Longitude, AccuracyMetres, Photo, StaffId, Notes` and saves it with the Toolkit's `FileSaver` (registered in the service container as `IFileSaver` and injected): staff choose where (Windows: Save As; Android: the system file dialog), and the page shows the saved path or why it was not saved.

**Handler customisation (Part F).** The `Editor` is new this week (the notes); [HandlerCustomizations](src/ApexPost.Branch/HandlerCustomizations.cs) gives it the Entry fields' look: on Android the rounded box instead of the underline and text starting at the top; on Windows rounder corners and the navy selection.

## 10. Running on an Android phone

A phone cannot reach the PC's `localhost`, and the emulator alias `10.0.2.2` used in Weeks 7–8 works only on the emulator. The app now reaches the API through **`adb reverse`**, which forwards a port on the device to the same port on the PC over the USB cable (or to the emulator):

```powershell
adb reverse tcp:5280 tcp:5280
```

[ApiEndpoints.cs](src/ApexPost.Branch/ApiEndpoints.cs) gives Android `http://127.0.0.1:5280/`, and [network_security_config.xml](src/ApexPost.Branch/Platforms/Android/Resources/xml/network_security_config.xml) allows plain HTTP for `127.0.0.1` only. The API is started over HTTP only, in Development, exactly as in Weeks 7–8 (README). No API file and no network setting on the PC change. The steps are in the README, "Run on an Android phone".

**Physical-device status (2026-12-27): connected; most checks below are done (results in §12). Still open: the last row of §12.** The branch was cloned on the owner's laptop, and the Samsung Galaxy M35 (SM-M356B, Android 17) is connected to it by USB. The app is installed and signs in through `adb reverse`; the results are in §12. Fast Deployment failed on this phone (`XA0129`), so the app was built with `-p:EmbedAssembliesIntoApk=true`; the project file is unchanged.

**Status on 2026-12-26 (development VM): Blocked – Remote browser-based VM cannot directly reach the Samsung Galaxy M35 over USB or the local Wi-Fi network.** The development machine is a VMware VM reached through a browser (address `172.30.194.194`, gateway `172.30.100.254`). On 2026-12-26 the phone was plugged into the owner's laptop: no Samsung USB device (vendor `04E8`) reached the VM and `adb devices` stayed empty. Wireless debugging was then tried: the phone is at `192.168.1.8` on the home Wi-Fi, a TCP test from the VM to its pairing port failed, and two `adb pair` attempts ended in "protocol fault". No Android device test was run that day.

The Android-only checks and the evidence each needs (results so far are in §12):

| Android-only check | Evidence still needed |
|---|---|
| Install over USB, `adb reverse tcp:5280 tcp:5280`, sign in against the API at `http://127.0.0.1:5280/` | API log lines from the phone's requests |
| The Windows tests 1–7 on the phone (dashboard, list, filters, paging, find, details, create/edit/delete, sign out) | API log lines; phone screenshots |
| Scan action and scanner page manual entry on the phone | Phone screenshot |
| Light, Dark and System themes; System following the phone's dark mode while the app is open | Phone screenshots of Settings (3) |
| Theme and bag limit remembered after closing and reopening the app | Phone screenshot after restart |
| The `{OnPlatform}` / `{OnIdiom}` phone layouts (one-column form, round "+" button, Picker dialog title) | Phone screenshots |
| UC1 with the camera: scan a UC4 label (QR and Code 128) shown on the laptop (a printed label is **blocked**: the owner has no printer); existing shipment → details; unknown → "Create shipment"; torch; green and red flash with vibration | Phone screenshots (light and dark) |
| Camera permission: allowed; refused once (Try again, Open settings); refused permanently (Open settings) | Phone screenshots (D4) |
| UC4 label page on the phone (shadowed sheet) | Phone screenshots (light and dark) |
| The intake's GPS coordinates through `CoordinatesConverter` (needs a real fix) | Phone screenshot |
| D1 measurements: decode time of the same label, 3 attempts, screen and paper | Owner's measurements for DECISIONS.md |
| UC3 with the camera: continuous scanning, a rejected duplicate (flash and vibration), the summary | Phone screenshots (light and dark); 3 scans in the recording |
| UC2 with the camera and GPS: photo, retake, remove; "Mark received here" (coordinates, accuracy, time); location refused once and permanently | Phone screenshots; D2 photo sizes and D3 fix times and accuracy for DECISIONS.md |
| The handwritten parcel label received through UC2 with photo and GPS | Owner's personal evidence |
| UC6 with GPS: list sorted from the phone's location; location refused | Phone screenshots |
| UC5 on the phone: FilePicker filter, preview, import in progress, result with the API's errors | Phone screenshots |
| UC7 on the phone: summary and the file saved with FileSaver | Phone screenshots |
| Each permission denied with the Open settings message (camera, location) | Phone screenshots |
| The 60–90 second recording. The trainer's personal code is **not tested**: the owner has not received a code | Owner's personal evidence |

## 11. API gaps

The API is not changed (a rule of the assignment). What the device use cases need and the API does not offer stays on the device:

| Need | What the API lacks | What the app does |
|---|---|---|
| Dispatch bags (UC3) | No bag resource: nothing to create, close or list a bag | The bag is a `DispatchBag` object in memory, passed to its summary by route; it is not kept after the app closes. Each parcel is still checked with `GET /api/v2/shipments/{trackingNumber}` |
| Counter intake records (UC2) | No intake resource (who received it, condition, notes, location) | Kept on the device in `intake-records.json` under the app's data folder (`IntakeStore`) |
| Intake photos (UC2) | No photo upload | Kept on the device in `intake-photos/` under the app's data folder |
| Received at the counter | No way to record a counter receipt as a scan or status (the status endpoint is for couriers only) | The intake record shows on the details page; the shipment's status in the API is unchanged |
| Branches (UC6) | No branch resource | 10 fictional branches in `Resources/Raw/branches.json`, read from the app package |
| End-of-day report (UC7) | No intake data to report on (see above) | Built on the device from the intake records and saved as a CSV file with FileSaver |
| Bulk create (UC5) | No batch endpoint | One `POST /api/v2/shipments` per valid row, in file order |

## 12. Verification log

| Date | What | Result |
|---|---|---|
| 2026-12-26 | Baseline before any Week 9 change: `dotnet build` of both targets | 0 warnings, 0 errors |
| 2026-12-26 | After the Toolkit migration of `ViewModelBase` and `SignInViewModel`: both targets | 0 warnings, 0 errors |
| 2026-12-26 | Windows app against the live API: a sign-in with a wrong password | `POST /api/v2/auth/token` 401; the app showed the error (API log, 12:14:56) |
| 2026-12-26 | After the full migration, compiled bindings (XC0022/XC0025 as errors) and Shell routes: both targets | 0 warnings, 0 errors |
| 2026-12-26 | After the theme system, Settings, scanner page, Scan action and the phone connection: both targets | 0 warnings, 0 errors |
| 2026-12-26 13:15 | Combined M1 runtime test on Windows, test 1: Admin sign-in and dashboard | Sign-in passed (`POST /api/v2/auth/token` 200); the Shell, the flyout header and the bottom bar with Scan appeared. **Defect found:** the dashboard counts stayed at "–" and no `GET /api/v2/shipments` was sent |
| 2026-12-26 | Cause and fix | CommunityToolkit.Maui behaviors do not take their page's BindingContext, so the `EventToCommandBehavior` command bindings were empty and `LoadCommand` never ran (the same affected Shipments, Details, Edit and the list's `SelectionChanged`). Each of those pages is now named `ThisPage`, and each behavior binds `BindingContext="{Binding BindingContext, Source={x:Reference ThisPage}, x:DataType=ContentPage}"`, the Toolkit's documented pattern. Rebuilt: 0 warnings, 0 errors on both targets |
| 2026-12-26 13:18 | Retest 1 on Windows | **Passed.** `POST /api/v2/auth/token` 200, then four `GET /api/v2/shipments` 200; the cards showed 28 / 5 / 6 / 0 (all, in transit, delivered, failed) |
| 2026-12-26 20:14 | Session expiry (observed, not planned) | The token from 13:18 had passed its 60-minute lifetime: `GET /api/v2/shipments` 401, and the app returned to the sign-in page. Signed in again: `POST /api/v2/auth/token` 200, dashboard 28 / 5 / 6 / 0 |
| 2026-12-26 20:18 | Test 2a: Shipments from the bottom bar | **Passed.** `GET /api/v2/shipments` 200; "28 shipment(s)", "Page 1 of 3", 10 rows, Previous disabled |
| 2026-12-26 20:19 | Test 2b: In transit chip | **Passed.** GET 200; "5 shipment(s)", "Page 1 of 1", all 5 rows In transit |
| 2026-12-26 20:19 | Test 2c: All chip, city Mumbai, Filter | **Passed.** Two GETs 200; "4 shipment(s)", all 4 rows in Mumbai |
| 2026-12-26 20:19 | Test 2d: Clear, Next, Previous | **Passed.** Three GETs 200; "Page 1 of 3", then "Page 2 of 3" (APX-90000010 to 019), then "Page 1 of 3" |
| 2026-12-26 20:19 | Test 2e: Find APX-90000010 | **Passed.** `GET /api/v2/shipments/APX-90000010` 200 (find), then the details page's GET and `/scans` 200; details opened with the right recipient, city and latest scan |
| 2026-12-26 20:20 | Test 2f: Find APX-99999999 | **Passed.** GET 404; "Shipment not found." on the list |
| 2026-12-26 20:20 | Test 3: details from a list tap, scan history, Back | **Passed.** A list tap (`SelectionChanged` behavior) opened APX-90000002 (GET and `/scans` 200; the empty scan history shows its message). APX-90000010 lists 3 scans. Back returns to the list, which reloads (GET 200). Observation: a scan without a note shows a trailing "·" after the courier (Weeks 7–8 layout, unchanged) |
| 2026-12-26 20:21 | Test 5: create (run before Test 4, so the edit and delete use a new shipment, not seeded data) | **Passed.** Save disabled until the required fields are filled. Weight 100: `POST` 400, "The weight must be between 0.1 and 70 kg." under the field. Tracking number APX-90000010: `POST` 409, "Shipment APX-90000010 already exists." (the API also logs the database's duplicate-key error). APX-99990001: `POST` 201, back to the list, "29 shipment(s)" |
| 2026-12-26 20:22 | Test 4: edit, then a status change | **Passed.** The form loaded APX-99990001 (GET 200; tracking-number box hidden). City changed: `PUT` 200, back to details showing "To Mumbai". Status changed to Picked up: `PUT` 200, then `PATCH …/status` 403; the page showed "The details were saved. The status was not changed: You don't have permission." |
| 2026-12-26 20:23 | Test 6: delete | **Passed.** Confirmation dialog, then `DELETE /api/v2/shipments/APX-99990001` 204; back to the list (`../..`), "28 shipment(s)" |
| 2026-12-26 20:23 | Scan action and scanner page | **Passed.** The bottom bar's Scan opened the scanner page; "Use this number" stays disabled while the box is empty. " apx-90000013 " was trimmed and upper-cased, returned to the list and found: GET 200, details opened. APX-99999999: GET 404, "Shipment not found." on the list. Cancel returned to the list with no find request |
| 2026-12-26 20:24 | Themes | **Passed.** Dark and Light applied to every page, the flyout and the bottom bar. System followed Windows (light); with System selected, switching the Windows app theme to dark changed the running app to dark within seconds, and back again. Observation: in Dark the window's title-bar strip stays light while signed in (WinUI title bar, not themed by `UserAppTheme`) |
| 2026-12-26 20:24 | Bag limit | Stepper `+` three times: "23 parcels per bag" (the two-way `int` binding to the Stepper works) |
| 2026-12-26 20:25 | Test 7: sign out | **Passed.** Sign-in page with "You have signed out.", empty fields, Sign in disabled; no API call (sign out is local) |
| 2026-12-26 20:26 | Restart persistence | Theme: **passed**, the restarted app opened in Dark on the sign-in page. Bag limit: the Preferences file holds `{"theme":"Dark","bagLimit":"23"}`; the Settings screen after a restart is still to be checked (needs a sign-in) |
| 2026-12-26 | Physical Android device (Samsung Galaxy M35) | **Blocked – Remote browser-based VM cannot directly reach the Samsung Galaxy M35 over USB or the local Wi-Fi network.** USB: no Samsung device reached the VM, `adb devices` empty. Wi-Fi: the VM (`172.30.194.194`) cannot open a TCP connection to the phone (`192.168.1.8`); two `adb pair` attempts failed with "protocol fault". Not tested, not passed; the remaining Android checks are listed in §10 |
| 2026-12-26 20:37 | Bag limit after the restart | **Passed.** Signed in again (`POST /api/v2/auth/token` 200, dashboard GETs 200); Settings showed "23 parcels per bag". The test values were then set back (bag limit 20, theme System) |
| 2026-12-26 21:03 | M1 evidence capture: scanner opened from the Dashboard, unknown number | **Defect found.** The list stayed empty (no summary, "Page 1 of 1"); the API log showed only the 404 lookup, no list request. Cause: back from the scanner, `ShipmentsViewModel.LoadAsync` ran the lookup *instead of* loading the list, which was only correct when the list had been loaded before (Test 2 and the scanner tests had started from a loaded list). Fix: load the list, then look the scanned value up. Rebuilt: 0 warnings, 0 errors on both targets |
| 2026-12-26 21:16 | Retest of the fix, and UC1 on Windows | **Passed.** Dashboard → Scan: "Camera scanning is not available on this device…" (D8). "Use this number" disabled for `apx-9999`, enabled for `apx-99999998`. Back on the list: `GET /api/v2/shipments` 200, then `GET …/APX-99999998` 404; "28 shipment(s)" still shown, and the "Shipment not found / Create shipment" dialog. Create shipment: the form opened on top of the list with APX-99999998 filled in. Save: `POST` 201, then the details page (GET and `/scans` 200) replaced the form |
| 2026-12-26 21:21 | UC1 clean-up | Edit → Delete: `DELETE …/APX-99999998` 204; the app landed on the list with no Back button, confirming the form had been replaced (`../shipment-details`) |
| 2026-12-26 21:20 | UC4 first test on Windows | **Defect found (1).** Label did not appear and the overview lost its values: the content host's default was a local `Content` value, which a DataTrigger cannot override. Fix: one DataTrigger per section (`IsOverviewSelected`, `IsScansSelected`, `IsLabelSelected`). **Defect found (2)**, after that fix: a real click on Label crashed the app with no managed exception. Narrowed down by removing parts: without the barcode controls the label opened; with the QR control alone it opened; the crash is ZXing's `BarcodeGeneratorView` drawing Code 128 on Windows (details in §2). Fix: both codes drawn as PNG images at a fixed size (`LabelImages`) |
| 2026-12-26 21:25 | Automated Admin sign-in for testing | With the owner's permission, the test script reads only `DemoData:StaffPassword` from this VM's user-secrets and types it into the sign-in page; the password is never printed or stored. `POST /api/v2/auth/token` 200; dashboard 28 / 5 / 6 / 0 |
| 2026-12-26 22:20 | UC4 retest on Windows | **Passed.** APX-90000010's Label opens; Overview, Scan history and Label switch in every direction. Screenshots decoded with ZXing.Net (a scratch program outside the repository): light QR `APX-90000010`, light Code 128 `APX-90000010`, dark QR `APX-90000010`, dark Code 128 `APX-90000010`. The sheet stays white with black print in Dark |
| 2026-12-26 22:24 | UC1 evidence | Scanner fallback (light, dark), the "Create shipment" offer and the pre-filled form captured; Cancel on the pre-filled form returned to the list without a request |
| 2026-12-26 22:33 | UC3 dispatch bag on Windows (bag limit set to 3 in Settings for the test) | **Passed.** APX-90000010 added (GET 200, "1 / 3"); apx-90000003 added (normalised, GET 200); APX-90000010 again refused as a duplicate with no API call; APX-99999999 refused after GET 404; APX-90000007 added ("3 / 3", counter red); APX-90000001 refused, bag full, no API call. Groups "To Mumbai (2)" and "To Pune (1)". Close bag: summary "3 of 3 parcels", "8.10 kg in total", Mumbai 2, Pune 1, the three parcels, opened and closed times and staff ID. "Start a new bag": a new empty bag (new ID, "0 / 3"); Back to the dashboard. A second bag: "Done" (`../..`) went to the dashboard. The bag limit was set back to 20 |
| 2026-12-26 22:34 | Find scanner after the scan panel refactor | **Passed.** Scan → APX-90000013 → details opened (GET, GET, `/scans` 200) |
| 2026-12-26 22:42 | UC2 counter intake on Windows | **Passed.** The intake page shows "Choose photo file" and "Location is not available on this device…" with no "Mark received here" (D8). A photo file chosen in the Windows Open dialog was copied to `intake-photos/`; Remove deleted the copy. A test image was chosen, condition Damaged, notes entered; Save wrote the record to `intake-records.json` (condition, notes, photo path, no location) and the details page showed "Received at counter", "12/26/2026 10:42 PM by demo-staff-04 · Damaged", the notes and the photo. A second intake with a photo, then Cancel: the unsaved photo was deleted, the saved one kept. During the first attempt the test script chose a different image in the dialog by mistake; only a copy in the app's data folder was made, and Remove deleted it |
| 2026-12-26 22:50 | UC6 nearest branch on Windows | **Passed.** "Location is not available on this device. Choose your city…" and the branches listed without distances. Pune chosen: "Sorted by distance from Pune."; Pune Hinjewadi and Shivajinagar 6.6 km, Mumbai Fort 109 km, Mumbai Andheri East 115 km, Hyderabad 509 km, … Lucknow last. Tapping Mumbai Fort opened BR-MUM-01 with address, phone, opening hours and coordinates. **Defect found:** back on the finder, the status went back to "Choose your city…" while the list stayed sorted from Pune (the page reloaded on Appearing). Fix: the finder loads only on its first appearance. Retested 22:55: after Back, "Sorted by distance from Pune." |
| 2026-12-26 22:56 | UC7 end-of-day report on Windows | **Passed.** Summary "1 parcel(s) received · 1 with a photo · 0 with a location", Good 0, Damaged 1, Wet 0, Opened 0, and the APX-90000010 line. Export CSV opened Save As (FileSaver); the page showed "Saved 1 record(s) to …\uc7-report.csv"; the file has the header and the row, with the notes (which contain a comma) quoted |
| 2026-12-26 22:57 | UC5 CSV import on Windows with samples/shipments.csv | **Passed.** Preview "13 row(s): 8 ready, 5 invalid", each invalid row with its reason; the quoted address with a comma parsed. Import: APX-95000001, 02, 03, 04 and 07 `POST` 201 "Created (201)"; APX-95000005 400 "The recipient phone must be in E.164 format…"; APX-95000006 400 "The weight must be between 0.1 and 70 kg."; APX-90000010 409 "Shipment APX-90000010 already exists."; "Done: 5 created, 3 refused by the API, 0 not sent, of 8." |
| 2026-12-26 22:58 | UC5 Cancel on Windows | **Passed.** A scratch file of 500 rows that the API refuses (phone `12345`, so nothing is stored): Import, then Cancel import after about 0.7 s: "Done: 0 created, 432 refused by the API, 68 not sent, of 500." |
| 2026-12-26 22:59 | Clean-up | The five shipments created by the import were deleted through the app (`DELETE` 204 each); the list is back to "28 shipment(s)" |
| 2026-12-26 23:00 | Dark theme on the new pages | Dispatch bag, branch finder, end-of-day report and intake captured in Dark: readable, theme colours applied; the theme set back to System |
| 2026-12-27 00:10 | Five gap fixes approved by the owner (code) | The `label` route (`LabelPage`, `LabelViewModel`; the details page's Label button navigates to it; `ShipmentLabelView` removed); `TrackingNumberBehavior` refuses characters that cannot form `APX-` and eight digits and limits the field to 12 characters; import progress through a StringFormat MultiBinding; `CoordinatesConverter`; the photo placeholder in `PhotoPathToImageConverter`; `DispatchBag.DuplicatesRejected` on the summary. Scanner reuse for `purpose=intake` and `purpose=bag` not implemented (§5). Both targets: 0 warnings, 0 errors |
| 2026-12-27 00:20 | Gap fixes tested on Windows | **Passed.** Label: details → Label opened the `Label` page by route (`GET …/APX-90000010` 200); QR and Code 128 decoded as `APX-90000010`, light and dark. Behavior: `apx-9` → `APX-9`; `apx-9x`, `B` and `APX 9` refused (the field kept `APX-9` / `APX-90000010`); `APX-90000010` accepted; a 13th character refused; `APX-9000` shown in the error colour. Import: "337 of 500 processed" during the run, "500 of 500 processed" at the end; a new file hid the count; Cancel: "16 of 500 processed", 484 not sent. Coordinates: branch details "18.9322° N, 72.8347° E". Placeholder: the intake page shows it before a photo. Duplicates: APX-90000010 scanned three times and APX-90000003 once: "2 of 20 parcels", "2 duplicate scan(s) rejected" |
| 2026-12-27 00:25 | Regression on Windows | Dashboard 28 / 5 / 6 / 0; UC1 unknown number → "Create shipment" offer with the list loaded; UC6 finder and details; UC3 bag and summary; UC2 intake page; UC5 import; UC7 report opens (0 intakes on 27 December: the only test intake was on the 26th). No 5xx in the API log |
| 2026-12-27 00:30 | Full test suite and clean build | `dotnet test ApexPost.slnx`: 1831 passed, 0 failed. Non-incremental build of both targets: 0 warnings, 0 errors |
| 2026-12-27 | D5 rules checked against the code (docs only) | The four rules the owner accepted as the starting position match `CsvImportViewModel` (§9, UC5). Tested on Windows: invalid rows not sent, carrying on past 400/409, a duplicate line in the file, 500 rows. **Not tested:** a file over 500 rows |
| 2026-12-27 14:25 | Samsung Galaxy M35 (Android 17): app installed over USB, sign-in as `demo-staff-04`, dashboard | **Passed.** Dashboard 26 / 5 / 6 / 0 on a fresh demo database; shipments read through `http://127.0.0.1:5280/` (API log) |
| 2026-12-27 14:42 | UC3 on the Samsung M35, **manual entry**, limit 20, Light theme, driven over ADB; each result read from the screen | **Passed.** APX-90000001: "Added APX-90000001 (to Pune). 1 of 20." (`GET` 200). Again: "APX-90000001 is already in this bag.", the counter stays 1 / 20, no API call. APX-99999999: "… is not a known shipment. It was not added." (`GET` 404). Vibration in the phone's log: 95 ms accepted, 413 ms and 411 ms refused. Close bag: "1 of 20 parcels", "1.20 kg in total", "1 duplicate scan(s) rejected". **Not tested here:** camera scanning and the colour flash |
| 2026-12-27 14:50–14:52 | UC3 on the Samsung M35 **with the camera**: UC4 labels shown on the laptop screen, limit 20, Light theme | **Passed.** QR code of APX-90000001 and of APX-90000002 added; the Code 128 barcode of APX-90000003, shown without its QR code, added ("3 of 20"). Known parcels: `GET` 200 each. A label scanned again: "APX-90000002 is already in this bag." Green flash on accepted and red flash on the duplicate, both captured; vibration about 90 ms accepted, about 415 ms refused. Summary: "3 of 20 parcels", "5.50 kg in total", "9 duplicate scan(s) rejected". **Observation:** a label left in view is read again every 3 seconds or so (the `ScanSession` repeat window) and each read counts as a duplicate, so the count can be higher than the number of deliberate rescans. **Not tested:** a printed label, the Dark theme, an unknown shipment by camera |
| 2026-12-27 14:54 | UC1 on the Samsung M35 with the camera: the QR code of APX-90000002 shown on the laptop screen, Light theme | **Passed (shipment found).** Scan action → scanner → the label read → the details of APX-90000002 opened by route (`GET …/APX-90000002` 200, `…/scans` 200). **Not tested:** an unknown shipment, the barcode on this screen, a printed label, the torch, the Dark theme |
| 2026-12-27 14:55 | UC1 on the Samsung M35, unknown shipment by manual entry on the scanner, Light theme | **Passed.** APX-99999999 (`GET` 404): "There is no shipment APX-99999999 yet. Create it now?"; Create shipment opened the form with the tracking number pre-filled and Save disabled; Cancel returned to the list. Nothing was saved: 26 shipments in the database before and after, no `POST` |
| 2026-12-27 14:56 | Shipments list on the Samsung M35 in **landscape** | **Failed (layout).** The phone turned to landscape during the test: the list shows no shipment rows, and the paging buttons cover the status chips and the "26 shipment(s)" line. The data had loaded (`GET` 200). In portrait the list is correct. Fixed later the same day (15:23 below) |
| 2026-12-27 15:06 | Dark theme on the Samsung M35, portrait: Settings, dispatch bag (empty), scanner, label | **Passed, with two appearance problems.** Theme colours applied on all four pages and the text is readable; the label sheet stays white with both codes. A new bag took the limit just set in Settings ("0 / 17"). **Problems (fixed later the same day, 15:25 below):** the bag limit's − and + buttons stay light grey when the theme is changed to Dark while the app is open (after a restart they are dark), and "Torch on" is pale blue on white, which is hard to read. The bottom bar cuts "Dashboard" and "Shipments" short in portrait, in both themes |
| 2026-12-27 15:07 | UC7 end-of-day report on the Samsung M35, Dark theme, no intakes on the device | **Passed (empty report only).** "Counter intakes on Sunday, 27 December 2026", "0 parcel(s) received · 0 with a photo · 0 with a location", Good, Damaged, Wet and Opened all 0, "No parcels have been received at the counter today.", Export CSV disabled. **Not tested:** a report with intakes, and the export with FileSaver (both need a UC2 intake) |
| 2026-12-27 15:08 | Settings kept after a restart, on the Samsung M35 | **Passed.** Theme set to Dark and bag limit to 17; the app was force-stopped (process gone) and reopened. The sign-in page opened in Dark, and after signing in Settings showed "Dark" and "17 parcels per bag". No crash in the phone's log. Both were then set back to Light and 20 |
| 2026-12-27 15:18 | Five layout fixes in the Branch app (see "Layout fixes after the first phone tests" in §7) | Client, Windows and Android built: 0 warnings, 0 errors. Installed on the Samsung M35 |
| 2026-12-27 15:23 | Fix 1 on the Samsung M35: Shipments in landscape, Light theme | **Passed.** Filters on the left, list on the right, about two rows in view. Scrolled the list; Next and Previous; the filter column scrolls to the status chips; "In transit" gave 5 shipments; a shipment opened and Back returned to the filtered list; turning the phone upright restored the stacked layout. Also opened while already in landscape, in Dark (15:38): correct |
| 2026-12-27 15:23–15:25 | Fixes 2 and 5 on the Samsung M35: bottom bar and quick actions, Light and Dark | **Passed.** "Dashboard" and "Shipments" shown in full. Quick actions are 44 units high in two columns; Dispatch bag, Nearest branch, Import CSV, End-of-day report and New shipment opened their pages (New shipment was cancelled; nothing saved) |
| 2026-12-27 15:25 | Fix 4 on the Samsung M35: bag limit − and + buttons, theme changed while the app is open | **Passed.** Light → Dark → Light → Dark in the same app process: both buttons changed colour each time. + gave 21 and − gave 20. At 1 the − button is disabled and its sign faded (15:37) |
| 2026-12-27 15:26 | Fix 3 on the Samsung M35: torch button in Dark | **Passed.** Navy text on white. The first tap lit the scene and the button read "Torch off"; the second put it back to "Torch on". Manual entry of APX-90000004 opened its details (`GET` 200) |
| 2026-12-27 15:29–15:32 | The same build on Windows | **Passed.** Quick actions in four columns; the − and + buttons follow a theme change at once; the Shipments page keeps its stacked layout in a normal window |
| 2026-12-27 15:36 | UC6 on the Samsung M35 with GPS, precise location allowed by the owner | **Passed.** "Nearest to your location (±100 m).", branches sorted by distance in km, and a tap opened the branch's details with its coordinates. **Not tested:** location refused, once or permanently |
| 2026-12-27 15:44 | UC6 on the Samsung M35 opened again for the screenshots, Light theme | **Passed.** "Nearest to your location (±11 m).", a distance beside each branch, and the first branch's details opened. **Distance values were redacted for privacy** in the saved screenshots, because they would give away the owner's location; the app itself shows them |
| 2026-12-27 | Full test suite after the fixes (1831 tests) | **1830 passed, 1 failed.** `DailySales_ShowsRetailAndServiceTotalsForManagersHomeBranch` expects a `d/d/2026` date and the laptop's culture (en-IN) writes `dd-MM-yyyy`; it failed the same way before the fixes. In a first run with the suites in parallel two more tests failed on a dropped SQL Server connection; those two passed when the API and Web suites were run again one after the other. The Branch app has no automated tests of its own; it was checked on the devices |
| 2026-12-27 15:56 | UC2 on the Samsung M35 with the camera and location, APX-90000004, Light theme | **Passed.** Photo of a handwritten parcel label, "Mark received here", Save. The record in `intake-records.json` has the tracking number, staff ID, time, condition Good, photo path, coordinates, accuracy (±100 m) and time of the fix; the photo is in `intake-photos/` (1600 x 1200, 130,005 bytes, no GPS data in the file). The details page shows the "Received at counter" card with the photo. **API:** the shipment and its scans are read again (`GET` 200, twice); nothing is written to the server, as designed (§11). In the database the shipment is identical before and after |
| 2026-12-27 15:58–16:00 | UC2 on the Samsung M35: remove, retake, condition and notes | **Passed, with one defect.** Remove deleted the photo's file; Retake deleted the earlier file and kept the new one. Condition Opened and a note were saved and shown on the details page as the latest intake; the first record was kept. Two records, two photos, no write request to the API, no crash. **Defect, not fixed:** the intake page shows the time of the location fix in UTC ("10:30:11 am" when the phone showed 16:00). The saved value is correct, because it includes the offset. Cause: `IntakePage.xaml` formats `Location.Timestamp` without converting it to local time. **Not tested:** location or camera refused, the Dark theme |
| 2026-12-27 16:05 | Correction of the location time on the intake page | `IntakePage.xaml` now formats `Location.Timestamp.LocalDateTime`; only the display changed, the saved timestamp keeps its offset. Client, Windows and Android built with 0 warnings and 0 errors. After the reinstall on the Samsung M35 the two saved intake records and their two photos were unchanged (same checksums) |
| 2026-12-27 16:10 | UC2 on the Samsung M35: the corrected location time, Light theme | **Passed.** "Mark received here" showed ±12 m and "4:10:42 pm"; the phone's clock showed 16:11 in India time directly after. The intake was cancelled and nothing was saved |
| 2026-12-27 16:12 | UC7 on the Samsung M35 with two intakes, and the export with FileSaver, Light theme | **Passed, with one defect.** "2 parcel(s) received · 2 with a photo · 2 with a location", Good 1, Damaged 0, Wet 0, Opened 1. Export CSV opened the Android file dialog; the page showed "Saved 2 record(s) to …/Download/apexpost-intake-2026-12-27.csv". The file has the 9 columns and 2 rows, and all values match the saved records. The file contains exact coordinates, so it is not in the repository. **Defect, not fixed:** `ExportAsync` asks for a UTF-8 marker (BOM), but `GetBytes` does not write one, so Excel may show non-English notes incorrectly |
| 2026-12-27 | Full test suite after the time correction (1831 tests) | **1828 passed, 3 failed.** `DailySales_ShowsRetailAndServiceTotalsForManagersHomeBranch` fails every time (the en-IN date format, as before). The other two, `CreateTransaction_InvalidMvcForm…` (Web) and `SignIn_AsOtherStaff…` (API), failed on a dropped SQL Server connection. The drops come and go: repeated runs of these suites failed in one or two tests each, not always the same ones. The affected test classes passed when run alone or in a smaller group (`StaffTokenTests` three times, 14 of 14; `LowStockReportsControllerTests` 10 of 10; `TransactionsControllerTests` with no failure) |
| 2026-12-27 16:23 | UC5 on the Samsung M35: preview of `samples/shipments.csv`, Light and Dark | **Passed, with one display defect.** The file was chosen with the Android file picker. "13 row(s): 8 ready, 5 invalid", each invalid row with its reason. This file was **not** imported, because it would add new shipments to the demo database. **Defect, not fixed:** in Dark, the word "Ready" is dark blue on the dark card and hard to read |
| 2026-12-27 16:24 | UC5 on the Samsung M35: refusals by the API | **Passed.** A scratch file with only the three rows the API refuses: APX-95000005 400 (phone format), APX-95000006 400 (weight), APX-90000010 409 (already exists). "Done: 0 created, 3 refused by the API, 0 not sent, of 3." **Not tested on Android:** a row that is created (201) |
| 2026-12-27 16:25 | UC5 on the Samsung M35: progress and Cancel | **Passed.** A scratch file of 500 rows that the API refuses. The progress bar and "30 of 500 processed" were shown; after Cancel import: "Done: 0 created, 50 refused by the API, 450 not sent, of 500." The database had 26 shipments before and after all UC5 checks |
| 2026-12-27 16:25–16:27 | UC7 and UC2 on the Samsung M35, Dark theme | **Passed, with one display defect.** The report shows the same two intakes and counts as in Light. On the intake page "Mark received here" showed ±100 m and the local time 4:26:57 pm; the intake was cancelled. **Defect, not fixed:** the condition options (Good, Damaged, Wet, Opened) stand on black boxes that do not match the card |
| 2026-12-27 16:32 | UC1 on the Samsung M35: camera refused once and permanently, Light theme | **Passed.** Refused once: "Camera access was refused…" with Try again and Open settings; Try again showed the Android prompt again. Refused permanently: "Camera access is turned off for ApexPost Branch…" with Open settings only, which opened the app's page in the system settings. Manual entry still opened APX-90000004 |
| 2026-12-27 16:33 | UC2 on the Samsung M35: camera and location refused once and permanently, Light theme | **Messages passed; "Open settings" failed.** All four messages were correct and Save intake stayed available. **Defect, not fixed:** the Open settings button is pushed off the right edge of the phone's screen and cannot be used, because the message and the button share one `HorizontalStackLayout` in `IntakePage.xaml` |
| 2026-12-27 16:34 | UC6 on the Samsung M35: location refused once and permanently, Light theme | **Messages and city choice passed; "Open settings" failed.** Both messages were correct and the city list opened. **Defect, not fixed:** the message is cut off and the Open settings button is outside the screen, for the same reason, in `BranchFinderPage.xaml` |
| 2026-12-27 16:40 | Four fixes in the Branch app (see "Fixes after the refusal and Dark theme tests" in §7) | Client, Windows, Android and the full solution built: 0 warnings, 0 errors. Reinstalled on the Samsung M35; the two saved intakes and their photos had the same checksums before and after |
| 2026-12-27 16:45–16:49 | Open settings on the Samsung M35, retested | **Passed.** Intake: camera and location, each refused once and permanently, Light; location refused permanently also in Dark. Nearest branch: refused once and permanently, Light; the refused-permanently page also shown in Dark. The button is inside the screen under the message, and in every Light case and in the Dark intake case a tap opened the app's page in the system settings |
| 2026-12-27 16:48 | Dark theme on the Samsung M35, retested | **Passed.** "Ready" is pale blue and readable. The condition options have the card's colour, and choosing Damaged selected it. The scanner's permanent refusal is readable too. The intake was cancelled |
| 2026-12-27 16:50 | UC7 export on the Samsung M35, retested | **Passed.** The file starts with `EF BB BF`; the rest is identical to the 16:12 export. **Not tested:** opening the file in Excel with a non-English note |
| 2026-12-27 | Full test suite after the four fixes (1831 tests) | **1827 passed, 4 failed.** `DailySales_ShowsRetailAndServiceTotalsForManagersHomeBranch` as before (en-IN date format). The other three failed on a dropped SQL Server connection: `SignIn_AsOtherStaff…(BranchManager)` (API), `SignIn_ExceedingConfiguredPerIpLimit…` and `LowStock_MissingThreshold…` (Web). Their test classes passed when run on their own (14 of 14, and 28 of 28). `SignIn_AsOtherStaff…` has now failed in three full API runs on this laptop and passed each time alone; the cause of the drops is not known |
| 2026-12-27 17:03–17:05 | UC2 on the Samsung M35 with the owner's own handwritten label (APX-90000004, Hyderabad, 2.00 kg, name, date, Week 9), Light theme | **Passed.** The photo was retaken twice first, because it showed the wrong label; Retake replaced the file each time. Location ±100 m at 5:04:27 pm (local time), condition Good, saved. The new record has the tracking number, staff ID, time, photo path, coordinates, accuracy and time of the fix; the photo is 1600 x 1200, 168,845 bytes, with no GPS data in the file. The details page shows the new intake. The two earlier records were unchanged. **API:** only `GET` 200 for the shipment and its scans; its database row is identical to before. No crash |
| 2026-12-27 16:58 and 17:12 | Demo shipment APX-90000002 deleted by accident on the Samsung M35, then restored | The shipment was deleted by hand in the app (`DELETE` 204), which left 25 shipments. With the owner's approval it was created again with the **New shipment** form and its original demo details (Meera Iyer, +919000000102, 7 Palm Grove Road, Adyar, Chennai, 0.50 kg): `POST` 201, then `GET` 200 for the shipment and its scans. The app's list and details page show it, and the total is 26 again. The other 25 shipments, the 53 scans and the three saved intakes were unchanged. **Its creation time differs from the original:** it is now 2026-12-27 11:42:29 UTC (17:12 in India), because it was restored; the other demo shipments keep their original creation time |
| 2026-12-27 18:04 | Theme "System" on the Samsung M35 | **Passed.** With System selected, turning the phone's dark mode on changed the open app to Dark, and turning it off changed it back, in the same app process. The phone's setting and the app's theme (Light) were then restored |
| 2026-12-27 18:09–18:18 | UC3 on the Samsung M35 in Dark, manual entry | **Passed.** Three parcels added, a duplicate refused, the summary shows "3 of 20 parcels" and "1 duplicate scan(s) rejected". With the limit set to 2 in Settings, the third parcel was refused: "The bag is full (2 parcels). Close it before adding APX-90000004.", with a red counter. The limit was set back to 20 |
| 2026-12-27 18:10–18:11 | UC1 and UC2 pages on the Samsung M35 in Dark | **Passed.** The details page with its counter intake; the "Create shipment" offer for APX-99999999 (typed) and the pre-filled form, cancelled |
| 2026-12-27 18:13–18:15 | UC5 on the Samsung M35 in Dark | **Passed.** The three refused rows show 400, 400 and 409. A file of 501 rows is refused as a whole: "The file has 501 rows; at most 500 can be imported at once." A file of 500 rows ran to the end: 0 created, 500 refused by the API |
| 2026-12-27 18:00–18:15 | UC5 edge cases, Windows and the Samsung M35 | **Passed, with one defect.** On Windows: a wrong header, an empty file, and a file with only the header (0 rows, import disabled). On both: a UTF-8 marker, quoted fields with commas, quotes and a line break, a lower-case tracking number, a repeated number, an empty weight and an extra field were handled as designed. **Defect, not fixed:** a quoted weight `"1,5"` is accepted as "Ready", because `NumberStyles.Number` reads the comma as a thousands separator; it would be sent as 15 kg. Observation: "Line N" counts records, so it is one lower after a field with a line break. These files were only previewed |
| 2026-12-27 18:16 | UC6 on the Samsung M35 in Dark | **Passed.** ±100 m; the nine distances in view were in ascending order. The values are covered in the screenshot for privacy |
| 2026-12-27 18:17 | UC7 on the Samsung M35 in Dark, three intakes | **Passed.** "3 parcel(s) received · 3 with a photo · 3 with a location"; the export saved 3 records and the file starts with `EF BB BF`. The exported copy was then deleted, because it holds an exact location |
| 2026-12-27 17:59 and 18:19 | Own behaviors on Windows and the Samsung M35 | **Passed.** Notes: 201 and 260 characters refused on Windows; 210 typed on the phone, 200 kept; the text is in the error colour near the limit. Tracking number on the phone: `apx-9x` became `APX-9`, and a 13th character was refused. Both intakes were cancelled |
| 2026-12-27 17:58–18:22 | Windows app after the four fixes | **Passed, except the label (next row).** Dashboard, find by manual entry, intake page without GPS, city choice in the branch finder, CSV preview with a readable "Ready" in Dark, empty report, bag (duplicate and unknown parcel refused) and summary. The CSV export was not repeated on Windows: there is no intake on this laptop's app |
| 2026-12-27 18:05–18:22 | UC4 label on Windows, opened again and again | **Failed, not fixed.** The first label of the session showed both codes; the next 22 openings showed "Something went wrong. Please try again." and no codes, although the API answered 200. Cause, from an exception trace and the package's code: `BarcodeGenerator.WriteToStreamAsync` (ZXing.Net.Maui 0.10.4, Windows) awaits the image encoder with `ConfigureAwait(false)` and then reads the `WriteableBitmap`, which only the UI thread may use. It works only when the encoder is ready at once. Android has its own code path and showed no such error |
| 2026-12-27 18:00–18:40 | All ten test projects repeated, project by project (1831 tests) | **1829 passed, 2 failed, both in Web (315 of 317).** The other nine projects passed in full. `DailySales_ShowsRetailAndServiceTotalsForManagersHomeBranch` fails every time: `DailySales.cshtml` writes `@row.BusinessDate` in the server's culture, which is `27-12-2026` on this laptop (en-IN), while the test expects slashes. `StatusChange_RequiresAntiforgeryToken` failed in the full run and passed when its class ran alone (98 of 98) |
| 2026-12-27 18:34 | Branch app rebuilt in full (`--no-incremental`), Windows and Android | 0 warnings, 0 errors on both |
| 2026-12-27 18:20 | Data after these checks | 26 shipments and 53 scans, unchanged (same checksums); the three intake records are unchanged, and there are still three photos; no crash in the phone's log |
| 2026-12-27 18:43 | Two defects corrected in the Branch app: the label codes and the comma in weights (§7, "Fixes after the final checks") | Windows and Android built: 0 warnings, 0 errors. Installed on the Samsung M35 as an update; the three intakes and their photos were kept |
| 2026-12-27 18:48–18:52 | UC4 label opened again and again, after the fix | **Passed.** Windows: 22 openings (14 of APX-90000004, 4 each of APX-90000001 and APX-90000010); Samsung M35: 8 openings. Every time, the QR code and the Code 128 barcode in the screenshot decoded as the tracking number |
| 2026-12-27 18:51–18:58 | Weights after the fix, Windows and the Samsung M35 | **Passed.** CSV preview: 1.5, 70, 0.1, .5, 0 and -1 are read as numbers; `"1,5"`, `"1,234.5"`, `abc`, an empty value, `1e2` and `5kg` are invalid, with the reason. Imported with weights 0, -1 and 70.1: each refused by the API (400, "between 0.1 and 70 kg"), nothing created. `samples/shipments.csv` still gives 8 ready and 5 invalid (Windows). New shipment form on Windows: `1,5` is not sent as a weight ("The WeightKg field is required."); `1.5` is accepted |
| 2026-12-27 18:53 | Domain, Application, Courier.Sync and API tests after the fix | Domain 286, Application 162 and Courier.Sync 215: all passed. **API: 374 passed, 1 failed** (`SignIn_AsAnAdministrator…`), in a run in parallel with the others; its class passed when run alone (14 of 14). The cause of that failure was not recorded. No automated test covers the Branch app |
| 2026-12-27 19:06–19:43 | D1–D3 measured by the owner on the Samsung M35, with a separate measuring app (not part of the repository) | **Measured**; the values are in [DECISIONS.md](DECISIONS.md). D1: the QR code on the label shown by the Windows app was decoded three times (0.38 to 0.46 s); on paper not measured (no printer). D2: the same photo at full size and at 1600 px / quality 80. D3: Medium and High, indoors and outdoors. MAUI returns the first position within 250 m (Medium) or 100 m (High); most positions came from the network provider, for both settings |
| 2026-12-27 20:03–20:04 | Location age check, **in the measuring app** (the same `LocationFix.cs`, with a 1 ms timeout) on the Samsung M35 | **Passed.** Timeout with an old position on the phone, twice: MAUI returned positions 505 s and 511 s old, and the check refused both. Chosen times: now and 29 s old accepted; 31 s old, 1 hour old, 1 hour in the future, 1970 and no time refused |
| 2026-12-27 20:10 | Branch app, "Mark received here" with airplane mode on and Wi-Fi off | **No timeout happened, so the timeout was not tested here.** Android's network location answered at once. **Defect found:** the page kept the time of the earlier position (fixed, §7) |
| 2026-12-27 20:14 | Additional D3 observation, Branch app: airplane mode on and Google Location Accuracy off, so only satellites could answer | 5.4 s, ±15 m |
| 2026-12-27 20:28 | Branch app, "Mark received here" twice at the same coordinates, after the fix | **Passed.** ±58 m at 8:28:05 pm, then ±86 m at 8:28:25 pm: the time and accuracy are updated |
| 2026-12-27 20:29 | **The full 10-second timeout in the Branch app**, "Mark received here", with a temporary silent location source on the phone | **Passed.** The app asked for 10.0 s and received nothing; an old network position (42 s at the start) was on the phone and was not shown. Message: "No current location within 10 seconds. Try again, or save without a location."; no coordinates; Save intake available. With normal location again: ±14 m with the current time. The intake was cancelled. **Not tested:** pressing Save without a location, to keep the three saved intakes |
| 2026-12-27 20:30 | The same timeout in Nearest branch | **Timeout passed; layout failed.** The request ended after 10.0 s with the message and the city choice, but the message was cut off and "Locate again" was outside the screen (fixed, §7) |
| 2026-12-27 20:32 | Additional D3 observation, measuring app: one Medium request indoors, normal conditions | 7.7 s, ±28 m |
| 2026-12-27 20:37–20:41 | Nearest branch after the layout fix | Windows and Android built: 0 warnings, 0 errors; installed on the Samsung M35 as an update. **Passed on the phone, Light theme.** The 10-second timeout, twice, with the temporary silent source: the message wraps on two lines and "Locate again" is under it (in the first run a city list was open over the page; it was not opened by the test and did not appear in the second run). "Locate again" with normal location, twice: ±24 m and ±22 m, branches sorted by distance; a branch's details open. The silent source was removed after each run. The 26 shipments, 53 scans, three intakes and three photos had the same checksums before and after. **Not tested:** this page in Dark, and on Windows after the change |
| 2026-12-27 20:44 | UC1 on the Samsung M35 with the camera: the label of APX-90000004 made by the Windows app, shown on the laptop screen, Light theme | **Passed.** The Branch app's scanner read the label and opened the details (`GET …/APX-90000004` and `…/scans` 200) |
| 2026-12-27 20:50 | UC1 on the Samsung M35 with the camera: a QR code of the unknown number APX-99999999 on the laptop screen (made for this test, not by the app), Light theme | **Passed.** `GET …/APX-99999999` 404; "There is no shipment APX-99999999 yet. Create it now?" with Not now and Create shipment. Not now chosen: nothing created; shipments, scans, intakes and photos unchanged |
| 2026-12-27 21:04–21:07 | The screen recording on the Samsung M35, Light theme, labels on the laptop screen | **Recorded:** scan APX-90000004 → details → Receive at counter (photo, location ±100 m, Save intake) → details with the new "Received at counter" card; then a dispatch bag with APX-90000002, APX-90000001 and APX-90000003, two repeated scans refused, and the summary (3 of 20 parcels, 5.50 kg). The project copy is 69 seconds long and is cut from a take of 2 min 48 s: waiting time, the phone's home screen, the room and other text on the laptop screen were cut out; nothing was sped up. Solid grey boxes cover the coordinates and the photo of the earlier intake |
| 2026-12-27 21:07 | Data after the recording | One intake and one photo added (four of each now). The three earlier records and photos are identical; 26 shipments and 53 scans unchanged (same checksums) |
| 2026-12-27 21:29 | A fifth intake saved by the owner on the Samsung M35 (APX-90000004, Damaged, a torn box), used for the damage check in D2 | Five intakes and five photos; the four earlier photos are identical; 26 shipments and 53 scans unchanged |
| 2026-12-27 21:47 | Take photo, then Cancel, on the Samsung M35 | **Defect found.** The camera's copy of the photo (249,095 bytes) stayed in the app's cache after Cancel; 11 such copies were there. Cause: `TakePhotoAsync` copied the file and never deleted the camera's copy |
| 2026-12-27 21:55–21:59 | The camera's copy is deleted after it has been copied (Android only; on Windows the file can be the user's own picture) | Windows and Android built: 0 warnings, 0 errors; installed on the Samsung M35 as an update, and the 11 old copies deleted. **Passed on the phone:** two photos taken, then Cancel; no camera copy left; the five intakes and photos identical. **Known limit:** Android's image loader keeps a display copy (895 x 1193) of each photo shown, in the app's private cache; not changed |
| 2026-12-28 19:51–19:52 | **Scanner reuse, `purpose=bag`**, on Windows (development VM, live API, `demo-staff-01`), manual entry, limit 20 | **Passed.** Full-screen scanner → "Scan a parcel for the bag", "In this bag: 0 of 20" → APX-90000001 → back on the bag: "Added APX-90000001 (to Pune). 1 of 20." Opened again: "In this bag: 1 of 20". APX-90000001 again: "APX-90000001 is already in this bag.", 1 / 20. APX-90000002: "Added APX-90000002 (to Chennai). 2 of 20.", grouped under Chennai and Pune |
| 2026-12-28 19:53–19:57 | **Scanner reuse, `purpose=intake`**, on Windows, intake of APX-00000008 | **Passed.** Check label → "Scan the parcel's label" → APX-00000008 → "Label checked: APX-00000008 matches this shipment."; the location text kept. APX-90000002 → in red: "The label reads APX-90000002, not APX-00000008. Check that this is the right parcel." A photo chosen from a file (`APX-00000008-20261228-195458.png`) was **still there** while the scanner was open and after returning; after Back without saving it was **deleted** |
| 2026-12-28 19:52 | Bag page after returning from the scanner with a refused duplicate, on Windows | **Defect found and fixed.** "The bag is empty." was drawn over the parcel in the list (the grouped `CollectionView` kept a wrong empty state after the page was hidden). Fix: `DispatchBagViewModel.StartAsync` gives the list a new collection with the same groups when the page reappears. **Retested 20:01:** the duplicate refused, the parcel shown, no empty text; Close bag → summary "1 duplicate scan(s) rejected" |
| 2026-12-28 20:01 | New bag after Close bag → Start a new bag, on Windows | **Defect found** (fixed 23:22, next row): the counter showed 0 / 20 but "The bag is empty." was not visible. The VM's display session was disconnected at 20:01, so the cause was examined later |
| 2026-12-28 23:10–23:22 | The same, on Windows, after the merge of PR #39 | **Fixed and retested.** Cause, found by trying each case: on Windows a grouped `CollectionView` that has shown parcels does not show its EmptyView again once it is emptied (emptying it before the summary opens, and replacing it with a new empty collection, both left it blank), and neither does a page pushed in the same navigation as `../..`. A bag page opened on its own from the dashboard shows it. Fix: **Start a new bag** on the summary now goes back to the dashboard (`../..`) and opens a new bag page (`dispatch-bag`) as a second step (`BagSummaryViewModel.NewBagAsync`). The EmptyView stays, as the brief asks. Retested the full sequence: APX-00000008 added (1 / 20); the same number returned from the full-screen scanner refused, the parcel still shown, no empty text; Close bag → "1 duplicate scan(s) rejected"; Start a new bag → 0 / 20 with "The bag is empty." ([screenshot](docs/week9/windows/windows-light-uc3-new-bag-empty-view.png)); Back → the dashboard. Android: the same two standard navigations; not yet run on the phone |
| 2026-12-28 23:23–23:30 | Build and tests after the new-bag fix | Clean build of Windows and Android: 0 warnings, 0 errors ([build-week9-new-bag-fix.txt](docs/week9/logs/build-week9-new-bag-fix.txt)). `dotnet test ApexPost.slnx`: 1831 passed, 0 failed, 0 skipped ([test-run-week9-new-bag-fix.txt](docs/week9/logs/test-run-week9-new-bag-fix.txt)) |
| 2026-12-28 | Build and tests after the scanner reuse | Clean build of Windows and Android with warnings as errors: 0 warnings, 0 errors ([build-week9-scanner-reuse.txt](docs/week9/logs/build-week9-scanner-reuse.txt)). Full suite `dotnet test ApexPost.slnx`: 1831 passed, 0 failed, 0 skipped ([test-run-week9-scanner-reuse.txt](docs/week9/logs/test-run-week9-scanner-reuse.txt)). No test project covers the Branch app itself; it is checked by the runs in this log |
| Pending | Samsung M35: a CSV row that is created (201); D1 on paper; `purpose=intake` and `purpose=bag` with the camera | — |

## 13. Evidence

The Windows files come from the VM, except those marked "laptop"; the files in `docs/week9/android/` come from the Samsung M35. Still missing: a scanner preview in Light, the intake page in Dark with a photo and a location, and the personal evidence listed in §14.

| File | What it shows |
|---|---|
| [docs/week9/logs/build-week9-clean.txt](docs/week9/logs/build-week9-clean.txt) | A non-incremental build of both targets: 0 warnings, 0 errors |
| [docs/week9/logs/api-windows-requests.txt](docs/week9/logs/api-windows-requests.txt) | The API's request lines for every Windows test in §12 |
| [docs/week9/logs/test-run-week9.txt](docs/week9/logs/test-run-week9.txt) | The full test suite after the Week 9 changes: 1831 tests, 0 failed (no back-end code changed) |
| [docs/week9/logs/test-run-laptop-2026-12-27.txt](docs/week9/logs/test-run-laptop-2026-12-27.txt) | The full test suite on the laptop after the phone fixes: 1829 passed, 2 failed (§12) |
| `docs/week9/windows/windows-light-settings-system.png`, `-light.png`, `windows-dark-settings-dark.png` | Settings in System, Light and Dark |
| `windows-dark-shipments.png` | The shipments list in Dark |
| `windows-light-scanner-manual-entry.png`, `windows-dark-scanner-manual-entry.png` | UC1 on Windows: no camera, manual entry (D8) |
| `windows-light-uc1-create-offer.png`, `windows-light-uc1-create-prefilled.png` | UC1: an unknown scanned number, "Create shipment", the pre-filled form |
| `windows-light-uc4-label.png`, `-label-barcode.png`, `windows-dark-uc4-label.png`, `-label-barcode.png` | UC4: the label page (route `label`), QR code and Code 128 barcode, light and dark (all four decoded as `APX-90000010`) |
| `windows-light-behavior-tracking-number.png` | `TrackingNumberBehavior`: an incomplete number shown in the error colour |
| `windows-light-uc3-bag-full.png`, `windows-light-uc3-bag-duplicate.png`, `windows-light-uc3-bag-summary.png`, `windows-dark-uc3-bag.png` | UC3: a full bag (red counter), a rejected duplicate, the summary with "2 duplicate scan(s) rejected"; the bag in Dark |
| `windows-light-uc2-intake-photo-file.png`, `windows-light-uc2-location-unavailable.png`, `windows-light-uc2-details-intake.png`, `windows-dark-uc2-intake.png` | UC2 on Windows: a photo from a file, location not available (D8), the intake on the details page; the intake page in Dark |
| `windows-light-uc6-finder-city.png`, `windows-dark-uc6-finder-city.png`, `windows-light-uc6-branch-details.png` | UC6 on Windows: branches sorted from a chosen city (D8), a branch's details with "18.9322° N, 72.8347° E" |
| `windows-light-uc5-preview.png`, `windows-light-uc5-result.png`, `windows-light-uc5-progress.png`, `windows-light-uc5-cancelled.png` | UC5: the preview (valid and invalid rows), the result with the API's 400 and 409, the progress count ("500 of 500 processed"), a cancelled import ("16 of 500 processed") |
| `windows-light-uc2-intake-placeholder.png` | UC2: the intake page before a photo, with the placeholder image |
| `windows-light-uc7-report-summary.png`, `windows-light-uc7-report-saved.png`, `windows-dark-uc7-report-summary.png` | UC7: the summary and the saved file |
| [android-light-uc3-bag-summary.png](docs/week9/android/android-light-uc3-bag-summary.png) | UC3 on the Samsung M35: the summary with one parcel and one rejected duplicate |
| [android-light-settings-bag-limit-20.png](docs/week9/android/android-light-settings-bag-limit-20.png) | Settings on the Samsung M35: the bag limit at 20 |
| [android-light-uc4-label.png](docs/week9/android/android-light-uc4-label.png) | UC4 on the Samsung M35: the label page with both codes |
| [android-light-uc3-camera-added-barcode.png](docs/week9/android/android-light-uc3-camera-added-barcode.png) | UC3 with the camera: a Code 128 barcode accepted, with the green flash |
| [android-light-uc3-camera-duplicate-qr.png](docs/week9/android/android-light-uc3-camera-duplicate-qr.png) | UC3 with the camera: a QR code refused as a duplicate, with the red flash |
| [android-light-uc3-camera-summary.png](docs/week9/android/android-light-uc3-camera-summary.png) | UC3 with the camera: the summary of the three scanned parcels |
| [android-light-uc1-scan-details.png](docs/week9/android/android-light-uc1-scan-details.png) | UC1 with the camera: the shipment's details, opened by scanning its QR code |
| [android-light-uc1-create-offer.png](docs/week9/android/android-light-uc1-create-offer.png), [android-light-uc1-create-prefilled.png](docs/week9/android/android-light-uc1-create-prefilled.png) | UC1: an unknown number, the "Create shipment" offer and the pre-filled form (cancelled) |
| [android-light-landscape-shipments-no-rows.png](docs/week9/android/android-light-landscape-shipments-no-rows.png) | Before the fix: the shipments list in landscape shows no rows |
| [android-dark-settings.png](docs/week9/android/android-dark-settings.png), [android-dark-uc3-bag.png](docs/week9/android/android-dark-uc3-bag.png), [android-dark-uc1-scanner.png](docs/week9/android/android-dark-uc1-scanner.png), [android-dark-uc4-label.png](docs/week9/android/android-dark-uc4-label.png) | Dark theme on the Samsung M35: Settings, an empty bag, the scanner and the label |
| [android-dark-uc7-report-empty.png](docs/week9/android/android-dark-uc7-report-empty.png) | UC7 on the Samsung M35: the report on a day with no intakes |
| [android-light-landscape-shipments-fixed.png](docs/week9/android/android-light-landscape-shipments-fixed.png), [android-dark-landscape-shipments-fixed.png](docs/week9/android/android-dark-landscape-shipments-fixed.png) | After the fix: the shipments list in landscape, Light and Dark |
| [android-light-shipments-portrait.png](docs/week9/android/android-light-shipments-portrait.png) | The shipments list in portrait after the fix |
| [android-light-dashboard-fixed.png](docs/week9/android/android-light-dashboard-fixed.png), [android-dark-dashboard-fixed.png](docs/week9/android/android-dark-dashboard-fixed.png) | After the fix: quick actions at normal height, and full words in the bottom bar |
| [android-dark-settings-live-switch-fixed.png](docs/week9/android/android-dark-settings-live-switch-fixed.png) | After the fix: the − and + buttons in Dark, straight after the switch from Light |
| [android-dark-uc1-scanner-torch-fixed.png](docs/week9/android/android-dark-uc1-scanner-torch-fixed.png) | After the fix: the torch button readable in Dark, with the torch on |
| [android-light-uc6-branch-list-redacted.png](docs/week9/android/android-light-uc6-branch-list-redacted.png), [android-light-uc6-branch-details-redacted.png](docs/week9/android/android-light-uc6-branch-details-redacted.png) | UC6 on the Samsung M35: the branches sorted from the phone's location, and the first branch's details. **Redacted for privacy:** grey boxes were drawn over the distance values and the coordinates after capture; nothing else was changed |
| [android-light-uc2-location-time-local-redacted.png](docs/week9/android/android-light-uc2-location-time-local-redacted.png) | UC2 on the Samsung M35: the location time in local time after the correction. **Redacted for privacy:** a grey box was drawn over the coordinates after capture; nothing else was changed |
| [android-light-uc7-report-exported.png](docs/week9/android/android-light-uc7-report-exported.png) | UC7 on the Samsung M35: the report with two intakes, after the CSV export |
| [android-light-uc5-preview-ready.png](docs/week9/android/android-light-uc5-preview-ready.png), [android-light-uc5-preview-invalid.png](docs/week9/android/android-light-uc5-preview-invalid.png), [android-dark-uc5-preview-ready.png](docs/week9/android/android-dark-uc5-preview-ready.png), [android-dark-uc5-preview-invalid.png](docs/week9/android/android-dark-uc5-preview-invalid.png) | UC5 on the Samsung M35: the grouped preview, Light and Dark (Dark shows the hard-to-read "Ready") |
| [android-light-uc5-api-refused.png](docs/week9/android/android-light-uc5-api-refused.png), [android-light-uc5-progress.png](docs/week9/android/android-light-uc5-progress.png), [android-light-uc5-cancelled.png](docs/week9/android/android-light-uc5-cancelled.png) | UC5 on the Samsung M35: 400 and 409 per row, the progress, and a cancelled import |
| [android-dark-uc7-report-two-intakes.png](docs/week9/android/android-dark-uc7-report-two-intakes.png) | UC7 on the Samsung M35: the report with two intakes, Dark |
| [android-dark-uc2-intake.png](docs/week9/android/android-dark-uc2-intake.png), [android-dark-uc2-location-redacted.png](docs/week9/android/android-dark-uc2-location-redacted.png) | UC2 on the Samsung M35: the intake page in Dark (shows the black boxes behind the conditions). In the second, a grey box was drawn over the coordinates after capture |
| [android-light-uc1-camera-refused.png](docs/week9/android/android-light-uc1-camera-refused.png), [android-light-uc1-camera-refused-permanently.png](docs/week9/android/android-light-uc1-camera-refused-permanently.png) | UC1 on the Samsung M35: camera refused once and permanently |
| [android-light-uc2-camera-refused.png](docs/week9/android/android-light-uc2-camera-refused.png), [android-light-uc2-camera-refused-permanently.png](docs/week9/android/android-light-uc2-camera-refused-permanently.png), [android-light-uc2-location-refused.png](docs/week9/android/android-light-uc2-location-refused.png), [android-light-uc2-location-refused-permanently.png](docs/week9/android/android-light-uc2-location-refused-permanently.png) | UC2 on the Samsung M35: camera and location refused once and permanently (before the fix: Open settings is outside the screen) |
| [android-light-uc6-location-refused.png](docs/week9/android/android-light-uc6-location-refused.png), [android-light-uc6-location-refused-permanently.png](docs/week9/android/android-light-uc6-location-refused-permanently.png) | UC6 on the Samsung M35: location refused once and permanently (before the fix: Open settings is outside the screen) |
| [android-light-uc2-camera-refused-fixed.png](docs/week9/android/android-light-uc2-camera-refused-fixed.png), [android-light-uc2-camera-refused-permanently-fixed.png](docs/week9/android/android-light-uc2-camera-refused-permanently-fixed.png), [android-light-uc2-location-refused-fixed.png](docs/week9/android/android-light-uc2-location-refused-fixed.png), [android-light-uc2-location-refused-permanently-fixed.png](docs/week9/android/android-light-uc2-location-refused-permanently-fixed.png), [android-dark-uc2-location-refused-permanently-fixed.png](docs/week9/android/android-dark-uc2-location-refused-permanently-fixed.png) | After the fix: UC2 refusals with Open settings inside the screen |
| [android-light-uc6-location-refused-fixed.png](docs/week9/android/android-light-uc6-location-refused-fixed.png), [android-light-uc6-location-refused-permanently-fixed.png](docs/week9/android/android-light-uc6-location-refused-permanently-fixed.png), [android-dark-uc6-location-refused-permanently-fixed.png](docs/week9/android/android-dark-uc6-location-refused-permanently-fixed.png) | After the fix: UC6 refusals with Open settings inside the screen |
| [android-dark-uc5-preview-ready-fixed.png](docs/week9/android/android-dark-uc5-preview-ready-fixed.png), [android-dark-uc2-intake-fixed.png](docs/week9/android/android-dark-uc2-intake-fixed.png) | After the fix, Dark: "Ready" readable; the condition options without black boxes |
| [android-dark-uc1-camera-refused-permanently.png](docs/week9/android/android-dark-uc1-camera-refused-permanently.png) | UC1 in Dark: camera refused permanently |
| [android-light-uc2-own-label-photo.png](docs/week9/android/android-light-uc2-own-label-photo.png), [android-light-uc2-own-label-location-redacted.png](docs/week9/android/android-light-uc2-own-label-location-redacted.png), [android-light-uc2-own-label-details-redacted.png](docs/week9/android/android-light-uc2-own-label-details-redacted.png) | Personal evidence, UC2 on the Samsung M35: the owner's handwritten label on the intake page, with the location, and on the details page. **Redacted for privacy:** a grey box was drawn over the coordinates after capture; nothing else was changed |
| `android-light-settings-light.png`, `android-light-settings-system.png`, `android-dark-settings-system-live.png`, `android-dark-settings-dark-2.png` | Settings on the Samsung M35: Light; System with the phone in light mode; System after the phone switched to dark; Dark |
| `android-dark-uc1-create-offer.png`, `android-dark-uc1-create-prefilled.png` | UC1 in Dark: an unknown number (typed), the offer and the pre-filled form |
| `android-dark-uc2-details-intake-redacted.png`, `android-dark-uc2-notes-limit.png` | UC2 in Dark: the intake on the details page (a grey box covers the coordinates); the notes at the 200-character limit |
| `android-dark-uc3-bag-items.png`, `android-dark-uc3-bag-duplicate.png`, `android-dark-uc3-bag-summary.png`, `android-dark-uc3-bag-full-limit-2.png` | UC3 in Dark, manual entry: three parcels, a rejected duplicate, the summary, a full bag (limit 2) |
| `android-dark-uc5-api-refused.png`, `android-dark-uc5-progress.png`, `android-dark-uc5-over-500-rows.png` | UC5 in Dark: 400 and 409 per row, the import in progress, a file over 500 rows refused |
| `android-dark-uc6-branch-list-redacted.png` | UC6 in Dark: the branches sorted from the phone's location. Grey boxes cover the distances |
| `android-dark-uc7-report-exported.png` | UC7 in Dark: three intakes and the saved file |
| `android-light-recording-scan-intake-bag.mp4` | The recording, 69 seconds: scan, details, intake with photo and location, details, a bag with 3 scans and its summary. Cut, and coordinates covered (§12) |
| `android-dark-behavior-tracking-number.png` | `TrackingNumberBehavior` on the Samsung M35: an incomplete number in the error colour |
| `windows-dark-uc5-preview-ready.png`, `windows-light-uc5-over-500-rows.png`, `windows-light-uc2-notes-limit.png` (laptop) | "Ready" readable in Dark; a file over 500 rows refused; the notes at the limit |
| `windows-light-uc4-label-repeated-opening-fixed.png` (laptop), `android-light-uc4-label-fixed.png` | After the fix: both codes on the label |
| `windows-light-uc5-comma-weight-refused.png`, `windows-light-uc5-weight-range-refused.png`, `windows-light-form-comma-weight-refused.png` (laptop), `android-light-uc5-comma-weight-refused.png`, `android-light-uc5-weight-range-refused.png` | After the fix: weights with a comma refused; 0, -1 and 70.1 refused by the API |
| `windows-light-uc4-label-apx-90000004.png`, `windows-light-uc4-label-codes-missing.png` (laptop) | UC4 on Windows: the first label of the session, and the defect with both codes missing |
| [windows-light-scanner-purpose-bag-counter.png](docs/week9/windows/windows-light-scanner-purpose-bag-counter.png) | The one scanner page in bag mode (`scanner?purpose=bag`): heading and the bag's counter "In this bag: 1 of 20", manual entry (Windows) |
| [windows-light-uc3-scanner-page-added.png](docs/week9/windows/windows-light-uc3-scanner-page-added.png), [windows-light-uc3-scanner-page-duplicate.png](docs/week9/windows/windows-light-uc3-scanner-page-duplicate.png) | UC3: parcels returned from the scanner page and added to the bag (2 / 20, grouped by city); a returned duplicate refused, the list correct after the fix |
| [windows-light-uc3-new-bag-empty-view.png](docs/week9/windows/windows-light-uc3-new-bag-empty-view.png) | UC3: Start a new bag after Close bag: 0 / 20 and the grouped list's EmptyView "The bag is empty." (after the 23:22 fix) |
| [windows-light-uc2-label-check-match.png](docs/week9/windows/windows-light-uc2-label-check-match.png), [windows-light-uc2-label-check-mismatch.png](docs/week9/windows/windows-light-uc2-label-check-mismatch.png) | UC2: the label check (`scanner?purpose=intake`): a matching label, and a different shipment's label shown in red |
| `android-d1-d2-results-cropped.png` (cropped to the results), `android-d3-indoors-first-set.png`, `android-d3-outdoors.png` | The D1–D3 measurements; no coordinates shown |
| `android-d3-location-age-check-cropped.png` (cropped to the results) | The age check in the measuring app: old positions refused |
| `android-light-uc1-unknown-label-camera.png` | UC1 with the camera: an unknown label and the "Create shipment" offer |
| `android-light-uc1-laptop-label-details-redacted.png` | UC1 with the camera: the details opened from a label made by the Windows app. **Redacted for privacy:** a grey box over the coordinates |
| `android-light-uc2-location-timeout-10s.png` | UC2: no position within 10 seconds, in the Branch app |
| `android-light-uc6-location-timeout-10s-layout-defect.png` | UC6: the same timeout, **before** the layout fix: message cut off, no "Locate again" |
| `android-light-uc6-location-timeout-10s-fixed.png` | UC6: the same timeout **after** the layout fix |
| `android-d1-scan-times-screen.png` | The first D1 set (APX-90000002), not counted: it was not recorded what the code was shown on |
| [android-dark-settings-after-restart.png](docs/week9/android/android-dark-settings-after-restart.png) | Settings on the Samsung M35 after closing and reopening the app: Dark and 17 kept |

## 14. Submission checklist

What the assignment's Part H and Part G ask for, and where each stands. Nothing here is marked done until it has been verified.

| Deliverable | Status |
|---|---|
| Branch `week9-branch-ops` with small commits | Done: 18 commits on `week9-branch-ops` |
| Merged into main by a pull request | Done: [PR #39](https://github.com/SP-Tiwari/Satya_ApexPost-Counter-Platform/pull/39), merged into `master` on 2026-12-28. Later fixes go through a follow-up pull request |
| Repository link in the README | Done (top of README.md) |
| WEEK9-DESIGN.md: route table, complex objects, Toolkit migration (before and after), converters and behaviors, each use case with its permission flow and Windows fallback, theme system, API gaps | Done for both platforms; what is still open is in the last row of §12 |
| Screenshots in `docs/week9/`, from Android, light and dark (UC1–UC7, each permission denied, Settings System/Light/Dark) | **Two missing:** the scanner preview in Light, and the intake page in Dark with a photo and a location. The others, and the Windows fallbacks, are done (§13) |
| Personal evidence: own label scanned with the phone, handwritten parcel label received through UC2, trainer's personal code scanned through UC1 | Own label: on screen: done. The phone read a label that the app on the laptop made (§12, 20:44). A printed label is blocked, because the owner has no printer. Handwritten parcel label: done (§12, 17:03). Trainer's code: **not done**, the owner has not received one |
| Screen recording, 60–90 seconds | Done, 69 seconds: `docs/week9/android/android-light-recording-scan-intake-bag.mp4` |
| `samples/shipments.csv` (at least 12 rows, at least 4 invalid with different errors, at least 1 existing number) | Done: 13 rows, 5 invalid on the device, 2 refused 400, 1 refused 409 |
| README: running on an Android device, what works on Windows, the allowed packages | Done |
| AI usage note | **Done** ([AI-USAGE.md](AI-USAGE.md), approved by the owner on 2026-12-28) |
| DECISIONS.md, D1–D8 in the owner's own words with their own measurements and screenshots | **Done** ([DECISIONS.md](DECISIONS.md), approved by the owner on 2026-12-28) |
| D1–D8 summary (a TXT file instead of the handwritten page, under the trainer's updated Week 9 guideline, reported by the owner) | **Pending: owner:** `docs/week9/decisions-summary.txt`, one line per decision with the choice, the owner's name and the date |
| The five approved gap fixes (the `label` route, the behavior's input restriction, StringFormat progress, the coordinates converter and photo placeholder, duplicates in the `DispatchBag`) | Done and tested on Windows and on the Samsung M35 (§12) |
| Scanner reuse for `purpose=intake` and `purpose=bag` | Done on 2026-12-28 and tested on Windows (§5, §12). **Pending:** the same two flows on the Samsung M35 |