# Rock Bottom Resort: Paradise, Below

3D birinci şahıs co-op crafting-survival korku oyunu. Oyuncular "bedava ada tatili" kazanır, otel lobisine varır ve adanın altındaki mağara ağında çalıştırılır. Çalışmanın aslında bir deney olduğu oyunun ortasında ortaya çıkar. Patron Mr. Buck Vale, imza cümlesi: "Enjoy your stay. Indefinitely." Oyun dili İngilizce (uluslararası hedef); geliştirici iletişimi Türkçe.

Tam tasarım: `Docs/GDD.md` (tek doğruluk kaynağı, v0.14). Çelişki olursa GDD geçerlidir. GDD'nin 0. bölümü v0.7 yön değişikliğini, terim eşlemesini (maden → mağara katmanı) ve v0.8 değişikliklerini açıklar.

## Çekirdek döngü (özet)
- Her sabah her oyuncuya **kişisel sipariş listesi** verilir (yosun, kristal, fosil, yumurta, mekanik parça...). Liste tamamlanınca günlük kira karşılanır; eksik kalan açık borca eklenir. Kira kişiseldir.
- Eşyaların sahibi yok; teslim eden oyuncunun listesine yazılır. Tek oyuncuda liste basit.
- Oyuncular eksikleri **pazarlıkla takas eder** (fiyatı kendileri belirler). Liste dışı fazlalık piyasa fiyatından satılır; para takviye ve ekipmana harcanır.
- **Kat anahtarı yok.** Alt katlar, ekibin liste tamamlanma oranıyla dolan **asansör uzatma çubuğuna** göre ertesi gün açılır. Listelerde **mekanik parçalar** da vardır (küçük/orta/büyük; büyük parçayı iki oyuncu taşır); parça teslimi hem kişisel listeyi hem çubuğu doldurur. Çubuk birikir, azalmaz.
- Başarılı oyuncu ödülü: Günün Çalışanı (yardım da sayılır), terfi, para yatırımı; ödüller güçten çok seçenek ve statü verir.
- **Mantar listede yok, yiyecektir:** yenince enerji ve can verir, ihtimalle halüsinasyon yapar (yalnızca o oyuncuya özel, zararsız ama yanıltıcı). Ertesi gün bozulur, düşük fiyata satılabilir, takas edilebilir.
- Gün gerçek zamanlıdır (15-20 dk); 16:00'dan sonra alarmlar, 18:00'de asansör. Asansörde olmayan geç check-out ücreti öder; ölmek asla geride kalmaktan avantajlı olmamalı.
- Her gün bir **değiştirici/protokol** (GDD 3.19): `ModifierDefinition` SO, 12'lik katalog (Candlelight, Acoustic Wellness, Detox, Cardio, Float Therapy, Team Building, Buddy System, Flash Sale, Happy Hour, Water Feature, Mushroom Festival, Silent Retreat), zorluk puanı ortalaması ~0, ilk 2-3 gün yok, tekrar yok, listeyi imkânsız yapmaz, zor günlerde Deney Bonusu (+%10-20 fiyat). Host seed+gün ile seçer, kimliği NetworkVariable ile senkronlar. Reveal sonrası seçim Subject Report zayıflıklarına göre. Gürültü/lamba/taşıma sistemleri çarpanları dışarıdan okur.
- Wellness takviyeleri: fayda + yan etki.
- Kampanya (GDD 3.22, v0.14): 5 mağara × 5 kat; ada molası (tekne) mağaralar arası, borç korunur, karakter değişebilir; lansmanda 3 mağara (~20 gün, 6-7 saat), 4-5. mağara sezon güncellemesi; en fazla 4 oyuncu; sonlar: gemiyle kaç / gemiyi Buck'a ver, 5 mağara sonrası gerçek sonlar; Employee Evaluation sonucun rengi. Hikâye: Buck insan kılığında uzaylı, gemisi adaya düştü, oyuncuları köle olarak çalıştırıp gemiyi onarıyor; canavarlar geminin yan etkisi; reveal 3. mağarada. Eski metinlerde 'katman' = mağara, 'kat' = mağara içi seviye. Günün ana hedefi Buck'ın, bonusu oyuncuların; asansör çubuğu birikimli.
- Savunma (GDD 3.20): kazma kalır (vur-sersemlet; küçük canavarlar zor ama öldürülebilir ve 60 sn sonra yeniden doğar, v0.13; gürültülü), kılıç yok; "Safety Amenities" (Glow Stick, Air Horn, Pest Control Spray, taş atma, bagaj arabası). Caydırma/sersemletme ağırlıklı; her canavarın okunabilir zayıflığı var.
- Hapis "Quiet Wing" (GDD 3.21): hapisteki/ölü oyuncu Kanat işleri (kısa mini oyun, günlük tavan) + isteğe bağlı telsiz görevi (gecikmeli/kısmi kamera, Hotel Notice işaretleri; yardım olarak sayılır) yapar. Tek oyuncuda yalnızca Kanat işleri, ertesi sabah otomatik biter. Takasa para eklenebilir; spa tezgâhı ayrı; ateşli silahlar şimdilik kalır.
- Gizli yönetmen (director): stres değeri HUD'da görünmez, host'ta çalışır; Sakin → Birikim → Tepe → Rahatlama.

## Teknik
- Unity 6000.3 LTS, URP, Linear renk uzayı, Input System.
- Netcode for GameObjects 2.x. İlk günden ağ kodu yazılır; host-authoritative (saat, para, enerji, canavar AI, takas işlemi host'ta). Tek oyuncu = tek başına host.
- Oyuncu hareketi owner-authoritative (ClientNetworkTransform).
- Mağara seed tabanlı ve modüler; toplanan/kırılan nesne listesi senkronize edilir.
- Takviyeler `SupplementDefinition`, yönetmen ayarları `DirectorProfile` ScriptableObject.
- Steam lobi / proximity voice sonra.

## Klasör düzeni
`Assets/Scripts/{Core,Player,World,Monsters,UI}`; her alan için gerekirse ayrı asmdef. Sahne ve prefab'lar `Assets/Scenes`, `Assets/Prefabs`.

## Çalışma kuralları
- Git: ana dal `main`. Küçük, anlamlı commit'ler; Unity `.meta` dosyaları commit edilir. `Library/`, `Temp/` commit edilmez.
- Büyük binary'ler (blend, fbx, ses) için ileride Git LFS düşünülecek.
- Dinamik zorluk ve yönetmen değerleri oyuncuya gösterilmez; HUD'da stres barı yok.
- Cave Johnson / Portal'dan yalnızca ilham: test odası bulmacası, yapay zekâ, portal yok; çerçeve "turizm ve konaklama" kalır. Buck'ın repliklerini kopyalama.
- Ton: tekne/lobi hiciv; mağarada üst katmanlar renkli ve komik-gerilimli, derinleştikçe ciddi korku; Buck mağarada nadir ve bozulan sesle konuşur.
- **Görsel karakter: PEAK ve RV There Yet? çizgisi.** Stilize low poly: parlak, sade, kalın hatlı hacimler, abartılı oranlı karakterler, fizik komedisi, vertex color + küçük palet dokusu, URP'de basit stilize gölgeleme. Korku görsel karanlıktan değil ışık, ses ve katmanlar arası palet çözülmesinden gelir (broşür paleti → tek renk).

## Prototip 0 kapsamı
Seed'li tek kat mağara, toplanabilir numuneler (yosun, kristal) ve kırılabilir kristal kümeleri (okunabilir ipucu), enerji/lamba, yenilebilir mantar, kazma + Glow Stick + taş atma, örümcek, gürültü, yönetmen Kademe 1, gerçek zamanlı saat ve alarmlar, 18:00 asansör, kişisel sipariş listesi + elden takas, gün sonu sayım ve kira ekranı.
Sonraya: mekanik parçalar ve asansör uzatma çubuğu, Günün Çalışanı, takas paneli, istek çarkı, kiosk, takviyeler, değiştiriciler, reveal, Steam lobi, ses.
