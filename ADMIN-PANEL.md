# ApexPost Admin Panel (Week 6, Part B)

The admin panel lets ApexPost staff manage tracked shipments without calling the API by hand. Staff sign in with their staff ID and password, then list, filter, view, create, edit and delete shipments and read each shipment's scan history. Administrators can change shipments; every other member of staff has read-only access.

- **Project:** [`src/ApexPost.Admin`](src/ApexPost.Admin), a Blazor Web App on .NET 10.
- **Backend:** the ApexPost API only, through the generated Week 4 client [`src/ApexPost.Client`](src/ApexPost.Client). The panel references no other project, so it has no data-layer types and no database access.
- **Tests:** [`tests/ApexPost.Admin.Tests`](tests/ApexPost.Admin.Tests) for the panel, and [`StaffTokenTests`](tests/ApexPost.Api.IntegrationTests/StaffTokenTests.cs) for the API's new sign-in.
- **Run it:** [README, Run the admin panel](README.md#run-the-admin-panel).

## Contents

1. [Requirements and where they are met](#1-requirements-and-where-they-are-met)
2. [Architecture](#2-architecture)
3. [Rendering: static SSR with one Interactive Server component](#3-rendering-static-ssr-with-one-interactive-server-component)
4. [Sign-in, session and token expiry](#4-sign-in-session-and-token-expiry)
5. [Authorization: administrators and read-only staff](#5-authorization-administrators-and-read-only-staff)
6. [Reusing the typed client](#6-reusing-the-typed-client)
7. [API errors in the interface](#7-api-errors-in-the-interface)
8. [Screens](#8-screens)
9. [Security controls](#9-security-controls)
10. [Decisions and alternatives](#10-decisions-and-alternatives)
11. [Tests](#11-tests)
12. [Known limitations](#12-known-limitations)
13. [Evidence](#13-evidence)

## 1. Requirements and where they are met

| Assignment requirement | Implementation | Tests |
|---|---|---|
| **B1** Admin login using the API's JWT | API: `POST /api/v2/auth/token` ([StaffTokensController.cs](src/ApexPost.Api/Controllers/V2/StaffTokensController.cs)). Panel: [Login.razor](src/ApexPost.Admin/Components/Pages/Login.razor) exchanges the staff ID and password for the API's JWT and keeps it in the session cookie ([StaffPrincipal.cs](src/ApexPost.Admin/Authentication/StaffPrincipal.cs)) | `StaffTokenTests` (API); `AuthenticationTests.SignIn_*` |
| **B1** Logout | `POST /logout` in [Program.cs](src/ApexPost.Admin/Program.cs), from the form in [MainLayout.razor](src/ApexPost.Admin/Components/Layout/MainLayout.razor) | `SignOut_RemovesTheSession`, `SignOut_WithoutTheAntiforgeryToken_OrByGet_DoesNotSignOut` |
| **B1** Unauthenticated users are redirected to the login page; admin pages are protected | `[Authorize]` on every page ([Pages/_Imports.razor](src/ApexPost.Admin/Components/Pages/_Imports.razor)); `[Authorize(Roles = "Admin")]` on create and edit; cookie `LoginPath` and `AccessDeniedPath` | `ProtectedPage_WhenSignedOut_RedirectsToSignIn_WithTheReturnUrl` (5 pages), `ReadOnlyStaff_OpeningAnAdministratorPage_AreDenied` |
| **B1** Token expiry (rubric) | Four layers: [§4.3](#43-token-expiry) | `Session_AfterTheTokenExpires_IsSignedOut_OnTheNextRequest`, `ApiRefusingTheToken_EndsTheSession_AndAsksToSignInAgain`, `CircuitRevalidation_EndsTheStateOnceTheTokenHasExpired`, `Delete_WithARefusedToken_EndsTheSession` |
| **B2** Create, read (list and details), update and delete shipments | [Shipments/List.razor](src/ApexPost.Admin/Components/Pages/Shipments/List.razor), [Details.razor](src/ApexPost.Admin/Components/Pages/Shipments/Details.razor), [Create.razor](src/ApexPost.Admin/Components/Pages/Shipments/Create.razor), [Edit.razor](src/ApexPost.Admin/Components/Pages/Shipments/Edit.razor), [DeleteShipment.razor](src/ApexPost.Admin/Components/Shared/DeleteShipment.razor) | `ShipmentPagesTests` (list, details, create, edit), `ShipmentDeletionTests` |
| **B2** A read view of scans | The scan history table on the details page (`GET …/scans`) | `Details_ShowsTheShipmentAndItsScans` |
| **B2** Every resource the API exposes | Shipments and scans are covered. The two operations not in the panel are not admin tasks: the status change (`PATCH …/status`) requires the Courier role and the scan upload (`POST …/scans`) a courier's own scans, so an administrator's token is refused for both by the API's Week 4 rules; the partner route is for partner systems with an API key | — |
| **B3** Validation errors (ValidationProblemDetails) shown clearly | [ApiProblem.cs](src/ApexPost.Admin/ApiErrors/ApiProblem.cs) and [ApiValidation.cs](src/ApexPost.Admin/ApiErrors/ApiValidation.cs): each API field error appears under its field | `Create_RefusedWithValidationProblemDetails_ShowsEachErrorAtItsField`, `ValidationProblem_KeepsEachFieldsMessages` |
| **B3** 401, 403, 404 and 409 shown clearly | [§7](#7-api-errors-in-the-interface) | `ApiRefusingTheToken_…` (401), `Create_RefusedByTheApiWith403_…` (403), `Details_ForAnUnknownShipment_…`, `Edit_ForAnUnknownShipment_…` (404), `Create_ForAnExistingTrackingNumber_…`, `Edit_RefusedWith409_…`, `Delete_AfterTheShipmentLeftCreated_…` (409), `ProblemDetails_IsShownAsTheMessageForItsStatus` (all) |
| **B4** No direct database access; reuse the Week 4 typed client | [ApexPost.Admin.csproj](src/ApexPost.Admin/ApexPost.Admin.csproj) references `ApexPost.Client` only; [ApexPostApiRegistration.cs](src/ApexPost.Admin/Authentication/ApexPostApiRegistration.cs) | Every page test goes through the real generated client to a stub HTTP API ([§11](#11-tests)) |
| **B4** Decisions recorded; run instructions in the README | This file; [README](README.md#admin-panel-week-6-part-b) | — |

## 2. Architecture

```mermaid
flowchart LR
    B["Browser<br/>(HTML forms, blazor.web.js)"]
    subgraph Panel["ApexPost.Admin (https://localhost:7300)"]
        P["Razor components<br/>static SSR + 1 Interactive Server"]
        H["StaffAccessTokenHandler<br/>(this user's token)"]
        C["ApexPostApiClient<br/>(generated, ApexPost.Client)"]
    end
    subgraph Api["ApexPost.Api (https://localhost:7280)"]
        T["POST /api/v2/auth/token"]
        S["/api/v2/shipments ..."]
    end
    D[("SQL Server")]
    B -- "HTTPS + session cookie<br/>(encrypted, HttpOnly, SameSite=Strict)" --> P
    P --> C --> H -- "HTTPS + Authorization: Bearer" --> S
    C -. "sign-in (no token)" .-> T
    T --> D
    S --> D
```

- **The browser never sees the API token.** It holds only the panel's encrypted session cookie. The panel's server reads the token from the cookie and calls the API with it.
- **The API stays the authority.** It validates every token and applies its role rules, whatever the panel shows or hides.
- **The panel adds no backend of its own.** All data comes from, and every change goes to, the API.

## 3. Rendering: static SSR with one Interactive Server component

The assignment allows "Server-Side Rendering with interactivity, or WebAssembly". The panel renders on the server. Pages are **static server-side rendering (SSR)**, and the one screen that benefits from interactivity is an **Interactive Server** component. WebAssembly was not chosen: it would put the API token in the browser (exposed to any XSS), require CORS on the API, and gain nothing for forms and tables.

| Screen | Rendering | Needs interactivity? | Authorization enforced by | API calls | JavaScript |
|---|---|---|---|---|---|
| Sign in (`/login`) | Static SSR form (`EditForm`, POST) | No: one submit | Anonymous page; antiforgery token | `POST /api/v2/auth/token` (no bearer token) | None needed |
| Dashboard (`/`) | Static SSR | No | Panel `[Authorize]`; API bearer token | `GET /shipments?pageSize=1` per status (7 calls, in parallel) | None needed |
| Shipment list (`/shipments`) | Static SSR; filters are a plain GET form | No: filters and pages are links, so they can be bookmarked | Panel `[Authorize]`; API bearer token | `GET /shipments?page&pageSize&status&city` | None needed |
| Details and scans (`/shipments/{tn}`) | Static SSR | No | Panel `[Authorize]`; API bearer token | `GET /shipments/{tn}`, `GET /shipments/{tn}/scans` | None needed |
| Create, edit | Static SSR forms (POST) | No: validation runs on the server, and the API's errors are shown on the re-rendered form | Panel `[Authorize(Roles = "Admin")]`; API Admin role | `POST /shipments`, `GET` + `PUT /shipments/{tn}` | None needed |
| **Delete confirmation** | **Interactive Server** (`@rendermode="InteractiveServer"`) | **Yes:** the confirmation opens and closes in place, and a refusal (409, 403) is shown without leaving the page | Rendered only for administrators; API Admin role | `DELETE /shipments/{tn}` | `blazor.web.js` (the SignalR circuit) |
| Sign out | Static form (POST) in the layout | No | Antiforgery token | — | None |

`blazor.web.js` is loaded on every page, for enhanced navigation and the delete component's circuit. Every static page also works as plain HTML forms and links. No other JavaScript is used, and the page has no inline script (the template's `<ImportMap />` was removed), so the Content Security Policy can forbid inline scripts.

## 4. Sign-in, session and token expiry

### 4.1 Sign-in

1. The sign-in form posts the staff ID and password to the panel's own server, with the antiforgery token.
2. The panel calls `CreateStaffTokenAsync` (`POST /api/v2/auth/token`). The API checks the password with the Week 2 `StaffAuthenticationService` (PBKDF2 hashes, inactive staff refused) and returns a signed JWT: role `Admin` for an Administrator, `Staff` for anyone else ([API-NOTES.md](API-NOTES.md#staff-sign-in-week-6-part-b)).
3. The panel signs the user in with a cookie whose principal ([StaffPrincipal.cs](src/ApexPost.Admin/Authentication/StaffPrincipal.cs)) holds the staff ID, name, role, counter role, the access token and its expiry.
4. The user is sent to the page they asked for, but only if it is a path on the panel ([StaffSession.SafeReturnUrl](src/ApexPost.Admin/Authentication/StaffSession.cs)). An absolute or protocol-relative address such as `https://attacker.example` or `//attacker.example` goes to the dashboard instead, so the sign-in cannot be used as an open redirect.

A refused sign-in shows "The staff ID or password is incorrect." (401), whatever the reason. The password is never written back into the page: the field is a plain input without a value, and the model's password is cleared after every attempt. The API's rate limit (429) and an unreachable API (503) each get their own message.

**Stale sign-in forms.** An antiforgery token belongs to the user the form was rendered for. So a sign-in page left open in one tab while the user signed in in another, or kept from before the session ended, fails validation when it is submitted, which used to show Blazor's bare 400. Two changes prevent this, and neither switches antiforgery off:
- A signed-in user who opens `/login` is sent straight to the safe return address, so they are never given a form whose token could go stale.
- [StaleSignInFormMiddleware](src/ApexPost.Admin/Authentication/StaleSignInFormMiddleware.cs) runs after `UseAntiforgery`. It answers a `POST /login` whose token failed with a 303 redirect, before the page runs, and never reads the form or signs anyone in. A user who is already signed in goes on to the safe return address; anyone else is sent back to the sign-in page with "The sign-in form expired. Please sign in again."
- It acts only when the request carries the panel's antiforgery cookie. That cookie is `SameSite=Strict`, so the browser sends it only with posts made from the panel's own pages. A forged cross-site post never has it, so it still gets the 400, with or without a token.

### 4.2 The session cookie

| Setting | Value | Why |
|---|---|---|
| Name | `__Host-ApexPostAdmin` | The `__Host-` prefix makes browsers require Secure, `Path=/` and no `Domain` attribute |
| `HttpOnly` | true | JavaScript cannot read it, so the token in it cannot be stolen by injected script |
| `Secure` | always | Sent over HTTPS only |
| `SameSite` | Strict | Not sent on requests started by another site (defence in depth against CSRF) |
| Content | Encrypted and signed by ASP.NET Core Data Protection | The token inside cannot be read or changed |
| Expiry | The token's expiry (`ExpiresUtc`), no sliding renewal | The session cannot outlive the token |

### 4.3 Token expiry

The API token cannot be renewed without signing in again (there is no refresh token), so the session ends when the token does. Four layers make sure an expired token is never used and the user is told why:

| # | Where | What happens |
|---|---|---|
| 1 | Cookie expiry | Set to the token's expiry at sign-in, so the browser stops sending the cookie |
| 2 | Every request ([StaffSessionValidation](src/ApexPost.Admin/Authentication/StaffSessionValidation.cs), cookie `OnValidatePrincipal`) | If the token's expiry has passed, the cookie is rejected and removed before any page runs; a protected page then redirects to `/login` |
| 3 | Open interactive circuits ([TokenExpiryAuthenticationStateProvider](src/ApexPost.Admin/Authentication/TokenExpiryAuthenticationStateProvider.cs)) | A circuit keeps the user it started with, so layer 2 does not run in it. This provider re-checks the expiry every minute; once it has passed the user becomes anonymous, and the router ([RedirectToLogin.razor](src/ApexPost.Admin/Components/Shared/RedirectToLogin.razor)) reloads the sign-in page |
| 4 | Any API call that returns **401** ([StaffSession.EndExpiredAsync](src/ApexPost.Admin/Authentication/StaffSession.cs)) | For example, the API's clock is ahead or its signing key changed. A static page removes the cookie at once; an interactive component reloads the sign-in page, where layer 2 removes it. Either way the user sees "Your session has expired. Please sign in again." and returns to the same page after signing in |

**How the panel handles an expired token (viva question):** the panel never sends a token it knows has expired (layers 1–3). If the API still refuses a token (layer 4), the panel signs the user out and asks them to sign in again, then brings them back to the page they were on.

### 4.4 Sign-out

The layout's "Sign out" button posts to `POST /logout` with the antiforgery token. The endpoint checks the token itself (`IAntiforgery.IsRequestValidAsync`) and removes the cookie. A `GET /logout`, a link or an image cannot sign anyone out. A test found that endpoint metadata alone does not reject a missing token for an endpoint that binds no form; the explicit check, and the test that caught it, are now in place.

## 5. Authorization: administrators and read-only staff

| | Administrator (API role `Admin`) | Other staff (API role `Staff`) |
|---|---|---|
| Dashboard, list, details, scans | Yes | Yes |
| New shipment, edit, delete | Yes | No: not shown; the pages answer with the access-denied page (403) |
| Where it is enforced | The panel (`[Authorize(Roles = "Admin")]`, `AuthorizeView`) **and** the API (`[Authorize(Roles = "Admin")]` on create, replace and delete) | The API refuses any write with this token (403), even if the panel were bypassed |

The panel's checks are for usability. The API's checks are the security boundary, and a 403 from the API is still shown clearly ([§7](#7-api-errors-in-the-interface)).

## 6. Reusing the typed client

- **The generated client is reused unchanged.** `ApexPostApiClient` / `IApexPostApiClient` from [`src/ApexPost.Client`](src/ApexPost.Client) (NSwag, from `contracts/v2.json`) is used as generated. The API's new sign-in operation was added to the contract, and the client was regenerated (`CreateStaffTokenAsync`; [VERSIONING.md](VERSIONING.md#changes) change 22).
- **The request models are the form models.** The create and edit forms bind directly to the generated `CreateShipmentRequest` and `UpdateShipmentRequest`, whose data annotations (tracking-number pattern, E.164 phone, lengths, weight range) come from the contract. There is no second model to keep in step.
- **There is a per-user token handler.** [StaffAccessTokenHandler](src/ApexPost.Admin/Authentication/StaffAccessTokenHandler.cs) reads the current user's token from the authentication state and sets `Authorization: Bearer`. The Week 4 console consumer's `BearerTokenHandler` sends one fixed token from configuration for the whole process, so it is not used, and the panel does not reference `ApexPost.Client.Consumer`.
- **The client is registered per scope** ([ApexPostApiRegistration](src/ApexPost.Admin/Authentication/ApexPostApiRegistration.cs)). Each request scope (a static render) or circuit (the interactive component) gets its own client. Its token handler comes from the same scope, in front of the connection handler pooled by `IHttpClientFactory`. A handler added with `AddHttpMessageHandler` would be created in the factory's own scope, where the user of a circuit is not visible, which is why the pipeline is built here.
- **Safety settings:** the API address must be `https` (startup fails otherwise, because the panel sends tokens to it), and calls time out after 30 seconds.

## 7. API errors in the interface

[ApiProblem.From](src/ApexPost.Admin/ApiErrors/ApiProblem.cs) turns each exception the generated client throws into what the user sees. Pages catch only API failures, so any other exception still reaches the error page.

| API answer | Generated client throws | What the user sees | HTTP status of the panel's page |
|---|---|---|---|
| 400 ValidationProblemDetails | `ApiException<ValidationProblemDetails>` | "Please correct the highlighted fields." above the form, and each API message under its field (matched by property name, or by JSON path such as `$.weightKg`); an error for no field goes in the form summary | 400 |
| 401 | `ApiException<ProblemDetails>` | The session ends: the sign-in page with "Your session has expired. Please sign in again." ([§4.3](#43-token-expiry)) | 302 to `/login?reason=expired&ReturnUrl=…` |
| 403 | `ApiException<ProblemDetails>` | A warning: "You do not have permission to do this. Only administrators can create, edit or delete shipments." | 403 |
| 404 | `ApiException<ProblemDetails>` | The Not Found page, naming the shipment: "No shipment has tracking number APX-…" | 404 |
| 409 | `ApiException<ProblemDetails>` | The API's reason, such as "A shipment with tracking number APX-… already exists." or "The shipment was changed by someone else. Please try again." The form keeps the user's input | 409 |
| 429 (sign-in) | `ApiException<ProblemDetails>` | The API's message: "Too many sign-in attempts. Please try again later." | 429 |
| 5xx | `ApiException<ProblemDetails>` / `ApiException` | "The ApexPost API could not complete the request. Please try again later." The API's `detail` is never shown, because in Development it holds exception text | The API's status |
| API unreachable or timed out | `HttpRequestException` / `TaskCanceledException` | "The ApexPost API cannot be reached at the moment. Please try again shortly." | 503 |

Each message appears in an [ApiErrorAlert](src/ApexPost.Admin/Components/Shared/ApiErrorAlert.razor) (`role="alert"`) with the HTTP status for support. The panel also checks input before calling the API: the form's data annotations, and the tracking number in an address (`APX-` and eight digits, [TrackingNumbers](src/ApexPost.Admin/Shipments/TrackingNumbers.cs)), so a value such as `../partner` never becomes part of an API request path.

## 8. Screens

| Route | Who | Content |
|---|---|---|
| `/login` | Anyone | Staff ID and password; notices for "session expired" and "signed out" |
| `/` | Signed in | Shipment counts in total and per status, each a link to the filtered list; a read-only notice for non-administrators |
| `/shipments` | Signed in | Table of shipments (tracking number, recipient, city, weight, status, latest scan), filters by status and city, 20 per page with previous and next |
| `/shipments/{trackingNumber}` | Signed in | Recipient, parcel and status; the scan history; for administrators, Edit and the delete confirmation |
| `/shipments/new` | Administrators | The create form |
| `/shipments/{trackingNumber}/edit` | Administrators | The edit form for the recipient details and the weight (the status changes only through couriers) |
| `/access-denied` | Signed in | The read-only explanation (403) |
| `/not-found` | Anyone | Every 404, naming the shipment when the address is a shipment's |

The layout is Bootstrap 5 (CSS only, copied from the Blazor template, no JavaScript bundle). The navigation bar wraps on narrow screens, tables scroll horizontally, and forms use one column on phones and two on wider screens.

## 9. Security controls

| Threat | Control | Test |
|---|---|---|
| CSRF on sign-in, the shipment forms and sign-out | Blazor antiforgery tokens on every form (`UseAntiforgery`); explicit check on `/logout`; `SameSite=Strict` cookie; sign-out only by POST | `SignIn_WithoutTheAntiforgeryToken_IsRefused`, `SignIn_WithATokenButWithoutTheAntiforgeryCookie_IsRefused`, `SignIn_WithAnInvalidToken_IsNeverProcessed_AndKeepsOnlyASafeReturnUrl`, `SignOut_WithoutTheAntiforgeryToken_OrByGet_DoesNotSignOut` |
| XSS | Razor encodes all output, including data from the API and the tracking number in an address; no `MarkupString`; CSP `script-src 'self'` with no inline script | `Details_EncodesTheApisData`, `NotFound_EncodesTheTrackingNumberFromTheAddress`, `Responses_CarryTheSecurityHeaders` |
| Token theft | The token stays on the server, inside an encrypted HttpOnly cookie; it is never logged | `SignIn_WithValidCredentials_IssuesTheSecureSessionCookie_…` (the token is not readable in the cookie) |
| One user's token used for another | Scoped handler reading each scope's own user | `ApiCalls_CarryTheSignedInUsersOwnToken` |
| Open redirect after sign-in | `SafeReturnUrl` | `SignIn_WithAReturnUrlToAnotherSite_GoesToTheDashboard`, `SafeReturnUrl_AllowsOnlyAPathOnThisSite` |
| Clickjacking, MIME sniffing, referrer leaks | `X-Frame-Options: DENY`, CSP `frame-ancestors 'none'`, `X-Content-Type-Options: nosniff`, `Referrer-Policy: no-referrer` ([SecurityHeadersMiddleware](src/ApexPost.Admin/Security/SecurityHeadersMiddleware.cs)) | `Responses_CarryTheSecurityHeaders` |
| Path manipulation towards the API | Tracking number format checked before any API call | `Details_ForAMalformedTrackingNumber_IsNotFound_WithoutCallingTheApi`, `Delete_OfAMalformedTrackingNumber_NeverCallsTheApi` |
| Tokens over plain HTTP | API address must be https; HTTPS redirection and HSTS (outside Development) on the panel | `AddApexPostApi_WithoutAnHttpsAddress_Fails` |
| Password guessing | The API's per-address rate limit on the sign-in | `SignIn_AboveTheRateLimit_Returns429ProblemDetails` (API), `SignIn_AboveTheApisRateLimit_ShowsTheApisMessage` (panel) |
| Leaking internals | The API's 5xx `detail` is not shown; the panel's error page shows only a request ID | `Create_WhenTheApiFails_ShowsAGenericMessage_WithoutTheApisDetail` |

The panel has no secrets of its own. The API address is in `appsettings.json`; the cookie keys are ASP.NET Core Data Protection's per-user key ring.

## 10. Decisions and alternatives

| Decision | Chosen | Alternatives considered | Why |
|---|---|---|---|
| Hosting model | Blazor Web App, server-rendered | Blazor WebAssembly | The token stays on the server; no CORS on the API; no client download |
| Interactivity | Static SSR, Interactive Server only for the delete confirmation | Interactive Server for every page | Forms and tables need no live connection; static pages are simpler to secure (antiforgery, cookie check per request), test and bookmark. The confirmation is the one place where in-place feedback helps |
| Token storage | Inside the encrypted HttpOnly session cookie | Browser storage; a server-side session store | Browser storage is readable by script. A server store would need shared state for more than one instance, and the cookie is small enough (one JWT) |
| Sign-in | New API endpoint using the existing staff credentials | `/dev/token` (checks no password, Development only); a separate identity provider | Real staff logins with the Week 2 password rules, in every environment, with no new identity infrastructure ([API-NOTES.md](API-NOTES.md#staff-sign-in-week-6-part-b)) |
| Non-administrators | Allowed in, read-only (API role `Staff`) | Refuse non-administrators at sign-in | Staff can look up shipments, and the role rules are shown working at both layers (403) |
| Session renewal | None: sign in again when the token expires | Refresh tokens; sliding cookie | The API issues no refresh token; a sliding cookie would outlive the token |
| Component library | Plain Bootstrap 5 (CSS only) | MudBlazor, Radzen, Fluent UI | No new package and no extra JavaScript for a handful of forms and tables; Bootstrap already ships with the Blazor template and the MVC app |
| Form models | The generated request DTOs | Separate view models | One source of validation rules: the contract |
| Status change | Not offered | A status form for administrators | The API allows it for couriers only (Week 4 rule); the panel shows the status and the courier scans instead |
| Dashboard | Counts per status from the list endpoint | A new API summary endpoint | Needs nothing new in the API |

## 11. Tests

**`tests/ApexPost.Admin.Tests` (83 tests: 74 from M1, 8 for stale sign-in forms and 1 CSRF test for create, `Create_WithoutTheAntiforgeryToken_IsRefused_WithoutCallingTheApi`, added by the Week 6 security validation in [SECURITY-FINDINGS.md §9.2](SECURITY-FINDINGS.md#92-csrf)).** The panel runs in `WebApplicationFactory<Program>`. Only the API's network answers are replaced, by [StubApi](tests/ApexPost.Admin.Tests/StubApi.cs) at the HTTP level. So the real generated client, the per-user token handler, the cookie, antiforgery and the error handling all run, and every request the panel sends is recorded with its `Authorization` header and body. A test "browser" ([AdminTestHost.cs](tests/ApexPost.Admin.Tests/AdminTestHost.cs)) keeps cookies, posts forms with their antiforgery token and does not follow redirects, so every redirect is checked. A test clock moves time forward for the expiry tests.

| Class | Covers |
|---|---|
| [AuthenticationTests](tests/ApexPost.Admin.Tests/AuthenticationTests.cs) | Redirect to sign-in for 5 protected pages; the sign-in and its cookie attributes; a refused sign-in without the password echoed; panel-side validation; 429 and an unreachable API; CSRF on sign-in and sign-out; stale sign-in forms (a signed-in visit to `/login`, a form left open while signing in elsewhere, an invalid token) redirected and never processed; open redirects; each user's own token; expiry on the next request; API 401 ending the session; sign-out |
| [ShipmentPagesTests](tests/ApexPost.Admin.Tests/ShipmentPagesTests.cs) | Dashboard counts; the list with filters and paging passed to the API; unknown filters; details with scans; 404 from the API and for malformed tracking numbers; XSS encoding; read-only staff versus administrators; create (success, panel validation, 400 per field, 409, 403, 500 without details, refused without the antiforgery token); edit (prefilled, PUT, 404, 409 keeping input); security headers |
| [AdminUnitTests](tests/ApexPost.Admin.Tests/AdminUnitTests.cs) | `ApiProblem` for every status and for network failures; `StaffPrincipal` and expiry; `SafeReturnUrl`; the circuit revalidation; `ShipmentDeletion` (deleted, 409, 401, malformed); the https-only API address |

**API side, `tests/ApexPost.Api.IntegrationTests`.** [StaffTokenTests](tests/ApexPost.Api.IntegrationTests/StaffTokenTests.cs) covers the sign-in endpoint against the disposable SQL Server database with real PBKDF2 credentials (14 tests, [API-NOTES.md](API-NOTES.md#staff-sign-in-week-6-part-b)). The OpenAPI tests were extended for the new operation (one new metadata case), and `OpenApiDocument_DeclaresTheSchemes_AndEachOperationRequiresOne` now requires the sign-in to list no scheme and every other operation exactly one.

**Full run (2026-12-13), with the M0.5 coverage settings:** 1,768 tests, 1,768 passed, 0 failed, 0 skipped (the 1,679 of Week 5, plus 15 API and 74 panel tests); build with 0 warnings. Record: [docs/week6/admin-panel/m1-test-run.txt](docs/week6/admin-panel/m1-test-run.txt). Local line coverage of the same run (ReportGenerator, generated code excluded as in [QUALITY-REPORT.md](QUALITY-REPORT.md#6-exclusions)): `ApexPost.Admin` 85.5 %; `StaffTokensController`, `AccessTokenIssuer` and `StaffTokenOptions` 100 %. SonarQube's own figure comes with the next analysis.

**Demo shipments ([§13](#13-evidence)), 19 tests.**
- [DemoTrackedShipmentDataTests](tests/ApexPost.Infrastructure.Tests/Persistence/DemoTrackedShipmentDataTests.cs) (10): the exact 5/3/5/7/6/0 distribution; the reserved numbers; each status's scan history; the 53 scans in strict time order before seeding; the API's validation limits; varied recipients; only Created shipments deletable; the same data on every call.
- [SqlDemoTrackedShipmentSeederTests](tests/ApexPost.Infrastructure.Tests/Sql/SqlDemoTrackedShipmentSeederTests.cs) (7): runs against SQL Server and covers the first run on an already seeded database, repeated and concurrent runs, manual shipments and staff left unchanged (row version included), a reserved number already in use, and a deleted demo shipment not restored.
- Two [DemoProfileTests](tests/ApexPost.Web.IntegrationTests/DemoProfileTests.cs): the `demo` profile seeds them once, and a normal start seeds none.
- Full Release run afterwards: 1,787 tests, 1,787 passed; build with 0 warnings.

Not covered by automated tests: clicking the delete button inside a live browser circuit. The component's decisions are in `ShipmentDeletion`, which is tested; the component renders for administrators only (`ReadOnlyStaff_SeeNoChangeActions`). The interactive behaviour is shown in the screenshots ([§13](#13-evidence)).

## 12. Known limitations

| Limitation | Effect | Possible improvement |
|---|---|---|
| No optimistic concurrency token in the API's PUT | Two administrators editing the same shipment: the later save wins without a 409, unless the saves are simultaneous | An ETag / If-Match on the API's shipment resource |
| No refresh token | A user signs in again every 60 minutes (the configured lifetime) | Refresh tokens issued by the API |
| Revocation | A token stays valid until it expires, even if the staff member is deactivated meanwhile (the API checks the account at sign-in) | Short lifetimes, or a token check against the staff record per request |
| CSP and Blazor's reconnect display | `style-src 'self'` may block the default reconnect overlay's styling; the reconnect itself works | A styled `ReconnectModal` component in a CSS file |
| Rate limit per address | Several users behind one address share the five-attempt window | Limit per staff ID as well |

## 13. Evidence

Screenshots of the running panel (API at `https://localhost:7280`, panel at `https://localhost:7300`, demo data from `run-demo.ps1`), captured on 2026-12-13 in [`docs/week6/admin-panel/`](docs/week6/admin-panel/). Logins: `demo-staff-04` (Administrator) and `demo-staff-01` (Counter Clerk, read-only).

| # | File | What it demonstrates | Requirement |
|---|---|---|---|
| 01 | [01-sign-in.png](docs/week6/admin-panel/01-sign-in.png) | An unauthenticated visit is redirected to the sign-in page (`/login?ReturnUrl=…`) | B1 redirect, login |
| 02 | [02-sign-in-refused.png](docs/week6/admin-panel/02-sign-in-refused.png) | The API's 401 for a wrong password, shown as "The staff ID or password is incorrect."; the password is not echoed | B1, B3 401 |
| 03 | [03-dashboard-admin.png](docs/week6/admin-panel/03-dashboard-admin.png) | Dashboard for `demo-staff-04` with the **Administrator** badge: 26 shipments, Created 5, PickedUp 3, InTransit 5, OutForDelivery 7, Delivered 6, Failed 0 | B1 protected page, B2 read |
| 04 | [04-create-validation-error.png](docs/week6/admin-panel/04-create-validation-error.png) | New shipment with tracking number `APX-12`: a field-level message under *Tracking number*; nothing is created | B3 validation |
| 05 | [05-create-shipment-success.png](docs/week6/admin-panel/05-create-shipment-success.png) | Successful shipment creation: APX-90000028 created successfully. Shows the confirmation message, Created status, fictional recipient DEMO Recipient in Pune, and available Edit/Delete actions. | B2 create |
| 06 | [06-shipment-list-filtered.png](docs/week6/admin-panel/06-shipment-list-filtered.png) | Shipments list filtered by status: `?status=InTransit&city=` in the address bar, exactly `APX-90000009`–`013` listed, "Page 1 of 1 · 5 shipments" | B2 list, filtering, paging |
| 07 | [07-details-with-scans.png](docs/week6/admin-panel/07-details-with-scans.png) | Details of `APX-90000021` (Delivered) with the scan history Pickup → InTransit → Delivered; Delete is disabled with "Only shipments in Created status can be deleted." | B2 details, scans read view |
| 08 | [08-create-409-duplicate.png](docs/week6/admin-panel/08-create-409-duplicate.png) | Creating `APX-90000001` again: "Shipment APX-90000001 already exists. (HTTP 409)", with the input kept in the form | B3 409 |
| 09 | [09-read-only-dashboard.png](docs/week6/admin-panel/09-read-only-dashboard.png) | Dashboard for `demo-staff-01` with the **Read-only** badge and notice; no *New shipment* link | B1 roles |
| 10 | [10-read-only-access-denied.png](docs/week6/admin-panel/10-read-only-access-denied.png) | `demo-staff-01` opening `/shipments/new` gets the **Access denied** page (`/access-denied?ReturnUrl=%2Fshipments%2Fnew`) | B1 protected admin pages, B3 403 |
| 11 | [11-delete-confirmation.png](docs/week6/admin-panel/11-delete-confirmation.png) | The in-place delete confirmation on `APX-90000001` (Created): "Delete APX-90000001? This cannot be undone." with *Yes, delete* and *Cancel* (the Interactive Server component) | B2 delete |
| 12 | [12-session-expired-sign-in.png](docs/week6/admin-panel/12-session-expired-sign-in.png) | After the API stopped accepting the session's token, the panel ended the session and returned to sign-in with "Your session has expired. Please sign in again." and the page to return to (`ReturnUrl=%2Fshipments%2FAPX-90000001`) | B1 token expiry, B3 401 |

Supporting evidence in the same folder:

| File | Content |
|---|---|
| [signout.png](docs/week6/admin-panel/signout.png) | Sign-out: "You have signed out." at `/login?reason=signed-out` (B1 logout) |
| [m1-test-run.txt](docs/week6/admin-panel/m1-test-run.txt) | The M1 build and test record (§11) |

Edit (B2 update) and the API's 404 for an unknown tracking number are covered by `ShipmentPagesTests` (§11) rather than by a screenshot.

**Demo shipments for the screenshots.** `./scripts/run-demo.ps1` adds 26 fictional tracked shipments, all or nothing, once ([README](README.md#run-the-demo)). The dashboard then shows a total of 26: Created 5, PickedUp 3, InTransit 5, OutForDelivery 7, Delivered 6, Failed 0.

| Tracking numbers | Status | Scan history | Use for |
|---|---|---|---|
| `APX-90000001` – `005` | Created | none | The delete confirmation (only Created shipments can be deleted) |
| `APX-90000006` – `008` | PickedUp | Pickup | A short history; Delete disabled |
| `APX-90000009` – `013` | InTransit | Pickup, then one or two hub scans | The status filter |
| `APX-90000014` – `020` | OutForDelivery | Pickup, then one or two hub scans | The largest group on the dashboard |
| `APX-90000021` – `026` | Delivered | Pickup, hub scans, Delivered | Details with a full scan history |

Recipients are spread over ten cities (for example Mumbai, Pune and Kolkata for the city filter). Create your own shipments outside this range, for example `APX-00000101`, because the seeder adds nothing once any number in the range exists.
