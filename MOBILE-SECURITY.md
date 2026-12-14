# ApexPost Courier Client: Mobile Security

Week 6 deliverable. This document describes how the courier client protects its access token and the data it keeps on the device, with the source code and the tests that prove each control.

## Contents

1. [The courier client](#1-the-courier-client)
2. [Threat model](#2-threat-model)
3. [Controls](#3-controls)
4. [Token storage with Windows DPAPI](#4-token-storage-with-windows-dpapi)
5. [The token is never shown or logged](#5-the-token-is-never-shown-or-logged)
6. [Transport and session handling](#6-transport-and-session-handling)
7. [Data on the device: the offline scan store](#7-data-on-the-device-the-offline-scan-store)
8. [Known limitations and accepted risks](#8-known-limitations-and-accepted-risks)
9. [Verification](#9-verification)

## 1. The courier client

The courier "device" in this solution is the .NET console client from Week 4, not a MAUI app ([ADR 0030](docs/adr/0030-courier-console-client.md)):

| Project | Role |
|---|---|
| `src/ApexPost.Courier.Console` | The courier's interactive client: sign in with a pasted token, record scans offline, upload them |
| `src/ApexPost.Courier.Sync` | API client, token store, authentication handler, retry and sync |
| `src/ApexPost.Courier.Offline` | The offline scan store (Couchbase Lite) and its outbox |

A MAUI app would keep the token in `SecureStorage`. The console client uses Windows DPAPI as the equivalent, behind the same `ITokenStore` abstraction ([ITokenStore.cs](src/ApexPost.Courier.Sync/ITokenStore.cs)).

## 2. Threat model

| Threat | Example | Control |
|---|---|---|
| Token read from disk | Another Windows user, or someone copying the profile folder, reads the token file | DPAPI encryption for the current user (§4) |
| Token leaked through output | The token appears in a log, a console message or an exception text | Redaction in `ToString`, redacted HTTP logs, no echo when typed (§5) |
| Token sniffed in transit | The client is pointed at an `http://` address | Only `https` base addresses are accepted (§6) |
| Stale or revoked token reused | A token keeps being sent after it has expired or the API refused it | Expired tokens are deleted on read; a 401 clears the token (§4, §6) |
| Tampered token file | The file is replaced with plaintext or with another DPAPI blob of the same user | Purpose-specific entropy; anything that does not decrypt is deleted (§4) |

## 3. Controls

| ID | Control | Implementation | Test evidence |
|---|---|---|---|
| M1 | Token encrypted at rest with DPAPI, current-user scope | [DpapiTokenStore.cs:100](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L100) `ProtectedData.Protect(plaintext, Entropy, DataProtectionScope.CurrentUser)`; read back at [line 156](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L156) | `DpapiTokenStoreTests.TheFile_HoldsNoPlaintextToken`, `SavedToken_IsReadBack_ByANewStoreInstance` |
| M2 | Purpose-specific entropy | [DpapiTokenStore.cs:24](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L24) `"ApexPost.Courier.AccessToken"` | `TheFile_IsDecryptableOnlyWithTheStoresEntropy`, `PlaintextOrForeignDpapiData_ReturnsNull_AndIsDeleted` |
| M3 | No plaintext fallback on other platforms | [DpapiTokenStore.cs:39-40](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L39-L40) throws `PlatformNotSupportedException` instead of writing a plain file | `CourierSyncRegistrationTests.DefaultTokenStore_IsTheDpapiStore` |
| M4 | Atomic write, no partial or leftover files | [DpapiTokenStore.cs:110-111](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L110-L111) writes a temporary file, then `File.Move(..., overwrite: true)` | `AFailedSave_LeavesNoTemporaryFile_AndKeepsTheOldToken`, `Clear_AlsoRemovesALeftoverTemporaryFile` |
| M5 | Expired or unreadable tokens removed | [DpapiTokenStore.cs:80](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L80) deletes an expired token on read; corrupt data is deleted as well | `ExpiredToken_ReturnsNull_AndIsDeleted`, `CorruptFile_ReturnsNull_AndIsDeleted`, `IncompleteDecryptedData_ReturnsNull_AndIsDeleted` |
| M6 | Token never in `ToString` | [AccessToken.cs:21-22](src/ApexPost.Courier.Sync/AccessToken.cs#L21-L22) prints `Value = <redacted>` | `CourierJsonTests.AccessToken_ToString_NeverShowsTheToken` |
| M7 | Token never in logs | The store logs only fixed messages ([DpapiTokenStore.cs](src/ApexPost.Courier.Sync/DpapiTokenStore.cs)); every HTTP header is redacted in the client logs ([CourierSyncRegistration.cs:60](src/ApexPost.Courier.Sync/CourierSyncRegistration.cs#L60) `RedactLoggedHeaders(_ => true)`) | `DpapiTokenStoreTests.NoLogMessage_ContainsTheToken`, `AuthHeaderHandlerTests.NoLogMessage_ContainsTheToken_EvenAtTraceLevel` |
| M8 | Token typed without echo | [Program.cs:94](src/ApexPost.Courier.Console/Program.cs#L94) `ReadSecret` reads each key with `ReadKey(intercept: true)` and shows `*` | Manual: the console shows only asterisks while the token is pasted |
| M9 | HTTPS only | [CourierSyncRegistration.cs:66-74](src/ApexPost.Courier.Sync/CourierSyncRegistration.cs#L66-L74) refuses any base URL that is not absolute `https` | `CourierSyncRegistrationTests.AddCourierSync_WithoutAnAbsoluteHttpsBaseUrl_FailsWithAClearMessage` |
| M10 | 401 ends the session | [AuthHeaderHandler.cs:23-24](src/ApexPost.Courier.Sync/AuthHeaderHandler.cs#L23-L24) clears the stored token when the API answers 401 | `AuthHeaderHandlerTests` |

## 4. Token storage with Windows DPAPI

[DpapiTokenStore](src/ApexPost.Courier.Sync/DpapiTokenStore.cs) keeps one encrypted file, `access-token.bin`, under `%LOCALAPPDATA%\ApexPost\Courier` ([line 49](src/ApexPost.Courier.Sync/DpapiTokenStore.cs#L49)).

- **Encryption.** The token and its expiry are serialised to JSON and encrypted with `ProtectedData.Protect` using `DataProtectionScope.CurrentUser`. Only the same Windows user on the same machine can decrypt the file; the plaintext token is never written to disk.
- **Entropy.** A fixed, purpose-specific entropy value ties the blob to this use, so another DPAPI blob of the same user cannot be passed off as the token file.
- **Failure handling.** A file that cannot be decrypted or parsed is deleted and the user must sign in again; a file that cannot be read because of a file-system error is kept and reported. Neither case logs the file contents.
- **Expiry.** `GetToken` deletes a token whose expiry has passed, so an expired token is never sent.
- **Clearing.** `ClearToken(expectedValue)` deletes the file only if it still holds the token that the API refused, so a newer sign-in in the meantime is not lost.

## 5. The token is never shown or logged

- `AccessToken.ToString()` returns `AccessToken { Value = <redacted>, ExpiresAtUtc = ... }`. A token passed to a log template or printed by mistake shows nothing.
- The HTTP client used for the API is registered with `RedactLoggedHeaders(_ => true)`, so `IHttpClientFactory` logs `Authorization: *` even at Trace level.
- `AuthHeaderHandler` adds the `Authorization: Bearer` header to each request and never logs it.
- The console reads a pasted token without echo.

## 6. Transport and session handling

- The API base URL must be an absolute `https` URL; the client refuses to start otherwise, so a bearer token cannot be sent over plain HTTP.
- On a 401, the handler clears the stored token and the console asks the courier to sign in again. No other status touches the token, and the handler sends no requests of its own, so it cannot loop.

## 7. Data on the device: the offline scan store

Scans are kept in Couchbase Lite (`src/ApexPost.Courier.Offline`, [ADR 0027](docs/adr/0027-couchbase-lite-courier-offline-store.md)) until they are uploaded. A scan holds the tracking number, scan type, courier ID, location, time and optional notes. It holds no token, password or recipient details.

## 8. Known limitations and accepted risks

| Limitation | Risk | Why accepted | Possible improvement |
|---|---|---|---|
| DPAPI does not isolate applications | Another process running as the same Windows user may decrypt the token file | Same trust boundary as the user account; the token is short-lived and is deleted when it expires | A MAUI app with platform `SecureStorage` (Keychain / Keystore) |
| The scan database is not encrypted | Someone with access to the courier's profile folder can read pending scans | Couchbase Lite database encryption is an Enterprise Edition feature; the Community Edition is used. Scans hold no secrets and no recipient personal data | Couchbase Lite Enterprise encryption, or encrypting the notes field |
| Windows only | The client does not run on other platforms | Deliberate: no plaintext fallback (M3) | Platform-specific secure stores |

## 9. Verification

```powershell
dotnet test tests/ApexPost.Courier.Sync.Tests --filter "FullyQualifiedName~DpapiTokenStoreTests|FullyQualifiedName~AccessToken_ToString_NeverShowsTheToken|FullyQualifiedName~AuthHeaderHandlerTests|FullyQualifiedName~CourierSyncRegistrationTests"
```

These tests run in the full suite; the latest full run is recorded in [QUALITY-REPORT.md](QUALITY-REPORT.md#8-test-execution-results).
