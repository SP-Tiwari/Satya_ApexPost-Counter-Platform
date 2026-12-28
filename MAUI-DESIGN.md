# ApexPost Branch App: MAUI design

ApexPost Branch App is the .NET MAUI app branch staff use on the ApexPost API (v2). Staff sign in with their ApexPost account, see the day's dashboard, browse and search shipments, open a shipment and its scan history, and create, edit or delete shipments. The app holds no data of its own and adds no business rules: the API stays the single source of truth for validation, roles and statuses.

This document grew with each of the four milestones and is now complete for Weeks 7–8; [Status by milestone](#status-by-milestone) records what each milestone delivered.

> **Week 9 changes.** This document describes the app as submitted for Weeks 7–8. Week 9 replaced some of what it describes, as the Week 9 brief requires: the hand-written MVVM classes (§9.2) by CommunityToolkit.Mvvm; constructor passing and `PushAsync` (§8) by registered Shell routes with query parameters, with pages created through MAUI's service container; runtime-resolved bindings by compiled bindings (`x:DataType`); `LoadOnAppearingBehavior` (§9.3) by the Toolkit's `EventToCommandBehavior`; the dark-theme switch (§3.2) by Light/Dark/System modes saved with Preferences; and the emulator address `10.0.2.2` (§1) by `127.0.0.1` with `adb reverse`, for a phone over USB. The current design of those parts is in [WEEK9-DESIGN.md](WEEK9-DESIGN.md).

## Contents

1. [Project structure](#1-project-structure)
2. [How a control reaches the screen: handlers](#2-how-a-control-reaches-the-screen-handlers)
3. [XAML decisions](#3-xaml-decisions)
4. [Data: IShipmentDataService](#4-data-ishipmentdataservice)
5. [What the API does not support](#5-what-the-api-does-not-support)
6. [Screens, layouts and controls](#6-screens-layouts-and-controls)
7. [Screens and the API endpoints they call](#7-screens-and-the-api-endpoints-they-call)
8. [Navigation: Shell, stack, content switching and bottom bar](#8-navigation-shell-stack-content-switching-and-bottom-bar)
9. [MVVM structure](#9-mvvm-structure)
10. [Evidence: screenshots and logs](#10-evidence-screenshots-and-logs)
11. [Status by milestone](#status-by-milestone)

Every API operation and the screen that uses it is also tracked in [API-COVERAGE-MATRIX.md](API-COVERAGE-MATRIX.md).

## 1. Project structure

One single MAUI project, [`src/ApexPost.Branch`](src/ApexPost.Branch/ApexPost.Branch.csproj), in the existing `ApexPost.slnx`.

| Item | Value |
|---|---|
| Target frameworks | `net10.0-android` and `net10.0-windows10.0.19041.0` (`TargetFrameworks`) |
| References | `ApexPost.Client` (the Week 4 typed client) only; nothing else from the back end |
| NuGet packages | `Microsoft.Maui.Controls` only. No MVVM library, no DI container (the assignment's rules) |
| Windows packaging | Unpackaged (`WindowsPackageType=None`): runs from `dotnet run` and Visual Studio without Windows Developer Mode |
| XAML | Compiled with XamlC in every configuration (see [3.1](#31-xaml-compilation)) |

```
src/ApexPost.Branch/
├── ApexPost.Branch.csproj   targets, shared resources, the ApexPost.Client reference
├── MauiProgram.cs           app start-up: fonts, handler customisations
├── App.xaml(.cs)            app-wide resources; creates the data service once; window root (sign-in / Shell); runtime theme switch
├── AppShell.xaml(.cs)       the Shell: flyout header and the four FlyoutItem routes
├── ApiEndpoints.cs          the API base address per platform (#if ANDROID)
├── HandlerCustomizations.cs the two handler-mapper customisations (#if ANDROID / #if WINDOWS)
├── Mvvm/                    ObservableObject, RelayCommand, AsyncRelayCommand (the app's own, no MVVM package)
├── ViewModels/              one ViewModel per screen, their base class, StatusFilterOption
├── Views/                   the screens (XAML pages) and the details page's two content views
├── Controls/                reusable ContentViews: StatusBadge, StatCard, BottomBar
├── Data/                    IShipmentDataService, InMemoryShipmentDataService, SampleShipments, ApiError
├── Converters/              StatusToColorConverter, EnumToTextConverter, IsNotEmptyConverter
├── MarkupExtensions/        StatusColorExtension (custom markup extension)
├── Behaviors/               LoadOnAppearingBehavior (runs a page's LoadCommand each time the page appears)
├── Resources/               shared by both platforms
│   ├── AppIcon/             appicon.svg + appiconfg.svg (the ApexPost parcel mark)
│   ├── Splash/              splash.svg
│   ├── Images/              apexpost_logo.svg
│   ├── Fonts/               OpenSans Regular and Semibold
│   ├── Styles/              Colors.xaml (fixed colours), Styles.xaml (implicit, explicit and BasedOn styles)
│   └── Themes/              LightTheme.xaml, DarkTheme.xaml (the same keys, swapped at runtime)
└── Platforms/               platform-only code
    ├── Android/             MainActivity, MainApplication, AndroidManifest.xml, native colours,
    │                        Resources/xml/network_security_config.xml (plain HTTP to 10.0.2.2 only)
    └── Windows/             the WinUI App, app.manifest, Package.appxmanifest
```

**Shared resources.** The icon, splash screen, images and fonts are written once in `Resources/`. At build time MAUI turns each SVG into the PNG sizes every platform needs (Android `mipmap` densities, Windows scale factors) and registers the fonts on each platform. Pages refer to an image by its PNG name (`apexpost_logo.png`).

**Platform-only code** stays in `Platforms/<platform>/`: those files are compiled only for their own target, so Android types never reach the Windows build and the reverse.

**Multi-target platform abstraction: the API base address.** [`ApiEndpoints.cs`](src/ApexPost.Branch/ApiEndpoints.cs) is the one place that holds the address. The compiler picks the value for the platform being built:

| Platform | Base address | Why |
|---|---|---|
| Windows | `https://localhost:7280/` | Windows trusts the ASP.NET Core development certificate |
| Android emulator | `http://10.0.2.2:5280/` | `10.0.2.2` is the emulator's alias for the PC's `localhost`; the emulator does not trust the development certificate, so it uses the API's plain HTTP port, in Development only |

Pages show it with `{x:Static local:ApiEndpoints.BaseAddress}`. How to start the API for each platform is in the [README](README.md#apexpost-branch-app-weeks-7-8).

## 2. How a control reaches the screen: handlers

A MAUI control such as `Entry` is not drawn by MAUI itself. It is a cross-platform description (the *virtual view*) with properties like `Text`, `Placeholder` and `IsPassword`. A **handler** connects it to a real native control (the *platform view*) on each platform:

```
Entry  (MAUI control, shared code)
  │  EntryHandler: creates the native view and keeps it in step
  ├─ Android:  AppCompatEditText (an Android EditText)
  └─ Windows:  TextBox (WinUI)
```

1. When a page is shown, MAUI asks each control for its handler; `EntryHandler` creates the native view for the current platform.
2. The handler's **property mapper** (`EntryHandler.Mapper`) is a table from each MAUI property to a method that updates the native view. When `Entry.Text` changes, the mapper's `Text` entry sets the `EditText` text on Android or the `TextBox` text on Windows.
3. Events travel back the other way: the user types in the native view, and the handler writes the new text into `Entry.Text`, which updates any binding.
4. Code can reach the native view through `handler.PlatformView`.

The same pattern applies to every control, for example `Button` → `ButtonHandler` → an Android `MaterialButton` or a WinUI `Button`. Because the mapper is a table, an app can add its own entry with `AppendToMapping` (run after MAUI's own update) or replace one with `ModifyMapping` (wrap or replace MAUI's update) to change the native view on one platform.

### 2.1 The app's two handler customisations

Both are in [HandlerCustomizations.cs](src/ApexPost.Branch/HandlerCustomizations.cs), called once from `MauiProgram`. Each adds an entry to a handler's mapper with `AppendToMapping`, and its platform code is inside `#if ANDROID` or `#if WINDOWS`, so it is compiled only for that platform.

| # | Platform | Mapper entry | What it changes on the native view | Why |
|---|---|---|---|---|
| 1 | Android | `EntryHandler.Mapper` and `PickerHandler.Mapper`, on the `Background` entry | The `EditText`'s background (its coloured underline) is replaced by a `GradientDrawable`: a box with 8 dp rounded corners filled with the field's own `BackgroundColor` | The Material underline does not match the app's card style. Because the entry is the `Background` one, it runs again whenever the theme changes the field colour, so the box follows light and dark |
| 2 | Windows | `EntryHandler.Mapper`, a new `ApexPostTextBoxStyle` entry | The WinUI `TextBox` gets `CornerRadius = 8` and a `SelectionHighlightColor` in the ApexPost navy instead of the Windows accent colour | Rounded fields like the Android ones and the cards, and selected text in the brand colour |

A first Windows attempt restyled the native `Button`'s hover and pressed colours by writing its `ButtonBackgroundPointerOver` / `ButtonBackgroundPressed` resources. The app then crashed at start-up inside `Microsoft.UI.Xaml.dll` (exception code `0xc000027b`). MAUI's own Windows button code already manages those resource keys, so the customisation was moved to the `TextBox`, which uses plain native properties.

The visible results are in the Milestone 2 checks: Android fields are flat rounded boxes with no underline; Windows fields have round corners.

## 3. XAML decisions

### 3.1 XAML compilation

[`ApexPost.Branch.csproj`](src/ApexPost.Branch/ApexPost.Branch.csproj) sets `<MauiXamlInflator>XamlC</MauiXamlInflator>`, so XAML compilation (XamlC) is on in every configuration, including Debug.

- **What it does:** at build time XamlC checks every XAML file and compiles it to IL, instead of shipping the XAML and parsing it when a page opens.
- **What we gain:** XAML mistakes (an unknown property, a missing resource type, a wrong markup extension) fail the build instead of crashing at runtime; pages open faster, because nothing is parsed at runtime; the app is smaller, because the XAML text is not embedded.
- **What it costs:** XAML Hot Reload does not work with XamlC. MAUI's advisory warning about that (`MAUI1001`) is suppressed in the project file with the reason.
- `XC0022` and `XC0025` (the advice to add `x:DataType`, and to compile bindings that set a `Source`) are also suppressed: compiled bindings are out of scope for this assignment.

The build runs with the solution's `TreatWarningsAsErrors=true` ([Directory.Build.props](Directory.Build.props)) and has no warnings on either target.

### 3.2 Resources, styles and themes

| File | Holds | Used with |
|---|---|---|
| [Resources/Styles/Colors.xaml](src/ApexPost.Branch/Resources/Styles/Colors.xaml) | Colours that never change: the ApexPost brand (`Primary`, `Secondary`), `ErrorColor`, and one colour per shipment status (`StatusCreatedColor` … `StatusFailedColor`) | `{StaticResource}` |
| [Resources/Themes/LightTheme.xaml](src/ApexPost.Branch/Resources/Themes/LightTheme.xaml) / [DarkTheme.xaml](src/ApexPost.Branch/Resources/Themes/DarkTheme.xaml) | The same seven keys with light and dark values: `PageBackgroundColor`, `SurfaceColor`, `InputBackgroundColor`, `PrimaryTextColor`, `SecondaryTextColor`, `BorderColor`, `AccentColor` | `{DynamicResource}` |
| [Resources/Styles/Styles.xaml](src/ApexPost.Branch/Resources/Styles/Styles.xaml) | The app's styles | Implicit, or `Style="{StaticResource …}"` |

**Styles.**

- **Implicit styles** (a `TargetType` and no key) apply to every control of that type: `ContentPage`, `Shell` (navigation bar colours), `Label`, `Button`, `Entry`, `Picker`, `ActivityIndicator`.
- **Explicit styles** (with an `x:Key`) apply only where a page asks for them: `TitleLabelStyle`, `SubtitleLabelStyle`, `CaptionLabelStyle`, `FieldErrorLabelStyle`, `BadgeLabelStyle`, `SecondaryButtonStyle`, `DangerButtonStyle`, `ChipButtonStyle`, `CardBorderStyle`, `BadgeBorderStyle`.
- **`BasedOn`:** a style starts from another one and changes only what differs. `BaseLabelStyle` → `CaptionLabelStyle` → `FieldErrorLabelStyle` is a three-level chain; the implicit `Button` style, `SecondaryButtonStyle`, `DangerButtonStyle` and `ChipButtonStyle` all build on `BaseButtonStyle`, and so share its `Disabled` visual state (grey background, white text).
- **Property-element syntax** sets a value that is too rich for an attribute, for example `<Setter Property="CornerRadius"><OnPlatform x:TypeArguments="x:Int32">…</OnPlatform></Setter>` and the `Disabled` visual state inside `BaseButtonStyle`.

**Light and dark themes, switched at runtime.** `App.xaml` merges `LightTheme` at start-up. [`App.ApplyTheme`](src/ApexPost.Branch/App.xaml.cs) removes the current theme dictionary and adds the other one; every `{DynamicResource PageBackgroundColor}` (and the other six keys) re-reads its value, so all open pages change at once. It also sets `Application.UserAppTheme`, so native parts such as the Windows title bar follow. The app starts in the device's theme. A `{StaticResource}` is read once and would not change, which is why only the fixed colours use it.

### 3.3 Markup extensions

| Extension | Example in the app | Purpose |
|---|---|---|
| `{StaticResource}` | `Style="{StaticResource TitleLabelStyle}"`, `{StaticResource Primary}` | Values that never change while the app runs |
| `{DynamicResource}` | `{DynamicResource PageBackgroundColor}` in `Styles.xaml` | Theme colours that change at runtime |
| `{Binding}` with a converter | `BackgroundColor="{Binding Status, Converter={StaticResource StatusToColor}}"` | A shipment status turned into its badge colour ([StatusToColorConverter](src/ApexPost.Branch/Converters/StatusToColorConverter.cs)) |
| `{Binding}` with a converter | `Text="{Binding ScanType, Converter={StaticResource EnumToText}}"` | An API name such as `OutForDelivery` shown as "Out for delivery" ([EnumToTextConverter](src/ApexPost.Branch/Converters/EnumToTextConverter.cs)); also the status Picker's `ItemDisplayBinding` |
| `{Binding}` with `StringFormat` | `{Binding WeightKg, StringFormat='{0:F2} kg'}`, `{Binding ScannedAtUtc.LocalDateTime, StringFormat='{0:dd MMM yyyy, HH:mm}'}` | A weight shown as "2.50 kg"; a scan time |
| `{x:Static}` | `{x:Static local:ApiEndpoints.BaseAddress}` on the sign-in and settings pages | A C# constant shown in XAML |
| `{OnPlatform}` | Button `CornerRadius` and label `FontSize` in `Styles.xaml`; the floating button's text, size and shape; the Picker title | Different values on Android and Windows |
| `{OnIdiom}` | Page padding `{OnIdiom Phone='16', Desktop='32', Default='24'}`; the dashboard and form `ColumnDefinitions` and each cell's `Grid.Row` / `Grid.Column`; `TitleLabelStyle` font size | Different values on a phone and a desktop |
| **Custom:** `{markup:StatusColor}` | `BackgroundColor="{markup:StatusColor Delivered}"` | [StatusColorExtension](src/ApexPost.Branch/MarkupExtensions/StatusColorExtension.cs): the badge colour of a status written in XAML, such as a fixed filter chip |

The converter and the custom extension share one colour lookup (`StatusToColorConverter.ColorFor`): the converter is for a **bound** status that changes with the data; the extension is for a status **written in the XAML**. Both read the `Status<Name>Color` keys from `Colors.xaml`, so a status has the same colour everywhere.

## 4. Data: IShipmentDataService

The assignment's data structure is used exactly as written: one interface and two implementations, with no other layer.

| Type | Role |
|---|---|
| [IShipmentDataService](src/ApexPost.Branch/Data/IShipmentDataService.cs) | One method per API call the screens need |
| [InMemoryShipmentDataService](src/ApexPost.Branch/Data/InMemoryShipmentDataService.cs) | Week 7: sample shipments and scans held in memory ([SampleShipments](src/ApexPost.Branch/Data/SampleShipments.cs)) |
| [ApiShipmentDataService](src/ApexPost.Branch/Data/ApiShipmentDataService.cs) | Week 8: the live API through the Week 4 typed client, for every call. **In use since Milestone 4** |

| Method | API call |
|---|---|
| `SignInAsync(staffId, password)` | `POST /api/v2/auth/token` |
| `SignOut()` | none: forgets the in-memory token |
| `ListShipmentsAsync(page, pageSize, status, city)` | `GET /api/v2/shipments?page=&pageSize=&status=&city=` |
| `GetShipmentAsync(trackingNumber)` | `GET /api/v2/shipments/{trackingNumber}` |
| `GetScansAsync(trackingNumber)` | `GET /api/v2/shipments/{trackingNumber}/scans` |
| `CreateShipmentAsync(request)` | `POST /api/v2/shipments` |
| `UpdateShipmentAsync(trackingNumber, request)` | `PUT /api/v2/shipments/{trackingNumber}` |
| `ChangeStatusAsync(trackingNumber, status)` | `PATCH /api/v2/shipments/{trackingNumber}/status` |
| `DeleteShipmentAsync(trackingNumber)` | `DELETE /api/v2/shipments/{trackingNumber}` |

**Models: the API's own types.** The app's models are the typed client's contract classes (`ShipmentResponse`, `RecipientResponse`, `LatestScanResponse`, `ScanResponse`, `ShipmentPageResponse`, `StaffTokenResponse`, `CreateShipmentRequest`, `UpdateShipmentRequest`), generated from the API's published contract [`contracts/v2.json`](contracts/v2.json). The in-memory service builds these same classes, so it returns the API's shapes by construction, and no mapping code is needed.

**Errors in the same form.** The in-memory service reports a refusal the way the typed client does: `ApiException<ProblemDetails>` or `ApiException<ValidationProblemDetails>` carrying the API's status code, title and detail. Screens therefore handle one kind of error for both services, and swapping the services changes no page.

**What the in-memory service imitates** (it stands in for the API; it adds no rule of its own):

| Case | Answer, as the API gives it |
|---|---|
| Unknown staff ID or empty password | 401 "The staff ID or password is incorrect." (any password is accepted for the two demo IDs; the real password check is the API's) |
| Any call before sign-in | 401 |
| `demo-staff-01` (role `Staff`) creating, editing or deleting | 403 (writes need the `Admin` role) |
| Any status change | 403 (the API allows it for the `Courier` role only) |
| Unknown tracking number | 404 "Shipment not found." |
| Creating an existing tracking number | 409 |
| Deleting a shipment that is not `Created` | 409 |
| A required field left empty on create or edit | 400 with the field's name as the error key |
| Paging and filters | Exact status; exact city after trimming, ignoring case; ordered by tracking number, as the API's SQL query does |

Formats (tracking number pattern, E.164 phone, the 0.1–70 kg range) are checked only by the live API; they are not copied into the app.

The service is created once in [`App.xaml.cs`](src/ApexPost.Branch/App.xaml.cs) and passed to each ViewModel through its constructor (no DI container).

### 4.1 The live API: ApiShipmentDataService

[ApiShipmentDataService](src/ApexPost.Branch/Data/ApiShipmentDataService.cs) implements the same interface with the typed client `ApexPostApiClient` (generated from [`contracts/v2.json`](contracts/v2.json)). The app has no raw HTTP code anywhere.

| Concern | How |
|---|---|
| Base address | One `HttpClient` with `BaseAddress = ApiEndpoints.BaseAddress` (Windows `https://localhost:7280/`, Android emulator `http://10.0.2.2:5280/`, chosen at build time) |
| JWT on every call | `SignInAsync` calls `CreateStaffTokenAsync`, then sets the token as the `HttpClient`'s default `Authorization: Bearer` header, so every later call carries it. The token lives only in memory, for the session; `SignOut` removes the header |
| Refusals | Not caught: the typed client throws `ApiException<ValidationProblemDetails>` (400) or `ApiException<ProblemDetails>` (401, 403, 404, 409, 429) with the API's status code and message, exactly the form the in-memory service uses, so the ViewModels handle both alike. A 401 or 403 is never worked around |
| Network failure | No answer within 30 seconds, or no connection at all: "Can't reach the server." with Retry. The exception differs by platform, and [ApiError](src/ApexPost.Branch/Data/ApiError.cs) treats all three alike: `HttpRequestException` (Windows, connection refused), `WebException` (Android: the platform HTTP handler reports a dropped connection as `System.Net.WebException` around a `Java.Net.SocketException`), and `TaskCanceledException` (the 30-second timeout, both platforms) |
| Package | None added: `HttpClient` and the typed client only |

**The one-line switch (Week 8).** Moving the whole app from sample data to the live API changed this one line in [App.xaml.cs](src/ApexPost.Branch/App.xaml.cs), and no page or ViewModel:

```diff
-	private readonly IShipmentDataService dataService = new InMemoryShipmentDataService();
+	private readonly IShipmentDataService dataService = new ApiShipmentDataService();
```

`InMemoryShipmentDataService` stays in the project, as the assignment's design has both services behind one interface; switching back is the same one line.

### 4.2 Verified against the live API

Every flow and every response the assignment lists was run against the live API on 2026-12-19, on Windows (over HTTPS) and on the Android emulator (Pixel 7, Android API 36, over HTTP; see [README](README.md#apexpost-branch-app-weeks-7-8)). The API's own request log, trimmed to the request lines, is in [`docs/week7-8/logs/`](docs/week7-8/logs/); the screenshots are listed in [§10](#10-evidence-screenshots-and-logs). Each screenshot can be matched to its request by the time in the log.

| Flow / response | What the API answered | What the app showed | Verified on |
|---|---|---|---|
| Sign-in, wrong password | `POST /api/v2/auth/token` 401 | "The staff ID or password is incorrect." | Windows, Android |
| Sign-in | 200 with the JWT | The Shell, with the real staff name and role in the flyout header | Windows, Android |
| Sign-in, too many attempts | five 401s, then 429 | "Too many attempts. Please wait a minute and try again." | Windows (the limit is per client address, the same for both platforms) |
| Dashboard | four `GET /api/v2/shipments?status=&pageSize=1` 200 | All 28, In transit 5, Delivered 6, Failed 0 | Windows, Android |
| List, filter, paging, search | `GET /api/v2/shipments?...` 200; `GET /api/v2/shipments/{n}` 200 for Find | 28 shipments in 3 pages; status chips; city filter (Pune: 4); Find opens the shipment | Windows, Android |
| Details and scans | `GET /api/v2/shipments/{n}` and `.../scans` 200 (APX-90000021 on Windows, APX-90000009 on Android) | The overview and the real courier scans | Windows, Android |
| Find an unknown tracking number | `GET /api/v2/shipments/APX-99999999` 404 | "Shipment not found." | Windows, Android |
| Create with invalid fields | `POST /api/v2/shipments` 400 | The API's messages under the tracking number, phone and weight fields | Windows, Android |
| Create a duplicate | `POST /api/v2/shipments` 409 | "Shipment APX-… already exists." (the ProblemDetails detail) | Windows, Android |
| Create, edit, delete a test shipment | `POST` 201, `PUT` 200, `DELETE` 204 (APX-77000001 on Windows, APX-77000002 on Android) | The list and details refreshed after each; the shipment is gone again | Windows, Android |
| Delete a shipment that is no longer Created | `DELETE` 409 | "Shipment APX-90000022 is Delivered; only a Created shipment can be deleted." (Windows); "… APX-90000009 is InTransit; …" (Android) | Windows, Android |
| Status change (courier-only endpoint) | `PUT` 200, then `PATCH .../status` 403 | "The details were saved. The status was not changed: You don't have permission." | Windows, Android |
| Read-only staff creating | `POST /api/v2/shipments` 403 | "You don't have permission." | Windows, Android |
| Session expiry | API started with a one-minute token lifetime; after it (plus the API's one-minute clock skew), `GET /api/v2/shipments` 401 | The window root went back to sign-in with "Session expired. Please sign in again." | Windows, Android |
| API stopped | no connection | "Can't reach the server." with Retry; after the API restarted, Retry loaded the data again | Windows, Android |
| A courier scan from another front end | The Courier Console (Week 4) uploaded a scan for APX-77000001: `POST .../scans` 200 | The Branch App's Scan history showed it (Pickup, Pune branch counter, COURIER-DEMO-07) | Windows |

**A defect the Android run found, and its fix.** The first Android network-failure run showed "Something went wrong. Please try again." with no Retry button, where Windows showed "Can't reach the server.". A temporary log line showed why: on Android, a request on a connection the API had dropped fails with `System.Net.WebException` (with a `Java.Net.SocketException: Socket closed` inside), which `ApiError` did not yet recognise. `WebException` was added to the network-failure case in [ApiError.cs](src/ApexPost.Branch/Data/ApiError.cs) and the temporary line was removed. The Android network-failure and recovery screenshots were taken after the fix. The other screenshots were taken before it, and are unaffected: the fix changes only which message a network failure shows.

**Slow first sign-in after an API start.** In the Android runs the first sign-in after each API start took 10 seconds or more; once it passed the app's 30-second timeout, the API logged it as 499 (the client closed the request) the app (still without the fix above) showed "Something went wrong. Please try again.", and signing in again succeeded. Later sign-ins took 2–7 seconds on the emulator. The cause on the API side was not investigated, as the API is out of scope for this assignment.

## 5. What the API does not support

The assignment asks for these items to be recorded rather than worked around in the app. No back-end change is made.

| Screen need | What the API offers | What the app does |
|---|---|---|
| A "shipments today" card | Shipments have no creation date and the list has no date filter | The closest equivalent the API allows (added after the trainer's Weeks 7–8 review): an **All shipments** card (the `totalCount` of `GET /api/v2/shipments`) and a **Created** card (`?status=Created`, the status every new shipment starts with), next to In transit, Delivered and Failed, each the `totalCount` with a status filter. A note under the cards says that "today" needs a creation date or a date filter, which the API does not have ([screenshot](docs/week7-8/windows/windows-light-02-dashboard-created-card.png)) |
| A search box | The list filters only by `status` and an exact `city`; there is no text search | Two searches the API supports: an **exact tracking-number lookup** (`GET /api/v2/shipments/{trackingNumber}`, which opens the shipment or shows "Shipment not found.") and the **city filter** (`?city=`, an exact city name), combined with the status chips |
| Changing a shipment's status | `PATCH …/status` requires the `Courier` role; a staff sign-in is `Admin` or `Staff` | The edit form offers a status Picker; on Save the details are saved and the API's 403 for the status change is shown as "The details were saved. The status was not changed: You don't have permission." |
| A branch Picker on the create/edit form | Shipments have no branch field; the sign-in response has no branch either | A **Branch** Picker that is disabled, showing "Not stored by the API", with the reason under it (added after the trainer's Weeks 7–8 review). A working Picker would offer a value the API cannot store, and the app has no branch of the signed-in member of staff to show. A branch is not mapped to the recipient's city, which means something else ([screenshot](docs/week7-8/windows/windows-light-06-create-branch-disabled.png)) |
| The Android emulator over HTTP | The API redirects plain HTTP to HTTPS (`UseHttpsRedirection`) whenever it knows an HTTPS port | The API is started with an HTTP-only address for the emulator, without changing any API file; the redirect then has no HTTPS port to send to and passes the request on ([README](README.md#apexpost-branch-app-weeks-7-8)) |

## 6. Screens, layouts and controls

All screens are XAML pages in [`Views/`](src/ApexPost.Branch/Views/), each with the hierarchy page → layout → controls. Since Milestone 3 every screen binds to its ViewModel; the MVVM structure is in [§9](#9-mvvm-structure).

### 6.1 Layout choice per screen

| Screen | File | Layouts, and why each is the right choice there |
|---|---|---|
| Sign-in | [SignInPage.xaml](src/ApexPost.Branch/Views/SignInPage.xaml) | **VerticalStackLayout** for the form, because the fields simply follow one another; **HorizontalStackLayout** for the logo and title row; **ScrollView** so the form stays reachable when the Android keyboard covers the lower half |
| Dashboard | [DashboardPage.xaml](src/ApexPost.Branch/Views/DashboardPage.xaml) | **Grid** for the four statistic cards, which align in rows and columns (2 × 2 on a phone, 4 in a row on a desktop); a second **Grid** with the same columns for the quick actions, so they line up with the cards; **ScrollView** around the page for small phones (it holds no CollectionView) |
| Shipments list | [ShipmentsPage.xaml](src/ApexPost.Branch/Views/ShipmentsPage.xaml) | **AbsoluteLayout** as the root, so the floating "New shipment" button sits over the bottom-right corner of the page, in the free right end of the paging row (paging is kept to the left), so it never covers a shipment; a **Grid** inside it stacks the search rows, chips, list and paging row and gives the list the remaining height (`*`); **FlexLayout** for the status chips, which wrap on a phone. On a short window (a phone in landscape) a visual state with an `AdaptiveTrigger` moves the filters, in their own ScrollView, to the left of the list. The list is never inside a ScrollView, because the **CollectionView** scrolls itself |
| Shipment details | [ShipmentDetailsPage.xaml](src/ApexPost.Branch/Views/ShipmentDetailsPage.xaml) | **Grid** for the header, the "Overview / Scan history" switch and a content host that takes the remaining height; the overview ([ShipmentOverviewView](src/ApexPost.Branch/Views/ShipmentOverviewView.xaml)) is a label/value **Grid** in a **ScrollView**; the scan history ([ShipmentScansView](src/ApexPost.Branch/Views/ShipmentScansView.xaml)) is a CollectionView shown in place of it, so no CollectionView is ever inside a ScrollView |
| Create / edit shipment | [ShipmentEditPage.xaml](src/ApexPost.Branch/Views/ShipmentEditPage.xaml) | **ScrollView**, because the form is taller than a phone screen; a **Grid** aligns the fields (one column on a phone, two on a desktop); each field is a small **VerticalStackLayout** (label, input, the API's message for that field); **HorizontalStackLayout** for Save, Cancel and the busy indicator |
| Settings | [SettingsPage.xaml](src/ApexPost.Branch/Views/SettingsPage.xaml) | **VerticalStackLayout** of cards, because the settings simply follow one another; a **Grid** in the theme card puts the label on the left and the Switch on the right edge |

Dashboard, Shipments and Settings wrap that content in a two-row **Grid**: the content in the `*` row and the floating bottom bar in the `Auto` row below, so the bar never covers the content.

**Phone and desktop.** `{OnIdiom}` changes the dashboard's and the form's `ColumnDefinitions` and each cell's `Grid.Row` / `Grid.Column`, the page padding and the title size; the sign-in card and the form are limited in width (`MaximumWidthRequest`) so they do not stretch across a desktop window.

### 6.2 Controls on each screen

| Screen | Controls and how they are used |
|---|---|
| Sign-in | Staff ID `Entry` (`Keyboard="Plain"`, no spell check or prediction, `ReturnType="Next"` moves to the password); password `Entry` (`IsPassword`, `ReturnType="Go"` with `ReturnCommand` bound to `SignInCommand`); the **Sign in** `Button` is disabled until both fields are filled (`CanExecute`); a message for wrong credentials (401), too many attempts (429) or an unreachable API; an `ActivityIndicator` bound to `IsBusy` |
| Dashboard | Five `StatCard`s (All shipments, Created, In transit, Delivered, Failed) bound to the counts, with a note that "shipments today" needs an API date filter; three quick-action `Button`s (Shipments, New shipment, Settings) bound to navigation commands; a **Refresh** toolbar item; an error line with **Retry** for a network failure; the bottom bar |
| Shipments list | Tracking-number `Entry` + **Find**; city `Entry` + **Filter** / **Clear**; the status chips, generated from `StatusFilters` with `BindableLayout` (the selected one filled with its status colour by a `DataTrigger`); a `CollectionView` with an `ItemTemplate` (tracking number, recipient, city, weight and a `StatusBadge`), an `EmptyView`, and `SelectionChangedCommand` that opens the details; **Previous** / **Next** paging with "Page x of y" (each disabled when it does not apply); the floating "New shipment" button; the bottom bar |
| Shipment details | Header with a `StatusBadge`; **Overview** / **Scan history** buttons bound to commands, the active one filled by a `DataTrigger`; the content host; an **Edit** toolbar item |
| Create / edit | `Entry` fields two-way bound to the ViewModel: tracking number (create only), recipient name, phone (`Keyboard="Telephone"`), address, city and weight (`Keyboard="Numeric"`); a status `Picker` (edit only, items shown through `EnumToText`, `SelectedItem` two-way); a disabled branch `Picker` with the reason it cannot be used (§5); the API's validation message under each field; **Save** (disabled until the required fields are filled), **Cancel**, and **Delete** with a confirmation dialog (edit only) |
| Settings | The dark-theme `Switch` (`IsToggled` two-way bound), the API address in use, the signed-in member of staff, **Sign out**; the bottom bar |

### 6.3 Reusable controls (ContentView with BindableProperty)

| Control | Bindable properties | Used on |
|---|---|---|
| [StatusBadge](src/ApexPost.Branch/Controls/StatusBadge.xaml.cs) | `Status` (`ShipmentStatus`): its `propertyChanged` callback sets the badge colour (`StatusToColorConverter.ColorFor`) and text (`EnumToTextConverter.TextFor`) | Shipments list items, the details header and the overview table, e.g. `<controls:StatusBadge Status="{Binding Status}" />` |
| [StatCard](src/ApexPost.Branch/Controls/StatCard.xaml.cs) | `Title`, `Value`, `AccentColor`; its inner labels bind to the card itself (`Source={x:Reference Card}`), so it works inside any page's `BindingContext` | The four dashboard cards, `Value="{Binding AllCount}"` and so on |
| [BottomBar](src/ApexPost.Branch/Controls/BottomBar.xaml.cs) | `ActiveRoute` (`string`): its `propertyChanged` callback highlights the item for that route | Dashboard, Shipments and Settings, e.g. `<controls:BottomBar ActiveRoute="shipments" />` (see [§8.3](#83-the-floating-bottom-bar)) |

### 6.4 Platform-specific styling: Android and Windows

| # | What differs | Android | Windows | Where |
|---|---|---|---|---|
| 1 | Button corner radius | 22: pill-shaped (Material) | 4: square-ish (Fluent) | `BaseButtonStyle` in [Styles.xaml](src/ApexPost.Branch/Resources/Styles/Styles.xaml), `OnPlatform` |
| 2 | The floating "New shipment" button | A round 56 × 56 "+" (the Android floating action button) | A labelled "+  New shipment" button | [ShipmentsPage.xaml](src/ApexPost.Branch/Views/ShipmentsPage.xaml), `OnPlatform` on text, size and corner radius (its margin follows the page padding, by `OnIdiom`) |
| 3 | Body text size | 14 | 15 (read at desk distance) | `BaseLabelStyle`, `OnPlatform` |
| 4 | Picker title | Shown (it heads the Android picker dialog) | Empty (WinUI would repeat the label as a header) | [ShipmentEditPage.xaml](src/ApexPost.Branch/Views/ShipmentEditPage.xaml) |

The two handler customisations ([§2.1](#21-the-apps-two-handler-customisations)) add further native differences: flat rounded fields on Android, rounded `TextBox` corners and a navy selection colour on Windows.

## 7. Screens and the API endpoints they call

Only ViewModels call `IShipmentDataService`; pages never do. Since Milestone 4 every call goes to the live API through `ApiShipmentDataService` (§4.1).

| Screen | ViewModel and command | Data-service call | API endpoint (v2) | Responses the screen handles |
|---|---|---|---|---|
| Sign-in | `SignInViewModel.SignInCommand` | `SignInAsync` | `POST /api/v2/auth/token` | 401 wrong credentials, 429 too many attempts, network failure |
| Dashboard | `DashboardViewModel.LoadCommand` | `ListShipmentsAsync(1, 1, status, null)` × 4 | `GET /api/v2/shipments?status=&pageSize=1` (the `totalCount`) | Loading indicator, network failure with Retry, 401 |
| Shipments list | `ShipmentsViewModel.LoadCommand` (and the filter and paging commands), `FindCommand` | `ListShipmentsAsync(page, 10, status, city)`, `GetShipmentAsync` | `GET /api/v2/shipments?status=&city=&page=&pageSize=`, `GET /api/v2/shipments/{trackingNumber}` | Empty result, paging, 404 for Find, network failure with Retry, 401 |
| Shipment details | `ShipmentDetailsViewModel.LoadCommand` | `GetShipmentAsync`, `GetScansAsync` | `GET /api/v2/shipments/{trackingNumber}`, `GET /api/v2/shipments/{trackingNumber}/scans` | 404, network failure with Retry, 401 |
| Create shipment | `ShipmentEditViewModel.SaveCommand` (no shipment) | `CreateShipmentAsync` | `POST /api/v2/shipments` | 400 next to the fields, 403, 409 duplicate tracking number |
| Edit shipment | `ShipmentEditViewModel.SaveCommand` (with a shipment) | `UpdateShipmentAsync`, then `ChangeStatusAsync` if the status was changed | `PUT /api/v2/shipments/{trackingNumber}`, `PATCH /api/v2/shipments/{trackingNumber}/status` | 400 next to the fields, 403, 404, 409 |
| Delete shipment (edit form) | `ShipmentEditViewModel.DeleteCommand` | `DeleteShipmentAsync` | `DELETE /api/v2/shipments/{trackingNumber}` | 403, 404, 409 when the status is no longer Created |
| Settings / Sign out | `SettingsViewModel.SignOutCommand` | `SignOut` (through `App.EndSession`) | none: forgets the in-memory token | — |

[`ApiError.From`](src/ApexPost.Branch/Data/ApiError.cs) turns each refusal into the message the assignment specifies: 400 "Please correct the highlighted fields." plus a message per field; 401 "Session expired. Please sign in again." (the sign-in page shows "The staff ID or password is incorrect." instead); 403 "You don't have permission."; 404 "Shipment not found."; 409 the ProblemDetails message; 429 "Too many attempts."; no answer "Can't reach the server." with a Retry button.

## 8. Navigation: Shell, stack, content switching and bottom bar

The techniques are those of the assignment's Part 6. There is no navigation service and no Shell route registration or query parameters (all out of scope): ViewModels navigate with `Shell.Current` directly and pass data through page constructors.

### 8.1 Navigation map

```
App start ─► SignInPage (window root)
                │ sign-in succeeds: App.StartSession → window root = AppShell
                ▼
AppShell (flyout; header = signed-in member of staff)
 ├─ //dashboard    DashboardPage ............ bottom bar (ActiveRoute="dashboard")
 ├─ //shipments    ShipmentsPage ............ bottom bar (ActiveRoute="shipments")
 │                   │ PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(dataService, shipment)))
 │                   ▼
 │                 ShipmentDetailsPage ...... content switching: Overview ⇄ Scan history
 │                   │ PushAsync(new ShipmentEditPage(new ShipmentEditViewModel(dataService, shipment)))
 │                   ▼
 │                 ShipmentEditPage (edit) .. Save → PopAsync (details reloads)
 │                                            Delete → PopToRootAsync (list reloads)
 ├─ //newshipment  ShipmentEditPage (create)  Save / Cancel → GoToAsync("//shipments")
 └─ //settings     SettingsPage ............. bottom bar (ActiveRoute="settings")
                     │ Sign out, or any 401 anywhere: App.EndSession → window root = SignInPage
                     ▼
                   SignInPage with "You have signed out." / "Session expired. Please sign in again."
```

| Technique | Where | How |
|---|---|---|
| Sign-in to Shell | [App.xaml.cs](src/ApexPost.Branch/App.xaml.cs) `StartSession` / `EndSession` | The window's root page is replaced: sign-in → `AppShell` after a successful sign-in; `AppShell` → a new `SignInPage` on sign out or on a 401 (`ViewModelBase.RunAsync` calls `App.EndSession` for any 401 except on the sign-in screen). Back cannot return across the switch. The Shell is never wrapped in a `NavigationPage` |
| Flyout with header and routes | [AppShell.xaml](src/ApexPost.Branch/AppShell.xaml) | A flyout header bound to the sign-in result (name, staff ID, role) and four `FlyoutItem`s with `Route="dashboard"`, `"shipments"`, `"newshipment"`, `"settings"`. `FlyoutBehavior` is `Flyout` (menu button) on a phone and `Locked` (always open) on a desktop |
| Absolute routes in code | Dashboard quick actions, the list's floating button, the create form, the bottom bar | `Shell.Current.GoToAsync("//shipments")`, `"//newshipment"`, `"//settings"`, `"//dashboard"`: the strings are exactly the FlyoutItem routes |
| Stack navigation with constructor passing | `ShipmentsViewModel.OpenShipmentAsync`, `ShipmentDetailsViewModel.EditAsync` | `Shell.Current.Navigation.PushAsync(new ShipmentDetailsPage(new ShipmentDetailsViewModel(dataService, shipment)))`: the selected shipment is passed through the ViewModel's constructor, and the ViewModel through the page's |
| Return and refresh | `ShipmentEditViewModel` | After a successful save, `PopAsync` back to the details; after a delete, `PopToRootAsync` back to the list. The list, the details and the dashboard read the data again each time they appear (see [§9.3](#93-what-is-left-in-code-behind)) |
| Content switching | [ShipmentDetailsPage.xaml](src/ApexPost.Branch/Views/ShipmentDetailsPage.xaml) | See §8.2 |
| Custom bottom bar | [BottomBar](src/ApexPost.Branch/Controls/BottomBar.xaml) | See §8.3 |

**Page creation without a DI container.** [AppShell.xaml.cs](src/ApexPost.Branch/AppShell.xaml.cs) gives each `ShellContent` a `DataTemplate` that builds the page with its ViewModel and the one data service, for example `new DataTemplate(() => new ShipmentsPage(new ShipmentsViewModel(dataService)))`; each page is created the first time its item is opened.

### 8.2 Content switching on the details page

The header has two buttons, **Overview** and **Scan history**, bound to `ShowOverviewCommand` and `ShowScansCommand`, which set `IsScansSelected`. The content host is a `ContentView` with two `DataTrigger`s on `IsScansSelected`: `False` sets its `Content` to the `ShipmentOverviewView`, `True` to the `ShipmentScansView`. Both views are page resources and inherit the page's `BindingContext` (the details ViewModel), so the overview binds `Shipment.*` and the scan list binds `Scans`. The active button is filled by a `DataTrigger` that swaps its `Style`. No code-behind is involved.

### 8.3 The floating bottom bar

[BottomBar](src/ApexPost.Branch/Controls/BottomBar.xaml) is a `ContentView` (not a Shell `TabBar`): a rounded card with a shadow and margins, floating at the bottom of Dashboard, Shipments and Settings. Its `ActiveRoute` bindable property is the route of the page it is on. When `ActiveRoute` changes, the matching item gets `BottomBarActiveItemStyle` (filled) and the others `BottomBarItemStyle`. Its three buttons share `NavigateCommand`, which calls `Shell.Current.GoToAsync("//" + route)` unless the route is the active one, so tapping the current page's item does nothing. (Shell's own tab bar is hidden: `Shell.TabBarIsVisible="False"`.)

## 9. MVVM structure

### 9.1 From the page to the API

```
View (XAML page)                     SignInPage, DashboardPage, ShipmentsPage, ...
   │  data binding: {Binding ...} one-way for display, two-way for input;
   │  commands: Command="{Binding SaveCommand}", SelectionChangedCommand, ReturnCommand
   ▼
ViewModel                            SignInViewModel, DashboardViewModel, ShipmentsViewModel,
   │  state (ObservableObject),      ShipmentDetailsViewModel, ShipmentEditViewModel, SettingsViewModel
   │  commands (AsyncRelayCommand / RelayCommand), IsBusy, ErrorMessage, field errors
   │  async calls through RunAsync
   ▼
IShipmentDataService                 created once in App, passed to each ViewModel's constructor
   ├─ InMemoryShipmentDataService    (Week 7 sample data)
   └─ ApiShipmentDataService         (Week 8, in use: the live API)
         │ uses
         ▼
ApexPost.Client (typed client) ──HTTPS / Bearer JWT──► ApexPost.Api (v2)
```

| Layer | Holds | Files |
|---|---|---|
| Views | XAML only, plus the constructor that sets the `BindingContext` (see §9.3) | [`Views/`](src/ApexPost.Branch/Views/), [`AppShell.xaml`](src/ApexPost.Branch/AppShell.xaml) |
| ViewModels | The state and the behaviour of each screen: one ViewModel per screen | [`ViewModels/`](src/ApexPost.Branch/ViewModels/) |
| Models | The data: the typed client's contract classes (§4) | `ApexPost.Client` |
| Data service | The only way to the API; used only by ViewModels | [`Data/`](src/ApexPost.Branch/Data/) |

### 9.2 The app's own MVVM building blocks (no MVVM package)

| Type | What it does |
|---|---|
| [ObservableObject](src/ApexPost.Branch/Mvvm/ObservableObject.cs) | Implements `INotifyPropertyChanged`. `SetProperty(ref field, value)` stores a new value and raises `PropertyChanged` only when the value really changes; `[CallerMemberName]` supplies the property name |
| [RelayCommand](src/ApexPost.Branch/Mvvm/RelayCommand.cs) | `ICommand` for synchronous actions (content switching, the status chips, sign out), with `CanExecute`, `CanExecuteChanged` and `RaiseCanExecuteChanged()` |
| [AsyncRelayCommand](src/ApexPost.Branch/Mvvm/AsyncRelayCommand.cs) | `ICommand` for asynchronous actions (sign-in, load, refresh, find, save, delete, navigation). While its task runs, `CanExecute` returns `false`: a bound button is disabled and a second execution is ignored, so a double tap cannot create two shipments. `RaiseCanExecuteChanged()` is called when it starts and when it finishes |
| [ViewModelBase](src/ApexPost.Branch/ViewModels/ViewModelBase.cs) | `IsBusy`, `ErrorMessage` and `IsNetworkError` for every screen, and `RunAsync`, which wraps each data-service call: it sets `IsBusy`, turns an exception into a readable message with [ApiError](src/ApexPost.Branch/Data/ApiError.cs) (so no API error crashes the app), and ends the session on a 401 |

**Validation with CanExecute.** `SignInCommand` can execute only when the staff ID and the password are filled; `SaveCommand` only when the required fields are filled. Each property setter calls `RaiseCanExecuteChanged()`, so the button enables itself as the user types. Commands also depend on `IsBusy` (`OnBusyChanged` re-checks them), so Save and Delete cannot run at the same time. The API stays the final judge: its 400 messages are put next to the matching fields (`ShipmentEditViewModel.RecipientPhoneError` and so on, shown by labels whose `IsVisible` uses `IsNotEmptyConverter`).

**Lists use `ObservableCollection`.** `ShipmentsViewModel.Shipments`, `ShipmentsViewModel.StatusFilters` and `ShipmentDetailsViewModel.Scans` are each one collection for the screen's lifetime, cleared and refilled, so the `CollectionView`s update in place and show their `EmptyView` when empty.

**Binding modes.** Display values are `Mode=OneWay` (labels, the flyout header, the counts); inputs are `Mode=TwoWay` (every form `Entry`, the status `Picker`'s `SelectedItem`, the theme `Switch`'s `IsToggled`, the list's `SelectedItem`).

**Item taps through a command.** The shipments `CollectionView` binds `SelectedItem` two-way and `SelectionChangedCommand` to `OpenShipmentCommand`; the command opens the shipment and clears the selection, so the same shipment can be opened again.

### 9.3 What is left in code-behind

| File | Code | Why it is allowed |
|---|---|---|
| Every page | `InitializeComponent()` and `BindingContext = viewModel`, and nothing else (apart from the one line below) | The assignment allows exactly these |
| [SignInPage.xaml.cs](src/ApexPost.Branch/Views/SignInPage.xaml.cs) | `OnStaffIdCompleted` moves the cursor to the password field | Purely visual (focus) |
| [AppShell.xaml.cs](src/ApexPost.Branch/AppShell.xaml.cs) | The flyout header's `BindingContext` and each item's page-and-ViewModel template | Setting binding contexts, as allowed |
| [BottomBar.xaml.cs](src/ApexPost.Branch/Controls/BottomBar.xaml.cs), [StatusBadge.xaml.cs](src/ApexPost.Branch/Controls/StatusBadge.xaml.cs), [StatCard.xaml.cs](src/ApexPost.Branch/Controls/StatCard.xaml.cs) | Bindable properties and the controls' own visual updates | A reusable control defines its own properties; these are not screens |

**Loading when a page appears, without code-behind.** Dashboard, Shipments and Details must read their data again each time they appear (after a save, a delete, or a return through the flyout or the Back button). MAUI pages have no Appearing command to bind to, so instead of an `OnAppearing` override in code-behind each page declares it in XAML:

```xml
<ContentPage.Behaviors>
    <behaviors:LoadOnAppearingBehavior Command="{Binding LoadCommand}" />
</ContentPage.Behaviors>
```

[LoadOnAppearingBehavior](src/ApexPost.Branch/Behaviors/LoadOnAppearingBehavior.cs) is a small `Behavior<Page>` written for the app (no behaviours package): it follows its page's `BindingContext`, listens to `Appearing` and runs the bound command if `CanExecute` allows it, so a load that is still running is never started twice. The loading itself stays in the ViewModels' `LoadCommand`. Checked live on Android and Windows: each appearance makes exactly one load (the dashboard's four counts, the list's one page, the details' shipment and scans), and returning from the details page reloads the list once ([request log](docs/week7-8/logs/api-final-polish-requests.txt)).

**One known trade-off.** ViewModels reach the UI framework in three places: `Shell.Current` for navigation, `Shell.Current.DisplayAlertAsync` for the delete confirmation, and `App.StartSession` / `App.EndSession` for the root switch. A navigation or dialog service would hide these behind interfaces, but both are out of scope for this assignment, so the direct calls are used and listed here.

**A MAUI detail met on the way.** A status chip that was disabled while a list loaded (by its `AsyncRelayCommand`) came back grey: the `Disabled` visual state and the selected-chip `DataTrigger` both set `BackgroundColor`, and MAUI did not restore it. The chips therefore use a `RelayCommand` without `CanExecute` that starts `LoadCommand`; `LoadCommand` keeps its own double-run guard.

## 10. Evidence: screenshots and logs

Every screenshot below was taken on 2026-12-19 against the live API with the seeded demo data, by the app built from this repository (the Windows app over HTTPS, the Android emulator over HTTP). None is a mock-up and none shows in-memory data. Each one can be matched to its requests by the time in the request logs. The Android screenshots are scaled to 540 × 1200 from the emulator's 1080 × 2400.

**Retaken after the final polish.** When the floating "New shipment" button moved to the free end of the paging row, every screenshot of the shipments list that showed the old position was taken again, with the same file name, so the links below are unchanged: `android-light-03-shipments`, `android-dark-03-shipments`, `android-light-err-404-not-found`, `android-light-list-city`, `android-light-list-page2`, `windows-light-03-shipments`, `windows-dark-03-shipments` and `windows-light-err-404-not-found` ([request log](docs/week7-8/logs/api-final-polish-requests.txt)). The three Windows ones are 1044 × 620 instead of 1280 × 688, because the test machine's desktop was smaller on that run. The two Android flow screenshots in §10.3 (after the edit, after the delete) record a create-edit-delete run and were kept: the list in `android-light-flow-deleted.png` still shows the button's earlier position over the list.

### 10.1 The eight screens, light and dark

| Screen | Windows | Android |
|---|---|---|
| 1. Sign-in | [light](docs/week7-8/windows/windows-light-01-sign-in.png) · [dark](docs/week7-8/windows/windows-dark-01-sign-in.png) | [light](docs/week7-8/android/android-light-01-sign-in.png) · [dark](docs/week7-8/android/android-dark-01-sign-in.png) |
| 2. Dashboard | [light](docs/week7-8/windows/windows-light-02-dashboard.png) · [dark](docs/week7-8/windows/windows-dark-02-dashboard.png) | [light](docs/week7-8/android/android-light-02-dashboard.png) · [dark](docs/week7-8/android/android-dark-02-dashboard.png) |
| 3. Shipments list | [light](docs/week7-8/windows/windows-light-03-shipments.png) · [dark](docs/week7-8/windows/windows-dark-03-shipments.png) | [light](docs/week7-8/android/android-light-03-shipments.png) · [dark](docs/week7-8/android/android-dark-03-shipments.png) |
| 4. Details: overview | [light](docs/week7-8/windows/windows-light-04-details-overview.png) · [dark](docs/week7-8/windows/windows-dark-04-details-overview.png) | [light](docs/week7-8/android/android-light-04-details-overview.png) · [dark](docs/week7-8/android/android-dark-04-details-overview.png) |
| 5. Details: scan history | [light](docs/week7-8/windows/windows-light-05-details-scans.png) · [dark](docs/week7-8/windows/windows-dark-05-details-scans.png) | [light](docs/week7-8/android/android-light-05-details-scans.png) · [dark](docs/week7-8/android/android-dark-05-details-scans.png) |
| 6. New shipment | [light](docs/week7-8/windows/windows-light-06-create.png) · [dark](docs/week7-8/windows/windows-dark-06-create.png) | [light](docs/week7-8/android/android-light-06-create.png) · [dark](docs/week7-8/android/android-dark-06-create.png) |
| 7. Edit shipment | [light](docs/week7-8/windows/windows-light-07-edit.png) · [dark](docs/week7-8/windows/windows-dark-07-edit.png) | [light](docs/week7-8/android/android-light-07-edit.png) · [dark](docs/week7-8/android/android-dark-07-edit.png) |
| 8. Settings | [light](docs/week7-8/windows/windows-light-08-settings.png) · [dark](docs/week7-8/windows/windows-dark-08-settings.png) | [light](docs/week7-8/android/android-light-08-settings.png) · [dark](docs/week7-8/android/android-dark-08-settings.png) |
| Flyout (phone) | The flyout is always open on desktop (visible in every Windows screenshot) | [light](docs/week7-8/android/android-light-flyout.png) · [dark](docs/week7-8/android/android-dark-flyout.png) |

### 10.2 The API's answers on screen

| Response | Windows | Android |
|---|---|---|
| 400 validation, messages under the fields | [400](docs/week7-8/windows/windows-light-err-400-validation.png) | [400](docs/week7-8/android/android-light-err-400-validation.png) |
| 401 wrong credentials | [401](docs/week7-8/windows/windows-light-err-401-wrong-credentials.png) | [401](docs/week7-8/android/android-light-err-401-wrong-credentials.png) |
| 401 session expired (one-minute token) | [401](docs/week7-8/windows/windows-light-err-401-session-expired.png) | [401](docs/week7-8/android/android-light-err-401-session-expired.png) |
| 403 read-only staff creating | [403](docs/week7-8/windows/windows-light-err-403-forbidden.png) | [403](docs/week7-8/android/android-light-err-403-forbidden.png) |
| 403 status change (courier-only) | [403](docs/week7-8/windows/windows-light-err-403-status-change.png) | [403](docs/week7-8/android/android-light-err-403-status-change.png) |
| 404 unknown tracking number | [404](docs/week7-8/windows/windows-light-err-404-not-found.png) | [404](docs/week7-8/android/android-light-err-404-not-found.png) |
| 409 duplicate tracking number | [409](docs/week7-8/windows/windows-light-err-409-conflict.png) | [409](docs/week7-8/android/android-light-err-409-conflict.png) |
| 409 delete refused (not Created) | [409](docs/week7-8/windows/windows-light-err-409-delete-not-created.png) | [409](docs/week7-8/android/android-light-err-409-delete-not-created.png) |
| 429 too many sign-in attempts | [429](docs/week7-8/windows/windows-light-err-429-too-many.png) | Not repeated (same API limit) |
| Network failure, with Retry | [retry](docs/week7-8/windows/windows-light-err-network-retry.png) | [retry](docs/week7-8/android/android-light-err-network-retry.png) · [after Retry](docs/week7-8/android/android-light-network-recovered.png) |

### 10.3 Flows across screens

| Flow | Evidence |
|---|---|
| Android: search, filter and paging | [city filter "Pune": 4 shipments](docs/week7-8/android/android-light-list-city.png) · [Next: page 2 of 3](docs/week7-8/android/android-light-list-page2.png) · [Find APX-90000020 opens its details](docs/week7-8/android/android-light-find-found.png); the In transit status chip opened the list the details screenshots come from (log 16:35:49) |
| Android: create APX-77000002 (201), edit it (PUT 200), delete it (204) | [after the edit](docs/week7-8/android/android-light-flow-replaced.png) · [after the delete, list back to 28](docs/week7-8/android/android-light-flow-deleted.png); the 201 is in the log, and the 404 screenshot lists the new shipment |
| Windows: a scan uploaded by the Courier Console appears in the Branch App | [Scan history](docs/week7-8/windows/windows-courier-scan-in-branch-app.png) · [console session](docs/week7-8/logs/courier-console-session.txt) |

### 10.4 Logs

| File | What it shows |
|---|---|
| [api-windows-requests.txt](docs/week7-8/logs/api-windows-requests.txt) | The API's request log for the Windows run, including the Courier Console's scan upload |
| [api-windows-expiry-requests.txt](docs/week7-8/logs/api-windows-expiry-requests.txt) | The Windows session-expiry run (one-minute tokens) |
| [api-windows-2-requests.txt](docs/week7-8/logs/api-windows-2-requests.txt) | The Windows 429 run |
| [api-android-requests.txt](docs/week7-8/logs/api-android-requests.txt) | The Android runs: main, session expiry, network failure and recovery |
| [courier-console-session.txt](docs/week7-8/logs/courier-console-session.txt) | The Courier Console session that uploaded the scan (no token shown) |
| [api-final-polish-requests.txt](docs/week7-8/logs/api-final-polish-requests.txt) | The final polish run on Android and Windows: the retaken list screenshots and one load per page appearance |
| [regression-test-run.txt](docs/week7-8/logs/regression-test-run.txt) | The full regression suite during Milestone 4: 1,831 passed, 0 failed |
| [regression-test-run-final.txt](docs/week7-8/logs/regression-test-run-final.txt) | The full regression suite after the final polish: 1,831 passed, 0 failed, 0 skipped |
| [build-final-clean.txt](docs/week7-8/logs/build-final-clean.txt) | `dotnet build ApexPost.slnx --no-incremental` after the final polish: 0 warnings, 0 errors, with the Branch App built for Android and Windows. Its "Sonar: … targets file not found" lines are informational messages from the SonarQube build integration (Week 6) when no analysis is running |

The regression suites test the rest of the solution (the API, Web app, admin panel, courier client and domain). No test project references `ApexPost.Branch`: automated tests are out of scope in the Weeks 7–8 brief, and the Branch App was verified by the live runs above, not by unit tests.

No log or screenshot contains a password or a token.

## Status by milestone

| Milestone | Scope | Status |
|---|---|---|
| 1. Foundation | Project, targets, platform address, data contract and in-memory data, resources, styles, themes, converter, custom markup extension | Done |
| 2. Screens (Week 7 checkpoint) | Every screen on in-memory data, all layouts, controls, handler customisations, platform styling, reusable controls, basic navigation; layout choice per screen | Done: checked on Windows and on the Android emulator, light and dark |
| 3. MVVM and Shell | ViewModels, commands, Shell navigation, content switching, bottom bar, sign-out and session expiry | Done: checked on Windows and on the Android emulator (on in-memory data; the 401 return to sign-in is checked live in Milestone 4) |
| 4. Live API and submission | `ApiShipmentDataService`, error handling, live screenshots, README, final review | Done: every flow and response verified against the live API on Windows and on the Android emulator, light and dark (§4.2, §10); one Android-only defect found and fixed (§4.2). Final polish: page loading moved from code-behind to a XAML behaviour (§9.3), the floating button no longer covers list rows (§6.1), two unused members removed; clean build and regression suite run again (§10.4) |
