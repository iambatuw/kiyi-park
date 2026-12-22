# Kıyı Park 1.0.0 · Sürüş ve test raporu

**22 Aralık 2026** · Windows x64 · Unity 6000.7.1f1 · [Sürüm sayfası](https://github.com/iambatuw/kiyi-park/releases/tag/v1.0.0) · [Görsel raporu indir](https://github.com/iambatuw/kiyi-park/releases/download/v1.0.0/KiyiPark-Rapor.html)

Sekiz sınavın tamamı, 16 trafik aracı açıkken örnek manevralarla geçildi. Toplam 24 yıldız ve sıfır temas, otomatik test sürüşlerinin sonucu. Testler sonunda oyuncunun önceki süreleri ve yıldızları geri yüklendi.

## 7. sınavda neden bitmedi?

Aracın dört köşesi park cebinin içinde olsa bile **Ters açı** sınavı ayrıca yön kontrolü yapıyor. Önce DUR bölgesi dahil üç kontrol noktasını geç. Cepten çık, yola hizalan ve geri viteste gir. Aracın burnu yola bakarken çizgilerin içinde **1,15 saniye** dur.

| Yanlış yön | Doğru yön |
|---|---|
| ![Dört köşe içeride ama aracın burnu kaldırıma bakıyor](gorseller/yon.png) | ![Aynı konumda araç yola bakarken bekleme çubuğu doluyor](gorseller/dogru.png) |

Karşılaştırma için aynı kamera açısı kullanıldı. Oyun içinde kamera aracı takip eder. Sol üstteki zamanlar test sahnesindeki anları gösterir.

**Önce test edildi.** İlk kontrolde ters yöndeki araç 1,60 saniye aynı yerde kaldı ve sınav bitmedi. Eski uyarı geri girmeyi söylüyordu fakat tam bu konumda aracın burnunun nereye bakacağını açıklamıyordu. Bu açıklamayı arayan test ilk denemede başarısız oldu.

**Düzeltme.** 3. ve 7. sınavların geri park ceplerinde ters yöndeyken iki satır birlikte görünüyor. “Aracın burnu yola baksın.” ve “Cepten çık, geri viteste gir.” Sarı ok aracın yönünü, yeşil ok hedefi gösteriyor. Ekran tuşları açıkken DUR ve bekleme çubukları geri sarma düğmesinin altına taşındı.

**Tekrar test edildi.** [HeadingCheck](../Tools/HeadingCheck.cs) içindeki 9 kontrol geçti. Kapılar tamamlanmadan park kabul edilmedi. Aynı merkezde 180° ters yön ve 10° sapma reddedildi. Doğru yönde 1,10 saniye dolunca çubuk henüz bitmemişti. Yön değişince bekleme sıfırlandı. Doğru pozisyon korununca sınav üç yıldızla bitti. Bu testte konum ve yön doğrudan verildi. Aşağıdaki tam parkur testinde araç başlangıçtan cebe kendi sürüş modeliyle ulaştı.

Sınav son konumu, yönü ve duruşu ölçer. Giriş boyunca hangi viteste kalındığı ayrıca puanlanmaz. Hız 0,12 m/sn’nin altında kalmalı, yön farkı en fazla 9° olmalı ve dört köşe de çizgilerin içinde bulunmalı.

## Sahil boyunca renk değişimi

[City.Road](../Assets/Kiyi/Scripts/City.cs) içindeki kaldırım ve bordür yüzeyleri aynı derinliği paylaşıyordu. Hareketli kamerada pikseller iki renk arasında gidip geliyordu. Kaldırım gövdesi kenardan 28 cm içeri alındı. Kenar sıralarının boyu köşelerde birbirine taşmayacak şekilde hesaplandı.

| Düzeltmeden önce | Aynı açıdan sonra |
|---|---|
| ![Sahilde eski, titreşen ince renk şeridi](gorseller/once.png) | ![Düzeltmeden sonra ayrılmış bordür taşları](gorseller/sonra.png) |

[WaterfrontCheck](../Tools/WaterfrontCheck.cs) çalışma anında üretilen yol geometrisini inceler. Beş farklı ön yükseklikte ve üç üst kesitte 61’er taş ölçüldü. Her kesit 122 m boyunca boşluk veya çift kaplama olmadan devam etti. Taşların açık ve koyu renk sırası tasarımın sabit parçasıdır.

![Sahile eğik bakış](gorseller/acili.png)

## Kabinler ve otomatik şanzıman

- Üç ayrı iç mekân var. [Eksen R](gorseller/eksen.png) dijital gösterge, [Rota 86](gorseller/klasik.png) ahşap ve analog kadranlar, [Çakıl RS](gorseller/cakil.png) kırmızı detaylar ve yatay devir göstergesi kullanıyor.
- **V** kabine girer ve son dış kameraya döner. **C** dört görünümü sırayla değiştirir. **Q / E**, sağ fareyle sürükleme ve **B** etrafı kontrol etmeyi sağlar. Garajdan kabine girip o görünümle sürüşe başlayabilirsin.
- Direksiyon, göstergeler ve vites seçici sürüşle birlikte güncellenir. Sol, sağ ve dikiz aynaları ayrı kameralardan beslenir. Geri görüş ekranı açıksa çizgiler direksiyonun öngörülen izini gösterir.
- **W** ile hızlanınca D1–D5 sıralaması doğrulandı. **S** önce durdurdu, basılı tutunca R’ye geçti. R’de kamera etkinleşti. Dururken el freni P göstergesini açtı. **W** ile D1’e dönüldüğünde geri görüş kapandı.

| İlk kabin denemesi | Geri görüş kameralı Rota 86 |
|---|---|
| ![Erken kabin](gorseller/eskiKabin.png) | ![Rota 86 ile geri manevra](gorseller/geri.png) |

## Sınav sonuçları

[DriveCheck](../Tools/DriveCheck.cs), [eğitmenin manevralarını](../Assets/Kiyi/Scripts/Instructor.cs) 0,01 saniyelik adımlarla uygular. Araç konumunu ışınlamadan gaz, fren ve direksiyon değerlerini verir. Her adımda trafik ve temaslar kontrol edilir. Gerçek oyuncunun süreleri farklı olabilir.

| Sınav | Kapılar | Hedef | Test süresi | Temas | Yıldız |
|---|---:|---:|---:|---:|---:|
| 01 · İlk durak | 1/1 | 35 sn | 11,52 sn | 0 | 3 |
| 02 · Sağa yanaş | 1/1 | 45 sn | 12,22 sn | 0 | 3 |
| 03 · Geri manevra | 1/1 | 65 sn | 16,21 sn | 0 | 3 |
| 04 · Koni koridoru | 3/3 | 60 sn | 22,43 sn | 0 | 3 |
| 05 · Çarşı çıkışı | 3/3 | 70 sn | 31,80 sn | 0 | 3 |
| 06 · Sahil paraleli | 1/1 | 85 sn | 27,85 sn | 0 | 3 |
| 07 · Ters açı | 3/3 | 90 sn | 44,24 sn | 0 | 3 |
| 08 · Marina sınavı | 7/7 | 115 sn | 84,80 sn | 0 | 3 |

![Otomatik örnek sürüşlerde elde edilen test karnesi](gorseller/karne.png)

### Test kapsamı

| Doğrulama | Sonuç |
|---|---|
| [Sürüş kuralları](../Tools/RulesTest.cs) | 97 kontrol geçti. Dönüş, hızlanma ve vites düşürme, çarpışma, açı, alan ve yıldız hesabı dahil. |
| [Input System](../Tools/InputCheck.cs) | Sanal klavyede 25 kontrol geçti. Kokpit, bakış, hareket, el freni, menüler, D1–D5, R, P ve geri görüş dahil. |
| [Geri sarma](../Tools/RecoveryCheck.cs) | 22 kontrol geçti. Trafik, temas sayısı, kapı sırası, boş geçmiş, sınav başına tek hak, +5 saniye ve serbest sürüş tekrarları dahil. |
| [Yön ve bekleme](../Tools/HeadingCheck.cs) | 9 kontrol geçti. Doğru ve ters park için aynı cep kullanıldı. |
| [Kıyı geometrisi](../Tools/WaterfrontCheck.cs) | 8 kesit geçti. Ön ve üst yüzeyler ayrı ölçüldü. |
| Unity konsolu | Son kontrol sırasında derleme hatası, etkin hata ve etkin uyarı sayısı sıfırdı. |

### Yeniden çalıştırma

Proje kökünde PowerShell ile `./Tools/CheckRules.ps1` çalıştır. Bu test Unity 6000.7.1f1’in Mono derleyicisini kullanır. Farklı editör yolu için `-Editor` parametresi verilebilir.

Diğer testlerde [KiyiPark.unity](../Assets/Kiyi/KiyiPark.unity) sahnesini Play modunda ana menüde bırak. Unity CLI ve Pipeline ile şu komutları proje kökünde sırayla çalıştır.

```powershell
unity command --project-path . script eval --file Tools/HeadingCheck.cs
unity command --project-path . script eval --file Tools/DriveCheck.cs
unity command --project-path . script eval --file Tools/InputCheck.cs
unity command --project-path . script eval --file Tools/RecoveryCheck.cs
unity command --project-path . script eval --file Tools/WaterfrontCheck.cs
```

## Görsel inceleme

Editör görüntüleri üzerinden 5 puanlık tasarım değerlendirmesi. Bunlar gözleme dayalı puanlar. İlk sütun erken görsellerin, ikinci sütun son görsellerin değerlendirmesi.

| Ölçüt | İlk | Son |
|---|---:|---:|
| Renk tutarlılığı | 3 | 4 |
| Stil tutarlılığı | 3 | 4 |
| Işık ve derinlik | 3 | 4 |
| Otomobil silueti | 4 | 4 |
| Arayüz | 3 | 4 |
| Oyun geri bildirimi | 3 | 5 |

```text
Palette discipline: 4/5 — Kaldırımda renk çakışması giderildi. Yol, hedefler ve ekran aynı renk düzenini kullanıyor.
Style uniformity: 4/5 — Dış gövdeler, kabinler ve kentin köşeli mimarisi aynı çizgide.
Lighting depth: 4/5 — Gün batımında sıcak cepheler ve soğuk gölgeler okunuyor.
Silhouette: 4/5 — Üç modelin tavan, gövde ve arka kanat biçimleri garaj ve sürüşte ayrışıyor.
UI intentionality: 4/5 — Barlow yazı tipleri ve yerleşimi düzenlenmiş dokunmatik kontroller kullanılıyor.
Feedback visibility: 5/5 — Ters yön, düzeltme adımı, çifte ok ve doğru yönde dolan çubuk açıkça görünüyor.
```

| Sahilde sürüş | Garaj yakını | Geri park göstergeleri |
|---|---|---|
| ![Oyun kamerası](gorseller/sahil.png) | ![Karoser](gorseller/garaj.png) | ![Geri vites](gorseller/geri.png) |

Düşük kalite kontrolünde editörün etkin URP varlığı geçici olarak [Mobile profiline](gorseller/hafif.png) geçirildi. Geri görüş ekranı ve yazılar görünür kaldı. PC profili geri yüklendi. Bu görsel önizleme fiziksel telefon testi yerine geçmez. Teslim hedefi Windows x64. Fiziksel oyun kumandası ve diğer işletim sistemleri ayrıca denenmedi.

## Dağıtım

Windows x64 derlemesi temiz bir kaynak kopyasında tamamlandı. Unity çıkış kodu 0, derleme hatası 0. KiyiPark.exe 575.488 bayt. 42.859.860 baytlık ZIP içindeki 196 dosyanın tamamı yerel sürümle eşleşti. Oyun açıldı. Garaj, kokpit, geri kamera, ileri vitese dönüş, park kamerası ve geri sarma ekran düğmeleriyle doğrulandı.

- Kaynak revizyonu [f4083f7](https://github.com/iambatuw/kiyi-park/commit/f4083f7163659d93f8c26056dbead8f94eb761d1). Sonraki belge ve paketleme değişiklikleri oyun kaynaklarını değiştirmedi.
- Arşivde `KiyiPark-Windows/KiyiPark.exe`, veri klasörü, Windows kitaplıkları, [Oyna.txt](../Tools/Oyna.txt) ve yazı tipi lisansları birlikte bulunur.
- ZIP için SHA-256 değeri `faa91f6785445a6aaf424df247101cbec9bd1a2b8ade33698469ce627544345b`.
- Unity editörü ve Windows sürümü ilerlemeyi ayrı kaydeder. Test sürüşleri Windows profilini değiştirmez.

### Son kontroller ve sınırlar

- EXE’de önceki Windows kaydı açıldı. Kabin önizlemesinden sürüşe geçildi. Ekrandaki geri ve gaz düğmeleriyle R ve D1 geçişleri gözlendi. Geri sarma düğmesi kullanıldıktan sonra süreye 5 saniye eklendi, düğme kayboldu. Ana menüdeki yıldızlar değişmedi.
- Windows masaüstü otomasyonunun kısa S, V ve Esc tuş basışları bu oturumda oyuna yansımadı. Klavye eşlemeleri ve basılı tutma davranışı Unity Input System’in sanal klavyesinde doğrulandı. EXE’de fiziksel klavye bu testin kapsamı dışındadır.
- Windows günlüğünde Direct3D 12 bilgi kuyruğuna erişim uyarısı görüldü. Görüntü alındı, oyun normal kapandı. Yönetilen kod istisnası veya shader hatası kaydedilmedi.
- Tarayıcının yerel dosya erişim kuralı nedeniyle HTML sayfasının görsel kontrolü yapılamadı. Raporun iki sürümünde de dokuz seçim, altyazılar, altı sürgü konumu, görsel ve yazı tipi bağlantıları kod üzerinden kontrol edildi.

### Proje notları

URP ve Input System kullanıldı. Sahne, kamera, ışık, araçlar, şanzıman, park kuralları, sinyaller, ses, menüler ve yerel kayıt sistemi `Assets/Kiyi` altında bulunur. Sürümde oyun sahnesi, pencere boyutu, sürüm numarası ve uygulama simgesi ayarlandı. Barlow ailesinin lisansları korundu. Oyun için dışarıya oyuncu olayı gönderen bir analitik bağlantısı kurulmadı. Çevrim içi hesap ve çok oyunculu hizmet eklenmedi. Unity MCP editörde kullanıldı. Dağıtıma dahil edilmedi.

Sanat yönü, sahne ışığı, stilize yüzeyler, kamera, araç hareketi, görev döngüsü, sürüş hissi, görsel geri bildirim, ses, menüler ve görsel puanlama incelendi. 2B varlık akışı bu üç boyutlu oyun için uygulanmadı. [Uygulama planı](superpowers/plans/2026-12-21-kiyi-park.md) ve [27 betiklik kod haritası](kod-haritasi.html) kaynakla birlikte gelir. HTML haritayı tarayıcıda yerel olarak aç.

Arayüz yatay ekran için düzenlendi. Ekrandaki düğmelerle gaz, geri vites, fren, direksiyon, geri bakış, korna, kamera, eğitmen izi, geri sarma, yeniden başlatma ve mola kullanılabilir. Kabinde sağa ve sola serbest bakış için klavye, sağ fare veya kumanda gerekir. Fiziksel dokunmatik cihaz testi yapılmadı.

Uygulamada Unity CLI ve Pipeline ile sahne, derleme, oyun görüntüsü ve Play modu doğrulamaları yapıldı. Görsel değerlendirmede Craft Game Floors kapsamındaki sanat yönü, kamera, oynanış döngüsü ve görsel puan kartı esas alındı. Kod haritası Graphify ile yerel C# çözümlemesinden üretildi. Haritadaki 511 öğe ve 1.878 bağlantı statik analiz sonucudur.

## Sonraki sürüm için öneriler

1. **Katlı otopark.** Rampalar, kolonlar, dar dönüşler ve ayna kontrolü gerektiren ikinci bir sınav alanı.
2. **Hayalet sürüş.** Eğitmenin veya en iyi turunun izini yarı saydam bir araçla karşılaştır. Özellikle 7. sınavdaki geri giriş zamanını öğren.
3. **Gece ve yağmur.** Islak asfaltta uzayan fren mesafesi, farlar, silecekler ve görüş kısıtlı park senaryoları.
