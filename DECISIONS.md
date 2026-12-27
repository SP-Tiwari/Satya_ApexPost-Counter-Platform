# Week 9 decisions

<!-- In progress. Every decision is the project owner's, in their own words, from their own measurements and observations on their own device (assignment Part G). "(owner to write)" marks text still to be written; "Pending (Android)" marks measurements and screenshots still to be taken on the phone. Tables of facts from the app and the Windows tests are already filled in. Delete these comments when the file is complete. The signed handwritten summary is a separate deliverable: docs/week9/decisions-handwritten.jpg. -->

Device used for the measurements: _(phone model, Android version)_

Each decision gives: the options considered, the measurements in a small table, the choice, the trade-off accepted, and one thing to change with more time.

## D1 Barcode library

Status: not complete. Wording awaiting the owner's confirmation; measurements PENDING — ANDROID ON HOLD.

**Options considered:** ZXing.Net.Maui.Controls, or BarcodeScanning.Native.Maui with QRCoder.

**Measurements (to be taken on my Samsung M35):** only ZXing, the library I chose. Three attempts with the same label, on screen and on paper.

| Library | Attempt | Label on screen: decode time / read? | Label on paper: decode time / read? | Lighting |
|---|---|---|---|---|
| ZXing.Net.Maui.Controls | 1 | Pending (Android) | Pending (Android) | Pending |
| ZXing.Net.Maui.Controls | 2 | Pending (Android) | Pending (Android) | Pending |
| ZXing.Net.Maui.Controls | 3 | Pending (Android) | Pending (Android) | Pending |

I did not try BarcodeScanning.Native.Maui. I chose ZXing for how well it covers the assignment and how simple it keeps the app, rather than adding a second library only for a comparison.

Windows support: ZXing does not scan with the camera on Windows, so the app offers manual entry there. Drawing the QR code and the Code 128 barcode works on Windows.

**Choice:** ZXing.Net.Maui.Controls. One library does both scanning and generation, for QR codes and Code 128, which covers UC1, UC3 and UC4 without more packages and without my own Code 128 encoding.

**Trade-off accepted:** a .NET decoder instead of the phone's native scanning engine. I also accept a workaround: ZXing's ready-made drawing control crashed on Windows with Code 128, so the label draws both codes as images with ZXing's generator, on both platforms. How fast it scans still has to be checked on the phone.

**With more time:** a separate comparison with a native scanning engine, to see the decode speed and reliability in different lighting and scanning conditions.

Screenshot: Pending (Android)

## D2 Photo quality vs size

Status: not complete. 1600 px / JPEG quality 80 is a provisional starting setting; measurements PENDING — ANDROID ON HOLD.

**Options considered:** keep the photo at full size, or resize it to 1600 px on the longest side at JPEG quality 80.

My priority is enough detail to see damage on the parcel, such as a crushed corner, a torn seal or damaged packaging. Storage and speed matter, but not at the cost of useful evidence.

**Measurements (to be taken on my Samsung M35, with the same photo):**

| Same photo | Width x height | File size |
|---|---|---|
| Full size (original) | Pending (Android) | Pending (Android) |
| 1600 px, JPEG quality 80 | Pending (Android) | Pending (Android) |

Where photos are stored: in the app's private data folder, under `intake-photos/`, one file per intake named after the tracking number and time.

When photos are deleted: a photo is deleted when it is retaken, removed, or when I leave the intake without saving it. A saved intake's photo is never deleted automatically, because the app has no photo upload to a server, so the phone holds the only copy of that evidence.

**Choice:** I chose 1600 px and JPEG quality 80 as a starting balance between image quality and file size. I will confirm this choice after measuring the actual file sizes and checking the image detail.

**Trade-off accepted:** saved photos are never deleted, so they keep using storage on the phone. I accept that rather than risk losing the only copy of the evidence.

**With more time:** upload photos securely to the server and set a clear rule for how long they are kept, so photos could be removed from the phone without losing the evidence.

Screenshot: Pending (Android)

## D3 GPS accuracy vs speed

Status: not complete. Medium accuracy / 10 s is a provisional starting setting; measurements PENDING — ANDROID ON HOLD.

**Options considered:** Medium or High accuracy; using the last known location or always asking for a fresh fix.

For counter intake and the nearest-branch finder, a location at branch level is enough, as long as my measurements support that.

**Measurements (to be taken on my Samsung M35):**

| Accuracy | Place | Try | Time to fix | Reported accuracy |
|---|---|---|---|---|
| Medium | Indoors | 1 | Pending (Android) | Pending (Android) |
| Medium | Indoors | 2 | Pending (Android) | Pending (Android) |
| Medium | Indoors | 3 | Pending (Android) | Pending (Android) |
| Medium | Outdoors | 1 | Pending (Android) | Pending (Android) |
| Medium | Outdoors | 2 | Pending (Android) | Pending (Android) |
| Medium | Outdoors | 3 | Pending (Android) | Pending (Android) |
| High | Indoors | 1 | Pending (Android) | Pending (Android) |
| High | Indoors | 2 | Pending (Android) | Pending (Android) |
| High | Indoors | 3 | Pending (Android) | Pending (Android) |
| High | Outdoors | 1 | Pending (Android) | Pending (Android) |
| High | Outdoors | 2 | Pending (Android) | Pending (Android) |
| High | Outdoors | 3 | Pending (Android) | Pending (Android) |

