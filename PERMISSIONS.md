# Permissions and manifest entries

Source: merged launcher manifest of the debug build, 2026-12-25 (`com.Spectacle.ZENN`, min SDK 29, target SDK 36). Sources come from `manifest-merger-blame-debug-report.txt`.

## Permissions

| Permission | What it is for | Added by |
|---|---|---|
| `INTERNET` | Network access: Unity Gaming Services and loading ads | Unity / services; the ad SDK needs it too |
| `ACCESS_NETWORK_STATE` | Checking whether there is a connection | Unity / services; the ad SDK needs it too |
| `VIBRATE` | Vibrating the phone | Unity |
| `com.google.android.gms.permission.AD_ID` | Reading the advertising ID | **Google Mobile Ads** (`play-services-ads-api`) |
| `ACCESS_ADSERVICES_AD_ID` | Advertising ID through Android's ad services | **Google Mobile Ads** (`play-services-ads-api`) |
| `ACCESS_ADSERVICES_ATTRIBUTION` | Measuring whether an ad led to an action | **Google Mobile Ads** (`play-services-ads-api`) |
| `ACCESS_ADSERVICES_TOPICS` | Interest topics used to choose ads | **Google Mobile Ads** (`play-services-ads-api`) |
| `WAKE_LOCK` | Keeping the CPU awake during background work | `play-services-measurement-sdk-api` (ad SDK dependency) |
| `FOREGROUND_SERVICE` | Running background work as a visible service | `androidx.work:work-runtime` (ad SDK dependency) |
| `com.Spectacle.ZENN.DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION` | Keeps the app's internal broadcasts private | `androidx.core` |

## Entries added by the ad SDK

| Entry | What it is for |
|---|---|
| `APPLICATION_ID` (meta-data) | AdMob app ID. This is Google's sample ID |
| `UNITY_VERSION` (meta-data) | Tells the SDK the Unity version |
| `OPTIMIZE_AD_LOADING`, `OPTIMIZE_INITIALIZATION` (meta-data) | SDK performance settings |
| `AdActivity` | Shows full-screen ads |
| `MobileAdsInitProvider` | Prepares the SDK when the app starts |
| `AdService` | The SDK's background service |
| `OutOfContextTestingActivity` | SDK testing screen |
| `NotificationHandlerActivity` | Handles taps on the SDK's notifications |
| `<queries>`: browser, custom tabs, calendar, SMS, dialer | Lets ads check which apps can open their actions |
| `android.ext.adservices`, `org.apache.http.legacy` (optional libraries) | System libraries the SDK can use |

## Brought in by the ad SDK's libraries

| Entry | What it is for |
|---|---|
| `HsdpShimActivity`, `<queries>` package `com.android.vending` | Google Play component (`hsdp`) that works with the Play Store |
| `GoogleApiActivity`, `com.google.android.gms.version` | Google Play services |
| `InitializationProvider` | Starts AndroidX libraries |
| WorkManager services and receivers (`androidx.work.*`) | Scheduled background work |
| `MultiInstanceInvalidationService` (`androidx.room`) | Database used by WorkManager |
| `ProfileInstallReceiver` | Installs performance profiles |

## Entries from Unity

- `UnityPlayerGameActivity` (in use) and `UnityPlayerActivity` (disabled).
- `unitydl` intent filter: returns the player to the game after Unity Player Accounts sign-in.
- Features: OpenGL ES 3.1; Vulkan and touchscreen marked as not required.