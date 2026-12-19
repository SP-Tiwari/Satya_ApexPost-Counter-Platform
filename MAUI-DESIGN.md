# ApexPost Branch App: MAUI design

ApexPost Branch App is the .NET MAUI app branch staff use on the ApexPost API (v2). Staff sign in with their ApexPost account, see the day's dashboard, browse and search shipments, open a shipment and its scan history, and create, edit or delete shipments. The app holds no data of its own and adds no business rules: the API stays the single source of truth for validation, roles and statuses.

This document grows with each milestone. Sections for work that is not built yet are listed in [Status by milestone](#status-by-milestone) and are added when the work is done.

## Contents

1. [Project structure](#1-project-structure)
2. [How a control reaches the screen: handlers](#2-how-a-control-reaches-the-screen-handlers)
3. [XAML decisions](#3-xaml-decisions)
4. [Data: IShipmentDataService](#4-data-ishipmentdataservice)
5. [What the API does not support](#5-what-the-api-does-not-support)
6. [Status by milestone](#status-by-milestone)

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
├── MauiProgram.cs           app start-up: fonts
├── App.xaml(.cs)            app-wide resources; creates the data service once; runtime theme switch
├── ApiEndpoints.cs          the API base address per platform (#if ANDROID)
├── MainPage.xaml(.cs)       Milestone 1 foundation check (replaced by the real screens in Milestone 2)
├── Data/                    IShipmentDataService, InMemoryShipmentDataService, SampleShipments
├── Converters/              StatusToColorConverter
├── MarkupExtensions/        StatusColorExtension (custom markup extension)
├── Resources/               shared by both platforms
│   ├── AppIcon/             appicon.svg + appiconfg.svg (the ApexPost parcel mark)
│   ├── Splash/              splash.svg
│   ├── Images/              apexpost_logo.svg
│   ├── Fonts/               OpenSans Regular and Semibold
│   ├── Styles/              Colors.xaml (fixed colours), Styles.xaml (implicit, explicit and BasedOn styles)
│   └── Themes/              LightTheme.xaml, DarkTheme.xaml (the same keys, swapped at runtime)
└── Platforms/               platform-only code
    ├── Android/             MainActivity, MainApplication, AndroidManifest.xml, native colours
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

The same pattern applies to every control, for example `Button` → `ButtonHandler` → an Android `MaterialButton` or a WinUI `Button`. Because the mapper is a table, an app can add its own entry with `AppendToMapping` or replace one with `ModifyMapping` to change the native view on one platform; the app's two handler customisations are described in Milestone 2.

## 3. XAML decisions

### 3.1 XAML compilation

[`ApexPost.Branch.csproj`](src/ApexPost.Branch/ApexPost.Branch.csproj) sets `<MauiXamlInflator>XamlC</MauiXamlInflator>`, so XAML compilation (XamlC) is on in every configuration, including Debug.

- **What it does:** at build time XamlC checks every XAML file and compiles it to IL, instead of shipping the XAML and parsing it when a page opens.
- **What we gain:** XAML mistakes (an unknown property, a missing resource type, a wrong markup extension) fail the build instead of crashing at runtime; pages open faster, because nothing is parsed at runtime; the app is smaller, because the XAML text is not embedded.
- **What it costs:** XAML Hot Reload does not work with XamlC. MAUI's advisory warning about that (`MAUI1001`) is suppressed in the project file with the reason.
- `XC0022` (the advice to add `x:DataType` for compiled bindings) is also suppressed: compiled bindings are out of scope for this assignment.

The build runs with the solution's `TreatWarningsAsErrors=true` ([Directory.Build.props](Directory.Build.props)) and has no warnings on either target.

### 3.2 Resources, styles and themes

| File | Holds | Used with |
|---|---|---|
| [Resources/Styles/Colors.xaml](src/ApexPost.Branch/Resources/Styles/Colors.xaml) | Colours that never change: the ApexPost brand (`Primary`, `Secondary`), `ErrorColor`, and one colour per shipment status (`StatusCreatedColor` … `StatusFailedColor`) | `{StaticResource}` |
| [Resources/Themes/LightTheme.xaml](src/ApexPost.Branch/Resources/Themes/LightTheme.xaml) / [DarkTheme.xaml](src/ApexPost.Branch/Resources/Themes/DarkTheme.xaml) | The same seven keys with light and dark values: `PageBackgroundColor`, `SurfaceColor`, `InputBackgroundColor`, `PrimaryTextColor`, `SecondaryTextColor`, `BorderColor`, `AccentColor` | `{DynamicResource}` |
| [Resources/Styles/Styles.xaml](src/ApexPost.Branch/Resources/Styles/Styles.xaml) | The app's styles | Implicit, or `Style="{StaticResource …}"` |

**Styles.**

- **Implicit styles** (a `TargetType` and no key) apply to every control of that type: `ContentPage`, `NavigationPage`, `Label`, `Button`, `Entry`, `Picker`, `ActivityIndicator`.
- **Explicit styles** (with an `x:Key`) apply only where a page asks for them: `TitleLabelStyle`, `SubtitleLabelStyle`, `CaptionLabelStyle`, `FieldErrorLabelStyle`, `BadgeLabelStyle`, `SecondaryButtonStyle`, `DangerButtonStyle`, `CardBorderStyle`, `BadgeBorderStyle`.
- **`BasedOn`:** a style starts from another one and changes only what differs. `BaseLabelStyle` → `CaptionLabelStyle` → `FieldErrorLabelStyle` is a three-level chain; the implicit `Button` style and `SecondaryButtonStyle` and `DangerButtonStyle` all build on `BaseButtonStyle`.
- **Property-element syntax** sets a value that is too rich for an attribute, for example `<Setter Property="CornerRadius"><OnPlatform x:TypeArguments="x:Int32">…</OnPlatform></Setter>` and the `Disabled` visual state inside `BaseButtonStyle`.

**Light and dark themes, switched at runtime.** `App.xaml` merges `LightTheme` at start-up. [`App.ApplyTheme`](src/ApexPost.Branch/App.xaml.cs) removes the current theme dictionary and adds the other one; every `{DynamicResource PageBackgroundColor}` (and the other six keys) re-reads its value, so all open pages change at once. It also sets `Application.UserAppTheme`, so native parts such as the Windows title bar follow. The app starts in the device's theme. A `{StaticResource}` is read once and would not change, which is why only the fixed colours use it.

### 3.3 Markup extensions

| Extension | Example in the app | Purpose |
|---|---|---|
| `{StaticResource}` | `Style="{StaticResource TitleLabelStyle}"`, `{StaticResource Primary}` | Values that never change while the app runs |
| `{DynamicResource}` | `{DynamicResource PageBackgroundColor}` in `Styles.xaml` | Theme colours that change at runtime |
| `{Binding}` with a converter | `BackgroundColor="{Binding Status, Converter={StaticResource StatusToColor}}"` | A shipment status turned into its badge colour ([StatusToColorConverter](src/ApexPost.Branch/Converters/StatusToColorConverter.cs)) |
| `{Binding}` with `StringFormat` | `{Binding WeightKg, StringFormat='{0:F2} kg'}` | A weight shown as "2.50 kg" |
| `{x:Static}` | `{x:Static local:ApiEndpoints.BaseAddress}` | A C# constant shown in XAML |
| `{OnPlatform}` | Button `CornerRadius` and label `FontSize` in `Styles.xaml` | Different values on Android and Windows |
| `{OnIdiom}` | Page padding `{OnIdiom Phone='16', Desktop='32', Default='24'}`, `TitleLabelStyle` font size | Different values on a phone and a desktop |
| **Custom:** `{markup:StatusColor}` | `BackgroundColor="{markup:StatusColor Delivered}"` | [StatusColorExtension](src/ApexPost.Branch/MarkupExtensions/StatusColorExtension.cs): the badge colour of a status written in XAML, such as a fixed filter chip |

The converter and the custom extension share one colour lookup (`StatusToColorConverter.ColorFor`): the converter is for a **bound** status that changes with the data; the extension is for a status **written in the XAML**. Both read the `Status<Name>Color` keys from `Colors.xaml`, so a status has the same colour everywhere.

## 4. Data: IShipmentDataService

The assignment's data structure is used exactly as written: one interface and two implementations, with no other layer.

| Type | Role |
|---|---|
| [IShipmentDataService](src/ApexPost.Branch/Data/IShipmentDataService.cs) | One method per API call the screens need |
| [InMemoryShipmentDataService](src/ApexPost.Branch/Data/InMemoryShipmentDataService.cs) | Week 7: sample shipments and scans held in memory ([SampleShipments](src/ApexPost.Branch/Data/SampleShipments.cs)) |
| `ApiShipmentDataService` | Week 8: the live API through the typed client (Milestone 4) |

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

The service is created once in [`App.xaml.cs`](src/ApexPost.Branch/App.xaml.cs) and passed to pages through their constructors. Switching to the live API in Week 8 changes that one line.

## 5. What the API does not support

The assignment asks for these items to be recorded rather than worked around in the app. No back-end change is made.

| Screen need | What the API offers | What the app does |
|---|---|---|
| A "shipments today" card | Shipments have no creation date and the list has no date filter | Decided in Milestone 2 and recorded here then |
| A search box | The list filters only by `status` and an exact `city`; there is no text search | Decided in Milestone 2 and recorded here then |
| Changing a shipment's status | `PATCH …/status` requires the `Courier` role; a staff sign-in is `Admin` or `Staff` | The app may offer the change; the API refuses it with 403, which the app shows as "You don't have permission" |
| A branch Picker on the create/edit form | Shipments have no branch field; the sign-in response has no branch either | Decided before Milestone 2 and recorded here then |
| The Android emulator over HTTP | The API redirects plain HTTP to HTTPS (`UseHttpsRedirection`) whenever it knows an HTTPS port | The API is started with an HTTP-only address for the emulator, without changing any API file; the redirect then has no HTTPS port to send to and passes the request on ([README](README.md#apexpost-branch-app-weeks-7-8)) |

## Status by milestone

| Milestone | Scope | Status |
|---|---|---|
| 1. Foundation | Project, targets, platform address, data contract and in-memory data, resources, styles, themes, converter, custom markup extension | Done |
| 2. Screens (Week 7 checkpoint) | Every screen on in-memory data, all layouts, controls, handler customisations, platform styling, reusable control, basic navigation; layout choice per screen | Pending |
| 3. MVVM and Shell | ViewModels, commands, Shell navigation, content switching, bottom bar, sign-out and session expiry | Pending |
| 4. Live API and submission | `ApiShipmentDataService`, error handling, live screenshots, README, final review | Pending |