Timeout: 10 seconds. Counter staff should not wait long for a location. If no fix comes in time, the app carries on: the intake can be saved without a location, and the branch finder lets staff choose their city.

Last known location: not used, in either feature. A cached location could be out of date, which matters most for intake, where the location records where the parcel was received.

**Choice:** Medium accuracy with a 10-second timeout, for both features, always with a fresh fix. This is my starting setting. I will confirm the final setting after the measurements.

**Trade-off accepted:** Medium can be less precise than High. I accept that for a reasonable balance between a useful location, waiting time and battery use.

**With more time:** set the accuracy and timeout per feature, and check whether a last known location with an age limit could help the branch finder, without using it for intake evidence.

Screenshot: Pending (Android)

## D4 Permission timing and denial

**Options considered:** _(owner to write)_

**Observations:**

| Permission | When it is asked | Refused once: what the user sees | Refused permanently: what the user sees |
|---|---|---|---|
| Camera | When the scanner or the dispatch bag opens, and when "Take photo" is pressed on the intake page | Pending (Android) | Pending (Android) |
| Location | When "Mark received here" is pressed, and when the nearest-branch finder opens | Pending (Android) | Pending (Android) |

**Choice:** _(owner to write)_

**Trade-off accepted:** _(owner to write)_

**With more time:** _(owner to write)_

Screenshots: Pending (Android)

## D5 CSV import on errors

**Options considered:** _(owner to write)_

**Measurements (samples/shipments.csv, imported on Windows on 2026-12-26):**

| Rows | Valid | Invalid on the device | Created (201) | Refused 400 | Refused 409 |
|---|---|---|---|---|---|
| 13 | 8 | 5 | 5 | 2 | 1 |

Rules accepted as the starting position (checked against the code; tested on Windows except where marked):

| Rule | Behaviour in the app |
|---|---|
| Invalid rows | Listed with their reason and not sent to the API |
| A row the API refuses (400 or 409) | Marked with the API's answer; the import continues with the next row |
| A tracking number repeated in the file | Invalid from its second occurrence: "Duplicate of line N" |
| Maximum rows | 500 per file; a longer file is refused as a whole (not tested: no file over 500 rows was tried) |

Why continue rather than stop; why these duplicate and 409 rules; why 500: _(owner to write)_

**Choice:** _(owner to write)_

**Trade-off accepted:** _(owner to write)_

**With more time:** _(owner to write)_

Screenshot: `docs/week9/windows/windows-light-uc5-result.png` (Windows); Android pending

## D6 Pass the object or pass an ID

**Options considered:** _(owner to write)_

**Observations:**

| Where | Passed | Why |
|---|---|---|
| Shipments list → details, details → edit, details → intake, details → label | The tracking number (an ID) | _(owner to write)_ |
| Branch finder → branch details | The branch ID | _(owner to write)_ |
| Dispatch bag → bag summary | The `DispatchBag` object | _(owner to write)_ |
| Scanner → the page that opened it | The scanned tracking number, returned with `GoToAsync("..", parameters)` | _(owner to write)_ |

**Choice:** _(owner to write)_

**Trade-off accepted:** _(owner to write)_

**With more time:** _(owner to write)_

## D7 Dispatch bag rules

**Options considered:** _(owner to write)_

**Observations (tested on Windows with manual entry, 2026-12-26):**

| Rule | Behaviour |
|---|---|
| Default bag limit | 20, changeable in Settings |
| At the limit | Further parcels are refused: "The bag is full (20 parcels). Close it before adding …" |
| Unknown tracking number | Refused after the API answers 404: "… is not a known shipment. It was not added." |
| Duplicate | Refused: "… is already in this bag."; the bag counts it, and the summary shows "… duplicate scan(s) rejected" |

**Choice:** a default limit of 20 parcels. When the limit is reached, further parcels are blocked with a clear message. Unknown tracking numbers are rejected, and duplicates are rejected.

**Trade-off accepted:** _(owner to write)_

**With more time:** _(owner to write)_

Screenshot: `docs/week9/windows/windows-light-uc3-bag-full.png`, `windows-light-uc3-bag-duplicate.png` (Windows); Android pending

## D8 Windows fallback

**Options considered:** _(owner to write)_

**Observations (tested on Windows, 2026-12-26):**

| Device feature | What it does on Windows | Why |
|---|---|---|
| Scanner | No camera preview; "Camera scanning is not available on this device", and manual tracking-number entry | _(owner to write)_ |
| Camera (intake photo) | The photo is chosen from an image file | _(owner to write)_ |
| GPS | "Location is not available on this device"; the intake is saved without a location; the branch finder asks for the city | _(owner to write)_ |
| File picker / file saver | Work as on Android (Open and Save As dialogs) | _(owner to write)_ |

**Choice:** manual tracking-number entry for the scanner, an image file instead of the camera, GPS shown as unavailable while the intake can still be saved, a manual city choice for the branch finder, and the normal Windows file picker and saver.

**Trade-off accepted:** _(owner to write)_

**With more time:** _(owner to write)_

Screenshots: `docs/week9/windows/windows-light-scanner-manual-entry.png`, `windows-light-uc2-intake-photo-file.png`, `windows-light-uc2-location-unavailable.png`, `windows-light-uc6-finder-city.png`
