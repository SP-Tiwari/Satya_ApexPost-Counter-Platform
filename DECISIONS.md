# Week 9 decisions

<!-- Structure only. Each section is to be written by the project owner, in their own words, from their own measurements and observations on their own device (assignment Part G). Delete these comments when the file is complete. The signed handwritten summary is a separate deliverable: docs/week9/decisions-handwritten.jpg. -->

Device used for the measurements: _(phone model, Android version)_

Each decision gives: the options considered, the measurements in a small table, the choice, the trade-off accepted, and one thing to change with more time.

## D1 Barcode library

**Options considered:**

**Measurements:**

| Library | Attempt | Decode time (label on screen) | Decode time (label on paper) | Lighting |
|---|---|---|---|---|
| | 1 | | | |
| | 2 | | | |
| | 3 | | | |

Windows support:

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshot:

## D2 Photo quality vs size

**Options considered:**

**Measurements:**

| Same photo | Width x height | File size |
|---|---|---|
| Full size | | |
| Chosen size or compression | | |

Where photos are stored, and when old ones are deleted:

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshot:

## D3 GPS accuracy vs speed

**Options considered:**

**Measurements:**

| Accuracy | Place | Try | Time to fix | Reported accuracy |
|---|---|---|---|---|
| Medium | Indoors | 1 | | |
| Medium | Indoors | 2 | | |
| Medium | Indoors | 3 | | |
| Medium | Outdoors | 1 | | |
| Medium | Outdoors | 2 | | |
| Medium | Outdoors | 3 | | |
| High | Indoors | 1 | | |
| High | Indoors | 2 | | |
| High | Indoors | 3 | | |
| High | Outdoors | 1 | | |
| High | Outdoors | 2 | | |
| High | Outdoors | 3 | | |

Timeout, and whether the last known location is ever used:

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshot:

## D4 Permission timing and denial

**Options considered:**

**Observations:**

| Permission | When it is asked | Refused once: what the user sees | Refused permanently: what the user sees |
|---|---|---|---|
| Camera | | | |
| Location | | | |

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshots:

## D5 CSV import on errors

**Options considered:**

**Measurements (with samples/shipments.csv):**

| Rows | Valid | Invalid on the device | Created (201) | Refused 400 | Refused 409 |
|---|---|---|---|---|---|
| | | | | | |

Continue or stop on the first invalid row; how duplicates and a 409 are handled; the maximum number of rows:

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshot:

## D6 Pass the object or pass an ID

**Options considered:**

**Observations:**

| Where | Passed | Why |
|---|---|---|
| | | |

**Choice:**

**Trade-off accepted:**

**With more time:**

## D7 Dispatch bag rules

**Options considered:**

**Observations:**

| Rule | Behaviour |
|---|---|
| Default bag limit | |
| At the limit | |
| Unknown tracking number | |
| Duplicate | |

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshot:

## D8 Windows fallback

**Options considered:**

**Observations:**

| Device feature | What it does on Windows | Why |
|---|---|---|
| Scanner | | |
| Camera | | |
| GPS | | |
| File picker / file saver | | |

**Choice:**

**Trade-off accepted:**

**With more time:**

Screenshots:
