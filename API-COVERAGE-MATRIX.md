# API coverage matrix

Every operation of the ApexPost API (v2), the front end that uses it, and its integration status. The ten operations are those in the published contract [`contracts/v2.json`](contracts/v2.json) and in the typed client generated from it ([`src/ApexPost.Client/Generated/ApexPostApiClient.cs`](src/ApexPost.Client/Generated/ApexPostApiClient.cs)). The matrix is kept up to date each week, so that by the end of the programme every operation a front end needs is covered and every one that is not is explained.

Last updated: Weeks 7–8, Milestone 3 (every screen has its ViewModel and runs on in-memory data; the Branch App is connected to the live API in Milestone 4).

## Front ends

| Front end | Project | Week | Talks to the API through |
|---|---|---|---|
| ApexPost Branch App (.NET MAUI, Android and Windows) | `src/ApexPost.Branch` | 7–8 | `IShipmentDataService` → `ApiShipmentDataService` (Milestone 4) → the typed client |
| Admin panel (Blazor) | `src/ApexPost.Admin` | 6 | The typed client |
| Courier console client | `src/ApexPost.Courier.Console` with `src/ApexPost.Courier.Sync` | 4 | Its own typed `HttpClient` (`ApexApiClient`) |
| Client SDK console consumer (demonstration) | `src/ApexPost.Client.Consumer` | 4 | The typed client |

## Status key

| Status | Meaning |
|---|---|
| **Built, not live** | The Branch App screen, its ViewModel command and the data-service call exist and work on `InMemoryShipmentDataService`, which answers with the API's own types and status codes; the call to the live API is still to be made (Milestone 4). An operation is not counted as covered until it is **Live** |
| **Live** | The Branch App calls the live API for it (Milestone 4) and it is verified on Android and Windows |
| **Not for this app** | The operation exists for another kind of client; the reason is given |

## The ten v2 operations

