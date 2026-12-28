# Week 9 decisions

Device used for the measurements: Samsung Galaxy M35 (SM-M356B), Android 17.

Each decision records the options considered, measurements or observations, the choice, the accepted trade-off, and one thing I would change with more time.

## D1 Barcode library

**Options considered:** ZXing.Net.Maui.Controls and BarcodeScanning.Native.Maui with QRCoder.

**Measurements (taken on my Samsung M35):** I tested ZXing.Net.Maui.Controls three times using the same QR code displayed on the laptop screen. I did not test the alternative library or a printed label.

| Library | Attempt | Label on screen: decode time / read? | Label on paper: decode time / read? | Lighting |
|---|---|---|---|---|
| ZXing.Net.Maui.Controls | 1 | 0.46 s / yes | Not measured (no printer available) | Evening, room light on |
| ZXing.Net.Maui.Controls | 2 | 0.38 s / yes | Not measured (no printer available) | Evening, room light on |
| ZXing.Net.Maui.Controls | 3 | 0.45 s / yes | Not measured (no printer available) | Evening, room light on |

The three counted screen attempts were taken on 2026-12-27 at 19:43. I scanned the QR code for APX-90000004 displayed on the laptop screen in the Label page of the Windows app. I measured the time from tapping **Start scan** to the decoded value appearing. An earlier set at 19:33 (APX-90000002: 0.58, 0.39 and 0.38 seconds) is not included because I did not record whether that code was displayed on a screen or printed.

The average time for the three counted attempts was approximately 0.43 seconds, and all three scans succeeded. This result suggests that the scan was quick in this test. It does not establish how the library performs with printed labels or under different counter conditions.

I considered BarcodeScanning.Native.Maui with QRCoder, but I did not install or test it. Therefore, I cannot claim that ZXing is faster or more accurate than that alternative.

**Choice:** I chose ZXing.Net.Maui.Controls because it supports QR codes and Code 128 barcodes. I wanted to use one library for the barcode scanning and generation requirements rather than introduce separate libraries.

**Trade-off accepted:** Camera-based barcode scanning is available on Android, but not on Windows in this implementation. Windows staff can enter the tracking number manually, and the app can still generate QR codes and Code 128 barcodes on Windows. I accepted manual entry as the Windows fallback because Android is the mobile device used for the scanning workflow in this assignment. I did not have a separate barcode scanner or a printed label available for testing.

**With more time:** I would test QR codes and Code 128 labels on both screens and printed labels under different lighting conditions. I would also install and test the alternative library so that I could compare the results using the same labels and conditions.

Screenshot (cropped to the results): [android-d1-d2-results-cropped.png](docs/week9/android/android-d1-d2-results-cropped.png)

## D2 Photo quality vs size

**Options considered:** Keep the photo at its original full size, or resize it to 1600 pixels on the longest side and save it as JPEG at quality 80.

My priority is to retain enough detail to identify parcel damage, such as a crushed corner, a torn seal or damaged packaging. Storage space and processing time matter, but the photo must remain useful as evidence.

**Measurements (taken on my Samsung M35, using the same photo):**

| Same photo | Width x height | File size |
|---|---|---|
| Full size (original) | 4080 x 3060 | 4,068,554 bytes (4.07 MB) |
| Resized, JPEG quality 80 | 1200 x 1600 | 236,986 bytes (0.24 MB) |

I measured the files on 2026-12-27 at 19:40 and 19:41 using the measuring app. The resized file is approximately 94% smaller than the original. The original is about 17 times larger than the resized file.

**Damage-detail check:** On 2026-12-27, I took two photos of the same torn box. The Branch app photo was 1200 x 1600 pixels and 253,799 bytes (taken at 21:29). The normal camera app photo was full size and 4,404,936 bytes (taken at 21:30). I could see the tear in both photos. The comparison is shown in the linked close-up.

Where photos are stored: The app stores photos in its private data folder under `intake-photos/`, with one file per intake named using the tracking number and time.

When photos are deleted: A photo is deleted when it is retaken, removed, or when I leave the intake without saving it. Android's image loader may also keep a smaller display copy in the app's private cache, which Android can clear. A saved intake photo is not automatically deleted by the app. There is no photo upload to a server, so the phone holds the saved photo evidence.

**Choice:** I chose to resize photos to 1600 pixels on the longest side and use JPEG quality 80. In my file-size test, the resized image was approximately 0.24 MB compared with 4.07 MB for the original. In my damage-detail check, I could still see the tear in the resized photo. This gives me a practical balance between storage use and retaining visible evidence of damage.

