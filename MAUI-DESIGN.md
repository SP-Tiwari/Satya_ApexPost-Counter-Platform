# ApexPost Branch App: MAUI design

ApexPost Branch App is the .NET MAUI app branch staff use on the ApexPost API (v2). Staff sign in with their ApexPost account, see the day's dashboard, browse and search shipments, open a shipment and its scan history, and create, edit or delete shipments. The app holds no data of its own and adds no business rules: the API stays the single source of truth for validation, roles and statuses.

This document grows with each milestone. Sections for work that is not built yet are listed in [Status by milestone](#status-by-milestone) and are added when the work is done.

## Contents

1. [Project structure](#1-project-structure)
2. [How a control reaches the screen: handlers](#2-how-a-control-reaches-the-screen-handlers)
3. [XAML decisions](#3-xaml-decisions)
4. [Data: IShipmentDataService](#4-data-ishipmentdataservice)
5. [What the API does not support](#5-what-the-api-does-not-support)
6. [Screens, layouts and controls](#6-screens-layouts-and-controls)
7. [Screens and the API endpoints they call](#7-screens-and-the-api-endpoints-they-call)
8. [Navigation (Week 7)](#8-navigation-week-7)
9. [Status by milestone](#status-by-milestone)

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
├── App.xaml(.cs)            app-wide resources; creates the data service once; window root (sign-in / main); runtime theme switch
├── ApiEndpoints.cs          the API base address per platform (#if ANDROID)
├── HandlerCustomizations.cs the two handler-mapper customisations (#if ANDROID / #if WINDOWS)
├── Views/                   the screens (XAML pages) and the details page's two content views
├── Controls/                reusable ContentViews: StatusBadge, StatCard
├── Data/                    IShipmentDataService, InMemoryShipmentDataService, SampleShipments, ApiError
├── Converters/              StatusToColorConverter, EnumToTextConverter
├── MarkupExtensions/        StatusColorExtension (custom markup extension)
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

- **Implicit styles** (a `TargetType` and no key) apply to every control of that type: `ContentPage`, `NavigationPage`, `Label`, `Button`, `Entry`, `Picker`, `ActivityIndicator`.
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
| A "shipments today" card | Shipments have no creation date and the list has no date filter | The first card is **All shipments**: the `totalCount` of `GET /api/v2/shipments`. The other three cards (In transit, Delivered, Failed) are the `totalCount` with a status filter |
| A search box | The list filters only by `status` and an exact `city`; there is no text search | Two searches the API supports: an **exact tracking-number lookup** (`GET /api/v2/shipments/{trackingNumber}`, which opens the shipment or shows "Shipment not found.") and the **city filter** (`?city=`, an exact city name), combined with the status chips |
| Changing a shipment's status | `PATCH …/status` requires the `Courier` role; a staff sign-in is `Admin` or `Staff` | The edit form offers a status Picker; on Save the details are saved and the API's 403 for the status change is shown as "The details were saved. The status was not changed: You don't have permission." |
| A branch Picker on the create/edit form | Shipments have no branch field; the sign-in response has no branch either | **Left out.** The form keeps the status Picker; a branch Picker would offer a value the API cannot store. A branch is not mapped to the recipient's city, which means something else |
| The Android emulator over HTTP | The API redirects plain HTTP to HTTPS (`UseHttpsRedirection`) whenever it knows an HTTPS port | The API is started with an HTTP-only address for the emulator, without changing any API file; the redirect then has no HTTPS port to send to and passes the request on ([README](README.md#apexpost-branch-app-weeks-7-8)) |

## 6. Screens, layouts and controls

All screens are XAML pages in [`Views/`](src/ApexPost.Branch/Views/), each with the hierarchy page → layout → controls. In Week 7 their behaviour is in code-behind (allowed until the Week 8 MVVM refactor, Milestone 3).

### 6.1 Layout choice per screen

| Screen | File | Layouts, and why each is the right choice there |
|---|---|---|
| Sign-in | [SignInPage.xaml](src/ApexPost.Branch/Views/SignInPage.xaml) | **VerticalStackLayout** for the form, because the fields simply follow one another; **HorizontalStackLayout** for the logo and title row; **ScrollView** so the form stays reachable when the Android keyboard covers the lower half |
| Dashboard | [DashboardPage.xaml](src/ApexPost.Branch/Views/DashboardPage.xaml) | **Grid** for the four statistic cards, which align in rows and columns (2 × 2 on a phone, 4 in a row on a desktop); **FlexLayout** for the quick-action tiles, which wrap onto a new line on a narrow screen; **ScrollView** around the page for small phones (it holds no CollectionView) |
| Shipments list | [ShipmentsPage.xaml](src/ApexPost.Branch/Views/ShipmentsPage.xaml) | **AbsoluteLayout** as the root, so the floating "New shipment" button sits over the bottom-right corner of the list; a **Grid** inside it stacks the search rows, chips, list and paging row and gives the list the remaining height (`*`); **FlexLayout** for the status chips, which wrap on a phone; no ScrollView, because the **CollectionView** scrolls itself |
| Shipment details | [ShipmentDetailsPage.xaml](src/ApexPost.Branch/Views/ShipmentDetailsPage.xaml) | **Grid** for the header, the "Overview / Scan history" switch and a content host that takes the remaining height; the overview ([ShipmentOverviewView](src/ApexPost.Branch/Views/ShipmentOverviewView.xaml)) is a label/value **Grid** in a **ScrollView**; the scan history ([ShipmentScansView](src/ApexPost.Branch/Views/ShipmentScansView.xaml)) is a CollectionView shown in place of it, so no CollectionView is ever inside a ScrollView |
| Create / edit shipment | [ShipmentEditPage.xaml](src/ApexPost.Branch/Views/ShipmentEditPage.xaml) | **ScrollView**, because the form is taller than a phone screen; a **Grid** aligns the fields (one column on a phone, two on a desktop); each field is a small **VerticalStackLayout** (label, input, the API's message for that field); **HorizontalStackLayout** for Save, Cancel and the busy indicator |
| Settings | [SettingsPage.xaml](src/ApexPost.Branch/Views/SettingsPage.xaml) | **VerticalStackLayout** of cards, because the settings simply follow one another; a **Grid** in the theme card puts the label on the left and the Switch on the right edge |

**Phone and desktop.** `{OnIdiom}` changes the dashboard's and the form's `ColumnDefinitions` and each cell's `Grid.Row` / `Grid.Column`, the page padding and the title size; the sign-in card and the form are limited in width (`MaximumWidthRequest`) so they do not stretch across a desktop window.

### 6.2 Controls on each screen

| Screen | Controls and how they are used |
|---|---|
| Sign-in | Staff ID `Entry` (`Keyboard="Plain"`, no spell check or prediction, `ReturnType="Next"` moves to the password); password `Entry` (`IsPassword`, `ReturnType="Go"` signs in); the **Sign in** `Button` is disabled until both fields are filled; a message for wrong credentials (401), too many attempts (429) or an unreachable API; an `ActivityIndicator` while signing in |
| Dashboard | Four `StatCard`s (All shipments, In transit, Delivered, Failed) and three quick-action `Button`s (Shipments, New shipment, Settings); an error line with **Retry** |
| Shipments list | Tracking-number `Entry` + **Find**; city `Entry` + **Filter** / **Clear**; seven status chips (`Button`s, the selected one filled with its status colour); a `CollectionView` with an `ItemTemplate` (tracking number, recipient, city, weight and a `StatusBadge`), an `EmptyView`, and single selection that opens the details; **Previous** / **Next** paging with "Page x of y"; the floating "New shipment" button |
| Shipment details | Header with a `StatusBadge`; **Overview** / **Scan history** buttons that swap the content; an **Edit** toolbar item |
| Create / edit | `Entry` fields for tracking number (create only), recipient name, phone (`Keyboard="Telephone"`), address, city and weight (`Keyboard="Numeric"`); a status `Picker` (edit only, items shown through `EnumToText`); the API's validation message under each field; **Save** (disabled until the required fields are filled), **Cancel**, and **Delete** with a confirmation dialog (edit only) |
| Settings | The dark-theme `Switch`, the API address in use, the signed-in member of staff, **Sign out** |

### 6.3 Reusable controls (ContentView with BindableProperty)

| Control | Bindable properties | Used on |
|---|---|---|
| [StatusBadge](src/ApexPost.Branch/Controls/StatusBadge.xaml.cs) | `Status` (`ShipmentStatus`): its `propertyChanged` callback sets the badge colour (`StatusToColorConverter.ColorFor`) and text (`EnumToTextConverter.TextFor`) | Shipments list items, the details header and the overview table, e.g. `<controls:StatusBadge Status="{Binding Status}" />` |
| [StatCard](src/ApexPost.Branch/Controls/StatCard.xaml.cs) | `Title`, `Value`, `AccentColor`; its inner labels bind to the card itself (`Source={x:Reference Card}`), so it works inside any page's `BindingContext` | The four dashboard cards |

### 6.4 Platform-specific styling: Android and Windows

| # | What differs | Android | Windows | Where |
|---|---|---|---|---|
| 1 | Button corner radius | 22: pill-shaped (Material) | 4: square-ish (Fluent) | `BaseButtonStyle` in [Styles.xaml](src/ApexPost.Branch/Resources/Styles/Styles.xaml), `OnPlatform` |
| 2 | The floating "New shipment" button | A round 56 × 56 "+" (the Android floating action button) | A labelled "+  New shipment" button | [ShipmentsPage.xaml](src/ApexPost.Branch/Views/ShipmentsPage.xaml), `OnPlatform` on text, size, corner radius and margin |
| 3 | Body text size | 14 | 15 (read at desk distance) | `BaseLabelStyle`, `OnPlatform` |
| 4 | Picker title | Shown (it heads the Android picker dialog) | Empty (WinUI would repeat the label as a header) | [ShipmentEditPage.xaml](src/ApexPost.Branch/Views/ShipmentEditPage.xaml) |

The two handler customisations ([§2.1](#21-the-apps-two-handler-customisations)) add further native differences: flat rounded fields on Android, rounded `TextBox` corners and a navy selection colour on Windows.

## 7. Screens and the API endpoints they call

Each screen calls the API only through `IShipmentDataService`. In Week 7 the in-memory service answers; from Milestone 4 the same calls go to the live API.

| Screen | Data-service call | API endpoint (v2) | Responses the screen handles |
|---|---|---|---|
| Sign-in | `SignInAsync` | `POST /api/v2/auth/token` | 401 wrong credentials, 429 too many attempts, network failure |
| Dashboard | `ListShipmentsAsync(1, 1, status, null)` × 4 | `GET /api/v2/shipments?status=&pageSize=1` (the `totalCount`) | Loading indicator, network failure with Retry, 401 |
| Shipments list | `ListShipmentsAsync(page, 10, status, city)`, `GetShipmentAsync` (Find) | `GET /api/v2/shipments?status=&city=&page=&pageSize=`, `GET /api/v2/shipments/{trackingNumber}` | Empty result, paging, 404 for Find, network failure with Retry, 401 |
| Shipment details | `GetShipmentAsync`, `GetScansAsync` | `GET /api/v2/shipments/{trackingNumber}`, `GET /api/v2/shipments/{trackingNumber}/scans` | 404, network failure with Retry, 401 |
| Create shipment | `CreateShipmentAsync` | `POST /api/v2/shipments` | 400 next to the fields, 403, 409 duplicate tracking number |
| Edit shipment | `UpdateShipmentAsync`, then `ChangeStatusAsync` if the status was changed | `PUT /api/v2/shipments/{trackingNumber}`, `PATCH /api/v2/shipments/{trackingNumber}/status` | 400 next to the fields, 403, 404, 409 |
| Delete shipment (edit form) | `DeleteShipmentAsync` | `DELETE /api/v2/shipments/{trackingNumber}` | 403, 404, 409 when the status is no longer Created |
| Settings / Sign out | `SignOut` | none: forgets the in-memory token | — |

[`ApiError.From`](src/ApexPost.Branch/Data/ApiError.cs) turns each refusal into the message the assignment specifies: 400 "Please correct the highlighted fields." plus a message per field; 401 "Session expired. Please sign in again." (the sign-in page shows "The staff ID or password is incorrect." instead); 403 "You don't have permission."; 404 "Shipment not found."; 409 the ProblemDetails message; 429 "Too many attempts."; no answer "Can't reach the server." with a Retry button.

## 8. Navigation (Week 7)

Week 7 asks for basic navigation; Shell, the flyout, content switching by command and the bottom bar follow in Milestone 3.

| From | To | How |
|---|---|---|
| App start | Sign-in | `App.CreateWindow` returns a `Window` whose page is `SignInPage` |
| Sign-in | Dashboard | After a successful sign-in, `App.ShowMain` **replaces the window's root page** with a `NavigationPage` holding the dashboard, so Back cannot return to the sign-in page |
| Dashboard | Shipments, New shipment, Settings | `Navigation.PushAsync(new ShipmentsPage(dataService))` and so on: the data service is passed through each page's constructor |
| Shipments list | Details | Selecting a shipment: `PushAsync(new ShipmentDetailsPage(dataService, shipment))`, the selected shipment passed through the constructor |
| Details | Edit | `PushAsync(new ShipmentEditPage(dataService, shipment))` |
| Create / edit | Back | After a successful save, `PopAsync`; the list and details read the data again when they reappear |
| Edit | List (after delete) | The details page of the deleted shipment is removed from the stack (`RemovePage`), then `PopAsync` |
| Settings, or any 401 | Sign-in | `App.ShowSignIn(notice)` forgets the token and replaces the window's root with a new `SignInPage` showing "You have signed out." or "Session expired. Please sign in again." |

## Status by milestone

| Milestone | Scope | Status |
|---|---|---|
| 1. Foundation | Project, targets, platform address, data contract and in-memory data, resources, styles, themes, converter, custom markup extension | Done |
| 2. Screens (Week 7 checkpoint) | Every screen on in-memory data, all layouts, controls, handler customisations, platform styling, reusable controls, basic navigation; layout choice per screen | Done: checked on Windows and on the Android emulator, light and dark |
| 3. MVVM and Shell | ViewModels, commands, Shell navigation, content switching, bottom bar, sign-out and session expiry | Pending |
| 4. Live API and submission | `ApiShipmentDataService`, error handling, live screenshots, README, final review | Pending |
