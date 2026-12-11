# Üçüncü Taraf Bileşenler

GSMTuner, aşağıdaki üçüncü taraf açık kaynak araçları içerir veya kullanır.
Her araç kendi lisansına tabidir; lisans metinleri ilgili projelerin dağıtımlarında/r depolarında yer alır.

| Bileşen | Konum | Lisans |
|---|---|---|
| SharpOdinClient (Alephgsm) | `apks\sharpodin\SharpOdinClient.dll` | GPL-3.0 |
| APKEditor (REAndroid) | `apks\APKEditor.jar` | Apache-2.0 |
| apktool (iBotPeaches) | `apks\apktool.jar` | Apache-2.0 |
| uber-apk-signer (patrickfav) | `apks\uber-apk-signer.jar` | Apache-2.0 |
| scrcpy (Genymobile) | `apks\scrcpy\` | Apache-2.0 |
| Heimdall (Benjamin-Dobell) | `apks\heimdall\` | Üst projenin lisansı |
| Zadig (Pete Batard) | `apks\heimdall\Heimdall Suite\Drivers\` | Üst projenin lisansı |
| Android platform-tools (adb/fastboot) | Ayrı kurulum (PATH) | Apache-2.0 |
| Java runtime | Ayrı kurulum | Kendi lisansı (JRE) |

Notlar:
- SharpOdinClient GPL-3.0'dır; GSMTuner da GPL-3.0 olarak lisanslanmıştır (bkz. `LICENSE`).
- Diğer araçlar ayrı programlar olarak çalıştırılır/toplanır; kendi lisans koşulları geçerlidir.
