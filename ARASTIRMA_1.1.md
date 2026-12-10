# GSMTuner GUI 1.1 - Arayüz Yenileme Ön Araştırması

Tarih: 10.12.2026
Kaynak: `cs/GSMTunerGui.cs` (MainForm, AppForm, HesapForm), `Catalogs.cs`
Sürüm 1 yedeği: `surum_1_yedek\`

---

## 1. Mevcut Durum Analizi (v1)

### Yapı
- Tek pencere (`MainForm`, 1150x720):
  - Üst panel (42px): Cihaz etiketi + ComboBox (700px) + "Yenile" + "Yeni cihaz bağla" (henüz boş)
  - Orta: Ara kutusu + açıklama + paket paneli (mutlak konumlandırılmış CheckBox'lar, 3 sütun x 334px) + sağda detay etiketi
  - Alt: 12 butonlu FlowLayoutPanel (Uygula, Tüm reklamları kapat, Seçim kaydet/yükle, Çözünürlük, Yazı boyutu, AOD, Dressroom, Yeniden başlat, Cihaz Durumu, Uygulamalar, Hesaplar)
  - Uyarı etiketi (58px) + log TextBox (110px) + StatusStrip

### Tespit edilen sorunlar
| # | Sorun | Etki |
|---|-------|------|
| S1 | Her şey `Left/Top` mutlak konumlandırılmış; pencere küçültülünce öğeler üst üste biner | Yüksek |
| S2 | `btnTWRPPush` (8,56) paket paneli (8,56) ile aynı konumda – panelin üstüne biner | Yüksek (bug) |
| S3 | adb çağrıları UI thread'inde senkron; cihaz yoksa/offline ise pencere donar (timeout yok) | Yüksek |
| S4 | Paket listesi her filtre değişiminde tüm CheckBox'ları silip yeniden üretiyor | Orta |
| S5 | Paketler düz liste; grup (reklam/bloat/sistem/risk) bazlı görsel ayrım yok | Orta |
| S6 | Buton hiyerarşisi yok – 12 eşdeğer buton, birincil eylem (Uygula) öne çıkmıyor | Orta |
| S7 | Log alanı sabit; filtre/renk/kopyala/temizle yok | Orta |
| S8 | Cihaz durumu (USB/Wi-Fi, device/recovery/download/offline) görsel rozet olarak gösterilmiyor | Orta |
| S9 | DPI farkındalığı yok (`AutoScaleMode` varsayılan, manifest yok) | Orta |
| S10 | Kısayollar yok (Ctrl+F, F5, Ctrl+S, Ctrl+Enter) | Düşük |
| S11 | "Yeni cihaz bağla" butonu işlevsiz | Düşük |
| S12 | TWRP işlemleri her cihaz durumunda görünüyor; yalnız recovery'de anlamlı | Düşük |
| S13 | Pencere boyutu/konumu ve bölünme oranları hatırlanmıyor | Düşük |
| S14 | AppForm / HesapForm stilleri ana pencereyle tutarsız | Düşük |

---

## 2. 1.1 Hedefi

> "Daha az tık, daha okunur ekran, daha zor kazara zarar."

- Ana akış: **Cihaz seç → paketleri gör/filtrele → işaretle → Uygula**. Her şey bu akışa hizmet etmeli.
- Kalıcı görünürlük: cihaz durumu, bekleyen değişiklik sayısı, risk uyarısı.
- Yıkıcı işlemler daima onay + yedekle aynı akışta.

---

## 3. Önerilen Yeni Düzen (taslak)

```
+------------------------------------------------------------------------------------+
| [GSMTuner 1.1]  [Cihaz: SM-S901B  ● çevrimiçi  USB] [Yenile] [+ Bağla] [Ayarlar]     |
+-----------------------------------------+------------------------------------------+
| Ara: [__________] [Grup: Tümü v]        |  DETAY                                   |
| [ ] Sadece değişenler [ ] Sadece riskli  |  Samsung Messages (com.samsung.android..)  |
|                                         |  Durum: açık    Risk: YOK                 |
| ▼ Reklam (12)                           |  Grup: reklam                             |
|   [x] Google Ads           AÇIK         |  Not: Reklam servisidir; kapatınca ...     |
|   [ ] Facebook AppInstall -> KAPALI     |  ---------------------------------------- |
| ▼ Sistem / Bloatware (48)               |  Eylem: [Aç] [Kapat] [APK yedekle]         |
|   [x] Bixby Voice          AÇIK         |                                          |
|   [ ] Samsung Push ...     AÇIK         |                                          |
| ...                                     |                                          |
|          (panel kaydırılabilir)         |                                          |
+-----------------------------------------+------------------------------------------+
| [UYGULA (3)]  [Seçim kaydet] [Yükle] [Tüm reklamları kapat]   Diğer: [Araçlar v]      |
+------------------------------------------------------------------------------------+
| UYARI: 2 paket kapatılacak ...                                    (uyarı şeridi)     |
+------------------------------------------------------------------------------------+
| LOG  [filtre: ____] [Kopyala][Temizle][▼]                               (katlanabilir) |
| 09:32:05 Cihaz tarama tamam: 2 cihaz tespit edildi.                                |
+------------------------------------------------------------------------------------+
| Hazır                        144 paket, 3 değişiklik bekliyor                v1.1 |
+------------------------------------------------------------------------------------+
```

### Yerleşim teknolojisi
- `SplitContainer` (sol: paket listesi, sağ: detay) + `TableLayoutPanel` iskeleti.
- Üst: `ToolStrip`/özel panel; alt: `StatusStrip`.
- Minimum boyut 900x550'de dahi çakışmasız (Dock/Anchor ile).

---

## 4. İyileştirme Listesi (önceliklendirilmiş)

### P0 - Kritik (1.1 için şart)
1. **Layout yeniden inşası:** mutlak konumlandırmayı bırak; Dock/Anchor + SplitContainer + TableLayoutPanel. (S1, S2)
2. **adb çağrılarını asenkron yap:** `Process` yerine arka plan + `BeginInvoke` ile log; **timeout** (ör. 20 sn) ve iptal. UI donması biter. (S3)
3. **Cihaz durumu rozetleri:** state (device/recovery/download/fastboot/offline), bağlantı türü (USB/Wi-Fi), model/SN; çevrimdışı cihaz soluk göster. (S8)
4. **Paket listesi:** CheckBox yığını yerine **ListView (Details) / DataGridView**:
   - Sütunlar: Durum | Paket | Grup | Risk
   - `VirtualMode` ile performans (S4)
   - Gruplama + katlanabilir grup başlıkları (S5)
   - Sıralama (ad, durum, grup, risk)

### P1 - Önemli (kullanım rahatlığı)
5. **Filtre alanı:** anlık arama + grup seçici + "sadece değişenler" / "sadece riskli" / "sadece kaldırılmış" hızlı filtreleri; eşleşen metni vurgula.
6. **Buton hiyerarşisi:** `Uygula` birincil (vurgulu, değişiklik sayacıyla), ikincil eylemler menü/araç çubuğunda gruplu:
   - Hızlı: Uygula, Tüm reklamları kapat
   - Seçim: Kaydet / Yükle
   - Araçlar menüsü: Çözünürlük, Yazı boyutu, AOD, Dressroom, Cihaz Durumu, Yeniden başlat
   - Ekranlar: Uygulamalar, Hesaplar
7. **Detay paneli:** seçili paketin adı, paket adı, grup, risk rozeti, durum, not; eylem butonları (Aç/Kapat/APK yedekle).
8. **Log paneli:** katlanabilir, seviyeli renk (bilgi/uyarı/hata), filtre, kopyala, temizle, otomatik kaydırma.
9. **Onay diyaloğu standardı:** yıkıcı işlemde plan özeti + otomatik yedek notu + "Evet/Hayır" (kullanıcı kuralı: her telefon işlemi önce sorulur).
10. **TWRP eylemleri bağlama duyarlı:** yalnız cihaz recovery durumundayken görünür (Yedekle, Cache temizle, Dosya yükle). (S12)
11. **Kısayollar:** Ctrl+F ara, F5 yenile, Ctrl+S seçim kaydet, Ctrl+O seçim yükle, Ctrl+Enter uygula, Esc filtre temizle. (S10)

### P2 - İnce ayar
12. **DPI farkındalığı:** app.manifest (`dpiAware=true`) + `AutoScaleMode.Dpi`. (S9)
13. **Pencere durumu kalıcılığı:** boyut/konum/splitter oranı/filtre son tercihleri (küçük ayar dosyası). (S13)
14. **Tutarlı stil:** AppForm/HesapForm aynı renk/boşluk/font düzeni; ortak `Tema` yardımcı sınıfı. (S14)
13. **"Yeni cihaz bağla" akışı:** `adb connect <ip:port>` / `adb pair` diyaloğu (ya da butonu kaldır). (S11)
16. **Sürüm etiketi:** pencere başlığı ve durum çubuğunda "v1.1"; hakkında penceresi.
17. **İşlem ilerleme göstergesi:** Uygula sırasında düğmeleri devre dışı bırak + ilerleme çubuğu.

---

## 5. Teknik Notlar

- **Çerçeve:** Mevcut `csc.exe` (.NET Framework 4.x) ile devam; WinForms 4.8 Windows'ta hazır gelir, taşınabilirlik korunur. (Alternatif: .NET 8 WinForms - modern ama runtime kurulumu gerekir.)
- **Async adb:** `Task.Run` + `Process.WaitForExit(timeout)`; UI güncellemeleri `Invoke/BeginInvoke`.
- **Kaynak ayrımı:** MainForm ~700 satır; 1.1'de `MainForm.cs`, `PaketListesi.cs`, `Tema.cs`, `Adb.cs` olarak bölmek bakımı kolaylaştırır.
- **Geriye uyumluluk:** `cihaz_veritabani.json` ve `Katalog.Liste()` şeması değişmez; tüm işlemler korunur (yedekleme, AOD, Dressroom, mDNS, hesap DB vb.).
- **Test stratejisi:** her aşamada `DERLEME HATASIZ` + 5 sn pencere açılış testi + gerçek cihazda duman testi.

---

## 6. Uygulama Planı (aşamalar)

| Aşama | İçerik | Çıktı |
|-------|--------|-------|
| A1 | İskelet: ana pencere Dock/Anchor + SplitContainer + üst araç çubuğu + durum çubuğu | Derlenir, çalışır, aynı işlevler |
| A2 | Paket listesi ListView'e taşıma + filtre + gruplama | Ana akış |
| A3 | Detay paneli + uyarı şeridi + log paneli | Kullanılabilirlik |
| A4 | Async adb + timeout + ilerleme | Donma biter |
| A5 | Bağlam duyarlı TWRP, cihaz rozetleri, kısayollar, kalıcı ayarlar | Cila |
| A6 | AppForm/HesapForm stil birleştirme + v1.1 etiketi + duman testi | 1.1 |

---

## 7. Karar Noktaları

1. **Paket listesi:** ListView/DataGridView (önerilir) mi, grup başlıklı CheckBox düzeni mi? → *bekliyor*
2. **Araçlar:** alt butonlar mı (mevcut), sağ tıklama menüsü mü, `Araçlar` menüsü mü? → *bekliyor*
3. **Çerçeve:** ✅ **KARAR: WinForms + özel tema** (.NET Framework 4.8, aynı csc zinciri)
4. **Ekran düzeni:** ✅ **KARAR: Sol kenar çubuğu navigasyon** (tek pencere)
5. **Tema:** ✅ **KARAR: Açık + koyu tema** (Ayarlar'dan seçilir)
6. **A1-A3 öncelik mi** (görünür iyileşme), **A4 öncelik mi** (donma çözümü)? → *A1-A3 önce, A4 hemen ardından*

---

## 8. Sonraki Adım

Kullanıcı onayı sonrası **A1 iskeleti** ile başlanır; her aşama derlenir ve `surum_1_yedek`'e dokunulmadan yeni dosyalar üzerinde ilerlenir.

---

## 9. Modern Yapı Önerisi

### 9.1 Tasarım dili (Fluent'ten esinlenen, bağımlılıksız)

- **Tipografi:** `Segoe UI Variable` (yoksa `Segoe UI`), net hiyerarşi: Başlık 16-18pt yarı kalın, gövde 9-10pt, altyazı 8pt gri.
- **Izgara:** 8px tabanlı boşluklar, 8-12px köşe yarıçapı (yuvarlatılmış paneller `GraphicsPath` ile), 1px ince kenarlık.
- **Renkler:** Tek vurgu rengi (ör. mavi `#0A84FF`) + nötr yüzeyler; **açık ve koyu tema** (koyu: `#1E1E1E` zemin, `#2B2B2B` kart).
- **İkonlar:** Ek bağımlılık yok – Windows'ta hazır gelen **`Segoe MDL2 Assets` / `Segoe Fluent Icons`** glif fontu (cihaz, yenile, uygulama, dişli, terminal, çöp kutusu...). Proje ikonu yine `simge.ico`.
- **Durumlar:** hover/deaktif/hover vurgusu; ağır animasyon yok, yalnız yumuşak geçişler.
- **Geri bildirim:** İşlem sonrası kısa "toast" şerit (yeşil başarı / kırmızı hata) + log.

