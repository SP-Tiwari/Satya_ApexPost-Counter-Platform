# Week 9 decisions

Device used for the measurements: Samsung Galaxy M35 (SM-M356B), Android 17

Each decision gives: the options considered, the measurements in a small table, the choice, the trade-off accepted, and one thing to change with more time.

## D1 Barcode library

Status: wording confirmed by the owner on 2026-12-27; screen attempts measured on 2026-12-27; paper not measured.

**Options considered:** ZXing.Net.Maui.Controls, or BarcodeScanning.Native.Maui with QRCoder.

**Measurements (taken on my Samsung M35):** only ZXing, the library I chose. Three attempts with the same label, on screen and on paper.

| Library | Attempt | Label on screen: decode time / read? | Label on paper: decode time / read? | Lighting |
|---|---|---|---|---|
| ZXing.Net.Maui.Controls | 1 | 0.46 s / yes | Not measured (no printer) | Evening, room light on |
| ZXing.Net.Maui.Controls | 2 | 0.38 s / yes | Not measured (no printer) | Evening, room light on |
| ZXing.Net.Maui.Controls | 3 | 0.45 s / yes | Not measured (no printer) | Evening, room light on |

Screen attempts: 2026-12-27, 19:43, the QR code of APX-90000004 on the laptop screen (the Label page of the Windows app), timed by the measuring app from the tap on Start scan to the decoded value. An earlier set at 19:33 (APX-90000002: 0.58, 0.39 and 0.38 s) is not counted, because it was not recorded what that code was shown on.

I considered another library, but I did not install or test it. So I cannot say that ZXing is faster or better than the alternative. A proper comparison would need more time.

The average scanning time was around 0.43 seconds, and all three scans were successful. This looks fast enough for normal counter work because staff should not have to wait long for a barcode scan.

Windows support: ZXing does not scan with the camera on Windows, so the app offers manual entry there. Drawing the QR code and the Code 128 barcode works on Windows.

**Choice:** ZXing.Net.Maui.Controls. I chose ZXing because it supports both QR codes and Code 128 barcodes. I wanted one library that could handle both barcode generation and scanning, instead of using separate libraries.

**Trade-off accepted:** I think manual entry on Windows is acceptable for this project because barcode scanning works on Android, which is the mobile device used for counter operations right now, for this assignment only. I don't have any additional barcode scanner to connect right now, and I also don't have a printed barcode. However, scanning directly on Windows would be a useful improvement in the future.

The main weak point is that I timed only three QR scans on a laptop screen. I did not test paper labels or compare ZXing with the alternative library.

**With more time:** I would first test both QR and Code 128 labels under real counter conditions and compare the results.

Screenshot (cropped to the results): [android-d1-d2-results-cropped.png](docs/week9/android/android-d1-d2-results-cropped.png)

## D2 Photo quality vs size

Status: file sizes measured, choice confirmed and image detail compared by the owner on 2026-12-27.

**Options considered:** keep the photo at full size, or resize it to 1600 px on the longest side at JPEG quality 80.

My priority is enough detail to see damage on the parcel, such as a crushed corner, a torn seal or damaged packaging. Storage and speed matter, but not at the cost of useful evidence.

**Measurements (taken on my Samsung M35, with the same photo):**

| Same photo | Width x height | File size |
|---|---|---|
| Full size (original) | 4080 x 3060 | 4,068,554 bytes (4.07 MB) |
| 1600 px, JPEG quality 80 | 1200 x 1600 | 236,986 bytes (0.24 MB) |

Measured on 2026-12-27, 19:40 and 19:41, with the measuring app: the resized file is about 94% smaller (4,068,554 / 236,986 = 17 times).

Damage check (2026-12-27, two photos of the same torn box): Branch app at 21:29, 1200 x 1600, 253,799 bytes; normal camera app at 21:30, full size, 4,404,936 bytes. I am able to see the tear in both photos. Close-up of both: [android-d2-damage-comparison-cropped.png](docs/week9/android/android-d2-damage-comparison-cropped.png)

Where photos are stored: in the app's private data folder, under `intake-photos/`, one file per intake named after the tracking number and time.

When photos are deleted: a photo is deleted when it is retaken, removed, or when I leave the intake without saving it. Android's image loader can keep a smaller display copy in the app's private cache, which Android can clear. A saved intake's photo is never deleted automatically, because the app has no photo upload to a server, so the phone holds the only copy of that evidence.

**Choice:** I chose 1600 pixels with JPEG quality 80. The compressed photo was only 0.24 MB compared with the original 4.07 MB. This reduces storage requirements while keeping the photo available as intake evidence.

**Trade-off accepted:** Saved photos are never deleted from the phone. I accepted this because intake photos are important evidence of the parcel's condition. I don't want to lose the only copy of that evidence by deleting photos automatically. Keeping them is more important than saving a small amount of storage space.

**With more time:** I would test more photos of different types of parcel damage, such as torn packaging, crushed corners and damaged seals. I would compare different image sizes and compression quality to find the best balance between image clarity and storage space. I would also investigate a safe way to manage old photos without losing important intake evidence.

Screenshot (cropped to the results; full size #2 and 1600 px #1 are the same photo): [android-d1-d2-results-cropped.png](docs/week9/android/android-d1-d2-results-cropped.png)

## D3 GPS accuracy vs speed

Status: choice and wording from the owner, 2026-12-27; indoor and outdoor measurements taken on 2026-12-27.

**Options considered:** Medium or High accuracy; using the last known location or always asking for a fresh fix.

**Measurements (taken on my Samsung M35):**

| Accuracy | Place | Try | Time to fix | Reported accuracy |
|---|---|---|---|---|
| Medium | Indoors | 1 | 1.6 s | ±11 m |
| Medium | Indoors | 2 | 0.1 s | ±19 m |
| Medium | Indoors | 3 | 0.1 s | ±21 m |
| Medium | Outdoors | 1 | 0.1 s | ±100 m |
| Medium | Outdoors | 2 | 0.1 s | ±100 m |
| Medium | Outdoors | 3 | 3.3 s | ±39 m |
| Medium | Outdoors | 4 | 2.6 s | ±18 m |
| Medium | Outdoors | 5 | 2.5 s | ±19 m |
| Medium | Outdoors | 6 | 0.2 s | ±97 m |
| High | Indoors | 1 | 0.1 s | ±33 m |
| High | Indoors | 2 | 0.1 s | ±34 m |
| High | Indoors | 3 | 0.1 s | ±35 m |
| High | Outdoors | 1 | 0.1 s | ±100 m |
| High | Outdoors | 2 | 0.1 s | ±100 m |
| High | Outdoors | 3 | 0.0 s | ±79 m |
| High | Outdoors | 4 | 0.0 s | ±37 m |
| High | Outdoors | 5 | 0.0 s | ±62 m |
| High | Outdoors | 6 | 2.8 s | ±39 m |
| High | Outdoors | 7 | 0.0 s | ±100 m |

Indoor tries: 2026-12-27, 19:06, a few seconds apart, with a separate measuring app that asks for a location in the same way as the Branch app. The phone's location log shows that every position came from the network provider, none from satellites. In a second indoor set (19:15 to 19:18), every try gave ±100 m in 0.1 s or less; four of those tries (19:16:38, 19:17:14, 19:18:01 and 19:18:02) say "Outdoors" in the screenshot, but they were taken inside and are not counted as outdoor tries.

Outdoor tries: 2026-12-27, 19:23 to 19:29, all tries listed in the order taken. Two of the 13 positions came from satellites (Medium try 3 and High try 6); the others came from the network provider. Every position was 0 s old. The screenshot numbers these tries from #3. I went outside and walked around 500 metres for these tries.

Two later requests at Medium, not part of the tries above: 5.4 s, ±15 m (20:14, in the Branch app, satellites only) and 7.7 s, ±28 m (20:32, indoors, in the measuring app).

Timeout: 10 seconds. I chose 10 seconds because some location requests took longer than five seconds. I also observed a 5.4-second satellite fix and a 7.7-second Medium request. Thirty seconds would make counter staff wait too long, so 10 seconds is a practical balance.

Last known location: not used if it is older than 30 seconds, in either feature. An old location may show where the staff member was previously instead of where the parcel was actually received. This can create incorrect receiving-location evidence, so the app rejects locations older than 30 seconds.

**Choice:** I choose Medium because it provides a reasonable balance between location accuracy and response time. High did not consistently provide better results in my testing, so I did not find enough reason to use it.

**Trade-off accepted:** I accept that Medium may sometimes provide a less accurate location, such as ±100 metres. Also, if a current acceptable location is unavailable, staff can save the intake without GPS information.

**With more time:** I would test GPS accuracy in more indoor and outdoor (walk approx 500 meters) locations and compare the recorded coordinates with known locations. This would help me understand how reliably the app records the actual parcel receiving location.

Screenshots: [indoors](docs/week9/android/android-d3-indoors-first-set.png), [outdoors](docs/week9/android/android-d3-outdoors.png)

## D4 Permission timing and denial

**Options considered:** I thought about asking for camera and location permissions first, when the app opens. This requests all permissions at once, even when staff are not using those features.

**Observations:**

| Permission | When it is asked | Refused once: what the user sees | Refused permanently: what the user sees |
|---|---|---|---|
| Camera | When the scanner or the dispatch bag opens, and when "Take photo" is pressed on the intake page | Scanner: "Camera access was refused. Allow it to scan labels, or enter the number below." with Try again and Open settings. Intake: "Camera access was refused. Allow it to photograph the parcel, or save the intake without a photo." with Open settings | Scanner: "Camera access is turned off for ApexPost Branch. Open settings to allow it, or enter the number below." Intake: "Camera access is turned off for ApexPost Branch. Open settings to allow it." Both with Open settings; Android does not ask again |
| Location | When "Mark received here" is pressed, and when the nearest-branch finder opens | Intake: "Location access was refused. Allow it to record where the parcel was received, or save without a location." Finder: "Location access was refused. Allow it to find the nearest branch, or choose your city." Both with Open settings | Intake: "Location access is turned off for ApexPost Branch. Open settings to allow it." Finder: the same, "or choose your city." Both with Open settings; Android does not ask again |

**Choice:** ask for each permission only when its feature is used. Allowing everything at once is not a safe way. In Android development, requesting all permissions when the app starts is not a good practice because users may not understand why the app needs access to their camera or location. It can affect user privacy, reduce trust and make users uncomfortable. The app should follow the principle of requesting only the permissions it actually needs.

**Trade-off accepted:** Sometimes staff may accidentally tap "Don't allow" when they are in a hurry or serving a customer. Then the required feature may not work, which can delay the counter process. Android may also require users to enable the permission manually through Settings if permission requests are denied repeatedly.

**With more time:** I will improve permission handling by showing a clear message before requesting access.

Screenshots (`docs/week9/android/`): `android-light-uc1-camera-refused.png`, `android-light-uc1-camera-refused-permanently.png`, `android-light-uc2-camera-refused-fixed.png`, `android-light-uc2-camera-refused-permanently-fixed.png`, `android-light-uc2-location-refused-fixed.png`, `android-light-uc2-location-refused-permanently-fixed.png`, `android-light-uc6-location-refused-fixed.png`, `android-light-uc6-location-refused-permanently-fixed.png`

## D5 CSV import on errors

**Options considered:** I thought about stopping the entire CSV import when the application finds the first invalid row. However, this would prevent staff from importing valid shipment records just because one row contains incorrect data.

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
| A weight written with a comma, such as `"1,5"` | Invalid on the device, so it is never read as 15 kg. Tested on 2026-12-27 on Windows and on the Samsung M35 |
| Maximum rows | 500 per file; a longer file is refused as a whole. Tested on 2026-12-27 with 501 rows, on Windows and on the Samsung M35: "The file has 501 rows; at most 500 can be imported at once." |

**Choice:** Skipping invalid rows and continuing with valid ones saves staff time. They can import the correct shipment records in one attempt and review the failed rows separately instead of correcting the entire file and importing it again.

A tracking number should identify a shipment uniquely. If the application allows duplicate tracking numbers, it can create confusion during scanning, shipment lookup and tracking history. Rejecting duplicates protects data consistency.

I chose a limit of 500 rows to keep CSV imports manageable and avoid processing very large files at once.

**Trade-off accepted:** One disadvantage is that staff may not notice that some rows were skipped, especially when importing a large file.

**With more time:** I'd improve the final import summary to show all 13 rows, clearly separating successfully created rows, API-refused rows and locally skipped invalid rows, so staff can immediately understand what happened to every row.

Screenshot: `docs/week9/windows/windows-light-uc5-result.png` (Windows); `docs/week9/android/android-light-uc5-api-refused.png`, `android-dark-uc5-over-500-rows.png` (Samsung M35)

## D6 Pass the object or pass an ID

**Options considered:** I considered passing the complete shipment object between pages instead of passing only its tracking number. This would avoid making another API request, but the data could become outdated.

**Observations:**

| Where | Passed | Why |
|---|---|---|
| Shipments list → details, details → edit, details → intake, details → label | The tracking number (an ID) | The details page can fetch the latest shipment information from the server. If another staff member updates the shipment, the page can show the updated information instead of using an old object. |
| Branch finder → branch details | The branch ID | I prefer sending only the branch ID because the branch information is already stored locally in the application. The details page can find the required branch using its ID without making an unnecessary internet request or passing the complete branch object. |
| Dispatch bag → bag summary | The `DispatchBag` object | The bag is created and maintained locally in the application and is not saved on the server. Therefore, passing the complete bag object allows the summary page to display its current scans and information without trying to fetch something that does not exist on the server. |
| Scanner → the page that opened it | The scanned tracking number, returned with `GoToAsync("..", parameters)` | I prefer keeping the scanner responsible only for reading the tracking number. The Shipments page can then decide whether to open an existing shipment or offer to create a new one, making the scanner reusable across different workflows. |

**Choice:** I prefer sending only the tracking number for a shipment, and the complete object for the bag.

**Trade-off accepted:** The details page depends on network connectivity. If the server is unreachable or the internet connection is unavailable, the application may not be able to load the shipment details, and staff may have to retry.

**With more time:** I would consider a local cache for previously loaded shipment details, so staff can still view available information when the server is temporarily unavailable.

Screenshots: [shipment details, opened from a scanned tracking number](docs/week9/android/android-light-uc1-scan-details.png), [bag summary, opened with the `DispatchBag` object](docs/week9/android/android-light-uc3-camera-summary.png) (Samsung M35)

## D7 Dispatch bag rules

**Options considered:** I considered allowing an unlimited number of parcels in a dispatch bag and also allowing unknown tracking numbers with a warning. However, I preferred a limit of 20 and rejecting unknown parcels to keep the bag manageable and prevent incorrect shipment entries.

**Observations (tested on Windows with manual entry, 2026-12-26, and on the Samsung M35, 2026-12-27):**

| Rule | Behaviour |
|---|---|
| Default bag limit | 20, changeable in Settings |
| At the limit | Further parcels are refused: "The bag is full (20 parcels). Close it before adding …" |
| Unknown tracking number | Refused after the API answers 404: "… is not a known shipment. It was not added." |
| Duplicate | Refused: "… is already in this bag."; the bag counts it, and the summary shows "… duplicate scan(s) rejected" |

**Choice:** a default limit of 20 parcels. When the limit is reached, further parcels are blocked with a clear message. Unknown tracking numbers are rejected, and duplicates are rejected.

**Trade-off accepted:** A genuine parcel may be rejected if its shipment has not yet been created or synchronized with the system. This can delay staff because they need to resolve the shipment record before adding it to the dispatch bag.

**With more time:** I would introduce a controlled process to verify and register unknown shipments before allowing them into the dispatch bag. This would help staff handle genuine parcels without compromising shipment data accuracy.

Screenshot: `docs/week9/windows/windows-light-uc3-bag-full.png`, `windows-light-uc3-bag-duplicate.png` (Windows); `docs/week9/android/android-light-uc3-camera-duplicate-qr.png`, `android-dark-uc3-bag-full-limit-2.png` (Samsung M35)

## D8 Windows fallback

**Options considered:** I considered making the application only for Android. I preferred supporting Windows as well. The Android app is primarily intended for branch counter staff to manage parcel scanning, intake and dispatch operations. The desktop app is intended for branch office staff to manage shipments and perform administrative operations. Delivery staff could be supported in a future version with dedicated delivery features.

**Observations (tested on Windows, 2026-12-26):**

| Device feature | What it does on Windows | Why |
|---|---|---|
| Scanner | No camera preview; "Camera scanning is not available on this device", and manual tracking-number entry | Camera scanning is not available on Windows in this implementation, and I don't have an additional scanner device. Even if a device is present, manual work is sometimes required at the time of a technical issue, so staff can manually enter the tracking number and continue their work. |
| Camera (intake photo) | The photo is chosen from an image file | I preferred allowing staff to select an existing photo because desktop computers may not have a webcam, and staff can use a picture already available on the computer. |
| GPS | "Location is not available on this device"; the intake is saved without a location; the branch finder asks for the city | A desktop computer at a post office counter usually stays at a fixed location and may not have GPS hardware. Therefore, staff can save the intake without GPS and select a city for branch lookup. |
| File picker / file saver | Work as on Android (Open and Save As dialogs) | I used the standard Windows Open and Save dialogs because they provide a familiar way to select and save files and integrate naturally with the Windows operating system. |

**Choice:** manual tracking-number entry for the scanner, an image file instead of the camera, GPS shown as unavailable while the intake can still be saved, a manual city choice for the branch finder, and the normal Windows file picker and saver.

**Trade-off accepted:** Some features are limited compared with Android, especially camera barcode scanning and GPS-based location capture. Staff need to use alternative methods or devices to complete these tasks.

**With more time:** I will improve Windows support by adding webcam-based barcode scanning and better location support where suitable hardware is available.

Screenshots: `docs/week9/windows/windows-light-scanner-manual-entry.png`, `windows-light-uc2-intake-photo-file.png`, `windows-light-uc2-location-unavailable.png`, `windows-light-uc6-finder-city.png`
