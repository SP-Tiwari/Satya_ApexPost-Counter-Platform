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

Each column is recorded separately: code written is not the same as built, and built is not the same as tested. "Device" means a physical Android phone. "Windows" under Runtime tested means tested on Windows against the live API; Android has not been run. The physical-device tests are blocked in the current environment (see §10), so every "Pending" under Device stays pending.

| Requirement | Where | Implemented | Built (Android + Windows, 0 warnings) | Runtime tested | Device | Evidence |
|---|---|---|---|---|---|---|
| A1 `x:DataType` everywhere, XC0022/XC0025 as errors | every file in `Views/`, `Controls/`, `AppShell.xaml`; [ApexPost.Branch.csproj](src/ApexPost.Branch/ApexPost.Branch.csproj) | Yes | Yes | n/a (build-time check) | n/a | [build log](docs/week9/logs/build-week9-clean.txt) |
| A2 Two-way binding (forms, Settings, intake, import) | `ShipmentEditPage`, `SignInPage`, `ShipmentsPage`, `SettingsPage`, `ScanPanel` (manual entry), `IntakePage` (condition, notes), `BranchFinderPage` (city); the import screen has no input field besides the file picker | Yes | Yes | Windows | Pending | Pending |
| A4 Toolkit converters | `IsStringNotNullOrWhiteSpaceConverter`, `InvertedBoolConverter`, `IsNotNullConverter` ([App.xaml](src/ApexPost.Branch/App.xaml)); `BoolToObjectConverter` (`ScanPanel`, `DayReportPage`) | Yes (4) | Yes | Windows | Pending | — |
| B1 Routes registered | [AppShell.xaml.cs](src/ApexPost.Branch/AppShell.xaml.cs): `shipment-details`, `shipment-edit`, `scanner`, `intake`, `dispatch-bag`, `bag-summary`, `csv-import`, `branch-finder`, `day-report`, `label`, and `branch-details` | Yes: all 10 routes the brief lists, plus `branch-details` | Yes | Windows | Pending | — |
| B2 Simple query parameters | `shipment-details?trackingNumber=`, `shipment-edit?trackingNumber=`, `shipment-edit?newTrackingNumber=`, `scanner?purpose=` | Yes | Yes | Windows | Pending | Pending |
| B4 Result returned with `GoToAsync("..", parameters)` | `ScannerViewModel` → `ShipmentsViewModel` | Yes, for `scanner?purpose=find`. **Not** for the brief's other examples, `scanner?purpose=bag` and `scanner?purpose=intake`: the reason is in §5, "Scanner purposes not reused" | Yes | Windows | Pending | Pending |
| B5 `IQueryAttributable`; ViewModels never reach into pages | `ShipmentDetailsViewModel`, `ShipmentEditViewModel`, `ScannerViewModel`, `ShipmentsViewModel`, `BagSummaryViewModel`, `IntakeViewModel`, `BranchDetailsViewModel`, `LabelViewModel` | Yes | Yes | Windows | Pending | — |
| B6 Relative routes | `..` (save, cancel, scanner), `../..` (after delete), `../shipment-details?...` (after a create from a scan) | Yes | Yes | Windows | Pending | — |
| B7 Flyout and bottom bar kept; global Scan | [BottomBar.xaml](src/ApexPost.Branch/Controls/BottomBar.xaml) | Yes | Yes | Windows | Pending | Pending |
| C1 `ObservableObject`, `[ObservableProperty]` | all ViewModels | Yes | Yes | Windows (see §12) | Pending | — |
| C2 `[RelayCommand]`, CanExecute, `[NotifyCanExecuteChangedFor]`, `AllowConcurrentExecutions = false` | all ViewModels | Yes | Yes | Windows | Pending | — |
| C3 `[NotifyPropertyChangedFor]` | `ShipmentsViewModel`, `ShipmentEditViewModel`, `ScannerViewModel`, `ScanSession`, `ShipmentDetailsViewModel`, `DispatchBagViewModel`, `IntakeViewModel`, `BagSummaryViewModel`, `CsvImportViewModel` | Yes | Yes | Windows | Pending | — |
| C4 Hand-written MVVM classes removed | `Mvvm/` deleted (in Git history) | Yes | Yes | n/a | n/a | — |
| C5 `EventToCommandBehavior` | `Appearing` on Dashboard, Shipments, Details, Edit, Scanner, Dispatch bag, Label, Branch finder, Branch details and End-of-day report; `Disappearing` on Scanner, Dispatch bag and Intake; `SelectionChanged` on the shipments list | Yes | Yes | Windows | Pending | — |
| E1 Separate dictionaries merged in App.xaml | `Resources/Styles/Colors.xaml`, `Styles.xaml`, `Resources/Themes/LightTheme.xaml`, `DarkTheme.xaml` | Yes (since Weeks 7–8) | Yes | Windows | Pending | — |
| E2 Static vs dynamic | [Styles.xaml](src/ApexPost.Branch/Resources/Styles/Styles.xaml) | Yes | Yes | n/a | n/a | — |
| E3 Implicit, `BasedOn` and `AppThemeBinding` | Styles.xaml | Yes | Yes | Windows | Pending | — |
| E4 Light/Dark/System, remembered, System live | [App.xaml.cs](src/ApexPost.Branch/App.xaml.cs), `SettingsViewModel`, [BranchPreferences.cs](src/ApexPost.Branch/BranchPreferences.cs) | Yes | Yes | Windows (including both settings after a restart) | Pending | Pending (3 Settings screenshots) |
| Phone connection over USB | [ApiEndpoints.cs](src/ApexPost.Branch/ApiEndpoints.cs), `network_security_config.xml` | Yes | Yes | Pending | Blocked (§10) | — |
| UC1 Scan to find: found → details by route; not found → "Create shipment" pre-filled by a query parameter; manual entry | `ScannerViewModel`, `ShipmentsViewModel`, `ShipmentEditViewModel` | Yes | Yes | Windows (manual entry, see §12) | Pending | Windows screenshots; Android pending |
| UC1 camera preview, overlay frame, torch, Android camera permission flow | `ScannerPage` (+ code-behind), `DevicePermissions` | Yes | Yes | n/a on Windows (D8) | Pending | Android pending |
| UC4 Label: QR and Code 128, tracking number, city, weight, on its own page (route `label`) | `LabelPage`, `LabelViewModel`, `LabelImages` | Yes | Yes | Windows (opened by route; both codes decoded, light and dark) | Pending | Windows screenshots; Android pending |
| F Scan feedback: colour flash; vibration on Android | `ScannerViewModel`, `ScannerPage` | Yes | Yes | n/a on Windows (no camera); manual entry has no flash | Pending | Android pending |
| F Platform-specific style (OnPlatform) | `LabelSheetStyle` | Yes | Yes | Windows (dashed line) | Pending | Windows screenshot |
| C Own behavior 1: upper-cases, allows only APX- followed by 8 digits, marks the field invalid until it matches | `TrackingNumberBehavior` | Yes | Yes | Windows (wrong characters refused, 12-character limit, red until complete; see §12) | Pending | — |
| D8 Windows fallback: scanner | `ScanSession.StartAsync` | Yes | Yes | Windows | n/a | Windows screenshots |
| UC3 Dispatch bag: continuous scan, duplicate / unknown / full refused, live count, limit from Settings, Close bag → summary with the `DispatchBag` object | `DispatchBagViewModel`, `BagSummaryViewModel`, `DispatchBag` | Yes | Yes | Windows (manual entry, see §12) | Pending | Windows screenshots; Android pending |
| UC2 Counter intake: photo (retake, remove) under AppDataDirectory, condition, notes, record on the device, shown on details | `IntakeViewModel`, `IntakeStore`, `ShipmentOverviewView` | Yes | Yes | Windows (photo from a file, see §12) | Pending | Windows screenshots; Android pending |
| UC2 "Mark received here": GPS with timeout, coordinates, accuracy, time; location permission flow | `IntakeViewModel.MarkReceivedHereAsync` | Yes | Yes | n/a on Windows (D8) | Pending | Android pending |
| D8 Windows fallback: camera → image file; GPS → not available, intake saved without a location | `IntakeViewModel` | Yes | Yes | Windows | n/a | Windows screenshots |
| B3 Complex object between ViewModels | `DispatchBag` → `bag-summary` (`ShellNavigationQueryParameters`) | Yes | Yes | Windows | Pending | — |
| F Grouped CollectionView with EmptyView (dispatch bag) | `DispatchBagPage` | Yes | Yes | Windows | Pending | Windows screenshots |
| F Handler customisation for a control added this week | `HandlerCustomizations` (Editor) | Yes | Yes | Windows (rounded notes field) | Pending | — |
| A Own converters (at least four) | Week 9: `BagFillToColorConverter`, `PhotoPathToImageConverter` (with a placeholder), `DistanceConverter`, `RowStateToColorConverter`, `CoordinatesConverter`; Weeks 7–8: `StatusToColorConverter`, `EnumToTextConverter` | Yes | Yes | Windows | Pending | — |
| C Own behavior 2 | `CharacterLimitBehavior` (intake notes) | Yes | Yes | Windows (field accepts the notes; 200-character limit not exercised) | Pending | — |
| UC6 Nearest branch: branches.json (10 branches), sorted by `Location.CalculateDistance`, distance converter, tap → details | `BranchFinderViewModel`, `BranchDetailsViewModel`, `BranchCatalog`, `DistanceConverter` | Yes | Yes | Windows (city choice, see §12) | Pending | Windows screenshots; Android pending |
| UC6 location fix and location permission flow | `BranchFinderViewModel.LocateAsync` | Yes | Yes | n/a on Windows (D8) | Pending | Android pending |
| D8 Windows fallback: branch finder → manual city choice | `BranchFinderViewModel` | Yes | Yes | Windows | n/a | Windows screenshots |
| UC5 CSV import: FilePicker with file types per platform, parse, grouped preview (valid / invalid with reasons), create through the API with progress and Cancel, 400 / 409 per row | `CsvImportViewModel`, `Csv`, `ImportRow`, `RowStateToColorConverter` | Yes | Yes | Windows (see §12) | Pending | Windows screenshots; Android pending |
| C `[RelayCommand]` cancellation | `CsvImportViewModel.ImportAsync(CancellationToken)` with `IncludeCancelCommand` (`ImportCancelCommand`); `DayReportViewModel.ExportAsync(CancellationToken)` | Yes | Yes | Windows (import cancelled after 432 of 500 rows) | Pending | Windows screenshot |
| UC7 End-of-day report: summary by condition, CSV export with the Toolkit `FileSaver` | `DayReportViewModel` | Yes | Yes | Windows (see §12) | Pending | Windows screenshots; Android pending |
| G DECISIONS.md: D1–D8 in the owner's own words, with their own measurements and screenshots | [DECISIONS.md](DECISIONS.md) (in progress: D1–D3 written from the owner's answers, **not complete**: D1 wording awaiting the owner's confirmation, D2 1600 px / quality 80 and D3 Medium / 10 s provisional until measured, all measurements PENDING — ANDROID ON HOLD; D5 rules accepted as the starting position and checked against the code; D4–D8 factual tables filled, the owner's reasoning still to be written) | — | — | — | — | **Pending: owner** (the measurements need the phone) |
| G Handwritten signed summary photographed with the app's intake camera | `docs/week9/decisions-handwritten.jpg` | — | — | — | — | **Pending: owner** |
| H AI usage note | [AI-USAGE.md](AI-USAGE.md) (draft) | — | — | — | — | **Pending: owner** review and declaration |
| A Coordinates converter ("18.9322° N, 72.8347° E") | `CoordinatesConverter`: branch details, intake page, the details page's intake card | Yes | Yes | Windows (branch details); the intake's GPS coordinates need a fix: Android | Pending | Windows screenshot |
| A StringFormat for the import progress ("16 of 500 processed") | `CsvImportPage` MultiBinding on `ProcessedCount`, `ImportTotal` | Yes | Yes | Windows | Pending | Windows screenshot |
| UC3 `DispatchBag` counts the duplicates rejected; the summary shows them | `DispatchBag.DuplicatesRejected`, `BagSummaryPage` | Yes | Yes | Windows ("2 duplicate scan(s) rejected") | Pending | Windows screenshot |
| **Gap against the brief (not implemented, by the owner's decision)** | Part B's examples `scanner?purpose=intake` and `scanner?purpose=bag` are not used; the reason is in §5 | **No** | — | — | — | Nothing is claimed for it |
| H `samples/shipments.csv` (13 rows: 5 invalid on the device with different reasons, 2 refused 400 by the API, 1 existing → 409) | [samples/shipments.csv](samples/shipments.csv) | Yes | n/a | Windows (imported, see §12) | Pending | — |

## 2. Packages

Only the packages the brief allows are used.

| Package | Version | Why this version |
|---|---|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | The current release; generates `[ObservableProperty]` partial properties and `[RelayCommand]` commands |
| `CommunityToolkit.Maui` | 16.0.0 | The newest release for .NET 10 and MAUI 10 (it needs MAUI 10.0.90 or later; the app uses 10.0.110). Versions 17 and 18 target .NET 11 only |
| `ZXing.Net.Maui.Controls` (decision D1) | 0.10.4 | The current release (14 Aug 2026, MIT). It targets `net10.0-android36.0` and `net10.0-windows10.0.19041` and depends on MAUI 10. It brings `ZXing.Net.Maui`, `ZXing.Net` 0.16.11 and, on Android, CameraX. The "1.0.0" listed on NuGet is an old unlisted .NET 6 build and is not used |

`MauiProgram.CreateMauiApp` calls `UseMauiCommunityToolkit()` and `UseBarcodeReader()`.

**D1 compatibility check (before integration, 2026-12-26).** Done on the package itself, before it was added: its target frameworks and dependencies were read from the NuGet package, and the platform assemblies inspected. Android has the CameraX barcode reader (torch, `BarcodesDetected`, format filter, delay between continuous scans). QR and Code 128 generation are available on Android and Windows (`BarcodeGenerator`, `BarcodeGeneratorView`). The package's README states camera scanning is not supported on Windows, which matches the Windows fallback (D8: manual entry); decoding a still image does work on Windows. The measured comparison (decode times, screen and paper, on the phone) belongs to DECISIONS.md and is still to be done on the Samsung M35.

**Found in Windows testing.** ZXing's `BarcodeGeneratorView` crashes the app on Windows when it draws a Code 128 barcode. Its Windows handler renders once at 0 x 0, before layout; for a one-dimensional code the renderer then reserves 16 pixel rows for text in a 1-pixel-high bitmap and writes past the pixel buffer. The QR code alone did not crash, which isolated it. The label therefore draws both codes with `BarcodeGenerator.WriteToStreamAsync` at an explicit pixel size ([LabelImages.cs](src/ApexPost.Branch/Data/LabelImages.cs)) and shows them in plain `Image` controls, on both platforms. No other package was needed.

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
| `scanner` | `ScannerPage` | `purpose` (`find`) | The bottom bar's Scan action: `//shipments/scanner?purpose=find` |
| `dispatch-bag` | `DispatchBagPage` | — | `DashboardViewModel` (Dispatch bag quick action), pushed on the dashboard |
| `bag-summary` | `BagSummaryPage` | `bag`: the `DispatchBag` object (`ShellNavigationQueryParameters`) | `DispatchBagViewModel` (Close bag) |
| `intake` | `IntakePage` | `trackingNumber` | `ShipmentDetailsViewModel` (Receive at counter) |
| `branch-finder` | `BranchFinderPage` | — | `DashboardViewModel` (Nearest branch) |
| `branch-details` | `BranchDetailsPage` | `branchId` | `BranchFinderViewModel` (a tapped branch) |
| `csv-import` | `CsvImportPage` | — | `DashboardViewModel` (Import CSV) |
| `day-report` | `DayReportPage` | — | `DashboardViewModel` (End-of-day report) |

| `label` | `LabelPage` | `trackingNumber` | `ShipmentDetailsViewModel` (the Label button) |

### Scanner purposes not reused

The brief gives `scanner?purpose=find`, `scanner?purpose=intake` and `scanner?purpose=bag` as examples of one scanner page reused for several purposes, each returning its value with `GoToAsync("..", parameters)`. Only `purpose=find` is implemented this way; the other two are **not**, and nothing is claimed for them. The reasons, from the current implementation:

- **Dispatch bag:** it scans continuously. Each parcel is checked against the API and added to the list on the same page, with the live counter and the feedback in view. The scanner route returns one value and closes (`..`), so reusing it for the bag would mean leaving and re-entering the scanner for every parcel and losing the counter in between. Both pages share the same scanning code instead: the `ScanPanel` control and its `ScanSession` (camera, torch, manual entry, feedback).
- **Counter intake:** it is opened from a shipment's details page, so the tracking number is already known when the intake starts; the intake has no scan step to return a value from.

Adding `purpose=intake` (for example to check that the parcel in hand matches the shipment) and `purpose=bag` would be possible later; the owner decided not to do it in this pass.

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

**Styles (E3).** Implicit styles for `ContentPage`, `Shell`, `Label`, `Button`, `Entry`, `Picker` and `ActivityIndicator`. Explicit styles built with `BasedOn`: `TitleLabelStyle`, `SubtitleLabelStyle` and `CaptionLabelStyle` from `BaseLabelStyle`; `FieldErrorLabelStyle` and `BadgeLabelStyle` from `CaptionLabelStyle`; `SecondaryButtonStyle`, `DangerButtonStyle`, `ChipButtonStyle` and `BottomBarItemStyle` from `BaseButtonStyle`; `BottomBarActiveItemStyle` and `BottomBarScanItemStyle` from `BottomBarItemStyle`. New in Week 9: `ScanFrameStyle` (the scanner's overlay frame, fixed colours because the preview is always dark) and `LabelSheetStyle` (the UC4 label, platform-specific with OnPlatform). **AppThemeBinding:** the implicit `ActivityIndicator` style sets its colour with `{AppThemeBinding Light={StaticResource Primary}, Dark={StaticResource Secondary}}`.

**Light, Dark and System (E4).** In [App.xaml.cs](src/ApexPost.Branch/App.xaml.cs):

- `SetThemeMode(mode)` sets `Application.UserAppTheme` to `Light`, `Dark` or `Unspecified` (System). That tells MAUI, the native controls and every `AppThemeBinding` which theme to use. `Unspecified` hands the choice back to the device.
- The theme dictionary always matches `Application.RequestedTheme`, which is the chosen theme, or the device's theme in System mode.
- `App` handles `RequestedThemeChanged`, which MAUI raises when the user's choice or the device's theme changes. In System mode the app therefore follows the device when it switches to dark or light while the app is open.
- At start-up `App` applies the mode saved in Preferences.

## 8. Settings and Preferences

[BranchPreferences.cs](src/ApexPost.Branch/BranchPreferences.cs) holds the two settings that survive a restart, through MAUI `Preferences`:

| Setting | Key | Values | Used by |
|---|---|---|---|
| Theme mode | `theme` | `Unspecified` (System, the default), `Light`, `Dark` | `App` at start-up; `SettingsViewModel` |
| Dispatch bag limit | `bagLimit` | 1–100, default 20 | `SettingsViewModel`; the dispatch bag (UC3) |

The Settings page binds a Picker (`SelectedTheme`, two-way) and a Stepper (`BagLimit`, two-way). Each change is saved immediately (`OnSelectedThemeChanged`, `OnBagLimitChanged`) and the theme is applied at once. The default bag limit (20) and what happens at the limit (further parcels are refused with a message) are the owner's decision D7.

## 9. Device use cases UC1–UC7

[ScannerPage](src/ApexPost.Branch/Views/ScannerPage.xaml) with [ScannerViewModel](src/ApexPost.Branch/ViewModels/ScannerViewModel.cs) is the one scanner page that every purpose reuses. It receives its `purpose` as a query parameter and returns the tracking number it read with `GoToAsync("..", parameters)`. It never decides what happens to the value; the page that opened it does.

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

**How it was checked on Windows.** Screenshots of the label page (light and dark) were decoded with ZXing.Net in a separate scratch program: the QR code and the Code 128 barcode both read `APX-90000010`. Scanning a label with the phone is still to be done on the Samsung M35.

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
3. **Device checks**, each with its reason: the number of fields, the tracking-number format, a tracking number repeated in the file ("Duplicate of line N"), an empty recipient field, a weight that is not a number. The phone format, the weight range and an existing tracking number are left to the API, whose answer appears on the row.
4. **Preview:** a grouped CollectionView, "Ready to import (n)" and "Invalid, not imported (n)", with an EmptyView before a file is chosen.
5. **Import ready rows:** one `POST /api/v2/shipments` per row, in file order, with a progress bar, "Importing APX-…" and the count through StringFormat ("16 of 500 processed", a MultiBinding on `ProcessedCount` and `ImportTotal`); each row then shows "Created (201)" or "Refused (400): …" / "Refused (409): …" in the colour from `RowStateToColorConverter`. **Cancel import** is the command the Toolkit generates for a cancellable `[RelayCommand]` (`IncludeCancelCommand`, `ImportCancelCommand`): the import stops before the next row, and the rest are marked "Not sent". A 401 ends the session.

The D5 rules, accepted by the owner as the **starting position** (the owner's reasoning in DECISIONS.md D5 is still to be written), checked against [CsvImportViewModel](src/ApexPost.Branch/ViewModels/CsvImportViewModel.cs):

| Rule | Where in the code | Checked on Windows |
|---|---|---|
| Invalid rows are listed and not sent | `Check` marks them `Invalid`; `ImportAsync` sends only `Ready` rows | Yes: `samples/shipments.csv`, 5 invalid rows, none in the API log |
| The import carries on past a row the API refuses | The `catch` marks the row `Refused` and the loop continues; only a 401 (session ended) or Cancel stops it | Yes: the 400s and the 409 sit between created rows in the sample; 500-row file: 516 refused across two runs, the import kept going |
| A duplicate in the file is invalid from its second line | `firstLine` keeps the line of the first **valid** occurrence; a later one is "Duplicate of line N" (if the first occurrence was itself invalid, the next one can be ready) | Yes: sample line 13 repeats line 2 ("Duplicate of line 2") |
| At most 500 rows per file | `MaximumRows = 500`; a longer file is refused as a whole in the preview, not cut short | 500 rows: yes (imported). **A file over 500 rows: not tested** |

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

**Physical-device status: Blocked – Remote browser-based VM cannot directly reach the Samsung Galaxy M35 over USB or the local Wi-Fi network.** The development machine is a VMware VM reached through a browser (address `172.30.194.194`, gateway `172.30.100.254`). On 2026-12-26 the phone was plugged into the owner's laptop: no Samsung USB device (vendor `04E8`) reached the VM and `adb devices` stayed empty. Wireless debugging was then tried: the phone is at `192.168.1.8` on the home Wi-Fi, a TCP test from the VM to its pairing port failed, and two `adb pair` attempts ended in "protocol fault". No Android device test has been run; none is marked as passed.

Still to run on a physical phone, once a PC that can reach both the phone and the API is available:

| Android-only check | Evidence still needed |
|---|---|
| Install over USB, `adb reverse tcp:5280 tcp:5280`, sign in against the API at `http://127.0.0.1:5280/` | API log lines from the phone's requests |
| The Windows tests 1–7 on the phone (dashboard, list, filters, paging, find, details, create/edit/delete, sign out) | API log lines; phone screenshots |
| Scan action and scanner page manual entry on the phone | Phone screenshot |
| Light, Dark and System themes; System following the phone's dark mode while the app is open | Phone screenshots of Settings (3) |
| Theme and bag limit remembered after closing and reopening the app | Phone screenshot after restart |
| The `{OnPlatform}` / `{OnIdiom}` phone layouts (one-column form, round "+" button, Picker dialog title) | Phone screenshots |
| UC1 with the camera: scan a UC4 label (QR and Code 128) shown on the laptop and printed; existing shipment → details; unknown → "Create shipment"; torch; green and red flash with vibration | Phone screenshots (light and dark) |
| Camera permission: allowed; refused once (Try again, Open settings); refused permanently (Open settings) | Phone screenshots (D4) |
| UC4 label page on the phone (shadowed sheet) | Phone screenshots (light and dark) |
| The intake's GPS coordinates through `CoordinatesConverter` (needs a real fix) | Phone screenshot |
| D1 measurements: decode time of the same label, 3 attempts, screen and paper | Owner's measurements for DECISIONS.md |
| UC3 with the camera: continuous scanning, a rejected duplicate (flash and vibration), the summary | Phone screenshots (light and dark); 3 scans in the recording |
| UC2 with the camera and GPS: photo, retake, remove; "Mark received here" (coordinates, accuracy, time); location refused once and permanently | Phone screenshots; D2 photo sizes and D3 fix times and accuracy for DECISIONS.md |
| The handwritten parcel label received through UC2 with photo and GPS; the handwritten D1–D8 summary photographed with the intake camera | Owner's personal evidence |
| UC6 with GPS: list sorted from the phone's location; location refused | Phone screenshots |
| UC5 on the phone: FilePicker filter, preview, import in progress, result with the API's errors | Phone screenshots |
| UC7 on the phone: summary and the file saved with FileSaver | Phone screenshots |
| Each permission denied with the Open settings message (camera, location) | Phone screenshots |
| The trainer's personal code as a QR code, scanned with UC1 (manual entry not allowed); the 60–90 second recording | Owner's personal evidence |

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
| Pending | Physical Android device: blocked, see §10 | — |

## 13. Evidence

Everything here comes from the Windows VM. The Android screenshots in light and dark, and the personal evidence, are still to be made on the Samsung M35 (§10).

| File | What it shows |
|---|---|
| [docs/week9/logs/build-week9-clean.txt](docs/week9/logs/build-week9-clean.txt) | A non-incremental build of both targets: 0 warnings, 0 errors |
| [docs/week9/logs/api-windows-requests.txt](docs/week9/logs/api-windows-requests.txt) | The API's request lines for every Windows test in §12 |
| [docs/week9/logs/test-run-week9.txt](docs/week9/logs/test-run-week9.txt) | The full test suite after the Week 9 changes: 1831 tests, 0 failed (no back-end code changed) |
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

## 14. Submission checklist

What the assignment's Part H and Part G ask for, and where each stands. Nothing here is marked done until it has been verified.

| Deliverable | Status |
|---|---|
| Branch `week9-branch-ops` with small commits | Done: pushed, six commits |
| Merged into main by a pull request | **Pending:** the owner's approval, after the Android tests |
| Repository link in the README | Done (top of README.md) |
| WEEK9-DESIGN.md: route table, complex objects, Toolkit migration (before and after), converters and behaviors, each use case with its permission flow and Windows fallback, theme system, API gaps | Done for Windows; the Android results are pending (§10) |
| Screenshots in `docs/week9/`, from Android, light and dark (UC1–UC7, each permission denied, Settings System/Light/Dark) | **Pending (Android).** The Windows screenshots, including the Windows fallback for each device feature, are done (§13) |
| Personal evidence: own label scanned with the phone, handwritten parcel label received through UC2, trainer's personal code scanned through UC1 | **Pending (Android, owner)** |
| Screen recording, 60–90 seconds | **Pending (Android, owner)** |
| `samples/shipments.csv` (at least 12 rows, at least 4 invalid with different errors, at least 1 existing number) | Done: 13 rows, 5 invalid on the device, 2 refused 400, 1 refused 409 |
| README: running on an Android device, what works on Windows, the allowed packages | Done |
| AI usage note | **Pending: owner** ([AI-USAGE.md](AI-USAGE.md) is a draft for the owner's review and declaration) |
| DECISIONS.md, D1–D8 in the owner's own words with their own measurements and screenshots | **Pending: owner** ([DECISIONS.md](DECISIONS.md) is in progress) |
| Handwritten signed D1–D8 summary photographed with the app's intake camera (`docs/week9/decisions-handwritten.jpg`) | **Pending (Android, owner)** |
| The five approved gap fixes (the `label` route, the behavior's input restriction, StringFormat progress, the coordinates converter and photo placeholder, duplicates in the `DispatchBag`) | Done and tested on Windows (§12); Android pending |
| Scanner reuse for `purpose=intake` and `purpose=bag` | **Not implemented**, by the owner's decision; the reason is in §5 |