### 9.2 Navigasyon: sol kenar çubuğu (sidebar)

Sekmeler yerine **sol dikey menü** (VS Code / ADB AppControl tarzı):

```
[GSMTuner 1.1]
▸ Cihazlar        (rozet: 3)
▸ Paketler        (ana ekran)
▸ Uygulamalar
▸ Hesaplar
▸ Araçlar         (Çözünürlük, Yazı, AOD, Dressroom, Yeniden başlat)
▸ Log / Konsol
──────────────
▸ Ayarlar         (tema, DPI, kalıcı tercihler)
```

- Üstte cihaz kartı: model, SN kısaltması, bağlantı rozeti (● çevrimiçi USB / Wi-Fi / recovery / offline), "Yenile" ikonu.
- Ana içerik sağda değişir; alt durum çubuğu sabit.

### 9.3 Başlıca bileşenler (yeniden kullanılabilir özel kontroller)

| Kontrol | Açıklama |
|---|---|
| `KartPanel` | Yuvarlatılmış köşeli, ince gölgeli/kenarlıklı panel |
| `VurguButon` | Birincil eylem (Uygula) – dolu vurgu rengi |
| `IkincilButon` | Şeffaf zemin + kenarlık |
| `Rozet` | Renkli küçük etiket: AÇIK / KAPALI / RİSKLİ / TWRP / OFFLINE |
| `AramaKutusu` | Yer tutuculu, temizle (×) ikonlu, `Ctrl+F` odaklı |
| `FiltreCip` | Tıklanabilir filtre çipleri: Tümü / Reklam / Sistem / Değişenler / Riskli |
| `BosDurum` | Veri yokken açıklayıcı ikon + metin ("Cihaz bağlayın") |
| `Toast` | Kısa süreli bildirim şeridi |
| `KomutPaleti` | `Ctrl+K` ile tüm eylemleri arayarak çalıştırma (VS Code tarzı) |

