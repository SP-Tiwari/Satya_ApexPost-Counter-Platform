# API coverage matrix

Every operation of the ApexPost API (v2), the front end that uses it, and its integration status. The ten operations are those in the published contract [`contracts/v2.json`](contracts/v2.json) and in the typed client generated from it ([`src/ApexPost.Client/Generated/ApexPostApiClient.cs`](src/ApexPost.Client/Generated/ApexPostApiClient.cs)). The matrix is kept up to date each week, so that by the end of the programme every operation a front end needs is covered and every one that is not is explained.

Last updated: Weeks 7–8, Milestone 4 (2026-12-19). The Branch App runs on the live API and every operation it uses was verified live on Windows and on the Android emulator.

**Rule for this matrix.** An operation is counted as covered only when a front end calls the live API for it and the result has been seen working, with evidence. An endpoint that exists, a typed-client method that exists, or the API's own automated tests do not count as front-end coverage.

## Front ends

| Front end | Project | Week | Talks to the API through |
|---|---|---|---|
| ApexPost Branch App (.NET MAUI, Android and Windows) | `src/ApexPost.Branch` | 7–8, 9 | `IShipmentDataService` → `ApiShipmentDataService` → the typed client |
| Admin panel (Blazor) | `src/ApexPost.Admin` | 6 | The typed client |
| Courier console client | `src/ApexPost.Courier.Console` with `src/ApexPost.Courier.Sync` | 4 | Its own typed `HttpClient` (`ApexApiClient`), not the generated client |
| Client SDK console consumer (demonstration) | `src/ApexPost.Client.Consumer` | 4 | The typed client |

## Status key

The categories are kept separate; an operation is in exactly one.

| Status | Meaning |
|---|---|
| **Completed** | A front end calls the live API for the operation, and it was verified end to end, with screenshots or logs |
| **Restricted** | A front end calls the operation, but the API's role rules refuse it to that front end's users by design. The refusal (403) is verified live and shown to the user; the operation itself stays **pending** front-end coverage until a front end for the allowed role exists |
| **Pending** | No front end covers the operation yet |
| **Not applicable to this app** | The operation is for another kind of client. Used for the Branch App column only; the operation's overall status is given separately |
| **External partner workflow** | The operation is for external partner systems, not for any ApexPost front end. No ApexPost front end is planned for it, and the API's tests do not count as front-end integration |

## Summary for Weeks 7–8

| Category | Operations | Front end |
|---|---|---|
| Completed | 8: #1–#7 and #9 | #1–#7 by the Branch App, verified live on Windows and Android; #9 by the Courier console client, verified live on 2026-12-19 |
| Restricted (pending front-end coverage) | 1: #8 status change | The Branch App calls it; the API answers 403 to staff, verified live on Windows and Android. A courier-facing status screen does not exist |
| Pending | 0 beyond #8 | — |
| External partner workflow | 1: #10 partner lookup | None (partner systems, with an API key) |

## The ten v2 operations