**Trade-off accepted:** The resized and compressed photo may contain less detail than the original full-resolution photo. I accepted this reduction because the tear remained visible in my comparison, while the file size was much smaller.

**With more time:** I would test more examples of parcel damage, including crushed corners, torn packaging and damaged seals. I would compare different image dimensions and JPEG quality settings to find a better-supported balance between image clarity and storage use. I would also investigate a safe way to manage old photos without losing important intake evidence.

Screenshots (cropped to the results; the full-size image and resized image are the same source photo): [android-d1-d2-results-cropped.png](docs/week9/android/android-d1-d2-results-cropped.png). Damage-detail comparison: [android-d2-damage-comparison-cropped.png](docs/week9/android/android-d2-damage-comparison-cropped.png)

## D3 GPS accuracy vs speed

**Options considered:** Medium or High location accuracy, and using the last known location or requesting a fresh location fix.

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

**Indoor test notes:** The first indoor set was taken on 2026-12-27 at 19:06, a few seconds apart, using a separate measuring app that requests a location in the same way as the Branch app. The phone's location log shows that every position came from the network provider, not satellites. In a second indoor set, taken between 19:15 and 19:18, every attempt returned an accuracy of ±100 m in 0.1 seconds or less. Four readings were labelled "Outdoors" in the screenshot, but they were taken indoors and are not included in the outdoor measurements.

**Outdoor test notes:** The outdoor readings were taken on 2026-12-27 between 19:23 and 19:29, in the order shown in the table. Two of the 13 positions came from satellites: Medium try 3 and High try 6. The other positions came from the network provider. Every position was reported as 0 seconds old. The screenshot numbers these attempts from #3.

**Timeout:** I set the timeout to 10 seconds. Two later Medium-accuracy requests took 5.4 seconds and 7.7 seconds: the first was a satellite-only request in the Branch app at 20:14, and the second was an indoor request in the measuring app at 20:32. These results show that some requests can take longer than five seconds. I chose 10 seconds to allow more time for a location result without making counter staff wait as long as they might with a 30-second timeout.

**Last known location:** The app does not use a last known location if it is more than 30 seconds old. An old location may show where the staff member was previously rather than where the parcel was received. This could create incorrect receiving-location evidence, so the app rejects locations older than 30 seconds.

**Choice:** I chose Medium accuracy because it provides a reasonable balance between location accuracy and response time for this workflow. In my measurements, High accuracy did not consistently produce more accurate results than Medium. For example, some outdoor readings from both settings reported ±100 m, while some readings from both settings were more accurate.

**Trade-off accepted:** Medium accuracy can sometimes return a less precise location, including readings of ±100 m in my tests. If an acceptable current location is unavailable, staff can still save the intake without GPS information.

**With more time:** I would repeat the tests in more indoor and outdoor locations and compare the reported coordinates with known locations. This would help me assess how reliably the app records the parcel's actual receiving location.

Screenshots: [indoors](docs/week9/android/android-d3-indoors-first-set.png), [outdoors](docs/week9/android/android-d3-outdoors.png)

## D4 Permission timing and denial

**Options considered:** Request camera and location permissions when the app starts, or request each permission only when the user opens a feature that needs it.

**Observations:**

| Permission | When it is asked | Refused once: what the user sees | Refused permanently: what the user sees |
|---|---|---|---|
| Camera | When the scanner or dispatch bag opens, and when **Take photo** is pressed on the intake page | Scanner: "Camera access was refused. Allow it to scan labels, or enter the number below." with **Try again** and **Open settings**. Intake: "Camera access was refused. Allow it to photograph the parcel, or save the intake without a photo." with **Open settings**. | Scanner: "Camera access is turned off for ApexPost Branch. Open settings to allow it, or enter the number below." Intake: "Camera access is turned off for ApexPost Branch. Open settings to allow it." Both provide **Open settings**; Android does not ask again. |
| Location | When **Mark received here** is pressed, and when the nearest-branch finder opens | Intake: "Location access was refused. Allow it to record where the parcel was received, or save without a location." Finder: "Location access was refused. Allow it to find the nearest branch, or choose your city." Both provide **Open settings**. | Intake: "Location access is turned off for ApexPost Branch. Open settings to allow it." Finder shows the same message with the option to choose a city. Both provide **Open settings**; Android does not ask again. |

