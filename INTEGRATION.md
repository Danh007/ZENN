# Google Mobile Ads integration

Plugin: com.google.ads.mobile <version from manifest.json>, via OpenUPM

## Steps
1. Added the OpenUPM scoped registry (scope com.google).
2. Installed the plugin and resolved the Android libraries.
3. Set Google's sample app ID in the plugin settings.
4. Added IAdsService, AdMobAdsService and DummyAdsService.
5. Registered the service in Bootstrap and added the shop button.

## Not covered by the slides
- The resolver popup offered Always Resolve / Skip / Resolve, not Enable.

## A tutorial mistake
A tutorial dated 2025 uses new RewardedAd(...), LoadAd() and IsLoaded(). Google's migration guide says full-screen formats load through a static Load() since version 8