| # | Operation (typed client) | Method and route | Business purpose | Who the API allows | Branch App screen and action | Branch App status | Overall front-end status | Evidence |
|---|---|---|---|---|---|---|---|---|
| 1 | `CreateStaffTokenAsync` | `POST /api/v2/auth/token` | Staff sign-in; returns the JWT, name and role | Anyone (anonymous), 5 attempts per minute per address | Sign-in: **Sign in** | **Completed** (Windows, Android) | **Completed** | 200, 401 wrong credentials, 429 (Windows); see [MAUI-DESIGN §4.2](MAUI-DESIGN.md#42-verified-against-the-live-api) |
| 2 | `ListShipmentsAsync` | `GET /api/v2/shipments?page=&pageSize=&status=&city=` | Browse, filter and page through shipments | Any signed-in user | Dashboard: the four statistic cards; Shipments: list, status chips, city filter, Previous / Next | **Completed** (Windows, Android) | **Completed** | 200 with 28 shipments in 3 pages; 401 after token expiry → sign-in with "Session expired" |
| 3 | `GetShipmentAsync` | `GET /api/v2/shipments/{trackingNumber}` | One shipment's details | Any signed-in user | Shipments: **Find**; Details: reload when the page appears | **Completed** (Windows, Android) | **Completed** | 200; 404 "Shipment not found." |
| 4 | `GetShipmentScansAsync` | `GET /api/v2/shipments/{trackingNumber}/scans` | A shipment's scan history, oldest first | Any signed-in user | Details: **Scan history** | **Completed** (Windows, Android) | **Completed** | 200 with real courier scans; an empty history shows the EmptyView |
| 5 | `CreateShipmentAsync` | `POST /api/v2/shipments` | Book a new shipment (status Created) | `Admin` role | New shipment form → **Save** | **Completed** (Windows, Android) | **Completed** | 201; 400 per field; 403 for read-only staff; 409 duplicate |
| 6 | `ReplaceShipmentAsync` | `PUT /api/v2/shipments/{trackingNumber}` | Correct the recipient's details and the weight | `Admin` role | Details **Edit** → **Save** | **Completed** (Windows, Android) | **Completed** | 200, the reloaded details show the change |
| 7 | `DeleteShipmentAsync` | `DELETE /api/v2/shipments/{trackingNumber}` | Remove a shipment booked by mistake, while still Created | `Admin` role | Edit form → **Delete** → confirmation | **Completed** (Windows, Android) | **Completed** | 204, the list is back to 28; 409 for a shipment that is no longer Created |
| 8 | `ChangeShipmentStatusAsync` | `PATCH /api/v2/shipments/{trackingNumber}/status` | Move a shipment to its next status | `Courier` role only | Edit form → **Status** Picker → **Save** | **Restricted** (403 verified on Windows and Android) | **Pending** front-end coverage | The call is made and the API answers 403: a staff sign-in is `Admin` or `Staff`, never `Courier`. The app saves the other details (PUT 200) and shows "The details were saved. The status was not changed: You don't have permission." No ApexPost front end lets a courier change a status: the Courier console records scans only. Not worked around |
| 9 | `UploadShipmentScansAsync` | `POST /api/v2/shipments/{trackingNumber}/scans` | A courier's device uploads the scans it recorded offline | `Courier` role, own scans only | — | **Not applicable to this app** | **Completed**, by the Courier console client | Verified live on 2026-12-19: the Branch App created APX-77000001 (201); the Courier console, signed in as COURIER-DEMO-07, recorded a Pickup scan and synced it (`POST /api/v2/shipments/APX-77000001/scans` 200 at 15:03:54); the Branch App's Scan history then showed it; the test shipment was then deleted (204). See [the request log](docs/week7-8/logs/api-windows-requests.txt), [the console session](docs/week7-8/logs/courier-console-session.txt) and [the screenshot](docs/week7-8/windows/windows-courier-scan-in-branch-app.png). The console got its courier token from the Development-only `POST /dev/token` (its login option 1); see the limitations below |
| 10 | `GetPartnerShipmentAsync` | `GET /api/v2/partner/shipments/{trackingNumber}` | A partner system's tracking lookup | Partner API key (no JWT) | — | **Not applicable to this app** | **External partner workflow** | No ApexPost front end calls it, by design: the partner API key belongs to a partner's server, not to an app installed on staff devices. The API's integration tests call the endpoint (for example `SecurityTests`, `ApiVersioningTests`), but under the rule above they are not front-end integration |

## Front-end integration detail

| # | Operation | Branch App ViewModel command | Branch App against the live API | Other front ends that call it | Still needed from a front end |
|---|---|---|---|---|---|
| 1 | `CreateStaffTokenAsync` | `SignInViewModel.SignInCommand` | Verified, Windows and Android | Admin panel (Week 6; not re-verified in Weeks 7–8) | None |
| 2 | `ListShipmentsAsync` | `DashboardViewModel.LoadCommand`; `ShipmentsViewModel.LoadCommand`, `ApplyCityCommand`, `ClearFiltersCommand`, `FilterStatusCommand`, `PreviousPageCommand`, `NextPageCommand` | Verified, Windows and Android | Admin panel | None |
| 3 | `GetShipmentAsync` | `ShipmentsViewModel.FindCommand`; `ShipmentDetailsViewModel.LoadCommand`; Week 9: `ShipmentsViewModel.LoadCommand` (a scanned label, UC1), `DispatchBagViewModel` (each scanned parcel is checked, UC3), `LabelViewModel.LoadCommand` (the label page, UC4) | Verified, Windows and Android (Week 9 callers: Windows only so far) | Admin panel, Client SDK consumer | None |
| 4 | `GetShipmentScansAsync` | `ShipmentDetailsViewModel.LoadCommand` | Verified, Windows and Android | Admin panel | None |
| 5 | `CreateShipmentAsync` | `ShipmentEditViewModel.SaveCommand` (create; Week 9 also pre-filled from a scanned label, UC1); Week 9: `CsvImportViewModel.ImportCommand` (one call per valid CSV row, UC5) | Verified, Windows and Android (Week 9 callers: Windows only so far) | Admin panel, Client SDK consumer | None |
| 6 | `ReplaceShipmentAsync` | `ShipmentEditViewModel.SaveCommand` (edit) | Verified, Windows and Android | Admin panel | None |
| 7 | `DeleteShipmentAsync` | `ShipmentEditViewModel.DeleteCommand` | Verified, Windows and Android | Admin panel | None |
| 8 | `ChangeShipmentStatusAsync` | `ShipmentEditViewModel.SaveCommand` (when the status Picker changed) | Called; 403 verified, Windows and Android | None | A courier-facing status screen, signed in with a courier token |
| 9 | `UploadShipmentScansAsync` | — | — | Courier console client (verified live 2026-12-19), Client SDK consumer | None for the Branch App. A production courier sign-in (see below) |
| 10 | `GetPartnerShipmentAsync` | — | — | None | None from ApexPost; a partner's own system, if a later week asks for a partner integration |

## Week 9 additions

Week 9 uses no new API operation; the API is unchanged. The new Branch App screens reuse operations #3 and #5 above:

| Week 9 screen | Operation | Verified |
|---|---|---|
| Scan to find (UC1): a scanned or typed label | #3 `GET /api/v2/shipments/{trackingNumber}`: 200 opens the details, 404 offers "Create shipment" | Windows, 2026-12-26 ([WEEK9-DESIGN.md §12](WEEK9-DESIGN.md#12-verification-log)) |
| Create shipment from a scanned label (UC1) | #5 `POST /api/v2/shipments`: 201 | Windows, 2026-12-26 |
| Dispatch bag (UC3): each parcel | #3: 200 adds it, 404 refuses it | Windows, 2026-12-26 |
| Label page (UC4) | #3: the shipment's city and weight for the label | Windows, 2026-12-27 |
| CSV import (UC5): each valid row | #5: 201, 400 (phone, weight) and 409 (existing) shown on the row | Windows, 2026-12-26 |

Android verification of these screens is pending (no physical device could be connected to the development VM; see [WEEK9-DESIGN.md §10](WEEK9-DESIGN.md#10-running-on-an-android-phone)). What Week 9 needs and the API does not offer (dispatch bags, intake records and photos, branches, a batch create) is kept on the device and listed in [WEEK9-DESIGN.md §11](WEEK9-DESIGN.md#11-api-gaps).

## Endpoints outside the v2 contract

| Endpoint | Why it is not in the matrix above |
|---|---|
| `/api/v1/...` and the unversioned `/api/shipments/...` alias | Version 1 is deprecated, with a sunset plan in [VERSIONING.md](VERSIONING.md); new front ends use version 2 only |
| `POST /dev/token` | Development-only test tokens without a password ([DevelopmentTokenEndpoint.cs](src/ApexPost.Api/Security/DevelopmentTokenEndpoint.cs)); excluded from the contract. The Branch App never uses it. The Courier console uses it for its development login (option 1), as in the #9 verification |

## Genuine back-end limitations seen from the front ends

These are recorded, not worked around (Weeks 7–8 brief: "record it in MAUI-DESIGN.md rather than working around it in the app"):

- No creation date on a shipment and no date filter: the dashboard shows **All shipments** and **Created** cards instead of "Shipments today", with a note saying why.
- No text search: the app offers an exact tracking-number lookup (#3) and the exact city filter (#2).
- No branch on a shipment or in the sign-in response: the form shows a disabled branch picker with the reason.
- Status changes are for couriers only (#8), and no front end offers couriers a status screen.
- The v2 contract has no courier sign-in with a password: `POST /api/v2/auth/token` issues staff tokens only. The Courier console therefore uses `POST /dev/token` in Development, or an access token pasted in (its login option 2). A production courier sign-in is outside the v2 contract.

Details and the app's answer to each are in [MAUI-DESIGN.md §5](MAUI-DESIGN.md#5-what-the-api-does-not-support).
