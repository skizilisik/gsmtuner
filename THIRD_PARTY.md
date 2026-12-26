# Third-Party Components

GSMTuner bundles or uses the following third-party open-source tools.
Each tool is covered by its own license; license texts are included in the respective projects/distributions.

| Component | Location | License |
|---|---|---|
| SharpOdinClient (Alephgsm) | `apks\sharpodin\SharpOdinClient.dll` | GPL-3.0 |
| APKEditor (REAndroid) | `apks\APKEditor.jar` | Apache-2.0 |
| apktool (iBotPeaches) | `apks\apktool.jar` | Apache-2.0 |
| uber-apk-signer (patrickfav) | `apks\uber-apk-signer.jar` | Apache-2.0 |
| scrcpy (Genymobile) | `apks\scrcpy\` | Apache-2.0 |
| Heimdall (Benjamin-Dobell) | `apks\heimdall\` | Upstream license |
| Zadig (Pete Batard) | `apks\heimdall\Heimdall Suite\Drivers\` | Upstream license |
| Android platform-tools (adb/fastboot) | Separate install (PATH) | Apache-2.0 |
| Java runtime | Separate install | JRE license |
| Brotli decoder (Google) - `brotlidec.dll`, `brotlicommon.dll` | repo root + embedded resource in `GSMTunerGUI.exe` | MIT |

Notes:
- SharpOdinClient is GPL-3.0; GSMTuner is licensed GPL-3.0 as well (see `LICENSE`).
- The other tools run as separate programs/aggregates; their own license terms apply.