| # | Operation (typed client) | Method and route | Business purpose | Who the API allows | Branch App screen and action | Branch App status | Other front ends using it | Responses the Branch App handles, and notes |
|---|---|---|---|---|---|---|---|---|
| 1 | `CreateStaffTokenAsync` | `POST /api/v2/auth/token` | Staff sign-in; returns the JWT, name and role | Anyone (anonymous), 5 attempts per minute per address | Sign-in: **Sign in** | Built, not live | Admin panel | 401 wrong credentials ("The staff ID or password is incorrect."), 429 too many attempts, network failure. The token is kept in memory only |
| 2 | `ListShipmentsAsync` | `GET /api/v2/shipments?page=&pageSize=&status=&city=` | Browse, filter and page through shipments | Any signed-in user | Dashboard: the four statistic cards (`totalCount` with `pageSize=1` per status); Shipments: list, status chips, city filter, Previous / Next | Built, not live | Admin panel | Empty result (EmptyView), paging (10 per page), 401 → sign-in with "Session expired" |
| 3 | `GetShipmentAsync` | `GET /api/v2/shipments/{trackingNumber}` | One shipment's details | Any signed-in user | Shipments: **Find** (exact tracking-number lookup); Details: reload when the page appears | Built, not live | Admin panel, Client SDK consumer | 404 "Shipment not found." |
| 4 | `GetShipmentScansAsync` | `GET /api/v2/shipments/{trackingNumber}/scans` | A shipment's scan history, oldest first | Any signed-in user | Details: **Scan history** | Built, not live | Admin panel | Empty history (EmptyView), 404 |
| 5 | `CreateShipmentAsync` | `POST /api/v2/shipments` | Book a new shipment (status Created) | `Admin` role | Dashboard **New shipment**, Shipments floating **+** → New shipment form → **Save** | Built, not live | Admin panel, Client SDK consumer | 400 messages next to the fields, 403 "You don't have permission." for read-only staff, 409 duplicate tracking number (the ProblemDetails message) |
| 6 | `ReplaceShipmentAsync` | `PUT /api/v2/shipments/{trackingNumber}` | Correct the recipient's details and the weight | `Admin` role | Details **Edit** → Edit form → **Save** | Built, not live | Admin panel | 400 per field, 403, 404, 409. The tracking number and the status are not changed by this call |
| 7 | `DeleteShipmentAsync` | `DELETE /api/v2/shipments/{trackingNumber}` | Remove a shipment booked by mistake, while still Created | `Admin` role | Edit form → **Delete** → confirmation | Built, not live | Admin panel | 403, 404, 409 when the status is no longer Created (the ProblemDetails message). After a delete the app returns to the list |
| 8 | `ChangeShipmentStatusAsync` | `PATCH /api/v2/shipments/{trackingNumber}/status` | Move a shipment to its next status | `Courier` role only | Edit form → **Status** picker → **Save** | Built, not live (always refused for staff) | None (couriers record progress through scans) | **Authorization restriction:** a staff sign-in is `Admin` or `Staff`, never `Courier`, so the API answers 403 to every Branch App user. The app offers the picker, saves the other details, and shows "The status was not changed: You don't have permission." See [MAUI-DESIGN.md §5](MAUI-DESIGN.md#5-what-the-api-does-not-support) |
| 9 | `UploadShipmentScansAsync` | `POST /api/v2/shipments/{trackingNumber}/scans` | A courier's device uploads the scans it recorded offline | `Courier` role, own scans only | — | Not for this app | Courier console client (Week 4), Client SDK consumer | Branch staff are not couriers: the API would refuse a staff token with 403, and the Weeks 7–8 brief lists no scan-recording screen. Scans are uploaded by the courier client |
| 10 | `GetPartnerShipmentAsync` | `GET /api/v2/partner/shipments/{trackingNumber}` | A partner system's tracking lookup | Partner API key (no JWT) | — | Not for this app | None of the ApexPost front ends: it is for external partner systems | The partner API key belongs to a partner's server, not to a staff app installed on devices. Covered by the API's own tests (`PartnerShipmentsController`) |

## Summary for Weeks 7–8

| | Operations |
|---|---|
| Used by the Branch App (built with ViewModels in Milestones 2–3; live in Milestone 4) | 8: #1–#8 |
| Used, but always refused for staff by the API's role rules | 1 of those 8: #8 status change (Courier only) |
| Not for the Branch App, covered by another front end | 1: #9 scan upload (courier client) |
| Not for any staff front end | 1: #10 partner lookup (partner systems) |

No operation is left without a decision. If a later week asks for a courier screen or a partner integration, #9 and #10 are the candidates; no back-end change is needed for either.

## Front-end integration status by operation

"Live elsewhere" counts only an existing front end that already calls the live API for the operation; an endpoint that merely exists is not counted.

| # | Operation | Branch App ViewModel command (Milestone 3) | Branch App against the live API | Live elsewhere in ApexPost | Still needed from a front end |
|---|---|---|---|---|---|
| 1 | `CreateStaffTokenAsync` | `SignInViewModel.SignInCommand` | Pending: Milestone 4 (the connection from the emulator was proven with a temporary probe in Milestone 2) | Admin panel (Week 6) | Branch App live call |
| 2 | `ListShipmentsAsync` | `DashboardViewModel.LoadCommand`; `ShipmentsViewModel.LoadCommand`, `ApplyCityCommand`, `ClearFiltersCommand`, `FilterStatusCommand`, `PreviousPageCommand`, `NextPageCommand` | Pending: Milestone 4 | Admin panel | Branch App live call |
| 3 | `GetShipmentAsync` | `ShipmentsViewModel.FindCommand`; `ShipmentDetailsViewModel.LoadCommand` | Pending: Milestone 4 | Admin panel, Client SDK consumer | Branch App live call |
| 4 | `GetShipmentScansAsync` | `ShipmentDetailsViewModel.LoadCommand` | Pending: Milestone 4 | Admin panel | Branch App live call |
| 5 | `CreateShipmentAsync` | `ShipmentEditViewModel.SaveCommand` (create) | Pending: Milestone 4 | Admin panel, Client SDK consumer | Branch App live call |
| 6 | `ReplaceShipmentAsync` | `ShipmentEditViewModel.SaveCommand` (edit) | Pending: Milestone 4 | Admin panel | Branch App live call |
| 7 | `DeleteShipmentAsync` | `ShipmentEditViewModel.DeleteCommand` | Pending: Milestone 4 | Admin panel | Branch App live call |
| 8 | `ChangeShipmentStatusAsync` | `ShipmentEditViewModel.SaveCommand` (when the status Picker changed) | Pending: Milestone 4; the expected live answer for staff is 403 | None: no ApexPost front end signs in as a courier with a screen for it | A courier-facing screen, if a later week asks for one; the Branch App can only show the 403 |
| 9 | `UploadShipmentScansAsync` | — (not for this app) | — | Courier console client (Week 4), Client SDK consumer | None for staff front ends |
| 10 | `GetPartnerShipmentAsync` | — (not for this app) | — | None (partner systems call it with an API key; covered by the API's tests) | None for staff front ends; a partner integration if a later week asks for one |

## Endpoints outside the v2 contract

| Endpoint | Why it is not in the matrix above |
|---|---|
| `/api/v1/...` and the unversioned `/api/shipments/...` alias | Version 1 is deprecated, with a sunset plan in [VERSIONING.md](VERSIONING.md); new front ends use version 2 only |
| `POST /dev/token` | Development-only test tokens without a password ([DevelopmentTokenEndpoint.cs](src/ApexPost.Api/Security/DevelopmentTokenEndpoint.cs)); excluded from the contract and never used by an app |

## Genuine back-end limitations seen from the Branch App

These are recorded, not worked around (Weeks 7–8 brief: "record it in MAUI-DESIGN.md rather than working around it in the app"):

- No creation date on a shipment and no date filter: the dashboard shows **All shipments** instead of "Shipments today".
- No text search: the app offers an exact tracking-number lookup (#3) and the exact city filter (#2).
- No branch on a shipment or in the sign-in response: the form has no branch picker.
- Status changes are for couriers only (#8).

Details and the app's answer to each are in [MAUI-DESIGN.md §5](MAUI-DESIGN.md#5-what-the-api-does-not-support).