**Choice:** I chose to request each permission only when the user uses a feature that needs it. Requesting camera and location permissions together when the app starts would ask for access before the user understands why it is needed. Requesting permissions at the point of use follows the principle of asking only for the access required by the feature being used.

**Trade-off accepted:** Staff may accidentally refuse a permission when they are in a hurry. The related feature may then be unavailable until they try again or enable the permission through Android Settings. If Android stops showing the permission prompt after repeated refusals, staff must use Settings to enable it.

**With more time:** I would show a short explanation before the Android permission prompt so that staff understand why the feature needs camera or location access.

Screenshots (`docs/week9/android/`): `android-light-uc1-camera-refused.png`, `android-light-uc1-camera-refused-permanently.png`, `android-light-uc2-camera-refused-fixed.png`, `android-light-uc2-camera-refused-permanently-fixed.png`, `android-light-uc2-location-refused-fixed.png`, `android-light-uc2-location-refused-permanently-fixed.png`, `android-light-uc6-location-refused-fixed.png`, `android-light-uc6-location-refused-permanently-fixed.png`

## D5 CSV import on errors

**Options considered:** Stop the entire CSV import when the application finds the first invalid row, or skip invalid rows and continue importing the valid rows.

**Measurements (`samples/shipments.csv`, imported on Windows on 2026-12-26):**

| Rows | Valid | Invalid on the device | Created (201) | Refused 400 | Refused 409 |
|---|---|---|---|---|---|
| 13 | 8 | 5 | 5 | 2 | 1 |

**Import rules checked against the code and tested as noted below:**

| Rule | Behaviour in the app |
|---|---|
| Invalid rows | Listed with their reason and not sent to the API. |
| A row the API refuses (400 or 409) | Marked with the API's response; the import continues with the next row. |
| A tracking number repeated in the file | Invalid from its second occurrence: "Duplicate of line N". |
| A weight written with a comma, such as `"1,5"` | Invalid on the device, so it is not interpreted as 15 kg. Tested on 2026-12-27 on Windows and Samsung M35. |
| Maximum rows | 500 per file; a longer file is refused as a whole. Tested on 2026-12-27 with 501 rows on Windows and Samsung M35. Message: "The file has 501 rows; at most 500 can be imported at once." |

**Choice:** I chose to skip invalid rows and continue importing valid rows. This allows staff to import correct shipment records without correcting the entire file first. They can review the failed rows separately. I also chose to reject repeated tracking numbers from their second occurrence because a tracking number should identify one shipment. Allowing duplicates could create confusion during scanning, shipment lookup and tracking history. The maximum file size is 500 rows, which keeps each import to a defined batch instead of allowing an unbounded number of rows in one operation.

**Trade-off accepted:** Staff may not notice that some rows were skipped, especially when importing a large file. They need to review the import results to identify records that were not created.

**With more time:** I would improve the final import summary to show every row and clearly separate successfully created rows, API-refused rows and locally skipped invalid rows. This would help staff understand the result for each shipment immediately.

Screenshots: `docs/week9/windows/windows-light-uc5-result.png` (Windows); `docs/week9/android/android-light-uc5-api-refused.png`, `android-dark-uc5-over-500-rows.png` (Samsung M35)

## D6 Pass the object or pass an ID

**Options considered:** Pass the complete shipment object between pages, or pass only its tracking number (ID) and let the destination page retrieve the latest shipment details.

**Observations:**

| Where | Passed | Why |
|---|---|---|
| Shipments list → details, details → edit, details → intake, details → label | The tracking number (an ID) | The details page can fetch the latest shipment information from the server. If another staff member updates the shipment, the page can show the updated information instead of using an older object. |
| Branch finder → branch details | The branch ID | Branch information is stored locally in the application. The details page can find the required branch using its ID without making an unnecessary internet request or passing the complete branch object. |
| Dispatch bag → bag summary | The `DispatchBag` object | The bag is created and maintained locally in the application and is not saved on the server. Passing the complete bag object allows the summary page to display its current scans and information without trying to fetch an object that does not exist on the server. |
| Scanner → the page that opened it | The scanned tracking number, returned with `GoToAsync("..", parameters)` | The scanner returns the tracking number to the page that opened it. That page decides whether to open an existing shipment or offer to create a new one. |

**Choice:** I chose to pass the tracking number for a shipment so that the destination page can retrieve the latest server data. I pass the branch ID because branch information is already stored locally. I pass the complete `DispatchBag` object because the bag is maintained locally and has no server record to retrieve. The scanner returns only the tracking number so that the page that opened it can decide what to do next.

