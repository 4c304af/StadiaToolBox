# Changelog

## Unreleased

- Added a Diagnostics page that measures the wired HID report rate directly from the input report stream (`RateProbe`), so a 1000 Hz firmware patch (RATE-B) can be verified: shows Hz, median interval, min/max and sample count.
- The Diagnostics page also links the existing firmware installer, which accepts any valid `.bin` image (including report-rate patches) and keeps the stock Stadia identity.
- Added guided Bluetooth firmware flashing for the controller (`Settings → Bluetooth firmware`), following the official SDP/flashloader method with SHA-256 verification and serial checks.
- Added Simplified Chinese (中文) interface, installer and README.

## 1.0.2

- Improved vibration gain, live adjustments and full-range tests.
- Added slider track clicks, update notifications and an app-only updater.

## 1.0.1

- Fixed incomplete translations in English, French and German.

## 1.0.0

- Initial release.