### 9.4 Ekran bazlı modernleşme

1. **Paketler (ana ekran):**
   - Üstte arama + çipler + "sadece değişenler" anahtarı
   - Liste: sanal `ListView` – satırda durum noktası, paket adı, grup etiketi, risk ikonu
   - Sağda bağlam paneli: seçili paketin açıklaması + hızlı eylemler
   - Altta sabit birincil çubuk: **Uygula (N)** + bekleyen değişiklik özeti
2. **Cihazlar:** kart tabanlı liste (her cihaz bir kart: model, SN, tür, durum, bağlan/kes).
3. **Uygulamalar:** paket listesiyle aynı görsel dilde; APK yükle sürükle-bırak (drag & drop `AllowDrop`).
4. **Hesaplar:** hesap kartları, boş durum, yedekle/geri yükle butonları.
5. **Log:** katlanabilir alt panel; seviye renkleri, filtre, kopyala/temizle, otomatik kaydırma.
6. **Araçlar:** kart grid'i (her araç bir kart: ikon + başlık + kısa açıklama + buton) – buton çorbası yerine.

### 9.5 Etkileşim iyileştirmeleri

- Anlık arama (debounce 200 ms), eşleşme vurgusu
- Çoklu seçim + Shift/Ctrl davranışı
- Sağ tık bağlam menüsü (paket: Aç/Kapat/APK yedekle/Detay)
- Yıkıcı işlemlerde standart onay kartı: plan özeti + "otomatik yedek alınacak" bilgisi
- Klavye: `Ctrl+F`, `F5`, `Ctrl+S`, `Ctrl+O`, `Ctrl+Enter`, `Ctrl+K`, `Esc`