**Trade-off accepted:** The shipment details page depends on network connectivity to retrieve the latest information. If the server is unreachable or the internet connection is unavailable, the application may not be able to load the shipment details, and staff may have to retry.

**With more time:** I would consider a local cache for previously loaded shipment details so that staff can still view available information when the server is temporarily unavailable.

Screenshots: [shipment details, opened from a scanned tracking number](docs/week9/android/android-light-uc1-scan-details.png), [bag summary, opened with the `DispatchBag` object](docs/week9/android/android-light-uc3-camera-summary.png) (Samsung M35)

## D7 Dispatch bag rules

**Options considered:** Allow an unlimited number of parcels in a dispatch bag or set a maximum limit. I also considered allowing unknown tracking numbers with a warning or rejecting them until the shipment exists in the system.

**Observations (tested on Windows with manual entry on 2026-12-26 and on the Samsung M35 on 2026-12-27):**

| Rule | Behaviour |
|---|---|
| Default bag limit | 20, changeable in Settings. |
| At the limit | Further parcels are refused: "The bag is full (20 parcels). Close it before adding …" |
| Unknown tracking number | Refused after the API returns 404: "… is not a known shipment. It was not added." |
| Duplicate | Refused: "… is already in this bag."; the bag counts it, and the summary shows "… duplicate scan(s) rejected". |

**Choice:** I chose a default limit of 20 parcels so that a dispatch bag represents a manageable batch of shipments. The limit can be changed in Settings. When the limit is reached, the app blocks further additions and displays a message. Unknown tracking numbers are rejected because they do not match a shipment in the system. Duplicate scans are also rejected so that the same shipment is not added more than once.

**Trade-off accepted:** A genuine parcel may be rejected if its shipment has not yet been created or synchronized with the system. Staff must resolve the shipment record before adding that parcel to the dispatch bag, which may delay the process.

**With more time:** I would introduce a controlled process to verify and register unknown shipments before allowing them into the dispatch bag. This would help staff handle genuine parcels without compromising shipment data accuracy.

Screenshots: `docs/week9/windows/windows-light-uc3-bag-full.png`, `windows-light-uc3-bag-duplicate.png` (Windows); `docs/week9/android/android-light-uc3-camera-duplicate-qr.png`, `android-dark-uc3-bag-full-limit-2.png` (Samsung M35)

## D8 Windows fallback

**Options considered:** Build the application only for Android, or support both Android and Windows with platform-appropriate ways to complete tasks when a device feature is unavailable. For Windows, the fallback options include manual tracking-number entry, selecting an existing image file, saving an intake without GPS, and choosing a city in the branch finder.

**Observations (tested on Windows on 2026-12-26):**

| Device feature | What it does on Windows | Why |
|---|---|---|
| Scanner | No camera preview; displays "Camera scanning is not available on this device" and allows manual tracking-number entry. | Camera scanning is not available on Windows in this implementation, and I did not have an additional scanner device. Manual entry lets staff continue when camera scanning is unavailable. |
| Camera (intake photo) | Allows the user to choose an image file. | A desktop computer may not have a webcam. Selecting an existing image lets staff attach a photo already available on the computer. |
| GPS | Displays "Location is not available on this device"; the intake can be saved without a location, and the branch finder asks the user to choose a city. | A desktop computer at a post office counter may stay at a fixed location and may not have GPS hardware. Staff can still save the intake without GPS and choose a city for branch lookup. |
| File picker / file saver | Uses Windows Open and Save As dialogs. | These standard dialogs provide a familiar way to select and save files on Windows. |

**Choice:** I chose to support Windows as well as Android, using a fallback for each unavailable device feature. On Windows, staff can enter tracking numbers manually, select an image file for an intake photo, save an intake without GPS information, choose a city for the branch finder, and use the standard file picker and file saver.

**Trade-off accepted:** Some features are more limited on Windows than on Android, especially camera-based barcode scanning and GPS-based location capture. Staff must use the available fallback methods to complete those tasks.

**With more time:** I would improve Windows support by adding webcam-based barcode scanning and better location support where suitable hardware is available.

Screenshots: `docs/week9/windows/windows-light-scanner-manual-entry.png`, `windows-light-uc2-intake-photo-file.png`, `windows-light-uc2-location-unavailable.png`, `windows-light-uc6-finder-city.png`