---

## 10. Piyasa Referansları ve Alınabilecek Fikirler

| Uygulama | Beğenilen yön | GSMTuner'a uyarlama |
|---|---|---|
| **ADB AppControl** | Koyu tema, solda cihaz paneli, uygulama listesi, konsol |
| **Universal Android Debloater (UAD)** | Kategori bazlı paket açıklamaları, öneri seviyeleri (Recommended/Advanced/Expert), seçim dışa/içe aktarma |
| **Microsoft Phone Link / Smart Switch** | Büyük dostça cihaz kartı, net bağlantı durumu, tek birincil eylem |
| **Android Studio Device Manager** | Cihaz durumu rozetleri (device/recovery/offline) |
| **VS Code** | Komut paleti, katlanabilir paneller, sabit durum çubuğu |
| **Fluent/Material Design** | 8px ızgara, kartlar, çipler, boş durumlar, toast |

> Not: Bu sürümde internet araması sağlayıcı hatası verdi (HTTP 402); referanslar mevcut bilgiden derlendi. İsterseniz bağlantılar erişilebilir olduğunda tekrar doğrulanır.

---

## 11. Teknolojik Yön Seçenekleri

| Seçenek | Artı | Eksi | Öneri |
|---|---|---|---|
| **A. WinForms + özel tema** (mevcut zincir) | Aynı `csc` derleme, sıfır bağımlılık, hızlı | Animasyon sınırlı | **1.1 için önerilir** |
| B. WinForms + hazır tema kütüphanesi | Hazır kontroller | Lisans riski (Guna/Bunifu ücretli), boyut | Orta |
| C. **WPF** (.NET Framework 4.8, kod tabanlı) | Modern XAML, animasyon, vektörel | Derleme zinciri değişir (MSBuild), daha büyük yeniden yazım | 2.0 adayı |
| D. Avalonia / .NET 8 | En modern, çok platform | Runtime kurulumu gerekir | 2.0 adayı |

**Karar önerisi:** 1.1'i **A** ile yap (aynı exe, aynı klasör, aynı adb mantığı), 2.0 için C/D'yi değerlendir.

---

## 12. Kullanıcı Önerileri (Senden Bekleniyor)

Senin eklemek istediğin fikirleri buraya not edeceğim. Şimdilik toplanacak alanlar:
- Hangi ekranlar öncelikli? (Paketler / Cihazlar / Uygulamalar / Hesaplar / Araçlar)
- Koyu tema şart mı, açık sistem teması yeterli mi?
- Piyasada beğendiğin bir uygulama var mı? (adı + beğendiğin yön)
- Animasyon/ikon dili tercihi?
- Sol menü mü, sekmeler mi, tek ekran mı?

> Bu başlığı senin önerilerinle dolduracağız; ardından A1 iskeletine başlanır.
