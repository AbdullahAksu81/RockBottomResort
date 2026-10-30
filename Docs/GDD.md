# Rock Bottom Resort: Paradise, Below — Game Design Document

**Sürüm:** 0.56 (kayıp eşyalar mağarada: 3.28; önceki v0.55: hapis kaldırıldı, lansman kapsamı yalnız 1. mağara: 3.9, 3.21, 10; önceki v0.54: ateşli silahlar oyunda: 3.33; önceki v0.53: slot makineleri oyunda çalışıyor, dengeler `GameBalanceProfile`'da: 3.31; önceki v0.52: otel mekânları: koridor, havuz, odalar, banyolar, asansör, lobi süsleri: 3.32; önceki v0.51: casino salon dekoru, masalar, bar ve kasa, video slot sistemi: 3.31; önceki v0.50: casino ve slot makineleri: 3.31; önceki v0.49: otel zemin planı ve oda ölçüleri: 3.30; önceki v0.48: silah sistemi, fener, telsiz, elde tutma sistemi: 3.4, 3.29; önceki v0.47: kayıp eşya kataloğu, değer ve nadirlik: 3.28; kira günlük 100, 3 günde bir +20; önceki v0.46: düşman kadrosu: personel/misafir/mutasyon, Bellboy ve Animatör: 6.1; önceki v0.45: eğlence odaklı yön kararları: co-op ana mod, kayıp eşyalar, kat başına ana parça, muhasebe katmanları donduruldu: 3.25; önceki v0.44: mağara yüzey ve dekor üretim hattı kararları: 9.1; önceki: v0.17 kat yapısı koda girdi: çubuk, kat seçimi, mağara sonu, kata bağlı liste: 3.7, 3.16; v0.16: kira sistemi sipariş listesiyle birleştirildi: "liste = kira", 3.5; v0.15: tam tutarlılık güncellemesi: eski maden/altın/kılıç/katman metinleri ve eski hikâye temizlendi, tüm bölümler v0.14 hikâye ve kampanya kararlarına göre yeniden yazıldı, Prototip 0 durumu işlendi) · **Tarih:** 26 Ekim 2026
**Durum etiketleri:** **\[Karar\]** kesinleşti · **\[Öneri\]** önerildi, onay bekliyor · **\[Açık\]** henüz karar verilmedi · **\[Tahmin\]** hesap veya öngörü · **\[Uygulandı\]** Prototip 0'da kodlandı ve test edildi

---

## 0. Sürüm Geçmişi ve Terimler

**Kural:** Bu belge tek doğruluk kaynağıdır. v0.15'te bütün bölümler güncel kararlara göre yeniden yazıldı; eski "altın madeni" dönemine ait metinler Ek A.4'te arşivlenmiştir ve geçerli değildir.

**Terimler \[Karar\]**

| Terim | Anlamı |
| --- | --- |
| **Mağara** | Kendi teması, paleti, canavar seti ve gemi bölümü olan büyük bölüm. Toplam 5 (lansmanda yalnız 1. mağara, gerisi güncelleme). |
| **Kat** | Mağara içindeki seviye; her mağarada 5 kat. Yeni kat asansör uzatma çubuğu dolunca açılır. |
| **Gün** | 08:00-18:00 arası oyun günü, yaklaşık 16 gerçek dakika. |
| **Ada molası** | Bir mağaranın 5. katı bitince tekneyle adadan ayrılış ve sonraki mağara için dönüş. |
| **Sezon** | Lansman sonrası gelen yeni mağara (5 kat). |
| **Sipariş listesi / kira** | Her sabah her oyuncuya verilen kişisel toplama listesi. Listenin değeri o günün kirasıdır; teslim edilince kira ödenmiş sayılır (3.5). |
| **Numune** | Listede yer alan toplanabilir eşya (yosun, kristal, fosil, yumurta, mekanik parça...). |
| **Eski "maden" / "katman"** | Artık kullanılmaz. "Katman" = mağara, "maden" = mağara. |

**Sürüm geçmişi (kısa)**

| Sürüm | Değişiklik |
| --- | --- |
| v0.7 | Maden kazısından **mağara ağı + kişisel sipariş listesi + takas + günlük protokol** döngüsüne geçildi. Ada Keşfi ve Otel İçi Döngü yedek oldu (Ek A). |
| v0.8 | Kat anahtarı kaldırıldı; asansör uzatma çubuğu ve mekanik parçalar (3.16). Başarılı oyuncuyu ödüllendirme (3.17). Görsel yön PEAK / RV There Yet? oldu. |
| v0.9 | Mantar yiyecek oldu, halüsinasyon sistemi (3.18). Yosun numunesi listeye girdi. |
| v0.10 | Günlük değiştirici sistemi ayrıntılandı (3.19). |
| v0.11 | Günün ana hedefini Buck, bonus hedefi oyuncular belirler; çubuk birikimli; en fazla 4 oyuncu; kazma kalır, kılıç yok, savunma tasarımı (3.20). |
| v0.12 | Hapis "Quiet Wing" (3.21); takasa para eklenebilir; ayrı spa tezgâhı; ateşli silahlar şimdilik kalır. |
| v0.13 | Canavarlar kazmayla öldürülebilir ama zordur; örümcek 6 vuruş, 60 sn sonra yeniden doğar (3.20). |
| v0.14 | Hikâye: Buck insan kılığında uzaylı, gemisi adaya düştü, oyuncuları köle iş gücü olarak kullanıp gemiyi onarıyor; reveal 3. mağarada. Kampanya: 5 mağara × 5 kat, ada molası, sezonluk içerik, çoklu son, bölümler arası ara sahneler, karakter devam/değiştirme (3.22). Hall of Fame (3.23). |
| v0.15 | Bütün belge yeni kararlara göre temizlendi. |
| v0.19 | **Baret lambası ve karanlık mağara, otel Dilim 2, havuz:** lamba koni ışığı oldu, mağara karardı (3.3); resepsiyon kredisi, minibar ve ölünce hotbar eşyalarının kayıp çantaya düşmesi (3.3, 3.8); otelde boş havuz ve plaj topu; yeni "Fikirler" bölümü (Buck sosyal medyası, havuzun piranhalı geleceği). |
| v0.20 | **Geliştirici paneli (F1) ve denge profili:** test tuşları (F5-F10) kaldırıldı; açılır kapanır panel (Cheats/Balance/Director/Light/Supplements sekmeleri) oyun sırasında sayıları ve hileleri yönetir (+$100, günün listesini tamamla, parça hedefini karşıla vb.). Dağınık denge sayıları tek `GameBalanceProfile` asset'inde toplandı; panel değişiklikleri yalnız oturum boyunca geçerli. HUD sadeleştirildi. |
| v0.21 | **Koşma bedelli ve gürültülü:** Shift ile koşmak saniyede ~0,5 enerji harcar, aralıklı gürültü (8 m) çıkarır; enerji bitince koşulmaz (3.2, 3.15). |
| v0.22 | **Günlük modifier (activity) sistemi, ilk dilim:** 5 modifier (Candlelight Experience, Acoustic Wellness, Cardio Challenge, Mushroom Festival, Float Therapy) kodlandı; host seed + gün ile seçer, ilk 2 gün yok, art arda aynısı gelmez, zor günü hafif gün izler; sabah Buck anonsu, lobi panosu, HUD satırı; sayılar `ModifierProfile`'da; Deney Bonusu şimdilik yok (3.19). |
| v0.23 | **Subject Report (gün sonu raporu) uygulandı:** oyuncu başına istatistik (toplanan değer, gürültü, koşma süresi, yenen mantar, alınan hasar, canlandırma, teslim edilen parça), gün bitince her kategori için kesin lider ödül alır (Employee of the Day, Loudest Guest, Most Helpful Guest, Mushroom Enthusiast, Marathon Guest, Most Adventurous Guest), kişi başı en fazla bir ödül, beraberlikte verilmez; Buck imzalı espri satırı sayım ekranında. Sayılar şimdilik kodda (`DayManager.Min`), cilalamada profile taşınır. |
| v0.24 | **Mağara sonu sekansı (Cave Wrap-Up) uygulandı:** 5. katın sayımından ve uykudan sonra sıradaki mağaraya doğrudan geçilmez; önce bireysel **Employee Evaluation** (kazanç, yardım = canlandırma×3 + teslim edilen parça birimi + armağan, sadakat = listesini tamamlanan gün yüzdesi + kalan borç; kişiye "Team Player / Loyal Guest / Valued Debtor / Employee of the Cave / Guest" unvanı ve Buck satırı), sonra **Buck ara sahnesi** (basit 3B: siluet, mağara ilerledikçe gelişen makine, altyazı; reveal'a kadar yüz yok). Host [Enter] ile ilerler/atlar; tekne ekranı sonraki dilim, araya girecek. F1 panelinde "Complete cave" düğmesi. |
| v0.25 | **Tekne geçişi (Boat Crossing) uygulandı:** mağara sonu sekansının üçüncü adımı: Evaluation → Buck ara sahnesi → tekne (adadan ayrılış, fade + "Returning to Rock Bottom Resort...", adaya dönüş) → sonraki mağaranın sabahı. Sinematik ve yerel 3B (güvertede yürünmez), tekne hoparlöründen altyazılı Buck anonsu (Buck görünmez), host [Enter] ile atlar. Oyun açılışındaki tekne (ilk lobi) ana menü/lobi işiyle birlikte ayrı dilimde gelecek (8.1). |
| v0.26 | **Başlangıç akışı uygulandı (ana menü + tekne lobisi):** oyun artık ana menüyle açılır (Play Solo, Host Co-op, Join Co-op, Quit; arka planda tekne/ada), co-op şimdilik **doğrudan IP:port** (Steam lobisi sonra yerini alır); bağlanınca herkes **teknede toplanır**, Ready basar (hepsi hazır olunca 3 sn geri sayım, host [Enter] ile hemen), tekne yanaşır ve oyun otel lobisinde başlar; sonradan katılan doğrudan otele düşer. **Esc menüsü:** Resume / Leave to Main Menu (co-op'ta oyun durmaz). Komut satırı: `-host`, `-client`. Karakter seçimi ve kayıt/mağara seçim ekranı sonra (3.22, 8.1). |
| v0.27 | **Kayıt sistemi ve mağara seçim ekranı uygulandı:** 3 kayıt yuvası (host makinede JSON), **her sabah otelde** otomatik kayıt (gün ortası kayıt yok); kaydedilenler: gün, mağara/kat/açık katlar/çubuk, tamamlanan mağaralar (maske), kampanya seed'i, oyuncu başına para/borç/resepsiyon kredisi. Co-op konukları kurulum başına bir kimlikle (GUID, bağlanırken gönderilir; Steam kimliği sonra yerini alır) tanınır; aynı kampanyaya dönen konuk kendi para/borcunu geri alır. Menüde yuva ekranı (Continue/New Game/Delete). Mağara sonu sekansının son adımı **mağara seçim ekranı:** host seçer (açılmış her mağara, tamamlananlar tekrar oynanabilir; çubuk sıfırlanır, para/borç korunur), Resort Renovation Progress görünür; lansman 3 mağara, 4-5 "coming later" kilitli, 3 bitince "To be continued". Komut satırı test koşuları (`-host`/`-client`) kayda dokunmaz. |
| v0.28 | **Karakter özelleştirme uygulandı (yalnız kozmetik):** oyuncu bindirme lobisinde Ready'den önce isim (≤16, İngilizce/ASCII), ten, tişört rengi, ayakkabı rengi, şapka (Cap/Straw/Sun) ve gözlük (Sunglasses/Round) seçer; dönen 3B önizleme. Seçim yerel bilgisayarda (PlayerPrefs) saklanır ve her oturuma taşınır; Esc menüsünde "Customize" (mağara günü dışında) ile sonradan değiştirilir (geç katılanlar için). Diğer oyuncular modeli görür, isimler başın üstünde ve tüm listelerde (Evaluation, Subject Report, lobi, bildirimler) "Player N" yerine görünür. Arketip seçimi (bölüm 7) hâlâ park. |
| v0.29 | **Mağara boyutu ve yükseklik kararı (Dilim 1 uygulandı):** mağaralar derinliğe göre büyür (seviye = kat-1 + mağara-1; 28 oda + seviye başına 4, en çok 50) ve artık tek düzlemde değildir: odalar farklı yüksekliktedir (1 seviye = 3,5 m; lobiden 1 seviye yukarı, 2-4 aşağı), farklı yükseklikteki bağlı odalar rampayla (~25°) birleşir, tavan komşu yüksek zemine göre yükselir. Lobi (asansör kabini) yalnız aynı yükseklikteki odalara açılır. **Sonraki dilimler (onaylı):** dikey şaftlar (halat/merdiven ile çıkış), çıkıntılar ve çukurlar, küçük düşme hasarı + geri çıkış yolu (öldürücü düşme yok); özel el yapımı odalar (hedef odası vb.) sonra. |
| v0.30 | **Sabit parça listesi, para kirası, yatak cezası kararları (3.24):** her kat sabit mekanik parça listesiyle ilerler (değersiz, çubuk yüzdesi kalkar; sayılar sabit, yerler işaretli noktalardan seed'le seçilir; tek kişide büyük parça yerine iki orta parça); günlük kişisel liste kalkar, kira doğrudan para olur (derinlik + 3 günde bir yenilik ücreti), eşya satılarak ödenir; ödeyemeyen oyuncunun yatağı kalkar, yerde uyur, ertesi gün ~%30 düşük enerji, borç yok. Hapis borçtan çıkarıldı. Mağara yapısı: sabit elle tasarlanmış, organik, çok seviyeli mağaralar (SDF tabanlı mesh, NavMesh) — plan aşamasında (Kat 1 taslağı). |
| v0.31 | **Kat 1 mağarası, ilk parça (sabit, elle tasarlanmış):** asansör mağarası A (+ yukarı çıkıntı A2, rampalı), A→D kıvrımlı dar koridor, Büyük Göl Salonu D (yüksek tavan, göl çukuru, sütunlar, yan oda D3, yükseltilmiş plato D2 + rampa). Yöntem: editörde SDF + Surface Nets ile `CaveLayout` (mesh + oda/su/eşya noktaları) olarak fırınlanır (`Rock Bottom/Bake Cave 1 Floor 1`), `Resources/Caves/Cave_C_F.asset`; asset yoksa kat prosedürel kalır. Örümcek yol bulma sunucuda NavMesh ile. |
| v0.32 | **Kat 1 mağarası tamamlandı (12 oda):** A (asansör) + A2 çıkıntı; B (çukurlu doğu mağarası) + B2 çıkıntı; C (batı mağarası, çıkmaz); D göl salonu + D2 plato + D3; E (göl salonunun ötesinde alt mağara, sütunlu, çıkmaz); F (uzak doğu) + F2 çıkıntı; H (gizli oda). Döngü: A→B→B2→H→F2→F→D2→D→A. Koridorlar dar/kıvrımlı, rampalar ≤~28°. Şaft/ip, düşme hasarı, köprüler sonraki dilimde. |
| v0.33 | **Mağara sanat altyapısı:** zemin/duvar/tavan için yer tutucu kaya dokuları (albedo + normal, gerçek sanatla değiştirilebilir); sütunlar ayrı alt mesh + materyal; baker her kat için dekor noktaları (zemin/duvar/tavan) üretir, `CaveGenerator` bunlara yer tutucu kaya, sarkıt/dikit, bitki prefab'larını yerleştirir (yalnızca görsel, çarpıştırıcı yok, static batching). Gerçek dekor için `decorFloor/decorWall/decorCeiling` prefab listeleri değiştirilir. |
| v0.34 | **Sabit parça listesi uygulandı (3.24 madde 1):** her kat sabit listeyle ilerler (`FloorParts`, sayılar `GameBalanceProfile.parts*`; seviye arttıkça uzar), çubuk yüzdesi kalktı; parçalar değersiz (devre, enerji kristali, şaft, kablo demeti), yerleri baker'ın işaretli `partPoints` noktalarından seçilir, teslim edilenler kat tamamlanana dek korunur, tek kişide şaft yerine iki şaft parçası; liste ertesi gün alt katı açar, 5. kat mağarayı bitirir. HUD/otel panosu/akşam raporu ve kayıt (`pCircuit/pCrystal/pShaft/pCable`) güncellendi. Kira ve yatak cezası (madde 2-3) sırada. |
| v0.35 | **Parça kataloğu genişledi (3.24):** Mağara 1 (eski asansör makinesi) için 13 parça türü ve 5 kata özel sabit liste; her kat havuzdan 4-5 tür ister, komşu katlar farklı. Parça tablosu `FloorParts` içinde (ad, boyut, renk, tercih edilen odalar); büyük parçalar yarım birimle sayılır (tek kişide iki yarım parça). Özellikler: Fuse kırılgan (kazara düşerse başlangıca döner), Energy crystal parlar ve taşınırken gürültü çıkarır, Cable drum eğimde yuvarlanır, Motor coil'le koşulmaz. Parçalar tercih ettikleri odalarda çıkar (kristal karanlık yan odalar, ağır parçalar derin/büyük odalar, kontrol paneli yüksek odalar). Mağara 2-3 havuzları sonra; o zamana dek Mağara 1 listeleri mağara başına +1 ile kullanılır. |
| v0.36 | **Para kirası ve satış uygulandı (3.24 madde 2):** günlük kişisel yosun/kristal listesi ve borç kalktı. Kira her gece para: 100 + 25 x seviye, 3 günde bir +10 (`GameRules.Rent`); oyun/akşam bitince herkesin parasından düşer (`DayManager.ChargeRent`). Numuneler gece boyunca taşınır ve otel resepsiyonundaki iki satış noktasında (yosun, kristal) E ile birer birer satılır (`Market`, `SellInteractable`). Ortak günlük piyasa: aynı eşyayı sattıkça fiyat -%8 (en çok -%50), Buck her sabah bir eşyayı 'talepte' ilan eder (+%50); fiyatlar otel panosunda ve satış noktasında görünür. Ödeyemeyen oyuncu hiçbir şey ödemez, borcu olmaz, ertesi gün %70 enerjiyle başlar (yatağın kalkması ve ayrı oda adım 3). Kayıtta numuneler ve ödenmemiş bayrağı saklanır. |
| v0.37 | **Ayrı otel odaları, kapı ve yatak cezası (3.24 madde 3):** doğu kanadında 4 oda (her oyuncuya biri, kapı numarası + isim tabelası). Akşam asansör lobiye dönünce odaların kapıları kilitlenir; herkes numunelerini resepsiyonda satar, sonra ön büroda (FRONT DESK, resepsiyon masasında altın düğme) kirayı öder ve kapısı açılır. Para yetmiyorsa düğme "Insufficient funds" olur: kapı yine açılır ama oda yataksızdır (yerde uyur), ertesi gün %70 enerji, borç yok; sonraki akşam kira ödenirse yatak geri gelir. Kapıyı hiç açtırmayan (ev sahibi Enter ile geçerse) ödenmemiş sayılır. Akşam lobide borç para bulmak için J ile arkadaşa $10 verilir (basılı tutunca tekrar eder); evde sabah kapılar açıktır. Kira artık gece sonunda otomatik kesilmez, ön büroda ödenir. |
| v0.38 | **Borç defteri (3.12, 3.24):** J ile verilen para otomatik kaydedilir (`DebtBook`); borçlu olduğun kişiye para verince borcun düşer; alacaklı K ile borcu bağışlayabilir. Defter herkese açık ve otel panosunda 'GUEST LOANS (not our business)' başlığıyla görünür (ayrı defter tuşu yok). Borç hiçbir şeyi kilitlemez, yalnızca hatırlatır; kayıt dosyasında saklanır. Pano büyütüldü ve yazı küçüldü. |
| v0.39 | **Kat 2: Scenic Overlook (Cave 1, 3.24 kat planları):** Kat 2–5 planları onaylandı (oda sayıları 13/14/15/16, halat kuralı, Welcome Crab Kat 3'te, gizli odalarda para ve malzeme, ilk Kat 2). Kat 2 elle tasarlanıp fırınlandı (13 oda, `Cave_1_2`): Overlook Hall ortasında Büyük Çukur, dibinde Pit Bottom (Guide rail), çukurdan halat. Yeni mekanikler: **düşme hasarı** (yaklaşık 4 m üstü düşüş; en çok 30 can, asla öldürmez) ve **halat** (W/S ile tırmanma; orta ve büyük parça taşıyan tırmanamaz). **Gizli oda** (Staff Closet): her gün yenilenen zula (kat × $30, birkaç numune); yer tutucu değerler. Parçalar katın odalarına dengeli dağıtılır (Gear galeri/alkov, Relay bahçe/gözlem terası, Motor coil Guest Cave, Guide rail çukur dibi). |
| v0.40 | **Kat 3: Flooded Galleries (Cave 1, 3.24 kat planları):** Kat 3 elle tasarlanıp fırınlandı (14 oda, `Cave_1_3`): ortada üç parçalı nehir (kuzey, orta, güney), nehrin ortasında Pump Chamber adası; adaya dört yoldan girilir: köprü (lobiden, gıcırdar), dar yüksek patika (High Ledge Path), iki taş geçit (Lower Pool ve Stalactite Gallery tarafından, dizboyu suyun altında). Yeni mekanikler: **sığ su** (dizboyu: yürüyüş %30 yavaşlar ve koşmayla aynı gürültüyü çıkarır: 8 m, ~0,6 sn'de bir), **derin su** (yürünmez: ~1,25 m üstünde nehir oyuncuyu hasarsız kıyıdaki çıkış noktasına süpürür; taşıdığı parça başlangıç noktasına döner; suya düşmek hasar vermez; Lower Pool ve Crystal Lagoon'da çukur havuz + eğimli kıyı), **gıcırdayan köprü** (üzerinde yürümek 6 m gürültü). **Welcome Crab** (yalnız dizboyu suda yaşar, kuru zemine ve derin suya hiç çıkmaz; gürültüye duyarsız, Glow Stick ışığından kaçar; yakındaki suda yürüyen oyuncuya yürür ve ayağına çimdik atar: 8 can, 1,5 sn aralık; yengeç 2,4 m/sn, suda yürüyen oyuncu 2,8 m/sn olduğundan yavaş yürüyen kaçar; kazmayla 4 vuruşta ölür, 60 sn sonra geri gelir; kat başına 2, 3+ oyuncuda 3; ilki hep bir taş geçitte). Parçalar: Kristal×2 Crystal Lagoon, Fuse×3 Drained Wing (2) ve Lower Pool (1), Brake pad×2 West Gallery ve Stalactite Gallery, Cable drum Waterfall Hall'daki eğimli rafta (bırakılırsa suya yuvarlanıp başa döner), Control panel Pump Chamber. Gizli oda Cistern (Crystal Lagoon'dan uzun dar geçit): zula kat × $30 (yer tutucu). Sayılar `GameBalanceProfile` 'Water' ve 'Welcome Crab' bölümlerinde. **Welcome Crab davranışı değişti (Kat 3 tasarımı):** Bölüm 6'daki "gürültüyle ürkütülür / eşya çalar" yerine yukarıdaki. |
| v0.41 | **Sohbet taramasından eksik notlar (Bölüm 9, CLAUDE.md):** (1) Ses çok oyunculuda yalnız yerel oyuncuda değil, herkesin gördüğü olaydan tetiklenir; ses çağrıları sonradan eklenebilir, şimdiden altyapı gerekmez. (2) Mağaza sayfasında yapay zekâ ile üretilen içerik için Steam bildirimi gerekebilir; hangi varlıkların AI ile üretildiği kayıt altında tutulur. (3) Buck Vale'in nihai tasarımı gerçek bir kişiye ya da tanınmış bir karaktere benzememeli; ilk konsept yalnızca fikir referansıdır. |
| v0.42 | **Kat 4 uygulandı (Abandoned Staff Camp, 15 oda):** zayıf köprü (koşmak ya da orta/büyük parça taşımak tahtayı kırar; oyuncu Mine Cart Track'e küçük hasarla düşer, köprü 25 sn sonra yenilenir), karanlık bölgeler (Spider Nest, Dark Drift: ortam ışığı sıfır, lamba menzili yarıya iner, pil 2 kat hızlı biter), uyuyan Spider Nest (3 örümcek; yürümek sessiz, gürültü hepsini uyandırır, 2,5 m yakınlık hepsini kovalamaya sokar, sonra uyumaya döner; ışık uyandırmaz), Old Camp'te küçük, her gün yenilenen kayıp bavul zulası (Foreman's Office zulasından az). |
| v0.43 | **Kat 5 uygulandı (Machine Room, 16 oda):** Büyük Şaft (Engine Hall'ın ortasında çukur) etrafında aşağı inen rampa halkası; halat Shaft Bottom'dan Engine Hall'a (yalnız küçük parça); Upper Catwalk = çöken tahta kestirme (Catwalk Landing → Drive Room, zayıf köprü kuralları aynı) ve karanlık bölgeler (Flywheel Cave, Coolant Sump, Catwalk + Drive Room); Flywheel Cave'de 2 uyuyan örümcek yuvası (Guide rail orada); örümcek 3 gezgin. **Karar: Guide rail sayısı 2 → 1** (liste: Şaft, Fuse×3, Brake×2, Panel×2, Rail×1). Gizli oda: Cable Vault (Generator Room'dan dar geçit). |
| v0.44 | **Mağara yüzey ve dekor üretim hattı (9.1, 8.4):** Tripo yalnızca şekil için; mağara yüzeyleri ve kaya dekoru kendi ürettiğimiz boyalı dikişsiz dokularla, dünya uzayında triplanar shader ile kaplanır (UV'siz, tam çözünürlük). Zemin/duvar/tavan tek materyalde eğime göre yumuşak karışır (ayrı materyaller sert geçiş yapıyordu). Normal map boyalı dokudan üretilir; tekrar rastgele ofset+döndürme ile kırılır. Mağaralar arası palet bu materyal kopyalarıyla verilir. Bilinen açık: duvar-zemin geçişi hâlâ biraz sert. |
| v0.45 | **Eğlence odaklı yön kararları (3.25):** tek başına test oyunu boş hissettirdi; teşhis: dış döngü (kira, piyasa, borç, değerlendirme) zengin, an an oynanış ince, kayıp korkusu zayıf. Kararlar: co-op ana mod (önce arkadaşlarla test); kira ve yerde uyuma kalır ve daha görünür/komik yapılır; piyasa dalgalanması ve borç defteri panosu dondurulur (sabit fiyat); kristal/yosun/mantar spa ve restoran ürünü olarak yeniden çerçevelenir (kristal terapisi, kil/yosun maskesi, gurme menü); ana para kaynağı önceki misafirlerin **kayıp eşyaları** olur (fiziksel, kırılgan, çeşitli); kat başına bir büyük **ana parça** + 2-3 küçük parça, tek kişide ana parça sürüklenir. |
| v0.46 | **Düşman kadrosu (6, 6.1):** düşmanlar eski otel çalışanları, eski ziyaretçiler ve mutasyona uğramış canlılardan esinlenir; insansı olanlar tek "ölü otel personeli" iskelet/animasyon rigini paylaşır. İlk katın düşmanları: örümcek (mutasyon, uygulandı) + **Bellboy**. İkinci özgün canavar **Animatör** (oyuncuya mini oyun oynatır: Deve–Cüce, Kırmızı Işık–Yeşil Işık). Kristal böceği ve Welcome Crab kadrodan çıkarıldı (yengeç kodu prototipte duruyor). |
| v0.48 | **Silah sistemi, fener, telsiz ve elde tutma (3.3, 3.4, 3.29):** yumruk, kazma, sopa, kürek, paspas ve elektrikli süpürge sol tıkla vurur (sayılar kazma değerinin katları, ağır silahlar tık basılı tutularak yüklenir); el feneri (sol tık aç/kapa, diğer oyuncular ışığı görür) ve telsiz (şimdilik yalnız elde tutulur) eklendi. Tutulan eşyalar diğer oyuncuların avatarında sağ el kemiğine bağlı bir sokete takılır, animasyonu izler, vuruş animasyonu ağdan herkese gider. F1 paneline Dummies sekmesi eklendi (eşya ver, animasyon oynat, elde duruşu sürgüyle ayarla). |
| v0.49 | **Otel zemin planı ve oda ölçüleri (3.30):** oda önce tek başına gerçek ölçekte yerleştirildi (yatak, sürgülü dolap, TV ünitesi, dışarıda banyo), ölçü ondan çıktı: **iç 4,5 × 5,2 m**; banyo odanın dışında, kuzey duvarının arkasında (2 × 1,6 m, kapısında "OUT OF ORDER" kâğıdı); ardından ölçekli otel planı onaylandı: ana salon 20 × 16 m, 30 m koridor, bar, havuz salonu, 6 oda (5-6 kilitli), Hall of Fame koridorun sonunda. |
| v0.56 | **Kayıp eşyalar oyunda (3.28):** 33 eşya mağarada çıkar, elde taşınır, resepsiyonda satılır; kat başına 6-10, nadirlik katla artar, gizli odada daha iyi tablo; düşünce/vurulunca değer düşer (en çok iki kez %25). |
| v0.57 | **Kayıp eşya sepeti (3.28):** asansörün yanındaki sepete atılan eşya satılmış sayılır (değer atılırken sabitlenir, para atan oyuncuya yazılır); para gün sonu resepsiyonda [E] ile alınır, alınmazsa ertesi güne kalır (kayıtta saklanır). Sepetin tabelası takımın toplamını gösterir. Resepsiyonda doğrudan satış da sürer. |
| v0.55 | **Hapis kaldırıldı, lansman kapsamı daraldı (30 Ekim 2026):** Hapis (Quiet Wing, 3.9, 3.21) ve borçtan hapse düşme **tamamen kalktı**; borç eşiği yok, açık borç yalnızca sonraki satışlardan kapatılır. Lansmanda yalnız **1. mağara ve 5 katı** var; 2-5. mağaralar, reveal, Buck ara sahneleri, tekne sahnesi, otelin kapalı mekânları (güvenlik odası, müdür ofisi, personel odası, WC, Hall of Fame içi) ve Hall of Fame **oyun çıktıktan sonra güncellemeyle** gelir. Gizli dinamik zorluk kalır. |
| v0.54 | **Ateşli silahlar (3.33):** Revolver 6, Sawn-off 2 mermi; silahlar ve mermiler yalnız slot makinelerinden; sol tıkla ateş, boşalınca otomatik dolum, dost ateşi tam hasar (vurulan bayılır), her atış canavarları çeker; namlu alevi, ses, HUD sayacı. |
| v0.53 | **Slot makineleri Unity'de çalışıyor (3.31):** 6 makine, çekim host'ta; fiyat/şans F1 panelinde (Balance); para ödülü çeken oyuncuya, eşya ödülü hotbar'a (doluysa makinenin önüne düşer), kat parçası makinenin önüne düşer; silah/medkit ödülleri henüz yok, yer tutucu (bedel iade). |
| v0.50 | **Casino ve slot makineleri (3.31):** otelin "bar" salonu **Casino** oldu; ana para harcama yeri slot makineleri: her makinenin ödül havuzu ve çekim bedeli farklı (silah, para, kazma/kürek, kat parçası, medkit); oyuncular parayı kaybetmeyi göze alarak oynar. 6 makine (3 klasik kollu, 3 video) Blender'da parçalı (makara, kol, ekran, tabela) hazırlandı. Casino halısı ve duvarı onaylandı. Minibar ve spa tezgâhı lobiden şimdilik çıkarıldı. |
| v0.51 | **Casino salon dekoru ve sistemleri (3.31):** tavan, avize, neon tabela, rulet ve blackjack masaları, bar (64 şişe) ve kasa kafesi, video slot sistemi. |
| v0.52 | **Otel mekânları (3.32):** koridor dekoru ve Hall of Fame kapısı, kapalı yüzme havuzu, 6 konuk odası ve döşeli banyoları, temizlik odası (silah noktaları), asansör kabini (düğme paneli), lobi süsleri. Güvenlik odası, müdür ofisi, personel odası, WC ve Hall of Fame iç mekânı **oyun çıktıktan sonra güncellemeyle** gelecek. Aktarım modüler ve betikle yapılacak. |
| v0.47 | **Kayıp eşya kataloğu (3.28):** mağaradan toplanıp lobide satılan 33 eşya, her biri için değer, nadirlik (Yaygın / Nadir / Epik / Efsane) ve gerçek boyut belirlendi. **Kira:** günlük taban 100, her 3 günde bir +20 (kodda `rentNoveltyStep` 20). |
| v0.18 | **Otel ve asansör kabini Prototip 0'da:** sabah/akşam otelde, gün mağarada; asansör iki yerde de fiziksel bir kabin (tek kapı, kol, düğme, kat paneli); kapı kapanınca ışınlanma (3.6, 3.7, 8.1). |
| v0.17 | **Kat yapısı Prototip 0'da:** asansör çubuğu, derinlik/mağara seviyesine göre büyüyen liste, kat başına ayrı düzen, kat seçimi ve mağara sonu ekranı (3.7, 3.16). |
| v0.16 | **Kira sistemi sipariş listesiyle birleştirildi:** ayrı para kirası ve gün bazlı kira artışı kalktı; kira = listenin değeri, artış kat/mağara derinliğine göre (3.5). |

---

## 1. Genel Bakış

|  |  |
| --- | --- |
| **Oyun adı** | Rock Bottom Resort: Paradise, Below. Steam ve marka kayıtlarında çakışma kontrolü yapılacak \[Açık\] |
| **Tür** | Co-op korku komedi, crafting-survival |
| **Bakış açısı** | 3D birinci şahıs |
| **Görsel stil** | PEAK ve RV There Yet? çizgisinde stilize low poly: parlak, sade, kalın hatlı, fizik komedisi; derinleştikçe renk ve ışıkla çözülen "broşür dünyası" (8.4) |
| **Modlar** | Co-op (davet/lobi tabanlı) ve single player (ikincil mod, tek başına host) |
| **Oyuncu sayısı** | En fazla **4** \[Karar\]; kod oyuncu sayısını değişkenle tutar |
| **Kampanya** | 5 mağara × 5 kat; lansmanda yalnız 1. mağara; 2-5. mağaralar güncellemeyle (3.22) \[Karar\] |
| **Oyun dili** | İngilizce \[Karar\]; yerelleştirme lansman sonrası değerlendirilir \[Açık\] |
| **Platform** | PC (Steam) |
| **Geliştirme** | Tek kişi; Unity 6.3 LTS, Blender, Claude (MCP) · Windows · haftada 15-20 saat |
| **Hedef** | Ticari proje |

**Özet:** Gizemli bir tur şirketinin çekilişinden ücretsiz ada tatili kazanan sıradan insanlar, adadaki otele vardıklarında "yeni bir deneyim" adı altında adanın altındaki mağaralarda çalıştırılır. Her gün kişisel bir sipariş listesindeki numuneleri toplar, eksikleri birbirleriyle pazarlıkla takas eder ve böylece günlük "konaklama bedelini" öderler; karanlıkta canavarlardan, tehlikelerden ve patron Mr. Buck Vale'in günlük "protokollerinden" kurtulmaya çalışırlar. Oyunun ortasında gerçek ortaya çıkar: Buck insan kılığına girmiş bir **uzaylıdır**, gemisi adaya düşmüştür ve toplanan her şey o gemiyi onarmak içindir. Misafirler hem onun köle iş gücü hem de insan davranışı deneyinin denekleridir.

**Tema:** Kara mizahlı kurumsal hiciv (sahte tatil, borç, sömürü) ile derinlere indikçe ciddileşen korku. Mizah anonslardan, tabelalardan, fizik komedisinden ve oyuncuların birbirine yaptığı şeylerden doğar; komik anların paylaşılması oyunun pazarlamasının merkezindedir (3.23).

---

## 2. Amaç ve Ana Döngü

**Nihai amaç \[Karar\]:** Adadan kurtulmak. Oyuncuların topladıkları Buck'ın gemisini onarır; sonda gemiyle kaçmak ya da gemiyi Buck'a verip adadan ayrılmak gibi birden çok son vardır; 5 mağara bitince gerçek sonlar açılır (3.22). Dönüş için ödeme yapılmaz.

**Döngü ölçekleri \[Karar\]**

| Ölçek | Döngü |
| --- | --- |
| **Dakikalık** | Numune ara ve topla, kristal kümesini ritimle kır → gürültü canavarları çeker → kaç, savun (kazma, Glow Stick, taş) ya da mantar ye → devam et |
| **Günlük (~16 dk)** | Sabah lobi ve protokol → asansörle kata in → liste topla, takas et, parça taşı → 16:00'dan sonra alarmlar → 18:00 asansör penceresi → gün sonu sayım, kira, satış → oda |
| **Kat** | Liste tamamlanma oranı asansör uzatma çubuğunu doldurur → çubuk dolunca bir alt kat açılır (3.16) |
| **Mağara** | 5 kat biter → ada molası ve ara sahneler → sonraki mağara (3.22) |

**Günlük döngü \[Karar, ayrıntılar 3.11-3.19\]**

1. **Sabah (lobi):** Buck'ın anonsu günün protokolünü (ve varsa değiştiricisini) duyurur. Her oyuncuya **kendi sipariş listesi** verilir. İsteyen spa tezgâhından takviye, resepsiyondan ekipman alır.
2. Oyuncular topluca asansöre biner ve açılmış katlardan birlikte seçtikleri kata iner.
3. **Gün içi:** Numune toplanır, gerekirse **pazarlıkla takas** edilir; canavarlar ve tehlikelerle uğraşılır; takımın ortak hedefi olan **mekanik parçalar** bulunup asansör platformuna taşınır.
4. 16:00'dan itibaren her 30 dakikada bir alarm çalar ve canavar baskısı artar; 18:00'de asansör penceresi açılır.
5. **Gün sonu:** Her oyuncunun listesi sayılır. **Liste kira demektir: tamamlandıysa kira ödenmiş sayılır; eksik kalan değer açık borca eklenir.** Liste dışı fazlalık satılır. Gün Subject Report ekranı ve odada dinlenmeyle kapanır.

**Para bireyseldir \[Karar\].** İlerleme (kat ve mağara açmak, gemiyi onarmak) ortaktır; ekonomi (liste/kira, borç, kurtarma ücreti) bireyseldir. Bu, "takım olarak ilerle ama kendi cebini koru" gerilimini kurar.

---

## 3. Oynanış Sistemleri

### 3.1 Toplama ve Kristal Kırma \[Karar\]

> **Not (v0.45):** Kristal kırma kalır ama ana para kaynağı değildir; kristal artık spa'nın "şifalı kristal terapisi" ürünüdür. Ana ganimet kayıp eşyalardır (3.25).

- Başlangıç ekipmanı **kazmadır**; kılıç yoktur \[Karar\]. Kazma hem kırma aleti hem yakın dövüş aracıdır (3.20).
- Mağaranın duvar ve zemini kazılamaz; oyuncular yerdeki numuneleri toplar ve **kaynak noktalarını** (kristal kümesi, fosilli duvar, yuva vb.) kırar \[Karar\].
- **Ritimli kırma \[Uygulandı\]:** Kristal kümesi 3 vuruşta kırılır. Vuruşlar arasında en az 0,8 sn bırakılırsa kristaller sağlam kalır (2 kristal düşer); acele edilirse çatlar (1 kristal). Her vuruşta ses inceleşir, aceleci vuruş boğuk çıkar; ritim kulakla okunur.
- **Okunabilir ipuçları \[Karar\]:** Kaynak noktasının görünüşü ve sesi içindekine dair ipucu verir; sürpriz haksız hissettirmez (3.15).
- Her vuruş **gürültü** üretir (prototipte 12 m) ve canavarları çeker \[Uygulandı\].
- Yerdeki eşyayı **toplayan alır;** teslim eden oyuncunun listesine yazılır (3.11) \[Karar\].

### 3.2 Enerji \[Karar\]

- Enerji zamanla ve kazma savurdukça azalır; yemekle kazanılır. Enerji bitince oyuncu kazamaz ve savaşamaz \[Karar\].
- Mağarada bulunan yiyecek **mantardır** (3.18); yiyecek minibarda da satılır \[Karar\]. Ucuz/az enerjili ve pahalı/çok enerjili çeşitler vardır, bazıları bozulur.
- Enerji azalırken kademeli uyarı: ekran kararması ve "EXHAUSTED" yazısı \[Uygulandı\]; nefes sesi \[Öneri\].
- **Prototip değerleri \[Uygulandı, ayarlanacak\]:** 0-100 enerji, saniyede 0,06 pasif düşüş, savuruş başına 2, 25'in altında uyarı. Her gün tam enerjiyle başlanır.

### 3.3 Işık ve Ekipman \[Karar\]

- Kafa lambasının pili sınırlıdır; pil azaldıkça ışık zayıflar \[Uygulandı: 0-100, saniyede 0,1\].
- **Baret lambası \[Karar, Uygulandı: Prototip 0\]:** Lamba kafadaki bir madenci bareti gibi çalışır: ortamı değil baktığın yönü aydınlatan bir koni ışığıdır (yaklaşık 60° koni, 24 m menzil). Işık bakışı hafif gecikmeyle izler (baret salınımı), pil azaldıkça koni daralıp kısılır, %10'un altında titrer. Diğer oyuncuların lambaları da koni olarak görünür. Otelde lamba kapalıdır.
- **Karanlık mağara \[Karar, Uygulandı: Prototip 0\]:** Mağarada ortam ışığı, sis ve yansımalar neredeyse sıfıra iner; ışık yalnızca lambadan, glow stick'lerden, parlayan kristal ve mantarlardan gelir. Karanlık seviyesi tek bir değerdir (`CaveLightingProfile.caveDarkness`, 0-1, varsayılan 0,85) ve Inspector'dan, oyun sırasında da ayarlanır; lamba koni açısı, menzil, parlaklık ve takip hızı aynı dosyadadır. Otel her zaman aydınlıktır. Karanlık ayarının ileride oyuncu parlaklık seçeneğiyle birleşmesi gerekir \[Öneri\].
- Lamba ışığı canavarlara karşı bir araçtır (örümcek ışıktan kaçar) ve değiştiricilerle etkileşir (Candlelight Experience, 3.19).
- **Hotbar \[Karar, Uygulandı: Prototip 0\]:** 4 slot. Slot 1 kalıcı olarak kazma; diğer slotlarda yığılabilir ekipman durur (Glow Stick x5'e kadar, günlük 2'ye tamamlanır). 1-4 tuşları ya da fare tekerleği seçer, **Q** önceki slota döner, **sol tık elindeki eşyayı kullanır** (kazma yalnızca slot 1 seçiliyken savrulur). Taş atma sağ tıkta bedava kalır. Numuneler (yosun, kristal) ve mekanik parçalar hotbar'a girmez. Daha fazla slot ileride ücretli satın alınır \[Öneri\]. **Ölünce kazma dışındaki tüm hotbar eşyaları kayıp çantaya düşer** \[Karar, Uygulandı\]; çantayı alan kişinin hotbar'ına sığmayanlar çantada kalır. Minibar ürünleri: Spare Lamp Battery $12 (lambayı doldurur, yığın 2), Glow Stick $6 (yığın 5), Granola Bar $5 (+20 enerji, yığın 3), Resort Lunch Tray $14 (+55 enerji, yığın 2); sol tıkla kullanılır, dolu lamba/enerjide kullanılmaz \[Placeholder fiyatlar\].
- **El feneri \[Karar, Uygulandı\]:** Hotbar'da tutulan bir eşyadır; sol tık açar/kapatır. Baret lambasından farklı olarak elde taşınır ve baktığın yöne gider (geniş koni: yaklaşık 62°, 26 m menzil, sıcak renk, gölge yok). Açık/kapalı durumu herkese senkronlanır, diğer oyuncular elindeki feneri ve ışığını görür. Otelde ışık kapalıdır. Pil tüketimi ve fenerin mağarada bulunması ya da satın alınması \[Açık\].
- **Telsiz (walkie-talkie) \[Karar: kavram; Uygulandı: yalnız elde tutma\]:** Uzaktaki oyuncularla konuşmak için ekipman. Şimdilik yalnızca elde tutulur, sol tık bir şey yapmaz. Yakınlık sohbeti ve telsizle uzaktan konuşma planlanıyor; ses altyapısı (Unity Vivox mı, Netcode üzerinden kendi sesimiz mi) \[Açık\].
- Ekipmanlara sağlık/dayanıklılık eklenebilir \[Karar\]. Resepsiyonda yedek pil, ip, fişek gibi ekipmanlar satılır \[Öneri\].

### 3.4 Silahlar

- **Kılıç yoktur** \[Karar\]. Mağara savunmasının geçerli tasarımı **3.20**'dedir (kazma + Safety Amenities).
- **Ateşli silahlar şimdilik tasarımda kalır** \[Karar, v0.12\]; mermi az ve pahalıdır, silahlar "son çare"dir. Savunmayı canavar avına çevirme riski izlenecek; gerekirse çıkarılır \[Açık\].
- Asansördeki ağır makineli tüfek fikri 3.6'da \[Açık\].
- **Yakın dövüş silahları \[Karar: sistem; sayılar Öneri, Uygulandı\]:** Hotbar'daki eşya sol tıkla vurur. Boş el = yumruk. Sayılar kazmanın değerlerinin katıdır (`GameBalanceProfile`'daki kazma hasarı, menzili, bekleme süresi ve gürültüsü), böylece denge tek yerden ayarlanır. Hasar canavar başına host'ta hesaplanır, istemci daha iyi silah ilan edemez.

| Silah | Hasar | Menzil | Vuruş | Gürültü | Kristal kırar | Not |
| --- | --- | --- | --- | --- | --- | --- |
| Yumruk | x0,3 | x0,45 | tek tık, hızlı | x0,15 | hayır | boş el |
| Kazma | x1,0 | x1,0 | tek tık | x1,0 | evet | slot 1, kalıcı |
| Sopa (bat) | x1,4 | x0,9 | tık basılı tut, bırak | x1,4 | hayır | geniş vuruş, güçlü sarsıntı |
| Kürek | x1,2 | x1,1 | tık basılı tut, bırak (yavaş) | x1,0 | evet | en geniş vuruş alanı |
| Paspas | x0,5 | x1,4 | tek tık, hızlı | x0,25 | hayır | uzun menzil, sessiz |
| Elektrikli süpürge | x0,6 | x1,2 | tek tık | x2,0 | hayır | gürültülü, dikkat çeker |

  Ağır vuruşta (sopa, kürek) tık basılı tutulur, en az kısa bir hazırlık süresi geçince bırakılınca vurulur; vuruş anı animasyonun darbe anıdır. Silahların mağarada bulunması ya da satın alınması, kırılma ve dayanıklılık \[Açık\]; şu an test için oyuncu silahlarla başlar (`startWithPickaxe` geçici çözümü). Ayrıntılı elde tutma ve görünüm sistemi 3.29'da.

### 3.5 Ekonomi, Kira ve Borç \[Karar, v0.16: liste = kira\]

**Tek mekanizma:** Ayrı bir para kirası yoktur. Kira, **sipariş listesinin kendisidir.**

- Günlük kira hikâyede "konaklama bedeli"dir ve **kişiseldir.** Bedelin tutarı o günkü kişisel listenin **değeridir;** ayni olarak (numune ve parça teslimiyle) ödenir, ayrıca para çıkmaz.
- Liste tamamlanınca kira ödenmiş sayılır. Eksik kalan değer kadar **açık borç** oluşur (anında ceza yok); borç sonraki satışlardan önce kapatılır.
- **Kira artışı listenin büyümesidir** ve **derinliğe bağlıdır, gün sayısına değil:** liste değeri katla birlikte artar (prototip hedefi: 1. katta yaklaşık 100, 5. katta yaklaşık 200 değerinde) ve her yeni mağara bir kademe yukarıdan başlar \[Öneri, sayılar ayarlanacak\]. Gün sayacı kira hesabına karışmaz; bu ada molası sorusunu da çözer.
- **Yenilik ücretleri \[Öneri\]:** Her 3 günde bir Buck yeni bir "yenilik" duyurur (ısıtmalı duş, boş havuz) ve faturaya kalem eklenir. Bu kalemler listeye küçük ek yük olarak yansır (birkaç ek numune); hiciv ve kalem kalem fatura ekranı korunur, ayrı bir kira sayacı gerekmez.
- **Para neye yarar?** Liste dışı fazlalık gün sonunda piyasa fiyatıyla satılır; kazanılan para önce açık borcu kapatır, kalanı cebe girer \[Uygulandı\]. Para; takviye, ekipman, yemek, kurtarma ücreti ve geç check-out ücreti için harcanır. Prototip fiyatları: yosun 8, kristal 35.
- Oyuncular birbirine **para, eşya ve borç** verebilir; takas tekliflerine para eklenebilir (3.12).
- Parası yetmeyen oyuncu borç isteyebilir; single player'da borç tefeciden yüksek faizle alınır.
- Borç **hapse ya da başka bir cezaya yol açmaz** (hapis kaldırıldı, v0.55); borç eşiği yoktur. Açık borç yalnızca sonraki satışlardan önce kapatılır \[Karar\].
- Borç ve para ada molasında korunur (3.22).
- **Prototip durumu \[Uygulandı\]:** Borç eksik liste değerine eşit. Liste değeri seviyeyle büyür: seviye = (kat-1) + (mağara-1); değer = 100 + 25 × seviye (kristal sayısı 1 + seviye/2, kalan değer yosunla tamamlanır) ve her 3 günde bir +1 yosun ("yenilik ücreti"). Örümcek sayısı da seviyeyle artar.

### 3.6 Gün, Saat ve Asansör

**Asansör kabini ve günün akışı \[Karar, Uygulandı: Prototip 0\]**

- **Sabah otelde, gün mağarada, akşam yine otelde.** Saat yalnızca mağarada işler; otelde 08:00'de bekler. Otel, mağaradan uzak bir noktada, aynı sahnede durur (tek sahne; lobi ayrı bir kök nesne olarak yapıldı, ileride gerekirse ayrı sahneye taşınabilir).
- **Asansör, iki yerde de fiziksel bir kabindir:** biri otel lobisinde, biri mağaranın ilk odasında; içleri aynı, **tek çıkışlı** (3 m geniş kapı; büyük mekanik parça girebilsin diye). Kabinin arka duvarında **kat seçimi için kol**, **kalkış düğmesi** ve o anki katı gösteren **panel** vardır.
- **Sabah:** herkes kabine girip kolu çekerek katı seçer (açık katlar arasında döner; herkes kullanabilir), listeler seçilen kata göre görünür. Herkes kabinin içindeyken düğmeye basan olursa **kapı kapanır, kabin yaklaşık 3,5 sn "iner"** (hafif sarsıntı, uğultu); ışınlanma kapalı kapının ardında olur, **ekran kararmaz.** Mağarada kapı açılır ve saat başlar. (Host [Enter] ile zorlayabilir: AFK oyuncu için yedek.)
- **Akşam:** 18:00 penceresindeki kalkış kuralları aynen geçerlidir; kabinde olanlar kapı kapanınca otele taşınır. Yere düşenler ve geride kalanlar lobide uyanır. Gün sonu sayımı otelde açılır; oyuncular odadaki **yatağa** gidip [E] ile yatar, **herkes yatınca** ertesi sabah olur (host [Enter] yedek).
- Kabinden çıkan canavarlar ışınlanmaz; yalnızca oyuncular taşınır. Gün ortasında katılan oyuncu mağara kabininde doğar.
- Otelde şimdilik: lobi (pano: gün, tur, çubuk, fiyatlar, Buck satırı), **Resepsiyon** (her konuğa bir kerelik $20 "complimentary resort credit", [E]), **Minibar** (ürüne bakıp [E] ile satın al, hotbar'a girer; yalnızca sabah/akşam, yer yoksa/para yoksa alınmaz; fiyatlar 3.3'te) \[Uygulandı: Otel Dilim 2\], Spa için yer tutucu tezgâh ("coming soon"), konuk odası ve **boş havuz** (içinde fizik oynayan bir plaj topu; sol tıkla vurulur; ayrıntı ve gelecek planı: Fikirler F.2) \[Uygulandı\].

- Bir oyun günü 08:00-18:00'dir ve **15-20 gerçek dakika** sürer (prototip: 16 dk); saat gerçek zamanlıdır \[Karar\].
- **Alarm 16:00'da başlar ve her 30 dakikada bir çalar** (16:00, 16:30, 17:00, 17:30); her alarmda Buck kısa bir anons yapar ve canavar baskısı artar \[Karar, Uygulandı\].
- Asansör **18:00 olmadan yukarı çıkmaz** \[Karar\].
- **18:00 asansör penceresi \[Karar; prototip sayıları Uygulandı\]:** 18:00'de saat durur ve 45 sn'lik bir pencere açılır.
  - Tüm yaşayan oyuncular kabindeyse ve çoğunluk "bekle" demiyorsa asansör erken kalkar; oylamada eşitlik olursa asansör kalkar. Asansördeki oyuncular bir tuşla (N) "bekle" oyu verir.
  - Süre dolunca asansör her durumda kalkar.
  - Pencere boyunca canavarlar asansördekilere de saldırabilir. (Test kolaylığı: prototipte F1 paneli ile lobi platformu canavarlardan arındırılabilir; bu bir tasarım kuralı değildir.)
  - Platformda olmayan canlı oyuncu **geride kalır;** taşıdığı numuneleri kaybeder ve geç check-out ücreti öder (3.10). Tam oyunda hapse düşer (3.21); prototipte numune kaybı yerine geçer.
- Her "bekle" oyunda pencerenin uzaması ve canavar baskısının artması \[Öneri\].
- Asansörde aşırı ısınan ağır bir **makineli tüfek** (son dakika savunması) \[Açık\]: saat değişikliği ve savunma ilkesiyle (3.20) gözden geçirilecek.
- Kat boyutu: en uzak noktadan asansöre dönüş 2-2,5 gerçek dakikayı geçmemeli \[Öneri\].

### 3.7 Kat Seçimi \[Karar\]

- Herkes aynı katta çalışır; sabah topluca asansöre binip mevcut mağaranın **açılmış katları arasından ortak karar verdikleri kata** inerler \[Karar\]. **Prototip 0:** kat, otel kabinindeki **kolla** seçilir (herkes çekebilir, açık katlar arasında döner); oylama sonra \[Uygulandı\].
- Kat anahtarı yoktur; alt kat, asansör uzatma çubuğu dolunca açılır (3.16) \[Karar\].
- Derin kat daha değerli numune ve daha ağır parça, ama daha çok tehlike içerir. Katların kaynakları sınırlıdır; bir süre sonra daha derine inmek gerekir \[Karar\].
- **Her kat kendi düzenine sahiptir** (mağara ve kata göre türetilen seed); aynı kata dönüldüğünde düzen aynı kalır \[Karar, Uygulandı\]. Toplanan kaynakların yenilenip yenilenmeyeceği \[Açık\] (öneri: kısmen yenilenir, nadirler yenilenmez).
- **Çubuk yalnızca en derin açık katta ilerler;** daha sığ bir katta çalışmak güvenlidir ama çubuğu hareket ettirmez (kira yine ödenir) \[Öneri, Uygulandı\].

### 3.8 Ölüm ve Canlandırma

- **Canlandırma eşyayla yapılır \[Karar, 30 Ekim 2026; Uygulandı\]:** eller artık canlandırmaz. **Pill Bottle**, yere düşmüş ama ölmemiş (bayılmış: örümcek, düşme, Bellboy vb.) oyuncuyu **3 saniyede** kaldırır; **Medkit**, o gün için kalıcı ölmüş oyuncuyu (köpek balığı ve Animatör cezası) **8 saniyede** kaldırır. Canlandıran, doğru eşya seçiliyken ölünün yanında **sol tıkı basılı tutar**; süre bitince eşya harcanır. Canlandıran hasar alırsa, uzaklaşırsa, eşyayı değiştirirse ya da hedef değişirse işlem kesilir ve eşya harcanmaz. Hap 35 can ve en az 30 enerjiyle (`reviveHealth`), Medkit 50 canla (`reviveMedkitHealth`) kaldırır. Süreler ve can `GameBalanceProfile` Revive bölümünde. Eşyalar şimdilik Med-Kit Mania'dan düşer (3.31); başka kaynak \[Açık\]. Önceki kural (herkes elle, 5 sn) kaldırıldı.
- Ölen oyuncu taşıdığı numune ve eşyaları düşürür; bunlar cesedin yanındaki **kayıp çantada** kalır. Aynı gün başka oyuncu çantayı alabilir ya da ölüyü canlandırabilir \[Karar\].
- Ertesi gün aynı kata inilirse çanta yerinde durur, sonrasında kaybolur \[Karar\]. Çantayı ertesi gün kim alır \[Açık\]: öneri, yalnızca sahibi.
- Canlandırılmayan oyuncu günü kazançsız tamamlar; asansör kalkınca lobide uyanır. Günün kirası listeye göre hesaplanır, eksik borca eklenir \[Karar\].
- Ölü oyuncu gün sonuna kadar izleyici olur; Quiet Wing ve telsiz görevi kalktı (v0.55). Ölünün gün içinde yapacağı bir iş olup olmayacağı \[Açık\].
- Her sabah ücretsiz temel kazma verilir \[Karar\].
- **Denge kuralı \[Karar\]:** Ölmek asla geride kalmaktan avantajlı olmamalıdır; aksi hâlde oyuncular 17:55'te bilerek ölür. Asansörde olmayan herkesten geç check-out ücreti alınır (3.10).
- **Prototip 0 durumu:** Canlandırma eşyayla var (yukarıya bak; Pill Bottle ve Medkit). Kayıp çanta var: ölen oyuncunun taşıdığı yosun ve kristal cesedin yanında çantaya düşer, aynı gün herhangi bir oyuncu E ile alır; gün sonunda çanta kaybolur (ertesi güne kalma henüz yok). Para çantaya girmez.

### 3.9 Hapis \[Kaldırıldı, v0.55\]

Hapis oyundan çıkarıldı. Borçtan hapse düşme, kurtarma ücreti ve hapistekinin yükünün kalanlara binmesi yoktur. Açık borç yalnızca sonraki satışlardan önce kapatılır (3.5). Eski tasarım için bkz. F.3 (arşiv).

### 3.10 Denge Kuralları

**Gizli dinamik zorluk \[Karar\]**

- Kira kaybetme sarmalını önlemek için zorluk hissettirilmeden ayarlanır: borçlu ya da kazancı düşük oyuncunun nadir numune bulma ve kaynak noktasından fazla düşürme olasılığı yükselir.
- Kaynak noktasının içeriği, kırıldığı anda **host'ta kıran oyuncunun durumuna göre** belirlenir; kat düzeni herkes için aynıdır \[Öneri\].
- Ayar kısa vadeli kazanca değil **kira karşılama durumuna** (borç, birkaç günlük trend) bağlanır ve kademelidir; bilerek düşük kazanarak sömürülemez \[Öneri\].
- Ayarın **tavanı** vardır: oyuncuyu batmaktan kurtarır, zenginleştirmez \[Öneri\].
- Hiciv bağı: Buck bunu "Guest Loyalty Program" olarak anons eder, kimin ne aldığını hiç söylemez \[Öneri\]. Reveal sonrası "deney grubun zayıf yönüne göre ayarlanıyor" çerçevesine bağlanır (3.19).

**Geç check-out ücreti \[Karar\]**

- 18:00'de asansörde olmayan herkes (geride kalan canlı ya da canlandırılmamış ölü) geç check-out ücreti öder.
- **Ölmek asla geride kalmaktan avantajlı olmamalıdır.** Ölenin kayıp geliri artı ücret, geride kalmanın toplam bedelinden az olmamalıdır.
- Ücret ve gizli dinamik yardım aynı denklemde dengelenir \[Öneri\]; sayılar prototipten sonra \[Açık\].

**Günün orta kısmı \[Öneri\]** (taslak)

- **Parça arayışı:** "Kendi listeme mi bakayım, ekibin çubuğu için parça mı taşıyayım?" kararı günün yönlendiricisidir.
- **Zengin kristal damarları:** Çok kristal verir ama kırması uzun ve gürültülüdür, canavar çeker.
- **Gardiyan bölgeleri:** Büyük parçalar ve yumurtalar; ödül ve risk yüksek.
- **Çevre tehlikeleri:** Zehirli gaz cepleri, su baskını, çökme.
- **Kısa süreli olaylar:** Örneğin Buck'tan "Happy Hour" duyurusu; yan etkisi sonradan çıkar.
- **Rol dağılımı:** Işık tutan, kıran, taşıyan ve savunan oyuncular doğal olarak ayrışır.
- **\[Açık\]:** Olay listesi, sıklıkları ve günün hangi anına yerleşecekleri.

### 3.11 Mağara Ağı ve Günlük Liste \[Karar: yön; ayrıntılar Öneri\]

**Mekân:** Adanın altında beş **mağara** vardır, her biri 5 kat (3.22). Mağaralar ilerledikçe sahte broşür dünyası çöker ve gemiye yaklaşılır (8.4). Mağaraların ayrıntısı Bölüm 5'te.

- Her mağara kendi teması, canavar seti, paleti ve gemi bölümüyle bir veri varlığıdır (`CaveSeriesProfile`) \[Öneri\].
- Kat, seed'li modüler odalardan üretilir (giriş, geçit, büyük oda, su altı geçidi, dikey şaft, yuva, eski kamp, hedef odası); seed host'ta üretilir ve senkronlanır \[Karar; Uygulandı: oda grafiği ve üzerinde yol bulma\].
- Çevre tehlikeleri: karanlık, su baskını, çökme, zehirli gaz cepleri, dar geçit (büyük eşya geçmez), yankı \[Öneri\].

**Sipariş listesi \[Karar\]**

- Her sabah **her oyuncuya farklı, kişisel bir liste** verilir (örnek: 2 kristal, 3 yosun, 1 fosil). Başkasının listesi görünmez; ne gerektiğini sormak gerekir.
- **Liste tamamlanınca kira ödenmiş sayılır; eksik kalan değer açık borca eklenir** (anında ceza yok). Listenin değeri o günün kirasıdır (3.5).
- **Eşyaların sahibi yoktur:** eşya teslim eden oyuncunun listesine yazılır.
- Tek oyunculu modda liste basit tutulur.
- Listedeki öğeler Buck'ın siparişi olarak sabit fiyattan sayılır. Prototipte liste yosun ve kristalden oluşur ve günle büyür \[Uygulandı\].

**Liste dışı fazlalık \[Karar\]:** Listede olmayan eşyalar gün sonunda piyasa fiyatıyla satılır; para takviye, ekipman ve yemeğe harcanır.

**Denge kuralları \[Öneri\]**

- **Arz yeterli olur:** Kat, tüm listelerin toplamının en az yaklaşık %20 fazlasını üretir; imkânsız liste çıkmaz \[Uygulandı: numune ve mantar sayısı liste toplamına göre üretilir\].
- Listenin yaklaşık yarısı tek başına tamamlanabilir; takas kalan kısmı tamamlamanın ve kâr etmenin yoludur.
- Gizli dinamik zorluk (3.10) listenin sertliğini ve nadir eşya şansını ayarlar.
- Günün piyasa fiyatları lobide ve asansörde görünür ("Buck's Market").

**Toplanan eşyalar \[Öneri\]**

| Eşya | Nerede | Özellik | Gemideki gerçek kullanımı (reveal sonrası) |
| --- | --- | --- | --- |
| **Yosun numunesi** | Nemli odalar | Bol, düşük değer; ışıkta ve zamanla bozulur \[Karar\] | Biyolojik yalıtım / filtre |
| **Kristal** | Kristal kümeleri, derin odalar | Az, yüksek değer, kırılgan (ritimli kırma) | Enerji kaynağı |
| Fosil | Duvar içi | Orta değer, ağır | Gövde alaşımı için mineral |
| Yumurta | Yuvalar | Yüksek değer, canavarın dikkatini çeker | Buck'ın biyolojik örnekleri |
| Eski eşya | Önceki grupların kampı | Hikâye ve bonus | İpucu |
| **Mekanik parça** | Eski kamplar, enkaz, asansör yedekleri | Ağır ve çok değerli; çubuğu doldurur (3.16) | Asansör ve gemi parçaları |

Gemi sütunu oyuncuya reveal'a kadar gösterilmez; reveal sonrası Buck's Market etiketleri bu adlarla değişir \[Öneri\].

**Yiyecek listede yer almaz:** Mantar yenilebilir kaynaktır (3.18).

**Buck's Exchange kiosku \[Öneri\]:** Mağarada eşyaları kötü bir kurla değiştiren kiosk; tek oyuncuyu ve takım arkadaşı yanında olmayan oyuncuyu kilitlenmekten korur.

### 3.12 Takas ve Pazarlık \[Karar: oyuncu fiyatı belirler\]

> **Not (v0.45):** Borç defteri panosu donduruldu (kod kalır, emek harcanmaz). Elden para verme (J) sosyal anı ürettiği için kalır (3.25).

- Oyuncular birbirleriyle **kendi belirledikleri fiyattan** takas eder ("1 kristale karşılık 3 yosun"). Mantar da takas edilebilir.
- Teklife **para eklenebilir** \[Karar, v0.12\].
- **Listeler gizli olduğu için bir eşyanın değeri herkese göre farklıdır.** Bu blöfe ve pazarlığa alan açar \[Öneri\].

**Kademeli uygulama \[Öneri\]**

1. **İlk sürüm (Prototip 0):** Eşyayı ve parayı elden vermek; pazarlık sesli yapılır, panel yok \[sırada\].
2. **Sonra:** Teklif paneli. Yakındaki oyuncuyla etkileşince iki taraflı panel açılır; iki taraf eşya ve isteğe bağlı para koyar. Biri paneli değiştirirse onaylar sıfırlanır. Panel oyunu durdurmaz.
3. **Son:** İstek çarkı. "Need: crystal" ve "Have: moss" simgeleri takım arkadaşlarında görünür; Silent Retreat değiştiricisinde takası yürütür.

**Teknik \[Karar\]:** Takas host'ta tek bir atomik işlem olarak doğrulanır; eşya ve para kopyalanmaz ya da kaybolmaz.

### 3.13 Hikâye Fazları ve Günlük Protokoller \[Karar: yön; ayrıntılar Öneri\]

**Hikâye fazları \[Karar: reveal 3. mağarada\]**

| Faz | Ne zaman | Oyuncu ne yaşar |
| --- | --- | --- |
| 0. Karşılama | 1. mağara başı | Normal "tatil iş yeri"; gün sonu memnuniyet anketi |
| 1. Gözlem | 1-2. mağara | Oyun hâlâ "iş" gibi oynanır, ipuçları birikir (8.5) |
| **Reveal** | 3. mağara | Malzemelerin gemiye gittiği ve Buck'ın uzaylı olduğu anlaşılır; çalışmanın bir deney olduğu da ortaya çıkar |
| 2. Protokol | 3. mağara sonrası | Aynı görevler yeni adlarla gelir; bileklerde denek numarası; Buck açıkça "veri" konuşur |

- Reveal zamana değil **ilerlemeye** bağlıdır: 3. mağaranın belirli bir katında (öneri: 3. kat) gemi teknolojisi açıkça görünür \[Öneri\]. Böylece her grup hikâyeyi aynı noktada yaşar ve lansman içeriğinde (3 mağara) reveal yer alır.

**Günlük değiştiriciler:** Aynı kat üretimi her gün farklı bir koşulla farklı hissettirir. Reveal öncesi "otel aktivitesi", sonrası "test koşulu" olarak sunulur. Tam katalog, seçim kuralları ve Deney Bonusu **3.19**'dadır.

**Subject Report \[Öneri\]:** Gün sonunda hız, gürültü, takım çalışması, mantar tüketimi gibi ölçümlerle komik bir özet ekranı. Reveal sonrası Buck ertesi günün koşulunu bu rapora göre seçer (3.19). Mağara sonu Buck sahnesinde bu verinin özeti görülür (3.22).

**Günlük hedef \[Karar\]:** Ana hedefi (protokolü) Buck belirler; bonus hedefi oyuncular seçer.

### 3.14 Wellness Takviyeleri \[Karar: kavram ve ayrı spa tezgâhı; ayrıntılar Öneri\]

- Lobideki **spa tezgâhında** satılan tek günlük, tüketilebilir takviyeler \[Karar\]. Lamba pili, ip, fişek gibi ekipmanlar resepsiyonda kalır.
- Her takviyenin bir **faydası** ve mevcut bir sisteme dokunan bir **yan etkisi** vardır.
- Sabah içilir, 18:00'de biter; oyuncu başına 1 slot (ilerledikçe 2); ek masraftır \[Öneri\].
- Etiketteki "ince yazı" okunarak yan etki öğrenilir (kurumsal dille gizlenmiş) \[Öneri\].

| Takviye | Fayda | Yan etki | Sistem |
| --- | --- | --- | --- |
| Vitality Shot | Koşu hızı +%25 | Gün boyunca enerjin %50 daha hızlı düşer (pasif düşüş ve koşma maliyeti ×1,5) | Enerji |
| Night Sight Drops | Etrafında hafif bir ortam ışığı belirir | Baret lambası konisi %30 daralır | Işık |
| Calm Blend | Panik efektleri bastırılır | Tehdit uyarı sesleri kısılır | Ses |
| Strongman Smoothie | Taşıma kapasitesi artar | Taşırken yavaşlarsın | Taşıma |
| Glow Gel | Takım arkadaşları seni karanlıkta uzaktan görür | Örümcekler seni %50 daha uzaktan fark eder | Işık |
| Second Wind Capsule | Ölümcül hasarda bir kez 1 can kalır | Ertesi gün zayıf başlarsın | Enerji |

- İki takviye birlikte alınabilir; ince yazıda "interaction warning" olur, bazı çiftler birbirini güçlendirir, bazıları komik yan reaksiyon yaratır \[Öneri\].
- **Reveal sonrası:** Menü "Experimental Series" olur (daha güçlü, daha riskli, "Compound X-14" gibi adlar); sabahları rastgele bir oyuncuya "ücretsiz" zorunlu doz verilebilir (test grubu / kontrol grubu) \[Öneri\]. Takviyeler gemiden sızan maddeyle üretilmiş olabilir \[Öneri\].
- İleride \[Açık\]: plasebo, birikimli doz, kozmetik mutasyonlar.
- **Prototip 0 \[Karar, Uygulandı: Otel Dilim 3\]:** Spa tezgâhında 3 şişe (Vitality $15, Night Sight $15, Glow Gel $12). Ürüne bakıp [E] ile içilir, hemen etki eder, oyuncu başına günde 1 takviye, ertesi sabah biter; hotbar'a girmez. Bakınca fayda ve "ince yazı" yan etkisi görünür; HUD'da "Supplement: ..." satırı çıkar. Bütün sayılar tek bir Inspector asset'indedir (`Assets/Settings/SupplementProfile.asset`).
- Teknik: ilk sürüm 3 takviye (Vitality, Night Sight, Glow Gel); ileride her takviye ayrı bir `SupplementDefinition` ScriptableObject olabilir. Yönetmen takviyelerin toplam gücünü bütçeye hafifçe yansıtır \[Öneri\].

### 3.15 Yönetmen (Director) ve Okunabilir İpuçları \[Karar\]

**Yönetmen** gün boyu canavar yoğunluğunu ve gerilimin ritmini yönetir.

- **Stres değeri gizlidir,** host'ta çalışır ve HUD'da bar olarak **görünmez** \[Karar\].
- Dört durum: **Sakin → Birikim → Tepe → Rahatlama;** süreleri rastgele \[Karar\].
- **Yanlış alarm** yaklaşık %25, **pusu** yaklaşık %15 \[Karar\].
- **Yuvalardaki** kazıntı ipuçları gerçektir; yuva sesi duyan oyuncu yanılmaz \[Karar\].
- **Tehdit bütçesi** günün saatine (16:00'dan sonra artar), oyuncu sayısına ve stres değerine göre ölçeklenir \[Karar\].
- **Adalet kuralları \[Karar\]:** oyuncunun görüş hattında canavar doğmaz; oyuncu başına yaklaşık 45 sn bekleme; eşzamanlı canavar sınırı; merhametli ölçekleme.
- Üç kademede uygulanır \[Karar\]: (1) zaman eğrisi ve bütçe, (2) dört durumlu döngü, (3) stres girdileri (ışıksız süre, gürültü, dağınıklık, düşük can ve enerji) \[Öneri\].
- Ayarlar `DirectorProfile` ScriptableObject'te tutulur; geliştirici hata ayıklama HUD'ı (F3) vardır \[Karar\].

**Kademe 1 prototip değerleri \[Uygulandı, ayarlanacak\]:** Sınır = yukarı yuvarla(maks(1, taban × oyuncu/2 + 1) × zaman çarpanı), alarm dalgasında +1, mutlak üst sınır 8. Zaman çarpanı 16:00-18:00 arası 1'den 2,5'e çıkar. 6 sn'de bir kontrol; doğuş noktası yaşayan oyunculara en az 28 m uzak ve görüş hattı dışında. **Kademe 2-3 \[Uygulandı, ayarlanacak\]:** Döngü Sakin → Birikim → Tepe → Rahatlama (süreler: 40-70, 30-50, 20-35, 25-45 sn; tavan çarpanı ×0,5 / ×1 / ×1,6 / ×0,3, Tepe'de doğma bekleme süresi ×0,6). Gizli stres 0-100: ışıksız oyuncu (lamba pili <10) +1,5/sn, düşük can/enerji +1/sn, dağınık takım +0,8/sn, gürültü (yarıçap × 0,4, olay başına en çok 8), gerçek alarm +15; doğal düşüş 1,5/sn, Rahatlama başında −40. Birikim, stres 60'a ulaşınca erken Tepe'ye geçer; stres 15'in altındaysa Sakin bir kez %50 uzar. Sabit 4 alarm kalır (senaryo katmanı); her biri %25 yanlış alarmdır (halüsinasyondaki oyuncu varken %10): aynı anons ve zil, ama dalga gelmez. Pusu (Tepe başlarken %15): 1 sn kazıntı sesinden sonra hedef oyuncudan 14-30 m uzakta, kimsenin görüşünde olmayan bir yerde 2 örümcek doğar ve hedefe çekilir. Merhamet: biri yere düşmüşse ya da yaşayanların yarıdan fazlasının canı %30'un altındaysa Tepe atlanır/iptal olur. Tüm sayılar `DirectorProfile` asset'inde (Inspector); F3 satırı durum, kalan süre, stres, yanlış alarm ve pusu sayısını gösterir.

**Okunabilir ipuçları ve gürültü \[Karar: mantık; ayrıntılar Öneri\]**

- Mağara sesleri ve görüntüler içindekine dair ipucu verir: kazıntı sesi yuva, damlama sesi su, yankı büyük oda anlamına gelir; sessiz kaynak noktalarının ipucu yoktur.
- Eylemler **gürültü** üretir (kırma 12 m, taş 22 m, koşma (8 m, ~0,6 sn'de bir, yürümek sessiz), eşya düşürme); gürültü canavarları çeker \[Uygulandı: gürültü olay sistemi ve değiştirici çarpanı\]. Büyük odalarda yankı yarıçapı artırır \[Öneri\].

### 3.16 Asansör Uzatma ve Mekanik Parçalar \[Karar: yön; ayrıntılar Öneri\]

> **Not (v0.34):** Çubuk yüzdesi ve parça birimi/değeri anlatımı aşağıda **geçersizdir;** yerine 3.24'teki sabit kat parça listesi uygulanmıştır. Boyut ve taşıma kuralları geçerlidir.

Alt katlara inmenin tek yolu asansörü uzatmaktır. Uzatma, ekibin **teslim ettiği liste değerinin** toplam liste değerine oranıyla ilerler.

**Mekanik parçalar: takımın ortak hedefi \[Karar\]**

- Mekanik parçalar (kablo makarası, dişli, motor bobini, fren, ray, kontrol kartı) **bireysel listede değil, takımın ortak günlük hedefindedir**: ekranda "Team parts 3/5". Kişisel liste yalnızca yosun, kristal gibi numunelerdir ve kira/borç yalnızca ondan hesaplanır.
- Teslim edilen parça birimleri (1 birim = 30 değer) ortak havuza yazılır; gün sonunda bu değer asansör çubuğuna giden payın içinde sayılır (takımın teslim ettiği toplam değer / tüm liste ve parça hedefi). Parça eksik kalırsa ceza çubuktan gider, kimsenin borcu artmaz. Hedefin üstü çubuğa fazladan bir şey katmaz.
- Gün sonu raporunda "kim kaç birim taşıdı" görünür (ileride Günün Çalışanı ölçütü, 3.17).
- Parçalar eski kamplarda, enkaz alanlarında ve terk edilmiş asansör yedeklerinde bulunur \[Öneri\].

**Çubuk \[Karar: oran ve birikim\]**

- Çubuğa giren pay, ekibin gün sonunda teslim ettiği liste değerinin tüm listelerin toplamına oranıdır (kaçırılan asansör ve kaybedilen numuneler payı düşürür). **Prototip:** mükemmel gün çubuğa +125 ekler (tek günde kat açar), %80'lik gün +100 gibi; ortalama 1-2 gün \[Uygulandı, ayarlanacak\]. Öğe ağırlıkları liste fiyatıdır (yosun 8, kristal 35); parçalar eklenince ağırlıkları artar \[Öneri\].
- Gün sonunda ekibin teslim ettiği değerin oranı çubuğa eklenir; çubuk **günler arasında birikir ve hiç azalmaz** \[Karar\].
- Çubuk dolunca bir alt kat **ertesi gün** açılır ve çubuk o kat için yeniden başlar (taşan miktar en fazla %50 devreder) \[Uygulandı\]. 5. katın çubuğu dolduğunda **mağara tamamlanır** (3.22) \[Uygulandı\].
- Hedef tempo: mükemmel gün bir katı tek günde açar, ortalama gün 1-2 gün sürer (kat başına ~1,3 gün) \[Tahmin\].
- Yeni mağarada çubuk ve kat ilerlemesi sıfırlanır \[Karar\].

**Boyut sınıfları ve taşıma \[Öneri\]**

| Boyut | Taşıma |
| --- | --- |
| Küçük | Cepte taşınır |
| Orta | Tek elle taşınır, koşamazsınız |
| Büyük | **İki oyuncu birlikte** taşır (R.E.P.O. ve Chained Together hissi) |

- **Prototip 0 (uygulandı):** küçük parça 1, orta 2, büyük 4 birim; 1 birim = 30 liste değeri. Parça lobi asansör platformuna taşınınca hemen teslim olur. Orta parça taşıyanı %40 yavaşlatır ve alet kullandırmaz; büyük parça iki oyuncu birlikte kaldırır (yaklaşık %50 yavaş), 6 m'den fazla ayrılırlarsa düşer. Taşıyan ölürse parça olduğu yere düşer.
- Taşıyan ölürse parça kayıp çantaya düşer (3.8); gün sonuna kadar kurtarılmazsa ertesi gün orijinal yerine döner. Büyük parçaları gardiyan canavar koruyabilir.
- Herkes herhangi bir parçayı teslim edebilir; teslim edenin listesine yazılır (3.11).
- Kat, tüm parça taleplerinin üzerinde parça üretir (%20 arz kuralı).

**Hikâye bağı \[Karar: yön; ayrıntı Öneri\]:** Buck "Thank you for contributing to our elevator expansion project!" der. Asansörün derine inmesinin asıl nedeni, gemi bölümlerinin mağaraların dibinde olmasıdır; numuneler ve parçaların bir kısmı gemiye gider. Reveal'da (3. mağara) oyuncular bunu anlar (8.5).

### 3.17 Başarılı Oyuncuyu Ödüllendirme \[Öneri\]

Para bireysel olduğu için başarılı oyuncunun hem kendini hem takımı ödüllendiren bir yapıya ihtiyaç var. İlke: ödüller **güçten çok seçenek ve statü** verir; zayıf oyuncuyu ezmez.

**1. Günün Çalışanı (kısa vadeli)**

- Gün sonu Subject Report'ta öne çıkan oyuncu seçilir. Ölçüt yalnızca kendi listesi değildir; **yardım da sayılır** (adil takas, eşya devri, parça teslimi, canlandırma, telsiz desteği).
- Ödül: küçük para bonusu ve ertesi sabah **iki listeden birini seçme hakkı.** Lobide "Employee of the Day" panosuna adı asılır.

**2. Terfi (orta vadeli)**

- Kümülatif performansa göre rütbe: Intern → Associate → Senior → Manager.
- Rütbe yatay ayrıcalıklar açar: ek takviye slotu, kişisel dolap, indirim, isim etiketi.
- Hiciv: terfi kabul edilirse **liste de uzar** ("Congratulations on your promotion!"). Oyuncu kabul edip etmemeyi seçer.

**3. Para yatırımı (uzun vadeli)**

- Pahalı, kademeli üst düzey geliştirmeler (sınırsız ölçeklenmez).
- **Borç verip faiz almak:** zengin oyuncu "banka" olur.
- Borçlu takım arkadaşının borcunu ödemek.

**4. Mağara sonu ve final:** Her mağara sonunda ve finalde bireysel **"Employee Evaluation"** (kazanç, yardım, sadakat, borç) gösterilir; final sonunun rengini belirler (3.22) \[Karar\]. Steam başarımlarıyla bağlanabilir. (Topluluk kliplerinin sergilendiği Hall of Fame ayrı bir özelliktir, 3.23.)

**Kapsam \[Öneri\]:** İlk dikey dilimde yalnızca Günün Çalışanı; terfi ve para yatırımı sonra.

### 3.18 Mantar ve Halüsinasyon \[Karar: kavram; sayılar Öneri\]

**Rol:** Mantar mağarada bulunan **yiyecektir;** listede yer almaz. Yenince **enerji ve can** verir, ama belli bir olasılıkla **halüsinasyona** yol açar. Bedava iyileşme, parası biten oyuncuya çıkış sağlar (kira sarmalına karşı valf); halüsinasyon riski bunu bedelsiz bırakmaz.

**Kurallar \[Karar\]**

- Mantar gün sonunda bozulur, biriktirilemez.
- **Görsel \[Uygulandı\]:** Üç renk (kırmızı, yeşil, mavi), her renkten 4 model çeşidi; çeşit `NetworkObjectId`'ye göre sabit seçilir. Yeşil mantar eski beyazın yerine geçti (küçük enerji, etki aynı). Modeller `Resources/NatureModels`'te. Satılan kristal tek parça (4 çeşit), büyük kristal kümesi 4 çeşit modelle kırılır.
- Satılabilir ama çok düşük fiyata; takas edilebilir.

**Çeşitler**

| Çeşit | Prototip değeri \[Uygulandı\] | Halüsinasyon şansı \[Öneri\] | Doğma oranı \[Uygulandı\] | Görünüm ipucu |
| --- | --- | --- | --- | --- |
| Beyaz | +20 enerji | Düşük (~%10) | %55 | Düz, sade |
| Kırmızı benekli | +45 enerji, +25 can | Yüksek (~%35) | %30 | Benekler |
| Parlayan mavi | +10 enerji, +40 can | Orta (~%20), kısa | %15 | Karanlıkta parlar |

Kat başına mantar sayısı liste toplamına göre üretilir (prototip: 2 + yosun talebinin yarısı) \[Uygulandı\]. Halüsinasyon kodlandı (ses hariç).

**Halüsinasyon neler yapar? \[Öneri\]** Yalnızca o oyuncuya özeldir (ağ senkronu gerekmez), zararsız ama yanıltıcıdır:

- Renk kayması ve psychedelic ışıklar.
- Köşede sahte siluetler, sahte adım ve fısıltı sesleri.
- Listesindeki bir eşya gibi görünen hayalet nesneler (alınmaya çalışılınca kaybolur).

**Adalet kuralları \[Öneri\]**

- Halüsinasyon gerçek hasar vermez ve gerçek canavar doğurmaz; 30-60 sn sürer.
- Ekran kenarında hafif renk titremesi ipucu bırakır.
- Halüsinasyon sırasında yönetmenin yanlış alarm şansı düşer (3.15).

**Takım dinamiği:** Diğer oyuncular halüsinasyonu görmez; "Orada canavar var!" / "Yok, mantar yedin" tartışması proximity voice ile komedi ve güven problemi yaratır.

**Yanlış rehber \[Öneri\]:** Lobideki "Mushroom Field Guide" broşürü kısmen yanlış bilgi verir.

**Hikâye bağı \[Öneri\]:** Mantarlar gemiden sızan enerjiyle değişmiş canlılardır. Reveal sonrası Subject Report'a **"Perception Score"** eklenir. Derin mağaralarda (Research Annex, The Below) halüsinasyon bazen **gerçeği gösterir:** gemi sinyalleri, önceki grupların silüetleri, Buck'ın gerçek görünüşünün bir anlık görüntüsü.

### 3.19 Günlük Değiştirici (Modifier) Sistemi \[Karar: mantık; katalog ve sayılar Öneri\]

**Amaç:** Aynı kat ve aynı liste her gün farklı bir koşulla farklı hissettirsin; ekip her sabah plan değiştirsin. Reveal öncesi "otel aktivitesi", sonrası "test koşulu" olarak sunulur.

**Veri modeli \[Öneri\]:** `ModifierDefinition` ScriptableObject

- Reveal öncesi ad, reveal sonrası ad, kısa açıklama, HUD simgesi
- Etkiler (çarpanlar): gürültü yarıçapı, lamba tüketimi, enerji tüketimi, yiyecek enerjisi, taşıma kapasitesi, yerçekimi, sis, pazar oynaklığı...
- **Zorluk puanı** (−2…+3)
- **Etiketler** (aynı etikete sahip iki değiştirici birlikte seçilmez)
- Asgari mağara ve kat

**Katalog \[Öneri\]**

| Reveal öncesi adı | Etki | Zorluk |
| --- | --- | --- |
| Candlelight Experience | Lamba pili iki kat hızlı biter | +2 |
| Acoustic Wellness | Gürültü yarıçapı ×2 | +2 |
| Detox Program | Taşıma kapasitesi düşer | +1 |
| Cardio Challenge | Enerji tüketimi ×1,5, yiyecek enerjisi ×1,5 | +1 |
| Float Therapy | Düşük yerçekimi (zıplama ve düşme komedisi) | −1 |
| Team Building | Oyuncular çiftler halinde zincirli | +2 |
| Buddy System | Liste yalnızca eşe görünür; takas zorunlu hale gelir | +1 |
| Flash Sale | Saatlik fiyat dalgalanmaları | 0 |
| Happy Hour | İlk yarıda buff, ikinci yarıda çöküş | +1 |
| Water Feature | Yükselen su ~16:00'da alt geçitleri kapatır | +2 |
| Mushroom Festival | Bol mantar, halüsinasyon şansı ×2 | 0 |
| Silent Retreat | Yüksek ses gürültü sayılır (yakınlık sesi gerekir) | +3 |

**Seçim kuralları \[Karar\]**

- Günde bir değiştirici; takım alıştıktan sonra, etiketleri çakışmıyorsa iki.
- Kampanyanın ilk 2-3 gününde yok \[Karar\]; sonraki mağaralarda ilk günden itibaren olabilir \[Öneri\]; art arda aynısı gelmez.
- Host seçer: seed + gün numarası belirler, kimlik `NetworkVariable` ile senkronlanır.
- **Zorluk ortalaması ~0:** zor günün ardından hafif gün gelir. Takım zorlanıyorsa hafif değiştirici seçilir.
- Değiştirici listeyi **asla imkânsız** yapmaz (arz ≥ talep × 1,2).
- Her sabah duyurulur: Buck'ın anonsu, lobi panosu ve HUD simgesi.

**Prototip durumu \[Uygulandı: ilk dilim\]:** Katalogdan beş modifier var (Candlelight Experience +2, Acoustic Wellness +2, Cardio Challenge +1, Mushroom Festival 0, Float Therapy -1), `DayModifierState` (host seçer, kimlik `NetworkVariable`, her eş çarpanları `RunModifiers`'a uygular), sayılar `Assets/Settings/ModifierProfile.asset`'te ve F1 panelinde "Activities" sekmesinde (modifier'ı zorlama düğmeleri dahil). Kampanyanın 3. gününden itibaren, art arda aynısı gelmez, zor (+2) günün ardından hafif (≤0) gün gelir. Duyuru: Buck anonsu (banner), lobi panosunda "ACTIVITY", HUD'da "Activity" satırı. Float Therapy'de zıplama fırlatma hızı korunur, yerçekimi %35'e iner (zıplar daha yükseğe çıkar). Diğer katalog girdileri ve Deney Bonusu henüz yok.

**Deney Bonusu \[Öneri\]:** Zor günlerde liste fiyatları +%10-20 artar. (Ücretle değiştirici atlama, "Premium Experience Waiver", şimdilik kapsam dışı \[Açık\].)

**Reveal sonrası uyarlama \[Öneri\]:** Buck gün sonu Subject Report'a bakarak ertesi günün değiştiricisini seçer:

| Rapordaki zayıflık | Seçilen değiştirici |
| --- | --- |
| Gürültülü ekip | Silent Retreat / Acoustic Wellness |
| Dağınık ekip | Team Building |
| Az yardımlaşma | Buddy System |
| Aşırı mantar kullanımı | Mushroom Festival / Cardio Challenge |
| Kolay ilerleme | Detox Program / Candlelight Experience |

HUD'da zorluk değeri gösterilmez.

**Teknik kademeler \[Öneri\]**

| Kademe | İçerik |
| --- | --- |
| 1 | Çarpan altyapısı + Candlelight, Acoustic, Detox |
| 2 | Float Therapy, Mushroom Festival, Cardio, Buddy System, Happy Hour |
| 3 | Team Building, Water Feature, Flash Sale, Silent Retreat |

**Prototip 0 \[Uygulandı\]:** `RunModifiers` statik çarpanları (gürültü yarıçapı, lamba tüketimi, enerji tüketimi, yiyecek enerjisi) sistemlerden okunuyor; değiştiriciler eklenince yalnızca veri işi kalır.

### 3.20 Savunma ve Direnç \[Karar: kazma kalır, savunma olacak; ayrıntılar Öneri\]

**İlke:** Yalnızca kaçmak "ne yapsam kaybederim" hissi verir. Oyuncu kendini savunabilmeli, ama **canavarlar avlanacak hedef değil, yönetilecek tehdit** olmalı. Savunma çoğunlukla **caydırır, sersemletir, yön değiştirir ve zaman kazandırır;** her biri bedel ister (ses, enerji, tek kullanım, ortak çalışma).

**Kazma \[Karar\]**

- Hem kırma aleti hem yakın dövüş aracıdır.
- Canavara vurmak onu **sersemletir ve geri iter;** yeterli vuruşla küçük canavarları **öldürür** \[Karar, v0.13\]. Her savuruş gürültü ve enerji harcar.
- **Örümcek \[Uygulandı, sayılar ayarlanacak\]:** 6 can, vuruş başına 1; vuruş 1,8 sn sersemletir. Vururken ısırılma riski vardır; taş (yönlendirme) ve Glow Stick (ışık kenarından vurma) ile birlikte kullanmak ödüllüdür. Ölen örümceğin yerine **60 sn sonra** yenisi oyunculardan en az 25 m uzakta doğar; gün bitince bekleyen doğuşlar iptal olur.
- Büyük canavarlar öldürülemez ya da çok zordur; kazma yalnızca kaçış için zaman kazandırır \[Öneri\].

**Yan ekipman: "Safety Amenities" \[Öneri\]** Otelin "güvenlik hizmeti" olarak sattığı komik ekipmanlar (resepsiyondan, parayla):

| Ekipman | Etki | Bedeli / Riski |
| --- | --- | --- |
| Glow Stick | Atılır, ışık alanı yaratır; ışıktan kaçan canavarları geri iter | Kısa süre; ışık başka şeyleri çekebilir |
| Complimentary Air Horn | Yakındaki canavarı şaşırtır, yönünü değiştirir | Çok gürültülü; uzaktakileri çeker |
| Pest Control Spray | Bulut bırakır; örümcek ve böceklere etkili | Kısa süre, dar alan, az doz |
| Rock Throw (taş) | Gürültüyle canavarı bir noktaya çeker | Bedava, ama yönetmeni de besler |
| Luggage Cart | Dar geçide itilerek yolu geçici kapatır | İki oyuncu gerekir, tek kullanım |

**Takım savunması \[Öneri\]:** Çift kişilik eylemler (biri ışık tutar, öteki iter; ikisi arabayı iter). Yaralıyı korumak için yem olma ve yön çevirme Günün Çalışanı'nda yardım sayılır (3.17).

**Dengeleme kuralları \[Öneri\]**

- Her canavarın **okunabilir bir zayıflığı** vardır (ışık, ses, alan).
- Öldürme **zor, geçici ve ödülsüzdür** (eşya düşmez, yeniden doğar) \[Karar, v0.13\].
- Derin mağaralarda savunma etkisi azalır, kaçış ve gizlenme ağırlık kazanır; gemiye yaklaştıkça canavarlar güçlenir (8.5).
- Savunma araçları gürültü üretir; yönetmen ve değiştiricilerle birlikte çalışır.

**Prototip 0 \[Uygulandı\]:** Kazma (vur-sersemlet-öldür) + Glow Stick (Q, günde 2 adet, 30 sn, 5,5 m itme) + taş atma (sağ tık, bedava, 22 m gürültü).

### 3.21 Hapis: Quiet Wing \[Kaldırıldı, v0.55\]

Quiet Wing (Kanat işleri, telsiz görevi, kurtarma ücreti) oyundan çıkarıldı; tasarım kodlanmamıştı. Ölü oyuncunun gün içinde ne yapacağı \[Açık\]. Eski notlar F.3'te arşivde.

### 3.22 Hikâye ve Kampanya Yapısı: Mağaralar, Katlar ve Sezonlar \[Karar: yapı; sayılar ve ayrıntılar Öneri\]

> **Güncelleme (v0.55):** Lansmanda yalnız 1. mağara vardır. 2-5. mağaralar, reveal, Buck ara sahneleri ve tekne sahnesi oyun çıktıktan sonra güncellemeyle gelir; aşağıdaki "Lansman" etiketleri bu yüzden "güncelleme" diye okunmalıdır.

**Hikâye \[Karar\]**

- **Buck Vale insan kılığında bir uzaylıdır.** Gezegeninden diğer yaşam formlarını incelemek için gönderildi; gemisi adaya düştü ve mahsur kaldı. Gemiyi onarıp gitmek istiyor.
- Oyuncuları **öldürmek istemez;** onarım için **köle olarak çalıştırır.** Kira ve borç döngüsü hem insan davranışı deneyi hem kontrol aracıdır ("Enjoy your stay. Indefinitely." = gemi onarılana kadar buradasın).
- **Toplanan her şey geminin onarımı içindir.** Her mağara geminin **bir bölümünü** onarır.
- **Canavarlar geminin yan etkisidir:** sızan enerji ve biyolojik atık mağaradaki canlıları değiştirmiştir; gemiye yaklaştıkça güçlenirler. Mantar halüsinasyonu da aynı etkinin parçasıdır \[Öneri\].
- **Reveal (oyunun ortası):** Oyuncular malzemelerin gemiye gittiğini **3. mağarada** öğrenir. 1-2. mağarada yalnızca ipuçları vardır (8.5).

**Yapı \[Karar\]**

| Kavram | Tanım |
| --- | --- |
| **Mağara** | Kendi teması, paleti, canavar seti ve gemi bölümü olan bölüm. Toplam 5. |
| **Kat** | Mağara içi seviye; her mağarada 5. Yeni kat asansör uzatma çubuğu dolunca açılır (3.16). |
| **Ada molası** | Bir mağaranın 5 katı bitince oyuncular tekneyle adadan ayrılır, sonraki mağara için geri gelir. |
| **Sezon** | Lansman sonrası güncelleme: yeni bir mağara (5 kat). |

**Ada molası \[Karar: kavram; ayrıntılar Öneri\]**

- Oyuncular görünüşte **özgürdür;** geri dönmek zorunda kalmazlar. Geri dönmeleri (borç, bilek bandı, merak) deneyin ölçtüğü şeydir \[Öneri\].
- **Borç ve para korunur** (geri dönüşün nedeni budur). Çubuk ve kat ilerlemesi yeni mağarada sıfırlanır \[Karar\].
- **Karakter seçimi \[Karar\]:** Oyuncu isterse aynı karakterle devam eder, isterse değiştirir. Önceki gruplar sonraki mağaralarda iz olarak görülebilir \[Öneri\].

**Mağara listesi ve gemi bölümleri \[Öneri\]** (ayrıntı Bölüm 5)

| Mağara | Tema | Gemi bölümü | Yayın |
| --- | --- | --- | --- |
| 1 | Lagoon Caves | Gövde yaması (Hull patch) | Lansman |
| 2 | Crystal Grotto | Güç bobini (Power coil) | Lansman |
| 3 | Flooded Galleries | Seyrüsefer (Navigation); **reveal** | Lansman |
| 4 | Research Annex | İletişim kulesi (Comms tower) | Sezon 1 |
| 5 | The Below | Çekirdek (Core); final | Sezon 2 |

**Süre ve ölçek \[Tahmin\]**

- Kat başına ortalama 1,3 gün (1-2), mağara başına yaklaşık 6,5 gün (5-8), bir oyun günü ~16 dakika.
- **Lansman (3 mağara): ≈ 20 gün ≈ 6-7 saat. Tam oyun (5 mağara): ≈ 33 gün ≈ 10-11 saat.**
- Kira, liste değeri olarak kata ve mağaraya göre büyür (3.5); gün sayacı kiraya karışmaz. Ada molasında borç korunur, liste yeni mağarada bir kademe yukarıdan başlar \[Öneri\].
- Mağaralar **veri odaklıdır:** kat sayısı, tema, canavar havuzu, palet, değiştirici havuzu ve gemi bölümü `CaveSeriesProfile` varlığında durur; yeni mağara eklemek çoğunlukla içerik işidir \[Öneri\].

**Sonlar \[Karar: kavram; ayrıntılar Açık\]**

- **Lansman sonu (3 mağara sonrası):** Gemi kısa menzilli uçabilir hâle gelir. İki yol: **gemiyle kaç** (Buck adada kalır) ya da **gemiyi Buck'a ver** (o gider, oyuncular tekneyle adadan ayrılır). Employee Evaluation sonucun rengini belirler.
- **Gerçek sonlar (5 mağara sonrası):** Çekirdek ve iletişim kulesi gemiyi gezegen dışına çıkarabilir kılar; Buck'ın amacı, önceki grupların akıbeti ve canavarların kaynağı ortaya çıkar. Sonların sayısı ve içeriği sezon tasarımında netleşir \[Açık\].
- Kötü ya da yarım son: borç içinde adada kalmak gibi \[Öneri\].
- Son seçiminin çok oyunculuda nasıl yapılacağı (oylama mı, host mu) \[Açık\].

**Bölümler arası akış \[Karar: akış; ayrıntılar Öneri\]**

1. **Mağaranın 5. katı biter** → oyuncular tekneyle adadan ayrılır (ara sahne; oyuncular özgür görünür).
2. **Buck sahnesi (oyuncu karakterlerinin bulunmadığı sahne):** Buck bir makineyi tamir eder ve test sonuçlarını inceler. **Makinenin uzay gemisi olduğu 1-2. mağara sonrasında anlaşılmaz;** her bölümde makine biraz daha ayrıntılı ve ilerlemiş görünür, 3. mağaradan sonra gemi olduğu açıkça belli olur.
3. **Ana ekran:** Bir sonraki mağara seçilebilir hâle gelir. Oyuncular karakter seçer (aynısı ya da yenisi) ve adaya gelir.
4. Sezonlar aynı akışla devam eder.

**Notlar \[Öneri\]**

- **Test sonuçları kişiselleştirilir:** Buck'ın incelediği veri, oyuncuların o mağaradaki davranışıdır (borç, geride kalma, mantar, takas, hız, gürültü). Subject Report (3.13) ve Employee Evaluation (3.17) bu sahnede özetlenir.
- **Üretim:** Sahneler kısa ve atlanabilir olur (tek mekân, birkaç kamera açısı, ses). Çok oyunculuda host başlatır, herkes aynı anda izler; atlamak için çoğunluk oyu gerekir.
- **Kayıt ve seçim:** Kampanya kaydı host'tadır; mağara seçimi host'un açtığı mağaralarla sınırlıdır, client'lar bunlara katılır. Karakter seçimi herkese özeldir; co-op'ta aynı karakter iki kez seçilemez (Bölüm 7).
- **Mağara seçim ekranı:** Kilitli/açık mağaralar, tamamlanma durumu ve geminin onarılan bölümleri (reveal'a kadar "Resort Renovation Progress" adıyla) gösterilir.

**Üretim notu \[Öneri\]:** Prototip ve ilk dikey dilim yalnızca 1. mağaranın katlarını içerir. Ada molası, tekne, ara sahneler ve ana ekran sonra gelir. Mevcut sistemler (seed'li kat, günlük liste, asansör, yönetmen) her katta yeniden kullanılır.

### 3.23 Hall of Fame: "Peak Amusement Wing" \[Öneri; pazarlama ve topluluk özelliği, prototip kapsamı dışı\]

> **Güncelleme (v0.55):** Hall of Fame oyun çıktıktan sonra güncellemeyle gelir.

**Amaç:** Co-op korku komedi oyununun en güçlü pazarlama aracı, oyuncuların komik anları paylaşmasıdır. Hall of Fame bu paylaşımı oyunun içinde ödüllendirir: topluluğun en çok beğenilen anları otelde sergilenir.

**Hikâye bağı \[Öneri\]:** Buck insan davranışını inceler; mizah da "veri"dir. Salon Buck'ın "Most Statistically Amusing Guest Moments" arşivi gibi sunulur ("Our guests laugh the most when something goes wrong. We find this fascinating. Enjoy your stay. Indefinitely.").

**Akış \[Öneri\]**

1. Oyuncu komik anı kendi kaydeder (OBS, yayın, platformun kayıt özelliği) ve resmî etiketle sosyal medyada paylaşır (etiket sonra belirlenir).
2. **Seçim:** Faz 0'da geliştirici, etiketli paylaşımlar arasından periyodik olarak seçer; Faz 1'de oyun içi oylama eklenir.
3. **Salona ekleme:** Seçilen kliplerin oyun için hazırlanmış kısa kopyaları (izinle) salondaki duvar ekranlarında gösterilir; ekrana etkileşince klip oynar, yaratıcının adı yazar. Salon tüm oyunculara açıktır.
4. **Steam başarımı "Hall of Famer":** Listeye girenlere verilir. Doğrulama için paylaşım sırasında oyundan alınan, Steam kimliğine bağlı bir kod kullanılır; oyun listede kendi kimliğini görünce başarımı açar.

**Zorunlu kurallar ve riskler \[Öneri\]**

- **İzin ve hak:** Klibi yapan kişi açıkça izin verir; klipteki diğer oyuncuların görüntüsü ve **yakın sesli sohbeti** için onların da rızası gerekir.
- **Telif ve uygunluk:** Lisanslı müzik olmamalı, içerik yaş sınırına uymalı; moderasyon geliştiricidedir.
- **Platform sınırları:** YouTube, TikTok vb. videolar Unity'de gömülü oynatılamaz, beğeni sayılarını otomatik çekmek API kısıtları ve maliyet getirir. Klipler kendi barındırmamızda kısa ve küçük dosyalar olarak tutulur ya da tarayıcıda açılır.
- **Manipülasyon:** Seçim yalnızca beğeni sayısına bağlanmaz; küratör onayı vardır.
- **Maliyet:** Faz 0 neredeyse sıfır altyapıyla çalışır (klipler yamayla ya da küçük bir CDN ile gelir).

**Fazlar \[Öneri\]**

| Faz | Kapsam |
| --- | --- |
| 0 (lansman sonrası ilk aylar) | Resmî etiket + geliştirici seçimi, 6-12 ekranlı salon, Steam başarımı |
| 1 | Oyun içi aday gösterme (Steam kimlikli kod) ve oylama |
| 2 | İsteğe bağlı otomatik "komik an" yakalama / tekrar tamponu \[Açık, teknik maliyet yüksek\] |

### 3.24 Sabit Parça Listesi, Para Kirası ve Yatak Cezası \[Karar: yön v0.30; ayrıntılar Öneri\]

> **Not (v0.45):** Kira ve yatak cezası geçerli. Piyasa dalgalanması donduruldu (sabit fiyat). Parça listesi kat başına bir ana parça + 2-3 küçük parçaya iner; "tek kişide büyük parça iki yarım parça" kuralının yerini sürükleme alır (3.25).

Üç bağlı karar; hapis sarmalının yerini alır ve 3.5, 3.9, 3.16'nın ilgili maddelerini **geçersiz kılar**.

**1. Her katın sabit mekanik parça listesi \[Karar; Uygulandı v0.34\]**

- Her mağara katı, bir alt kata inebilmek için **sabit bir parça listesi** ister. Örnek (1. mağara, 1. kat): 1 elektronik devre, 2 enerji kristali, 1 şaft, 3 kablo demeti. Her mağaranın kendi teması ve parça havuzu vardır (Mağara 1: eski asansör makinesi, 13 tür; Mağara 2: su basmış pompa istasyonu; Mağara 3: jeneratör salonu) ve her kat bu havuzdan 4-5 tür ister; mağaralar arasında aynı parça tekrar etmez \[Karar\]. Katalog ve listeler `FloorParts.cs` içindedir \[Uygulandı: Mağara 1\].
- Parçaların **maddi değeri yoktur;** satılmazlar. Tek işlevleri kat ilerlemesidir. Asansör çubuğu yüzdesi (3.16) **kalkar;** yerini "liste tamamlandı" alır. Liste tamamlanınca alt kat **ertesi gün** açılır; 5. katın listesi bitince mağara tamamlanır (3.22).
- Teslim edilen parçalar günler arasında **korunur** (kat tamamlanana kadar). Parça kaybolursa (çukur, göl) başlangıç noktasına döner \[Öneri\].
- **Sayılar sabit, yerler seçilen noktalardan rastgele:** her kat için elle işaretlenmiş aday noktalar vardır (önemli odalarda); gün seed'i hangisinin dolacağını seçer \[Karar\].
- Boyutlar (küçük/orta/büyük, taşıma kuralları) 3.16'daki gibidir: devre ve kablo küçük, kristal orta, şaft büyük (iki kişi) \[Öneri\].
- **Tek kişilik oyunda** liste farklıdır: büyük parça (şaft) yerine iki orta parça gelir \[Karar\].
- Kaydedilecek: teslim edilen parçalar (kat başına) \[Öneri\].

**2. Kira doğrudan paradır \[Karar; Uygulandı v0.36\]**

- **Günlük kişisel sipariş listesi kalkar.** Konaklama bedeli (kira) her gece **sabit bir para tutarıdır;** her oyuncu kendi bedelini öder.
- Tutar derinliğe göre artar (3.5'teki seviye formülü) ve **3 günde bir yenilik ücreti** eklenir (3.5) \[Karar: kira artışı korunur\].
- Oyuncular topladıkları numuneleri (yosun, kristal, mantar vb.) satarak parayı kazanır. Aynı eşyayı çok satmak fiyatı düşürür ve Buck'ın günlük "talep" ilanı bazı eşyaları pahalı yapar, böylece herkes tek bir pahalı eşyaya yönelmez \[Öneri\].
- Oyuncular birbirine para verebilir (3.12); kirası yetmeyen arkadaşın bedelini ödemek bir ekip anıdır \[Öneri\].

**3. Kirasını ödeyemeyen yerde uyur \[Karar; Uygulandı v0.37\]**

- Her oyuncunun **kendi oteli odası** vardır (lobide ayrı kapı, yatak, kişisel eşya). Bedelini ödeyemeyen oyuncunun odasından **yatağı kaldırılır;** o gece yerde uyur (komik bir an).
- Ceza **hafiftir ve tek geceliktir \[Karar\]:** ertesi gün yaklaşık **%30 düşük enerjiyle** başlar, borç oluşmaz/birikmez; ertesi akşam kira ödenirse yatak geri gelir. Böylece sarmal oluşmaz.
- **Hapis (Quiet Wing) tamamen kaldırıldı (v0.55);** 3.9 ve 3.21 geçersizdir.

**Cave 1 kat planları (Kat 2–5) \[Karar: v0.39 onayı; Kat 2–3 Uygulandı, 4–5 sırada\]**

Ortak kurallar: kat başına 13–16 oda, 2 döngü, 2 çıkmaz, 1 gizli oda; lobi mağarası sabit ve düz; en uzak parça yaklaşık 110 m yürüyüş; her katta tek yeni şey; ölümcül düşüş yok. Gizli odalarda **para ve malzeme** bulunur (kat × $30 ve numuneler, her gün yenilenir \[Öneri: değerler yer tutucu\]).

- **Kat 2 Scenic Overlook (13 oda, Uygulandı):** düşme hasarı + halat. Halat çukur dibinden Overlook Hall'a çıkar; orta/büyük parça taşıyan kullanamaz (Guide rail yukarı uzun yoldan taşınır: Drain Tunnel → Guest Cave → Photo Alcove → Souvenir Gallery, ya da Echo Room → Observation Deck → Hall). Parçalar: Gear×3 (Souvenir/Photo), Relay×2 (Crystal Garden/Observation Deck), Motor coil (Guest Cave), Guide rail (Pit Bottom). Örümcek 1–2. Gizli oda: Staff Closet (Echo Room'dan dar geçit).
- **Kat 3 Flooded Galleries (14 oda, Uygulandı v0.40):** sığ su (%30 yavaşlatır, koşmayla aynı gürültü), derin su (yürünmez; nehir kıyıya süpürür), nehir 3 geçit (köprü, taş geçit, yüksek patika), **Welcome Crab** (yalnız dizboyu suda, ışıktan kaçar, gürültüye duyarsız, ayağa çimdik atar; yavaş yürüyen kaçar). Örümcek 2.
- **Kat 4 Abandoned Staff Camp (15 oda):** merkezde Old Camp, karanlık bölgeler, zayıf tek sıra köprü, Spider Nest (3 örümcekli yuva). Örümcek 2. **Uygulandı (v0.42).**
- **Kat 5 Machine Room (16 oda):** Büyük Şaft çevresinde sarmal, tüm mekanikler; Upper Catwalk kestirme. Solo yükü hafifletmek için Guide rail sayısı 2 → 1 \[Karar: v0.43\]. Örümcek 3. Son parçayı teslim etmek mağarayı bitirir (gemi bölümü). **Uygulandı (v0.43).**

**Etkilenen mevcut kod (uygulama zamanı):** `DayManager` (liste/borç/ödeme), `PlayerLedger` (borç), `CaveProgress` (çubuk), `SampleSpawner` (parçalar), `SaveSystem`, HUD ve Subject Report, otel lobisi (oda ve yatak).

---

---

### 3.25 Eğlence Odaklı Yön Kararları (v0.45) \[Karar: 1-6 yön; ayrıntılar ve 7. madde Öneri\]

**Teşhis.** Tek başına oynanan testte oyun boş hissettirdi. Sebebin bir kısmı türün kendisi (Lethal Company, R.E.P.O., RV There Yet? tek başına da boştur; eğlence ekipten çıkar), bir kısmı tasarım: oturumun dışını saran sistemler (kira, piyasa, borç defteri, değerlendirme, rapor) zengin, ama saniye saniye oynanış ince (yürü, vur, topla, taşı) ve kayıp korkusu zayıf (düşme öldürmez, derin su hasarsız, örümcek her vuruşta sersemler).

**İlkeler (psikoloji).** Kayıptan kaçınma kazanma isteğinden güçlüdür, kayıp sayıyla değil gözle görülmeli. Türün kalbi açgözlülük-güvenlik ikilemidir ("bir oda daha mı, asansör mü?"). Eğlence arkadaşa anlatılacak hikâyeden gelir: yakınlık sesi, fizik komedisi, kuralı öğrenilen canavarlar. Bilgi asimetrisi ve roller konuşma üretir. Buck'ın oyuncuya tepki vermesi ucuz ve güçlü bir komedi kaynağıdır. Vuruş hissinin yarısı sestir.

**1. Co-op ana mod \[Karar\].** Tasarım ve denge ekip oyununa göre yapılır; tek oyunculu "çalışsın" yeterli, cilası sonra. Bir sonraki büyük ölçüm arkadaşlarla (2-4 kişi) test: insanlar nerede güldü, nerede bağırdı.

**2. Kira ve yerde uyuma kalır \[Karar\].** Görünür, sosyal ve komik ceza türün doğru cezasıdır. Güçlendirme \[Öneri\]: Buck akşam anonsunda yerde uyuyacakları isimle anar ("Guest X will be enjoying our complimentary floor experience tonight"), yerde uyuyan sabah sırt ağrısıyla yavaş kalkar, horlama sesi duyulur; arkadaşlar onun yerine ödeyebilir (elden para verme zaten var).

**3. Dondurulanlar \[Karar\].** Piyasa dalgalanması (satıştan -%8, günlük talep +%50) kalkar, fiyatlar sabit olur (profil değerleri sıfırlanır, kod silinmez). Borç defteri panosu olduğu gibi bırakılır, üzerine emek harcanmaz. İlke: an üretmeyen muhasebe katmanı eklenmez.

**4. Doğal numuneler yeniden çerçevelenir \[Karar\].** Otelin lüks ürünleri misafirlerin mağaradan zorla topladığı malzemedir (turizm hicvi): **kristal** = spa'nın şifalı kristal terapisi, **yosun** = spa'nın kil/yosun yüz maskesi, **mantar** = restoranın el ile toplanmış gurme menüsü (yeme, enerji ve halüsinasyon özelliği aynen kalır). Reveal bağı \[Öneri\]: kristaller geminin sızan enerjisinin kalıntısıdır.

**5. Ana para kaynağı: kayıp eşyalar (Lost & Found) \[Karar: kavram; katalog ve sayılar Öneri\].** Mağaralarda daha önce "tatile gelip" kaybolan misafirlerin eşyaları durur: bavul, fotoğraf makinesi, flamingo simit, golf sopası, kar küresi, takma diş, balayı fotoğrafı, kasa... Komik ama ürkütücü ("Enjoy your stay. Indefinitely." cümlesinin kanıtı). Her eşyanın ağırlığı, değeri ve kırılganlığı farklıdır; çarpınca/düşünce değeri görünür biçimde düşer; ağır olanlar iki kişiyle taşınır; değerliler tehlikeli yerlerdedir (açgözlülük ikilemi). Bazı eşyalar uzaylı teknolojisi parçasıdır ve reveal'a kadar ipucu verir. Kat 4'teki kayıp bavul zulası bu fikrin tohumudur.

**6. Kat başına bir ana parça \[Karar\].** Uzun kontrol listesi yerine her katın bir **ana parçası** olur: büyük, katın en tehlikeli yerinde (ör. örümcek yuvası, nehrin öbür yakası), o katın sahnesi bu parçanın asansöre getirilmesidir; yanında 2-3 küçük parça. Parça = ilerleme (ortak, değersiz), eşya = para (kişisel); eller sınırlı olduğu için ikisi arasında seçim ve ekip içi pazarlık doğar. **Tek kişide ana parça sürüklenir** \[Karar\]: yaklaşık yarı hız, koşma ve halat yok, metal sürtünme sesi ve aralıklı gürültü (canavar çeker); co-op'ta iki kişiyle kaldırmak daha hızlı ve sessizdir. "Tek kişide iki yarım parça" kuralı kalkar.

**7. Eğlenceyi bulma sırası \[Öneri\].** (a) Arkadaşlarla test; (b) ses geçişi: kazma, kristal, örümcek, adım, Buck (prosedürel tonlar vuruş hissi vermiyor); (c) yakınlık sesli sohbeti + telsiz "sonra"dan öne çekilir; (d) gerçek kayıp: ölünce taşınanlar yerde kalır, ceset taşınarak geri getirilebilir; (e) kuralı olan ikinci canavar (örümcekten farklı, öğrenilip birbirine öğretilen bir kural); (f) halüsinasyonun sosyal hale gelmesi (halüsinasyondaki oyuncu sahte arkadaş/canavar görür, diğerleri onu izler); (g) Buck'ın oyuncuların yaptıklarına tepki veren anonsları.

---

### 3.26 Lobi: Dönüş ve Sosyal Merkez (v0.45) \[Karar: ilke; bileşenler Öneri\]

**Amaç.** Mağaradan dönen oyuncunun gerilimin boşaldığı, anlattığı ve ilerlemesini gördüğü yer. Mağara gerilim üretir, lobi o gerilimi boşaltır ve hikâyeyi taşır; lobi mağaranın karşıtı değil tamamlayıcısıdır.

**İlkeler \[Karar\].**
- Lobi rahat ama boş olmaz: her ziyarette bir iş, bir sohbet ya da bir merak olmalı.
- Zorluk mağaranın tasarımından gelir (karanlık, ses, canavar kuralı, dar geçit); hasar veya süre sayıları şişirilerek zorlaştırılmaz.
- Oyuncu ilerledikçe lobide değişiklik görünür (açılan katlar, lobiye bırakılan ortak eşyalar).
- Çanta kapasitesi oyuncuyu lobiye döndüren doğal baskıdır; yapay "geri dön" zorlaması yoktur.
- Dönüş yolu (asansör) kısa ve sesli olur; mağaradan çıkış ile lobiye varış arasında net bir geçiş anı vardır.

**Bileşenler \[Öneri; öncelik sırasıyla\].**
1. **Teslim masası (Buck):** Buck eşyaları sayar, yorum yapar, bozuk ya da değersiz eşyaya komik tepki verir; oyuncular mağarada yaşadıklarını burada anlatır. Yüksek öncelik. İlk sürümde sabit replikler yeterli (diyalog sistemi yok).
2. **Kat ilerleme panosu:** Açık katlar, eksik parçalar ve sıradaki kata gereken parçalar. Yüksek öncelik.
3. **Kayıp eşya tahtası:** Sahibi olmayan mağara eşyaları; oyuncular sahiplenir, geri verir ya da kendi hikâyesini uydurur. Eşyanın Sahibi (6) ile bağlanır. Yüksek öncelik.
4. **Ortak dinlenme köşesi:** Koltuklar, sahte içecek makinesi, kısa bir mini oyun; yakınlık sesli sohbeti burada da mekanik olur. Orta öncelik.
5. **Kira günü ve yerde uyanma sahnesi:** Kirasını ödeyemeyen oyuncu lobide uyanır, diğerleri yardım eder ya da anlatır (3.25 madde 2). Orta öncelik.
6. **Ortak eşya yerleşimi:** Oyuncular lobiye eşya bırakır, lobi zamanla dolup değişir. Düşük öncelik.
7. **Kilitli odalar ve akşam sesleri \[Karar: fikir; ses listesi ve üretim Öneri\]:** Lobi planında 6 oda vardır, oyuncu 4'tür; **oda 5 ve 6 her zaman kilitlidir** (anahtar yoktur, kapı açılmaz). Her akşam bu odalardan içeriden **farklı bir ses** gelir; amaç yalnızca tekinsizlik ve merak üretmektir (canavar ya da sonuç getirmez). İlk ses havuzu: darbeli matkap, kırılma sesleri, gülüşmeler, çığlıklar, uzaylı sesleri; sonra çeşitlendirilir. Kurallar \[Öneri\]: aynı ses art arda iki akşam gelmez, iki oda aynı akşam aynı sesi çıkarmaz; ses yalnız akşam fazında, kapıya yaklaşınca duyulur (3B, mesafeye bağlı); ses akşam başında host tarafından seçilir ve herkes aynısını duyar (Bölüm 9: çok oyunculuda ses olaydan tetiklenir). Yapay zekâyla üretilen sesler kayıt altında tutulur. Düşük öncelik; ilk dilimde yalnız yer tutucu kapılar yeter.

**Açık konular \[Açık\].** Kira ve yerde uyumanın ayrıntıları; lobi personeli (Housekeeping ertelendi, 6); lobide yakınlık sohbetinin rolü. Oda 5-6 ses havuzunun büyüklüğü, üretim yöntemi (yapay zekâ ya da hazır ses) ve seslerin hikâyeyle (Buck'ın gemisi, diğer misafirler) bağı.

---

### 3.27 Mağara Dip Sesi (v0.45) \[Karar: ilke ve yapı; sayılar Uygulandı, ses seçimi Öneri\]

**Fikir.** Half-Life 2'deki gibi kaynağı belirsiz, sürekli bir alçak uğultu mağaraya tekinsiz bir hava verir; gerilim sesin kendisinden çok **kesilmesinden** ve beklenmeyen küçük seslerden gelir. Lobi sessiz/sıcak kalır, asansörle inince katmanlar ~4 sn'de açılır.

**Yapı \[Uygulandı: `Core/CaveAmbience.cs`, ayarlar `Resources/Audio/CaveAmbienceProfile.asset`, F1 paneli "Audio" sekmesi\].** Yalnızca yerel çalar, sahne kurulumu gerektirmez (çalışma anında kendini kurar).
- **Zemin (bed):** 4 döngü (44 Hz alt uğultu, iki alçak drone, uzun yatak); her biri kendi hızında yavaşça kabarır ve alçalır.
- **Doku:** tek seferde bir tane, yavaş girip çıkar (tonal ambiyans, metalik uğultu, yeraltı, ıslık).
- **Ses (voice):** nadir, kısık, insan sesine yakın drone'lar.
- **3D olaylar:** damlalar (yakın, 1-3'lük kümeler hâlinde), uzak zincir/kapı, çok uzak ve boğuk hırıltı (alçak geçirgen filtre).
- **Sessizlik anı:** 100-240 sn'de bir zemin, doku ve sesler 1 sn'de kesilir, 3-7 sn kalır (damlalar sürer), sonra ~%50 ihtimalle uzaktan bir hırıltı gelir.

**İlkeler \[Karar\].**
- Dip sesi **süstür, oyun bilgisi taşımaz**: uzaktaki hırıltı gerçek bir canavar işareti değildir. Oyun bilgisi taşıyan sesler (canavar yaklaşması, alarm, kazma, taş) 9. bölümdeki kurala uyar: herkesin gördüğü olaydan tetiklenir, ağ üzerinden çalar. İleride dip sesi canavar yakınlığına bağlanırsa bu karar yeniden bakılır.
- Seviyeler önceden dengelenmiştir (zemin döngüleri ~-24 dB RMS); göreli ses ayarı profilde yapılır.
- Kaynak ses dosyaları Freesound'dan; kaynak ve yaratıcı listesi `Docs/AudioCredits.md`, işleme kayıtları `Docs/AudioManifest.csv`.

**Sıradaki ses işleri \[Öneri\].** Kazma ve kristal vuruşu (pakette `Impact/axe_hit_*` hazır, bağlanmadı), örümcek adım/ısırık/ölüm, Buck hoparlörü, kalp atışı (`Danger/heartbeat_pulse`) canavar yakınken, lobi ambiyansı.

---

### 3.28 Kayıp Eşya Kataloğu: Değer, Nadirlik ve Boyut (v0.47) \[Karar: kademeler ve fiyat aralıkları; tek tek değerler Öneri, denge testiyle değişir\]

Kayıp eşyalar (3.25 madde 5) mağaralardan toplanır ve lobide satılır. Bu bölüm ilk kataloğu verir; kod `CollectibleCatalog.cs` (kimlik, ad, nadirlik, değer), prefab'lar `Resources/Collectibles/` altındadır. Değerler satış taban fiyatıdır; piyasa dalgalanması dondurulduğu için (3.25 madde 3) sabittir.

**Kira ile ilişki \[Karar\].** Günlük kira **100** ile başlar ve **her 3 günde bir 20 artar** (1-3. gün 100, 4-6. gün 120, 7-9. gün 140, 10-12. gün 160...). Kod: `GameRules.Rent` = liste değeri (taban + kat derinliği) + `rentNoveltyStep` (20) × ((gün - 1) / 3). Katalog, ilk günkü 100'lük kirayı 4-5 yaygın eşya ya da bir nadir eşya ile birkaç yaygın eşya satarak karşılamaya göre ayarlıdır.

**Kademeler \[Karar\].**

| Kademe | Değer aralığı | Nasıl bulunur \[Öneri\] |
| --- | --- | --- |
| Yaygın (9 eşya) | $12-36 | Sık, geniş yerlerde; ağır ve büyük eşyalar buraya düşer (taşıması zor, değeri düşük) |
| Nadir (14 eşya) | $48-96 | Orta sıklıkta, odalarda ve dallarda |
| Epik (7 eşya) | $136-208 | Seyrek, tehlikeli ya da gizli köşelerde |
| Efsane (3 eşya) | $280-360 | Çok seyrek, katın en tehlikeli yerlerinde (açgözlülük ikilemi, 3.25) |

**Katalog.** Boyut, eşyanın en uzun kenarıdır (metre karşılığı, oyundaki gerçek ölçek). Başlangıç kuralı: değer eşyanın ne kadar kıymetli göründüğüne göre verilir, ağırlığa ya da büyüklüğe göre değil; ağır ve büyük eşya ucuzdur.

| Eşya | Nadirlik | Değer | Boyut |
| --- | --- | --- | --- |
| Wooden Hand Brush | Yaygın | $12 | 22 cm |
| Tire | Yaygın | $16 | 60 cm |
| Black Kitchen Pan | Yaygın | $20 | 45 cm |
| VHS Tape | Yaygın | $20 | 19 cm |
| Dumbbell | Yaygın | $24 | 30 cm |
| Danger Sign | Yaygın | $24 | 50 cm |
| Black Duffel Bag | Yaygın | $28 | 60 cm |
| Car Steering Wheel | Yaygın | $32 | 38 cm |
| Radiator | Yaygın | $36 | 80 cm |
| Car Side Mirror | Nadir | $48 | 30 cm |
| Kettle | Nadir | $52 | 25 cm |
| Vintage Thermos | Nadir | $56 | 30 cm |
| Toy Car | Nadir | $60 | 20 cm |
| Glasses | Nadir | $64 | 15 cm |
| Lifebuoy | Nadir | $64 | 75 cm |
| Vintage Desk Fan | Nadir | $68 | 40 cm |
| Rusty Red Alarm Clock | Nadir | $72 | 14 cm |
| Pink Pressure Pump | Nadir | $72 | 40 cm |
| Telephone | Nadir | $80 | 25 cm |
| Vintage Computer Monitor | Nadir | $80 | 35 cm |
| Vintage Radio | Nadir | $84 | 35 cm |
| Retro CRT Monitor | Nadir | $88 | 40 cm |
| Water Cooler | Nadir | $96 | 90 cm |
| Rugged Handheld GPS | Epik | $136 | 18 cm |
| Aurix Headphones | Epik | $144 | 20 cm |
| Gaming Console | Epik | $152 | 30 cm |
| Futuristic UFO Toy | Epik | $160 | 25 cm |
| Handheld Camera | Epik | $176 | 20 cm |
| Retro Boombox | Epik | $192 | 50 cm |
| Drone Quadcopter | Epik | $208 | 35 cm |
| Gold Rim Plate | Efsane | $280 | 27 cm |
| Ancient Pottery Vase | Efsane | $320 | 45 cm |
| Gold Horseshoe Pendant | Efsane | $360 | 10 cm |

Toplam katalog değeri $3324. Tek bir eşya kirayı çözmez; kiranın çoğunu birkaç eşya ve diğer kaynaklar (yosun, kristal) birlikte karşılar.

**Oyun içi uygulama \[Uygulandı, v0.56\].** Eşyalar `PartItem` taşıma sistemini kullanır (`Collectible` ve `Wear` ağ değişkenleri); parçalarla birlikte **elde tek şey** taşınır (E tut, F bırak). Boyut: en uzun kenar 45 cm'den büyükse orta (yavaşlatır, alet kullandırmaz, halat tırmandırmaz), 70 cm'den büyükse daha da yavaş (radiator, can simidi, su sebili). Asansör platformuna teslim edilmezler; **resepsiyondaki mor "SELL LOST ITEMS" noktasında** [E] ile satılır, para anında cebe girer, Buck kısa bir tepki verir. **Doğma \[Karar\]:** kat başına 5 + kat numarası eşya (6-10, `GameBalanceProfile.lostItemsBase`), rastgele zemin noktalarında, günün tohumuyla; aynı gün aynı eşya tekrarlanmaz (kademe tükenmedikçe). Nadirlik ağırlıkları (Yaygın/Nadir/Epik/Efsane): Kat 1 60/35/5/0, Kat 2 45/38/14/3, Kat 3 30/42/21/7, Kat 4 20/40/28/12, Kat 5 10/35/35/20; her gizli oda noktasında ayrıca bir eşya, daha iyi tablodan (0/25/45/30). **Kırılma \[Karar\]:** taşıyan hasar alırsa (canavar, düşme) ya da eşya kazayla düşerse (yere yığılma, sürüklenme) değeri **%25** düşer, en çok iki kez (çatlak, sonra kırık; kırık eşya yarı fiyatına satılır); renk de solar. Gün değişince taşınan eşya elde kalır (otele çıkar), yerde kalanlar silinir. **Sepet \[Uygulandı, v0.57\].** Mağara asansörünün yanında (kabinin sağında, kapıların önünde) kayıp eşya sepeti durur; elde eşya varken [E] ile içine atılır. Değer o anki (aşınmış) fiyattır. Para `PlayerLedger.LostEarnings` olarak birikir, resepsiyondaki mor noktada [E] ile tahsil edilir (elde eşya varsa o da birlikte satılır); bu gün alınmazsa ertesi güne kalır. Şimdilik kutu modeli; gerçek model: pivot taban ortası, yaklaşık 1,0×0,8×0,8 m, üstü açık. F1 > Spawn > "Lost item" rastgele bir eşya koyar.

**Açık konular \[Açık\].** Eşyaya özel ağırlık ve kırılganlık (şimdilik hepsi aynı kuralla, boyuta göre yavaşlama); hangi eşyanın iki kişi taşıması gerektiği (şimdilik hiçbiri); atılan eşya ve yüksekten düşme hasarı; hangi eşyanın uzaylı teknolojisi ipucu olduğu (3.25); kademe bulunma ağırlıkları ve kata göre dağılım; bazı eşyaların mağara temasına göre filtrelenmesi; antik vazonun çok parçalı alternatif modeli (şimdilik kullanılmıyor).

---

### 3.29 Elde Tutulan Eşyalar: Görünüm ve Test Araçları (v0.48) \[Karar: sistem; Uygulandı\]

- **İki görünüm, tek model:** Kendi elin birinci şahıs elinde, diğer oyuncuların elindeki eşya ise onların avatarında (üçüncü şahıs) görünür. İkisi aynı model prefab'larını kullanır (`Resources/HeldModels`: kazma, sopa, kürek, paspas, süpürge, fener, telsiz). Her prefab'ın pivotu tutma noktasında (sapın tutulan yeri) durur; yeni bir eşya eklerken önce pivot oraya konur.
- **Üçüncü şahıs elde tutma \[Uygulandı\]:** Eşya avatarın sağ el kemiğine bağlı bir "el soketine" takılır; IK yoktur, kol animasyonuyla birlikte oynar (yürüme, zıplama, vuruş). Tutarken dirsek biraz bükülür ve parmaklar (dört parmak tek zincir, baş parmak ayrı zincir) sapı sarar; vuruş animasyonunda bu iptal olur ve animasyon kolu tamamen alır. Sap yumruktan baş parmak yönünde çıkar, silahlar ileri-yukarı yaklaşık 30° eğik durur.
- **Vuruşun başkalarına gösterilmesi \[Uygulandı\]:** Oyuncu vurduğunda diğer istemcilere bir bildirim gider ve onun avatarı vuruş animasyonunu oynar (ağır silahlarda şarj başlarken).
- **Ayar dosyası:** Her eşyanın elde konumu, dönüşü ve boyutu için elle düzeltme `Assets/Resources/HandSocketTuning.json` dosyasındadır (F1 paneli, Dummies sekmesi, "Hand fit" sürgüleri, "SAVE"). Boyut düzeltmesi birinci şahıs eline de uygulanır; paspas x1,2 ve süpürge x1,5 gibi değerler oradan gelir.
- **F1 > Dummies sekmesi \[Uygulandı, test aracı\]:** Sahnedeki tüm dummy'lere her silahı/eşyayı vermek, tüm animasyonları (yürü, koş, çömel, düş, zıpla, öl, dans, tüfek hareketleri) ve vuruş/darbe tek seferlik animasyonlarını oynatmak, elde duruşu canlı ayarlamak için.
- **Açık konular \[Açık\]:** Telsizin işlevi ve ses sistemi (3.3); mağarada silah toplama ve silahın kırılması (3.4); koleksiyon eşyalarının (3.28) elde taşınması için aynı pivot ve el soketi kuralları; iki oyuncuyla (host + istemci) gerçek test; modelde kavrayış yetersizse parmak kemikleri.

### 3.30 Otel Zemin Planı ve Oda Ölçüleri (v0.49) \[Karar: plan ve ölçüler; ayrıntılar Öneri\]

**Yöntem \[Karar\].** Önce tek bir oda düz zeminde gerçek ölçekte yerleştirildi, oda boyutu mobilyadan çıkarıldı, sonra otelin geri kalanı o ölçüye göre ölçeklendi. Plan görseli: `hotel_plan.png`.

**Konuk odası \[Karar\].** İç ölçü **4,5 × 5,2 m**, pencere yok. Kapı koridora bakan duvarda; karşıda sürgülü dolap (arka duvar, sol kapısı açık, içinde iki beyaz havlu), yatak kapıya göre sağda ve başı yan duvarda, yatağın tam karşısında duvar boyunca TV ünitesi ve TV, yatağın baş ucunda komodin ve lamba (yatak modelinden ayrılıp yanına konuldu). **Banyo odanın dışındadır:** 2 × 1,6 m, kapısı odanın arka duvarındadır ve tüm oyun boyunca **kapalıdır**; kapısında bantla yapıştırılmış çizgili A4 kâğıda "OUT OF ORDER" yazılıdır. Oda bloğunun toplam derinliği duvarlarla 7,7 m.

**Plan (iç ölçüler, metre) \[Karar: v2, 25 Ekim\]**
- Lobi **28 × 22**, köşeler 1,5 m pahlı. Ana giriş güneyde (3 m çift kapı), resepsiyon kuzey duvarında (8 m), arkasında personel odası 10 × 5,7 (kürek).
- Batı kanat: asansör 6,7 × 6 (ortada), müdür ofisi 6,7 × 7,7 (kuzey), güvenlik odası 6,7 × 7,7 (güney; beyzbol sopası).
- Doğu duvarı: ortada koridor ağzı (2,6 m); iki yanında **WC (kuzey, 5 × 6,4)** ve **temizlik odası (güney, 5 × 6,4; paspas, süpürge)**, ikisinin kapısı **lobiye** açılır.
- Koridor 2,6 m geniş, yaklaşık 36 m. Kuzeyinde **casino 16 × 16** (3.31; eski adı "bar"), güneyinde **havuz salonu 16 × 16**; sonra odalar: kuzeyde 1-3-5, güneyde 2-4-6 (5 ve 6 en uçta, kilitli, akşam sesleri: 3.26 madde 7).
- Koridorun sonunda Hall of Fame (Peak Amusement Wing) 14 × 12, şimdilik "yenileme için kapalı" yer tutucu (3.23).
- Plan görseli: `Docs/hotel_plan.png` (v2).

**Üretim yöntemi \[Karar\]:** otelin kabuğu (duvar, zemin, tavan, kapı boşlukları, dolu oda mobilyaları) Blender'da bir oda tablosundan **tek betikle** üretilir (sahne: `HotelPlan` koleksiyonu); sayılar değişince betik yeniden çalıştırılır. Çarpışma için sade ayrı mesh; parçalar ayrı dışa aktarılır (lobi, koridor, casino, havuz salonu, oda). Banyo kapısı ve banyo bloğu sonraki dilimde eklenir \[Açık\].

**Etkilenen kod \[Açık\]:** `Hotel.cs` (şu an tek salon + 4 oda), asansör kabini konumu ve `Prototype0SceneBuilder`, oda sayısı 4'ten 6'ya (`PlayerLedger.Room`), lobi doğuş noktası, havuz ve bildirim panosu yeri. Oda mobilyaları Unity'ye aktarılacak (Blender sahnesi `RoomLayout`).

### 3.31 Casino ve Slot Makineleri (v0.50, salon ve sistemler v0.51) \[Karar: kavram ve makine kadrosu; sayılar Öneri\]

**Kavram \[Karar\].** Koridorun kuzeyindeki 16 × 16 m salon artık bir **casino**dur (eski adı bar). Oyuncunun kira için kazandığı parayı harcayabileceği tek yer budur: **slot makineleri**. Her makine tek bir ödül kategorisi verir, oyuncu ne istediğini bilerek makineyi seçer. Oyuncular **parayı kaybetmeyi göze alarak** oynar; çekimin çoğu boş ya da küçük ödüldür. Kira baskısı altında "bir daha çevirelim mi, yoksa parayı kiraya mı ayıralım" ikilemi co-op tartışması yaratır.

**Lobiden çıkarılanlar \[Karar: şimdilik\].** Minibar ve spa tezgâhı lobiden kaldırıldı; işlevleri (yiyecek, takviye, 3.3 ve 3.14) başka bir yerde yeniden düşünülecek \[Açık\]. Casino içinde küçük bir bar köşesi (içki, kısa süreli etki) \[Öneri\].

**Makine kadrosu \[Karar: 6 makine ve ödül kategorileri; fiyat ve şans değerleri Placeholder\]**

| Makine | Model | Ödül kategorisi | Çekim bedeli | Kazanma şansı |
| --- | --- | --- | --- | --- |
| **Gold Rush** | Klasik (kollu) | Para: küçük ödeme (bedele yakın), nadir jackpot (bedelin 5-10 katı) | orta | ~%25 |
| **Lucky Pickaxe** | Klasik (kollu) | Kazma veya kürek, nadiren fener | orta | ~%15 |
| **Med-Kit Mania** | Klasik (kollu) | Medkit, bazen bandaj/enerji içeceği | ucuz | ~%30 |
| **Lucky Shot** | Video | Ateşli silah (tabanca), bazen mermi | çok pahalı | ~%5 |
| **Double Barrel** | Video | Ateşli silah (pompalı), bazen kovan; tabancadan nadir ve pahalı | en pahalı | ~%3 |
| **Parts & Pieces** | Video | O katın ana parçası (mağarada da bulunur) | pahalı | ~%12 |

**Kurallar \[Öneri\]**
- **Kat parçası iki yolla edinilir \[Karar\]:** mağarada bulunur ya da Parts & Pieces makinesinden çıkar. Şanssız oyuncu takılmasın diye makine bir "pity" sayacı tutar (ör. 5 boş çekimden sonra parça garanti).
- Çıkan ödül makinenin önündeki tepsiye/yere düşer, herkes alabilir (kim kazandı, kim aldı tartışması).
- Gold Rush'ın beklenen getirisi **negatif** olmalıdır; kumar cazibesi riskten gelir.
- Çekim sonucu **host'ta** belirlenir, animasyon istemcide oynar (Netcode: yalnızca "çekim başladı, sonuç X" senkronlanır).
- Silah makineleri iki kademe: tabanca orta, pompalı en nadir/pahalı (3.4 silah sistemiyle uyumlu olmalı \[Açık\]).

**Görünüm ve parça yapısı \[Uygulandı: Blender\]**
- **Klasik makine (1,6 m):** gövde, 3 ayrı **gerçek silindir makara** (altı sembol, her biri 60°; makara X ekseninde döndürülür, sonuç sembolüne yumuşak duruş), kol (hub'ından döner), taç üzerinde **tema adı tabelası**. Her tema için ayrı sembol şeridi dokusu.
- **Video makine (1,9 m):** gövde ve iki ayrı ekran: **üst ekran ödül tablosu**, **alt ekran oyun ekranı** (boştayken "INSERT COIN", çekim sırasında sütunlar kayar \[Öneri\]). Ekranlar emissive materyaldir.
- Tüm makineler bir ana nesne altında parçalıdır (`Slot_<Ad>`), Unity'de makara/kol/ekran ayrı kontrol edilir.
- Görseller yapay zekâ ile üretildi ve kesilip oranlandı; üretim komutları ve dosyalar `luggage/_slotA` ve `_slotB` klasörlerindedir.

**Salon dekoru \[Karar: yön; Uygulandı: Blender\].** Salon 16 × 16 m, kapı güney duvarında. Zemin: bordo kumarhane halısı (kupa, maça, karo, yıldız motifleri). Duvar: koyu yeşil damask, altı koyu maun lambri. Tavan: bordo, altın çıtalı kasetli, gömme spot ışıklar, ortada avize (lobideki avizenin küçültülmüş kopyası). Duvarda "CASINO / ROCK BOTTOM RESORT" neon tabelası (yapay zekâ ile üretilmiş görsel, düz panel).

**Masalar \[Uygulandı: Blender; kurallar Açık\]**
- **Rulet:** masa 3,6 m (sahada çark ile arası açıldı), çark masanın batı ucunda, sahte kumaş dokulu rulet sahası (`roulette_felt2.png`). Ahşap kısmı blackjack masasıyla aynı (`casino_wood2.jpg`).
- **Blackjack (2 masa):** yeşil çuha sahası, yay şeklinde 8 kart yeri (±7/21/35/49°), masanın gerisinde "ROCK BOTTOM RESORT BLACKJACK" yazısı. Eski krupiye tepsisi ve kart ayakkabısı kaldırıldı, yerine tamamen boyalı yeni saha geldi.
- **Tabureler:** her slot makinesinin önünde bir tane (6) ve barda 3 tane; deri minder ve fırçalanmış pirinç dokulu.
- Masaların oyun kuralları, bahis ve ödeme düzeni henüz tasarlanmadı \[Açık\].

**Slot makine görünümü \[Uygulandı: Blender\].** Her makine kendi temasına göre boyandı: A (klasik) makinelerde gövde boyası ayrıntılı, üstte **kemer biçimli, ışıklı isim levhası** (Gold Rush, Lucky Pickaxe, Med-Kit Mania, yazılar makinenin kendi yüzeyinde); B (video) makinelerde tema boyası ve etiketler. Lucky Pickaxe ön yüz detayları ve Med-Kit beyaz yüzey yumuşatması kaldı.

**Oyun içi uygulama \[Uygulandı: Unity, v0.53\].** `World/SlotMachines.cs`: [E] ile çekim (casino yalnız sabah/akşam açık); host parayı düşer, sonucu belirler (`SlotSpinRpc`), herkes animasyonu oynar (`SlotResultRpc`); ödül makaralar durunca verilir. Fiyat, şans, Gold Rush ödeme çarpanları, pity ve dönüş süresi `GameBalanceProfile` içinde (F1 > Balance > "Casino slot machines"). Yer tutucu değerler: Med-Kit 20, Gold Rush 50, Lucky Pickaxe 60, Parts & Pieces 150, Lucky Shot 250, Double Barrel 400; şanslar yukarıdaki tablodaki gibi. **Kurallar \[Karar\]:** para ödülü doğrudan çeken oyuncuya; Pickaxe/Shovel/Flashlight doğrudan hotbar'a (doluysa makinenin önüne çantayla düşer); kat parçası fiziksel olarak makinenin önüne düşer ve lobi asansör platformuna taşınır; Parts & Pieces'te 5 boş çekimden sonra parça garantidir. **Med-Kit Mania \[Uygulandı\]:** ödül Pill Bottle (%60: yere düşmüş, ölmemiş yani örümcek saldırısıyla bayılmış misafiri diriltir) veya Medkit (%40: köpek balığı saldırısında ölmüş misafiri diriltir). İkisi şimdilik yalnız hotbar eşyası (`GearKind.Medkit`, `PillBottle`); elde tutulmaz; diriltme sistemi 3.8'de; hotbar doluysa makinenin önüne çantayla düşer. Bandaj ve enerji içeceği ödülü kaldırıldı. **Silah ödülleri \[Uygulandı, v0.54\]:** Lucky Shot ve Double Barrel artık gerçek silah ve mermi verir (3.33). **Video makineler \[Uygulandı\]:** alt ekranda 5 × 3 sembol ızgarası sütun sütun kayarak durur ve host'un sonucuna uyar (kazanınca bir satırda 3-5 eşleşen sembol, WILD sayılır, yanıp söner; kaybedince hiçbir satırda 3'lü yok); boşta rastgele bir ızgara durur. Çizim `World/SlotScreen.cs`: ekranın boyalı dokusu zemin, semboller `Resources/Hotel/SlotSymbols/<makine>_symbols.png` (saydam 3 × 3 sayfa, 0-6 normal, 7 WILD, 8 SCATTER), RenderTexture ile; üst ekran boyalı kalır. Klasik makinelerde makaralar yumuşakça yavaşlayıp tam bir sembolde durur ve durduktan sonra yerinden oynamaz; kazançta üç makara aynı sembolü gösterir, kayıpta farklı semboller (makara şeritleri bilerek farklı sembolden başlar, bu yüzden dinlenme pozu kazanç gibi görünmez). **Dikkat çekme ışığı \[Uygulandı\]:** silindirli üç makinenin önünde makineye özel renkli bir spot ışık (Gold altın, Lucky Pickaxe turuncu, Med-Kit nane yeşili, kısa menzil, gölgesiz) ve tabelanın kendi görselinden parlaması; boşta yavaş nefes alır, çekim sırasında parlak ve titrek, kazançta flaş yapar. Şiddet F1 otel ışık ayarına (`Hotel.LightScale`) bağlıdır; ışıklar çalışırken kodla kurulur (`SlotMachineView.SetupGlow`), Blender dışa aktarımına bağlı değildir. Video makinelerde bu yok (ekranları zaten parlak). **Sesler \[Uygulandı\]:** Pixabay'dan gerçek kayıtlar (`Tools/process_pixabay_sounds.py` işler → `Resources/Audio/Slots`): silindir dönüş döngüsü (uzun kayıttan kesilmiş), silindir durma vuruşu, küçük kazanç (2 çeşit), büyük kazanç/jackpot (3 çeşit) ve Gold Rush kazançlarında bozuk para katmanı. Kol çekme, kayıp ve video makine sesleri Python ile sentezlenmiş yer tutucu (`Tools/make_slot_sounds.py`, aynı adlı kayıtlarla değiştirilebilir). Seviye `GameBalanceProfile.slotVolume` (F1 > Balance). Büyük kazanç: Gold Rush jackpot'u ve nadir ödüller (şans ≤ %15, para dışı). Yok: parası yetmeyince çıkan ses. Gold Rush'ın beklenen getirisi şu an bedelin yaklaşık %38'i (negatif; ayar: `slotGoldSmallMult`, `slotGoldJackpotMult`, `slotGoldJackpotShare`).

**Video slot sistemi \[Öneri\].** Üç video makinenin oyun ekranı bir **Render Texture**'dır; gizli bir Canvas 5 × 3 sembol ızgarasını gösterir, sütunlar kayarak döner. Host sonucu belirler, istemciler animasyonu oynatır; ~5 boş çekimden sonra "pity" garantisi. Semboller: 1-7 normal, 8 Wild, 9 Scatter. Her makine için 9 sembol, yapay zekâ ile üretilmiş sayfadan kesilmiş sprite'lardır (`luggage/_symbols/<luckyshot|parts|barrel>/sym_01..09.png`); boş ekran dokuları `_slotB/screen_*_empty.png` dosyalarındadır ve yalnızca Unity'de uygulanır.

**Kasa (gişe) \[Uygulandı: Blender\].** Doğu duvarında 4,4 m genişliğinde **kasiyer kafesi**: ahşap ön tezgâh, krem renkli parmaklıklar, tezgâh üstünde fiş yığınları, üstte "CASHIER · CHIPS · PRIZES · NO REFUNDS" tabelası. Arka duvar tam boy ahşap kaplama (yapay zekâ ile üretilmiş görsel `cashier_back_2k.jpg`): ödül rafı (oyuncak ayılar, kupa, küre, fil, yelkenli, zil...), saat, iki otel posteri ve boş "Employee of the Month" panosu. Kasa işlevi (fiş alma/satma, ödül verme) henüz kodlanmadı \[Açık\].

**Bar köşesi \[Uygulandı: Blender; işlev Açık\].** Batı duvarında L biçimli bar: maun ön panolar ve pirinç çıtalar, cilalı maun tezgâh üstü (`bar_top2.jpg`), alt ayak demirleri, arkada aynalı üç raflı arka bar. Rafta **64 şişe**: kullanıcının getirdiği 10 şişelik FBX paketinden 9 form, yarı saydam renkli cam, mantar kapak ve 10 farklı kurgusal etiket (Old Buck bourbon, Sunset Rum, Palm Gin, Arctic Vodka, El Diablo Tequila, Rock Bottom Reserve, Coco Loco, Blue Lagoon, Casino Royale brandy, Island Breeze). Etiketler cam rengine uygun şişelere rastgele dağıtılmıştır (`luggage/lbl_0..9.png`). Barın oyuncu için işlevi (içki, kısa süreli etki) hâlâ \[Öneri\].

**Üretim kuralı \[Karar, güncellendi v0.52\].** Tüm dokular önce Blender'da deneme render'ıyla kontrol edilir. Aktarım **modüler ve betikle** yapılır (kabuk, lobi, koridor, casino, havuz, konuk odası, banyo, temizlik odası, asansör, Hall of Fame kapısı); her modül ayrı FBX, nesne adları sabit tutulur, Unity'de eklenen bileşenler yeniden aktarımda korunur. Aktarımda 4096 px dokular 2048'e indirilir.

### 3.32 Otel Mekânları: Koridor, Havuz, Odalar, Banyolar, Asansör ve Lobi Süsleri (v0.52) \[Karar: görünüm ve yön; işlevler Açık\]

Bu bölümün tamamı Blender'da hazırlandı \[Uygulandı: Blender\]; Unity'ye aktarım ve kodlama sonraki adımdır \[Açık\]. Doku yöntemi: dokuları kullanıcı yapay zekâ ile üretir, Blender'da yerleştirilir.

**Koridor \[Uygulandı: Blender\].** Tavan kirli krem sıva dokulu; her 6 m'de bir tavan paneli (sıcak beyaz, toplam 6) ve altında alan ışığı. Duvarda 6 turistik poster (90'lar tur ofisi tarzı), 101-106 oda plakaları (koyu ahşap, pirinç rakam), yön tabelaları (LOBBY, CASINO, POOL, ROOMS 101-106, HALL OF FAME, WELCOME TO PARADISE). **Hall of Fame kapısı:** çift kanat maun, altın çerçeve, pirinç "HALL OF FAME" plakası, üstünde "CLOSED FOR RENOVATION" kâğıdı ve çapraz sarı-siyah bant; açılmaz (3.23).

**Havuz salonu \[Karar: kapalı yüzme havuzu; Uygulandı: Blender\].** 16 × 16 m; 10 × 6 m dikdörtgen havuz, derinlik 0,9 m (kapı tarafı) → 1,8 m (güney), eğimli taban; solmuş turkuaz mozaik fayans, terakota zemin, beyaz fayans duvar (1,5 m) + teal şerit + dalga çizgisi, sararmış asma tavan. Havuz kenarında derinlik şeridi (0.9 m … DEEP END). 8 eskimiş beyaz plastik şezlong (6'sı dizili, 1 ayakta, 1 devrik), havuz dibinde plaj topu (fizik Unity'de). Avize ve şemsiye yok; merdiven kaldırıldı. Tavanda 9 floresan armatür (gerçek ışıklar Unity'de \[Açık\]).

**Konuk odaları 101-106 \[Uygulandı: Blender\].** Ölçü ve mobilya düzeni 3.30'daki gibi. Yüzeyler: tropikal hibiskus duvar kâğıdı (tekrarı azaltılmış), halı, krem sıvalı tavan; dolap ve TV ünitesi bal rengi çam, komodin lambası (ahşap masa, kumaş abajur, lacivert-altın seramik gövde). Kapı çerçeveleri ceviz. 5 ve 6 kilitli ve akşam sesleri 3.26'daki gibi \[Karar\].

**Banyolar \[Karar: kapalı kalır; içleri döşeli\].** Her odanın dışında, oda duvarının arkasında 2,4 × 2,5 m (3.30'daki 2 × 1,6 m ölçüsü yerine) bir banyo bloğu: duş (gri metalik), klozet ve lavabo (kirli seramik, gri metalik musluk). Kapısı açık krem boyalı ahşap, **oyun boyunca kapalıdır** ve üstünde bantlı "OUT OF ORDER" kâğıdı vardır; içeri girilemez. İçleri sonraki güncellemelerde kullanılabilir \[Açık\]. Boya: nane duvar, koyu gri-mavi zemin, beyaz tavan.

**Temizlik odası \[Uygulandı: Blender; silah kodu Açık\].** Temizlik arabası ve malzemeler kuzeydoğu köşede. Silah doğuş noktaları: `Spawn_Weapon_Mop` ve `Spawn_Weapon_Vacuum` (doğu duvarı); Blender'da boş nesne olarak durur, Unity'de okunur.

**Asansör kabini \[Karar: tasarım; Uygulandı: Blender\].** 90'lar otel asansörü, kapı arkasındaki 6,7 × 6 m odanın içinde 3,0 × 2,7 × 3,0 m'lik kabin: sade dikey ahşap paneller ve ince siyah şeritler (ayna yok), lobi halısı, üç duvarda pirinç tutamak, tavanda ışık paneli (titreyen ışık Unity'de \[Açık\]). İki kanatlı fırçalanmış çelik kapı. **Düğme paneli:** üstte **L (lobi, en üst kat)**, altında **-1 … -5** (mağara katları, 3.22'ye göre mağara başına 5 kat); erişilebilir katların düğmesi **yeşil** yanar, erişilemeyenler **kırmızı**; alarm düğmesi koyu sarı; düğmeler yarı saydam, pirinç çerçeveli yuvada. **Oyun bağlantısı \[Karar, Uygulandı: Prototip 0\]:** Oyun artık bu kabini kullanır (eski düz kabin hotelde kalktı; mağara kabini aynı kaldı). Kabin iç ölçüsü oyunun kabiniyle aynıdır (4 × 5 m, 3 m'lik çift kapı), oyuncular geçişte yerini korur. **Kat düğmeleri:** erişilebilir katın düğmesine bir kez basmak katı seçer (düğme yanıp söner), aynı düğmeye ikinci basış inmeyi başlatır (herkes kabinde olmalı, 3.6); kilitli kata basılırsa 'henüz açık değil' uyarısı çıkar. L ve alarm düğmesinin işlevi yok. Kapılar duvarın içine kayar. Eski kol ve düğme kaldırıldı. Güvenlik odası ve müdür ofisi bu bloğun yanında kapalı kalır.

**Lobi süsleri \[Uygulandı: Blender\].** 6 palmiye (saksı, gövde, yaprak dokulu), asansörün sağında **çerçeveli mantar pano** (3.26 bildirimleri) ve solunda eşboyutlu **çerçeveli kara tahta**, ortadaki sehpa ceviz dokulu, casino barında pirinç çıta.

**Erteleme \[Karar\].** **Güvenlik odası, müdür ofisi, personel odası, WC ve Hall of Fame iç mekânı oyun çıktıktan sonra güncellemeyle gelir.** Bu odalar şimdilik kilitli kapıdır. Dolayısıyla çıkışta otelde bulunacak silahlar paspas ve süpürgedir; **beyzbol sopası (güvenlik) ve kürek (personel) için yeni yer gerekir** \[Açık\].

**Mağara asansörü \[Karar, Uygulandı: Prototip 0\].** Mağaradaki kabin de aynı modeldir ve artık ilk odanın (F1_Start) ortasında durmaz: kuzey duvarındaki bir nişe gömülüdür, kapıları oda tarafına, güneye açılır; kabinin önünde koyu çelik bir duvar plakası ve sarı çerçeve vardır. Kabin merkezi (0, 0, 11,5). Mağarada tek çalışan düğme **L**'dir ('asansörü tut/bırak'); kat düğmeleri yalnızca bulunulan katı gösterir, panel 'UP ONLY' yazar.

**Resepsiyon ve pano \[Karar, Uygulandı\].** Resepsiyon masasında yalnızca ücretsiz kredi ve kira ödeme kalır; mum/kristal satışı, minibar ve spa şişeleri kaldırıldı. Canlı gün ve fiyat yazısı asansörün solundaki kara tahtada gösterilir. Yatak etkileşimi için görünmez, yürümeyi engellemeyen bir alan kullanılır.

**Aktarım yöntemi \[Karar\].** Otel tek seferde ama **modüler** aktarılır: kabuk, lobi, koridor, casino, havuz, konuk odası (tek model, 6 örnek), banyo, temizlik odası, asansör, Hall of Fame kapısı. Tek betik Blender'dan FBX'leri (nesne adları sabit) ve 2048 px dokuları dışa aktarır, Unity'de prefab ve malzemeleri kurar; Blender'daki değişiklik aynı betikle yalnızca ilgili modülü günceller. Etkilenen kod: `Hotel.cs`, `Prototype0SceneBuilder`, asansör kabini ve düğme paneli, oda sayısı 4 → 6.

### 3.33 Ateşli Silahlar (v0.54) \[Karar: kurallar, 30 Ekim 2026; Uygulandı: ateş sistemi\]

- **Kaynak \[Karar\]:** silahlar ve mermiler yalnız slot makinelerinden çıkar (3.31): Lucky Shot **Revolver** ya da mermisi, Double Barrel **Sawn-off** ya da kartuşu verir. Başka kaynak yok.
- **Şarjör \[Karar\]:** Revolver **6**, Sawn-off **2** mermi alır. Silah dolu gelir. Zaten o silahı taşıyan biri silah ödülü kazanırsa bir şarjör yedek mermi alır. Mermi ödülü yedeğe **+6** (revolver) ya da **+2** (kartuş) ekler; taşıma sınırı 24 ve 8. Yedek mermi hotbar'da yer kaplamayan ayrı bir sayaçtır; silahsız oyuncu da mermi alabilir.
- **Ateş \[Uygulandı\]:** sol tık. Revolver 0,38 sn, Sawn-off 0,6 sn aralıkla. Atışı **host** karara bağlar (soğuma, mermi, isabet, hasar). Mermi duvardan geçmez. Şarjör boşalınca yedekten **kendiliğinden dolar** (Revolver 2,2 sn, Sawn-off 1,4 sn); dolum sırasında ateş edilmez, silahı değiştirmek dolumu keser. Yedek de yoksa boş tık sesi duyulur.
- **Hasar \[Karar\]:** canavara revolver 3 can puanı, Sawn-off 8 saçma × 1 (yakından hepsi isabet eder, uzakta dağılır); eski canavarlar (örümcek, Bellboy, yengeç) sersemler. **Dost ateşi açık ve tam hasar:** oyuncuya revolver 30, saçma başına 9. Kurşunla vurulan oyuncu **bayılır, kalıcı ölmez**; Pill Bottle ile kaldırılır (3.8).
- **Gürültü \[Karar\]:** her atış çok gürültülüdür (Revolver 34 m, Sawn-off 46 m) ve yakındaki canavarları sesin geldiği yere çeker (3.15). Silahlar güçlü ama bedeli var.
- **Ölüm \[Uygulandı\]:** silah, içindeki mermilerle birlikte kayıp çantaya girer; yedek mermi oyuncuda kalır.
- **Görsel ve ses \[Uygulandı\]:** namlu alevi (alev, ışık, kıvılcım, duman), atış sesi (herkes duyar), kamera ve silah geri tepmesi, ekranda "mermi / şarjör, yedek" sayacı, dolum ve boş tık sesleri.
- **Ayarlar:** hasar, soğuma, dolum süresi, saçılma, menzil, gürültü, geri tepme, ses ve taşıma sınırı `GameBalanceProfile` "Guns" bölümünde (F1 > Balance).
- **Eksik \[Açık\]:** mermi izi ve çarpma efekti, başka oyuncuların silahı tutuş ve nişan duruşu (kol kalkmıyor), dinamit (Satchel) atma, silah ve mermi için başka kaynak.

## 4. Dünya ve İlerleme

- **Ada:** Otel (lobi, resepsiyon, casino, odalar, Hall of Fame salonu; minibar ve spa tezgâhı şimdilik çıkarıldı, 3.31) ve iskele; altında mağaralar.
- Tam oyunda **5 mağara, her mağarada 5 kat** (toplam 25 kat); lansmanda yalnız 1. mağara; 2-5. mağaralar güncellemeyle \[Karar, v0.55\].
- Yeni kat, asansör uzatma çubuğu dolunca **ertesi gün** açılır (3.16) \[Karar\].
- Yeni mağara, önceki mağaranın **5. katı tamamlanınca** açılır; arada ada molası ve ara sahneler vardır (3.22) \[Karar\].
- Katların kaynakları sınırlıdır; bir süre sonra daha derine inmek gerekir \[Karar\]. Kaynak yenilenmesi \[Açık\] (3.7).
- **Kalıcı olanlar:** para, borç, rütbe, kampanya kaydı; karakter (oyuncu isterse). **Mağarayla sıfırlananlar:** çubuk, kat ilerlemesi \[Karar\].
- Kampanya süresi (3.22): lansman ≈ 20 gün ≈ 6-7 saat; tam oyun ≈ 33 gün ≈ 10-11 saat \[Tahmin\].

---

## 5. Mağaralar \[Karar: 5 mağara ve sıra; içerik Öneri\]

Her mağara: tema ve palet (8.4), tehlike seti, canavar havuzu, gemi bölümü, hikâye ipuçları. Veriler `CaveSeriesProfile` varlığında tutulur.

| # | Mağara | Görünüm | Ana tehlikeler | Canavarlar (6) | Gemi bölümü | Hikâye rolü |
| --- | --- | --- | --- | --- | --- | --- |
| 1 | **Lagoon Caves** | Süslü ışıklar, "Scenic Cave Tour" tabelaları, turkuaz su | Karanlık, kaygan kayalar, basit su | Örümcek, Welcome Crab | Gövde yaması | Öğretici; tatil yalanı sağlam, ilk küçük ipuçları |
| 2 | **Crystal Grotto** | Parlayan kristaller, yankı | Yankı (gürültü büyür), kırılgan kristal köprüler, gaz cepleri | Örümcek, kristal böceği, ilk gardiyan | Güç bobini | Işık ve ses oyunu; eski misafirlerin eşyaları |
| 3 | **Flooded Galleries** | Su altı geçitleri, çökmeler, sis | Su baskını, çökme, dar geçit | Listener, gardiyan | Seyrüsefer | **Reveal:** gemi teknolojisi açıkça görülür |
| 4 | **Research Annex** | Buck'ın gemi enkazının çevresine kurduğu terk edilmiş laboratuvar | Arızalı sistemler, kilitli bölmeler, sızıntı | Değişmiş eski misafirler, Buck'ın başarısız deneyleri | İletişim kulesi | Önceki grupların akıbeti |
| 5 | **The Below** | Geminin çekirdeğinin gömülü olduğu en derin alan | Enerji dalgaları, mantıksız mimari, halüsinasyonun gerçekle karışması | Çekirdek mutasyonları | Çekirdek | Final ve gerçek sonlar |

- Her mağara belirli bir ekipmanı anlamlı kılabilir (Crystal Grotto için ses sönümleyici, Flooded Galleries için şnorkel/pompa, Research Annex için filtre maskesi) \[Öneri\].
- 1. mağara kısa ve öğretici, sonrakiler uzun ve sert olabilir; kat sayısı veriyle değiştirilebilir \[Öneri\].

---

## 6. Canavarlar \[Karar: kaynak geminin yan etkisi; tür listesi Öneri\]

Canavarlar adanın canlılarının gemiden sızan enerji ve biyolojik atıkla değişmiş hâlleridir; gemiye yaklaştıkça güçlenirler. Komik değildirler; mizah anonslardan ve durumdan sızar. Her birinin okunabilir bir zayıflığı vardır (3.20).

| Tür | Mağara | Davranış | Zayıflık |
| --- | --- | --- | --- |
| **Örümcek** | 1-3 | Yönetmenle doğar, gürültüye gelir, ısırır; sürü halinde \[Uygulandı\] | Işıktan kaçar; kazmayla 6 vuruşta ölür, 60 sn sonra yeniden doğar |
| **Welcome Crab** | 1-2 | Yalnız dizboyu suda yaşar; suda yürüyen oyuncuya yürür ve ayağına çimdik atar (eşya çalmaz); gürültüye duyarsız \[Uygulandı: Kat 3, v0.40\] | Işıktan (Glow Stick) kaçar; yürüyen oyuncu ondan hızlıdır, sudan çıkmak kovalamayı bitirir |
| **Kristal böceği** | 2 | Kristal kümelerine gizlenir, aceleci kırmada fırlar | Ritimli kırma onu uyandırmaz |
| **Gardiyan** | 2-5 | Büyük parçaları ve yumurtaları korur, alanını terk etmez | Alanı dışına çekilir; öldürülemez |
| **Listener** | 3-4 | Kördür, sese göre avlanır | Sessizlik, taşla yönlendirme |
| **Değişmiş eski misafirler** | 4-5 | Tatil kıyafetli, solmuş figürler; ışığa ve sese gelir | Glow Stick ve kaçış |
| **Çekirdek mutasyonları** | 5 | En güçlü tehdit; halüsinasyonla karışır | Gizlenme |

Canavarların ayrıntılı tasarımı her mağaranın üretiminde yapılır.

### 6.1 Personel ve Misafir Kadrosu (v0.46) \[Karar: kadro ve Bellboy/Animatör; sayılar Öneri\]

**İlke:** Her canavar tek bir numaraya, okunabilir bir uyarıya ve okunabilir bir zayıflığa sahiptir; basit durum makinesi. İnsansı olanlar (Bellboy, Animatör, Değişmiş misafirler) tek iskelet/animasyon rigini paylaşır. Kristal böceği ve Welcome Crab kadrodan çıkarılmıştır \[Karar\]; yengeç kodu (CrabAI) prototipte durur, silinmesi ayrı karar \[Açık\].

| Tür | Kat | Özet |
| --- | --- | --- |
| **Örümcek** | 1+ | Mutasyon; gürültüye gelir, ışıktan kaçar \[Uygulandı\] |
| **Bellboy** | 1 | Gruptan kopanı hedefler; zil çalar (aşağıda) \[Karar\] |
| **Animatör** | 2+ | Mini oyunlar oynatır (aşağıda) \[Karar\] |
| **Groundskeeper (Gardiyan)** | 2-5 | Bölgesel, öldürülemez mağara bekçisi \[Öneri\] |
| **Owner (Sahibi)** | 3+ | Lanetli kayıp eşyayı musallat eder: izlenirse donar, eşyayı taşıyanı takip eder; sat = para ama halüsinasyon laneti, geri ver = hikâye ödülü \[Öneri\] |
| **Housekeeping** | ertelendi | Islak zemin / kayma mekaniği \[Açık\] |

**Bellboy \[Karar\].** Gruptan uzaklaşan oyuncuyu hedefler. Yaklaşırken zil ("ding") çalar; zil takım arkadaşlarının duyduğu uyarıdır. Hedef 8 saniye içinde gruba dönmezse Bellboy onu sürükleyip götürür ve oyuncunun kurtarılması gerekir. Tek kişide "takım arkadaşı" yerine Glow Stick ışığının yakınlığı kullanılır. Zayıflık: gruba/ışığa dönmek; kazma ile sersemler.

**Animatör \[Karar\].** Otelin neşeli eğlence ekibinden mutasyona uğramış çalışan; güler yüzlü ama yanlış. Oyuncuları bir odaya çeker ve mini oyun oynatır; yanlış yapan kovalamacayı başlatır, doğru yapan ödül kazanır.
- **Deve–Cüce:** "Deve!" = ayakta dur, "Cüce!" = çömel. Giderek hızlanır, yanıltmaca ("Deveee... cüce!") yapar. Geç ya da yanlış yapan işaretlenir.
- **Kırmızı Işık–Yeşil Işık:** Animatör arkası dönükken yürünür/koşulur, dönünce durulur; hareket edeni fark eder. Arkası dönükken söylediği şarkının ritmi yavaşlar/hızlanır.
- **Heykel (Dondur):** müzik kesilince tam durulur (fare hareketi dahil) \[Öneri, ileride\].
- **Uyarı:** oyun öncesi zil/jingle, "Oyun zamanı!" anonsu ve oda ışığının renk değiştirmesi. Oyuncu ne olduğunu bilir.
- **Ceza:** yanlış yapan için kısa, yavaş ama öldürücü kovalamaca ya da ağır hasar (ölüm değil); her zaman bir çıkış yolu. Takım arkadaşı ses/taşla dikkatini çekerek saldırıyı yönlendirebilir.
- **Ödül:** 3 tur doğru = kayıp eşya/para.
- **Zayıflık:** ışık tutmak oyunu bozar ve onu afallatır; Air Horn turu sıfırlar; kazmayla 6+ vuruşta geri çekilir ama ölmez, birkaç dakika sonra döner.
- **Tek kişide** aynı çalışır, ceza daha hafif.
- **Mantar halüsinasyonu:** halüsinasyondaki oyuncu komutu yanlış duyar ("deve"/"cüce" karışır); takım arkadaşları fısıldayarak yardım eder (proximity voice komedisi).
- **Uygulama sırası:** önce Deve–Cüce, sonra Kırmızı Işık–Yeşil Işık. Çömelme durumu kontrolü ve sunucu zamanlayıcısı yeter.
- Ceza biçimi (kovalamaca mı sürüklenme mi) denemeyle netleşir \[Açık\].

---

## 7. Karakterler

- Oyunda farklı karakterler vardır; her birinin arka plan hikâyesi ve bu hikâyeden doğan oynanış özellikleri vardır \[Karar\].
- Hepsi **sıradan insanlardır:** gizemli tur şirketinin çekilişinden ücretsiz tatil kazanıp adaya gelmişlerdir. Çekilişe neden katıldıkları ve neden tatile ihtiyaç duydukları hem hikâyelerini hem özelliklerini belirler \[Öneri\].
- Co-op'ta **aynı karakter iki kez seçilemez** \[Karar\].
- Her mağara başında oyuncu **aynı karakterle devam edebilir ya da değiştirebilir** \[Karar, 3.22\]. Bırakılan karakterler sonraki mağaralarda iz bırakabilir (not, eşya, anons) \[Öneri\].
- Karakter sayısı prototip sonrası netleşir \[Açık\]; başlangıç için 4-5 karakter yeterlidir. Her güçlü özelliğin bir zayıflığı olur; "en iyi karakter" olmamalı \[Öneri\].

**Karakter taslakları (değişebilir)**

| Karakter | Tatile nasıl geldi? | Güçlü yanlar | Zayıflıklar |
| --- | --- | --- | --- |
| **Tamirci usta** | Yıllardır tatil yapmamış, atölyesi zor durumda; kuponu bir müşteri hediye etti. | Yüksek can, çok taşır, büyük parçayı kısa süre tek başına taşıyabilir, ekipman onarımı ucuz | Yavaş, 18:00'de asansöre yetişmekte zorlanır |
| **Hırsız** | Kuponu bir başkasının cebinden çaldı. | Hızlı, sessiz (az gürültü), tehlikeyi erken sezer | Düşük can |
| **Emekli asker** | Ailesi "artık dinlen" dedi, kuponu ona aldılar. | Savunmada güçlü (kazma vuruşu daha uzun sersemletir), sakin | Gürültü ve patlama sesleri onu sarsar (Air Horn kullanınca kısa yavaşlama) |
| **Hemşire** | Uzun vardiyalardan tükenmiş, kuponu iş yerindeki çekilişten kazandı. | Hızlı canlandırma, mantar ve yiyecekten fazla fayda | Enerjisi hızlı düşer, savunmada zayıf |
| **Gezi yazarı** | Tatil broşürü yazarı; vaatlerin "fazla iyi" olduğunu ilk gün sezdi. | Yönünü kaybetmez, nadir numune ve kısayol sezgisi, reveal ipuçlarını fark eder | Zayıf bünye, az taşır |

**Yedek fikirler:** aşçı (yiyecekten fazla enerji alır, mantar halüsinasyonuna dirençli), borçlu esnaf (pazarlıkta ve borçta avantaj), eski sporcu (hızlı ve dayanıklı, enerji ihtiyacı yüksek).

**Tasarım notları \[Öneri\]**

- Hemşirenin hızlı canlandırması, 5 saniyelik canlandırma kuralını (3.8) takım rolüne dönüştürür.
- Buck karaktere özel hitaplar kullanabilir ("Dear Nurse, an extra shift has been complimentarily added to your package!").

---

## 8. Hikâye

**Çekirdek fikir \[Karar\]:** Oyuncular gizemli bir tur şirketinden **ücretsiz ada tatili** kazanır. Adadaki otelde "yeni bir deneyim" adı altında mağaralarda çalıştırılırlar. Tur şirketinin patronu Mr. Buck Vale, insan kılığına girmiş, gemisi adaya düşmüş bir uzaylıdır; misafirleri hem gemisini onarmak için köle iş gücü olarak kullanır hem de insan davranışını incelediği deneyin denekleri olarak gözlemler (ayrıntı 3.22 ve 8.5).

**Hikâye ve mekanik bağlantısı \[Karar: yön; ayrıntılar Öneri\]**

- **Kira = konaklama bedeli.** Kira artışı "season adjustment", borç "Flexible Payment Plan" gibi sunulur. Paketin küçük harfli koşulları borç ve kira sisteminin hikâyedeki açıklamasıdır.
- **Buck oyun içinde görünmez \[Karar\]:** Sesi hoparlörden duyulur (neşeli, pazarlamacı, şakaların altında tehditkâr). Bildirimler, faturalar ve duyurular anlatı aracıdır.
- **Buck yalnızca bölümler arası ara sahnelerde görünür \[Karar, v0.14\]:** Oyuncu karakterlerinin bulunmadığı bu sahnelerde Buck makineyi tamir eder ve test sonuçlarını inceler. Ne kadar gösterileceği \[Açık\]; öneri: reveal'a kadar yüzü gösterilmez (arkadan, eller, siluet; insan kılığında küçük tuhaflıklar), reveal sonrası gerçek görünüşü kısmen.
- **Toplananlar gemiye gider:** Numuneler ve parçalar "resort renovation" ve "elevator expansion" diye sunulur; gerçekte geminin bölümlerini onarır.
- **Canavarlar geminin yan etkisi:** Değişmiş canlılar ve değişmiş eski misafirler "bu daha önce de oldu" hissini verir.
- **Karakterler sıradan insanlardır;** çekilişe katılma nedenleri arka planlarını besler.

**Sonlar \[Karar: kavram\]:** Gemiyle kaçış, gemiyi Buck'a verip tekneyle ayrılış, 5 mağara sonrası gerçek sonlar; kötü/yarım son olarak borç içinde adada kalmak \[Öneri\]. Ayrıntı 3.22.

**Opsiyonel bükülme \[Açık\]:** Eve dönenler son sahnede yeni bir "free vacation" çekilişi görür; döngü sorusu açık kalır.

**Anlatı araçları \[Öneri\]:** Mağaralarda bulunan notlar ve önceki grupların izleri, Buck'ın eski ve daha acemi anons kayıtları, gün sonu olayları, hoparlör duyuruları, bölüm arası Buck sahneleri. Hikâye anlatılmaz, bulduklarıyla çözdürülür.

### 8.1 Mekân: Tekne, İskele ve Otel \[Karar\]

- **Açılış sahnesi tekne:** Oyuncular teknede toplanır (ilk lobi). Hepsi hazır olunca tekne adaya yanaşır ve oyuncular otel lobisine girer.
- **Tekne her mağaranın sonunda geri gelir:** 5. kat bitince oyuncular tekneyle adadan ayrılır, sonraki mağara için tekneyle geri döner (3.22) \[Karar, v0.14\]. Tekne sahneleri kısa ve atlanabilir.
- **Otel lobisi gün merkezidir:**
  - **Resepsiyon = mağaza** (ekipman, Safety Amenities, lamba pili; borç ve kurtarma ücreti işlemleri) \[Öneri\].
  - **Minibar = yiyecek satışı.**
  - **Spa tezgâhı = wellness takviyeleri** (3.14).
  - **Oda = gün sonu dinlenme** (kira ekranı, Subject Report, ertesi güne hazırlık).
  - **Asansör girişi** ("Cave Tour Experience" tabelası); sabah buradan inilir.
  - **Peak Amusement Wing** (Hall of Fame salonu, 3.23) \[Öneri\].
- **Tatil bilekliği \[Öneri\]:** Herkes çıkarılamayan "all-inclusive" bileklik takar; para ve borç durumu bileklikte görünür. Reveal'da bilekliğin bir izleme cihazı olduğu anlaşılır.

### 8.2 Kira, Yenilikler ve Patron Üslubu \[Karar\]

- **Ada tatili çerçevesi:** Kölelik oyunculara "new experience, new activity" olarak sunulur; şirket hiçbir zaman "slavery", "prison" ya da "death" demez.
- **Kira = konaklama bedeli.** Kira, sipariş listesinin değeridir (3.5). Her 3 günde bir duyurulan işe yaramaz "yenilikler" faturaya kalem olarak eklenir ve listeyi biraz büyütür (örnekler 8.3).
- **Patron sesi:** Portal 2'deki Cave Johnson'dan yalnızca ilham alınır; birebir replik, ses ya da karakter kopyası yoktur. Üslup: karizmatik, esprili, kurumsal, nazik ama şakaların altında tehditkâr.
- **Üslup ilkeleri \[Öneri\]:** Maske zamanla düşer (ilk günler nazik, kira arttıkça tehdit belirginleşir). Karaktere özel hitaplar kullanılır. Euphemism sözlüğü (oyun içi İngilizce):

| Gerçek | Buck'ın dili |
| --- | --- |
| Mağarada zorla çalışma | "Cave Tour Experience" |
| Ölüm | "early check-out" |
| Borç | "Flexible Payment Plan" |
| Değişmiş eski misafirler | "our long-term guests" |
| Gemi onarımı | "resort renovation" / "elevator expansion project" |
| Deney | "guest satisfaction research" |

- **Kira ekranı \[Öneri\]:** Kalem kalem otel faturası gibi; her 3 günde bir yeni kalem eklenir.
- **Yeniliklerin sahnede izi \[Öneri\]:** Anonsta duyulan yenilikler lobide görünür (boş havuz, çalışmayan duş, asansör müziği, memnuniyet anketi kutusu).
- **Ses üretimi \[Açık\]:** Ticari projede Buck için ses oyuncusu ya da lisanslı ses çözümü gerekir.

### 8.3 Patron: Buck Vale ve Anons Havuzu \[Karar\]

- **Ad:** Mr. Buck Vale, tur şirketinin patronu ve otelin sahibi. "Buck" hem klişe bir Amerikan müdür ismidir hem de "dolar" anlamına gelir; "The buck stops here" kalıbı nadir ve doğru anlarda kullanılır \[Öneri\].
- **İmza cümlesi:** *"Enjoy your stay. Indefinitely."* Her anonsun sonunda tekrar eder; bazen ilk kelime duruma göre değişir ("Enjoy your rest. Indefinitely.") \[Öneri\]. Reveal sonrası cümlenin anlamı değişir: gemi onarılana kadar.
- **Dil:** Tüm oyun metinleri İngilizce yazılır \[Karar\].
- **Üslup kuralları \[Öneri\]:**
  - Hiçbir anons açık tehdit içermez; tehdit ancak ikinci okumada fark edilir.
  - Maske zamanla düşer; reveal öncesi uzaylılığına dair küçük dil kaymaları olur ("your species... your staff").
  - "Buck" şakası aşırı kullanılmaz.

**Anons havuzu (taslak, İngilizce) \[Öneri\]**

| Durum | Örnek anonslar |
| --- | --- |
| **Tekne: varış** | "Good morning, valued guests! This is Buck Vale, your host. Please keep your hands inside the vessel and your expectations firmly at ground level. Enjoy your stay. Indefinitely." / "Welcome aboard! Your luggage has been taken to a safe place. You won't be needing it. Enjoy your stay. Indefinitely." |
| **Otel lobisi: ilk giriş** | "Welcome to paradise! Please accept your complimentary wristband. It's all-inclusive, and it does not come off. Enjoy your stay. Indefinitely." / "Tomorrow, our world-class caves will be yours to explore. No experience necessary, no refunds available. Enjoy your stay. Indefinitely." |
| **Kira artışı (3 günde bir)** | "Our new heated showers are fully operational! Water temperature may vary. This improvement will be reflected in your accommodation fee as a minor adjustment. Enjoy your stay. Indefinitely." / "We've installed a pool! It's currently empty, but the potential for happiness is enormous. That potential is billed daily. Enjoy your stay. Indefinitely." / "Thanks to your feedback, we've added soothing elevator music. You didn't give any feedback, and that's why it's soothing. Enjoy your stay. Indefinitely." |
| **Sabah, asansöre biniş** | "Rise and shine! The caves are open and the day is yours. Not literally, but we appreciate your enthusiasm. Enjoy your stay. Indefinitely." / "Today's forecast: sunshine up top, opportunity below. Please dress for opportunity. Enjoy your stay. Indefinitely." |
| **Alarmlar (16:00, 16:30, 17:00, 17:30) \[Uygulandı\]** | "Dinner approaches, dear guests. Late arrivals may find the buffet closed, and the staff... hungry. Enjoy your stay. Indefinitely." / "Half past four! The buffet is filling up. So is the cave. Enjoy your stay. Indefinitely." / "Five o'clock. Management reminds you that punctuality is a form of loyalty. Enjoy your stay. Indefinitely." / "A friendly reminder: the elevator departs at six sharp. Guests who prefer to stay on the premises should know we love having them. Enjoy your stay. Indefinitely." |
| **18:00: asansör / "bekle" oyu** | "The elevator is now departing. Departures are final, as are arrivals. Enjoy your stay. Indefinitely." / "I see the vote was not unanimous. Democracy is wonderful. The creatures downstairs are very democratic too. Enjoy your stay. Indefinitely." |
| **Ölüm (early check-out)** | "A guest has checked out early. We're sorry to see them go, and their personal belongings have been transferred to our Lost and Found. Enjoy your stay. Indefinitely." / "Tragedy strikes the best resorts. Fortunately, we can offer the rest of you a 0% discount on grief. Enjoy your stay. Indefinitely." |
| **Yeni kat açılması** | "Congratulations! You've been upgraded to a deeper, richer, more expensive experience. Enjoy your stay. Indefinitely." |
| **Mağara sonu / tekne kalkışı** | "Your tour package has concluded! The boat is waiting, your balance is not. We look forward to welcoming you back. We always do. Enjoy your stay. Indefinitely." |
| **Borç** | "I see you're short on funds. Not to worry, our Flexible Payment Plan has no end date. Enjoy your stay. Indefinitely." |
| **Kira itirazı (nadir)** | "Your comfort is my responsibility. The buck stops here. Billing, however, is handled separately. Enjoy your stay. Indefinitely." |
| **Reveal sonrası** | "Yes, the renovation is a spacecraft. No, this does not change your accommodation fee. Enjoy your stay. Indefinitely." |

Not: Anons sayısı, gün aralığına göre ton seviyelendirmesi ve ses kaydı kararları dikey dilimde netleşir.

### 8.4 Ton ve Görsel Kimlik \[Karar\]

**Tür ve ton \[Karar\]:** Kara komedi ve hiciv yüklü co-op hayatta kalma korku oyunu. Referans çizgisi Portal 2'deki Cave Johnson ve Aperture Science'tır (yalnızca ilham): şirketin parlak vaatleri ile derinliklerdeki karanlık arasındaki çelişki oyunun motorudur.

**Hiciv ve korku dağılımı \[Karar: lobi; Öneri: mağara\]**

- **Tekne ve otel lobisi hiciv yüklüdür:** Kurumsal dil, euphemism'ler, kalem kalem fatura, tabelalar ve Buck'ın anonsları burada yoğunlaşır.
- **Mağarada sahte dünyanın arkası kademeli görülür:** 1. mağara (Lagoon Caves) hâlâ renkli, komik ve gerilimlidir; sonraki mağaralarda korku ciddileşir. Canavarların kendisi komik değildir; mizah anonslar, tabelalar ve fizik komedisiyle sızar.
- **Korku görsel karanlıktan değil kontrasttan gelir:** Işığın kesilmesi, sesin kesilmesi ve tanıdık şeylerin yanlış görünmesi korkutur (sevimli ama tehlikeli).

**Görsel dil: PEAK ve RV There Yet? çizgisi \[Karar: referans; ayrıntılar Öneri\]**

> Gerçek ekran görüntülerinden bir **referans panosu** toplanacak \[Açık\].

| Öğe | Yön \[Öneri\] |
| --- | --- |
| **Şekil dili** | Sade, kalın ve yuvarlatılmış hacimler; düşük poligon; siluet ilk bakışta okunur |
| **Karakterler** | Abartılı oranlar, basit ve ifadeli yüzler, tatil kıyafetleri; yumuşak/yaylanan animasyon |
| **Fizik komedisi** | Eşyalar, parçalar ve karakterler fiziğe tepki verir; kazalar mizah kaynağıdır |
| **Renk** | Doygun ve sıcak; her mağara kendi paletine sahip |
| **Işık** | Yumuşak, renkli; lamba konisi, parlayan mantar ve kristaller; siyah kuyu yerine mor/mavi derinlik |
| **Doku ve gölgeleme** | \[Karar, v0.44\] Mağara yüzeyleri ve kaya dekoru: el boyaması dikişsiz dokular + normal map, tek triplanar shader (9.1). Diğer nesneler: sade renk/vertex color. Basit stilize aydınlatma, sis |

**İki görsel dünya \[Öneri\]**

| | Broşür dünyası (tekne, lobi) | Gerçek dünya (mağaralar) |
| --- | --- | --- |
| **Renk ve ışık** | Parlak, doygun, plastik; pastel turkuaz, sarı, mercan | Mağaradan mağaraya solan palet, derinlerde tek renk ve yabancı (gemi) ışığı |
| **Estetik** | 60'lar-70'ler tatil afişi, plastik çiçekler, güneşli panolar | Aynı şekil dili ama lekeli, paslı; derinde yabancı teknoloji |
| **Ses** | Neşeli lift müziği, tatil jingle'ları | Müzik yok; ortam sesi, uzak yankılar, damlayan su, derinde uğultu |
| **Hissi** | Fazla temiz, fazla parlak | Terk edilmiş, tehlikeli, yabancı |

Asıl etki iki dünya birbirine karıştığında doğar: mağaranın içinde solmuş bir "Welcome!" tabelası, paslı duvarda gülümseyen bir maskot, tatil gömleği giymiş değişmiş misafirler.

**Broşür dünyası mağara mağara çözülür \[Öneri\]**

| Mağara | Palet ve broşür dünyasının durumu |
| --- | --- |
| **1. Lagoon Caves** | Turkuaz, mercan, sıcak sarı; sahte turistik spotlar; "Scenic Cave Tour" tabelaları düzgün |
| **2. Crystal Grotto** | Mor, camgöbeği; tabelalar solmaya başlar, eski misafirlerin eşyaları görünür |
| **3. Flooded Galleries** | Koyu mavi-yeşil, ıslak parlaklık, sis; broşür estetiği çökmüş, ilk açık gemi parçaları |
| **4. Research Annex** | Soğuk beyaz-yeşil floresan, solmuş turuncu uyarılar; Buck'ın laboratuvarı |
| **5. The Below** | Neredeyse tek renk, gemi çekirdeğinin yabancı ışığı; broşür paleti tamamen kaybolur, logo yine de görünür |

**Maskot \[Öneri\]:** Şirketin gülümseyen bir maskotu (örneğin güneş gözlüklü bir güneş ya da hindistancevizi). Lobide sevimlidir, mağarada yıpranmış hâlde çıkar ve oyuncuyu izler. Reveal sonrası maskotun yüzünün Buck'ın gerçek yüzüne benzediği fark edilebilir.

**Ses ve geçiş \[Öneri\]**

- Asansör kapısı kapanınca lobinin neşeli müziği kesilir ve mağara sessizlikle karşılar; yukarı çıkarken müzik geri gelir.
- Lobi bilerek fazla temiz ve parlak tutulur; yorgun bir günün ardından lobiye dönüş kontrastın kendisini komik ve tedirgin edici yapar.

**Buck'ın mağaradaki anonsları \[Karar\]**

- Buck mağarada da duyulur, ama lobiye kıyasla çok daha az.
- Anonslar olaylara bağlanır: 16:00-17:30 alarmları \[Uygulandı\], 18:00 asansör çağrısı, ölüm, yeni katın açılması. Rastgele anons günde en fazla bir iki \[Öneri\].
- Ses kalitesi derine indikçe düşer \[Öneri\]: ilk mağarada net, sonra cızırtılı ve kesik; en derinde yarım kalan anonslar ya da gemiden gelen yabancı sesler.
- Mağaradaki anonsların tonu kısa ve soğuktur. Mizah anonsun yerinden doğar (canavar saldırısı sırasında kibar bir "Please remain calm").

**Görsel üretim ilkesi \[Öneri\]:** Stilize low poly Blender ile tek kişilik ekip için en uygun yöntemdir: modüler mağara parçaları, vertex color ve küçük bir palet dokusu, URP'de basit stilize gölgeleme (Shader Graph), sis ve 1-2 gerçek zamanlı ışık. İlk aylarda gri kutularla çalışılır; görsel kimlik mekanik eğlenceli olduktan sonra uygulanır.

### 8.5 Gerçek: Uzaylı Buck, Gemi ve Deney; Reveal \[Karar: gerçek ve reveal 3. mağarada; ipuçları Öneri\]

**Gerçek \[Karar\]:** Buck, insan kılığındaki bir uzaylı araştırmacıdır. Gemisi adaya düşmüş ve parçaları mağaraların derinliklerine dağılmıştır \[parçaların dağılması Öneri\]. "Ücretsiz tatil" çekilişi, gemiyi onaracak iş gücünü toplamanın yoludur. Misafirler aynı zamanda deneklerdir: Buck insan davranışını (borç altında karar verme, işbirliği, ihanet, korku, mizah) inceler. Oyuncuları öldürmek istemez.

**Reveal öncesi ipuçları (1-2. mağara) \[Öneri\]**

- Takviye etiketlerinin ince yazısında "Cohort", "Subject ID", "Trial Phase".
- Mağarada zaten kurulu sensörler; bilekliğin yanıp sönmesi.
- Buck'ın ağzından kaçanlar ("our data, I mean, your satisfaction"; "your species, I mean, your staff").
- Mekanik parçaların bazılarının tanımlanamayan, tuhaf bir alaşımdan olması.
- Bölüm arası Buck sahnelerindeki gittikçe tuhaflaşan makine.
- Geri dönmeyen eski misafirler.
- Dikkatli oyuncular reveal'dan önce şüphelenebilir.

**Reveal anı (3. mağara) \[Öneri\]:** Flooded Galleries'in bir katında su çekildiğinde geminin seyrüsefer bölümü açıkça görülür; oyuncuların haftalardır teslim ettiği parçalar oraya takılmıştır. Buck aynı gün gayet sakin bir anons yapar (8.3). Önceki ipuçları geriye dönük anlam kazanır.

**Reveal sonrası:** Aynı raporlar ve anketler ürkütücüleşir; Buck hâlâ nazik ama açıkça "veri" konuşur. Takviyeler "Experimental Series" olur; Buck's Market etiketleri gemideki gerçek kullanımla değişir (3.11). Oyuncuların gemiye karşı tavrı sonları belirler (3.22).

**Dikkat:** Deney ve komik patron figürü Portal'daki Aperture/Cave Johnson'a yaklaşmamalı. Test odası bulmacası, yapay zekâ ve portal yok; çerçeve her zaman "turizm ve konaklama" (aktivite, wellness programı, memnuniyet anketi) kalır. Uzaylı çizgisi de klişe "kötü uzaylı istilası" olmamalı: Buck bürokratik, kibar ve kendi açısından makul, mahsur kalmış bir araştırmacıdır.

---

## 9. Görsel ve Ses

- **PEAK ve RV There Yet? çizgisinde stilize low poly;** korku ışık, ses ve mağaralar arası palet çözülmesinden gelir \[Karar: referans; ayrıntılar Öneri\] (8.4).
- Mağara yüzeyi ve dekor sanatı v0.44'ten itibaren 9.1'deki hatla yapılır; diğer nesneler (karakter, otel, eşyalar) gri kutu/yer tutucu ile sürer, sanat mekanik eğlenceli olduktan sonra yapılır \[Karar\].
- Ses: prototipte prosedürel tonlar (vuruş, alarm) \[Uygulandı\]. Mağara dip sesi katmanları gerçek ses dosyalarıyla kuruldu (3.27). Alarmlar, asansör sesleri, kazma vuruşları ve canavar sesleri gerilimin ana taşıyıcılarıdır.
- Buck'ın sesi için ses oyuncusu ya da lisanslı çözüm gerekir \[Açık\].
- Hazır varlık kullanılırsa ticari lisansları kaydedilir.
- **Ses çok oyunculuda \[Karar: ilke\]:** Bir ses yalnızca yerel oyuncuda çalmaz; herkesin gördüğü bir olaydan (kazma vuruşu, taş atma, canavar, kapı, asansör) tetiklenir ki herkes aynı şeyi duysun. Ses çağrıları sonradan tek satırla eklenebilir; şimdiden ayrı bir altyapı gerekmez. Müzik ve ortam sesi oyun mantığından ayrı eklenir ve Yönetmen durumuna bağlanabilir (3.15).
- **Yapay zekâ ile üretilen içerik \[Öneri\]:** Görsel, ses veya metin yapay zekâ ile üretilirse hangi varlıkların bu yolla üretildiği kayıt altında tutulur; Steam mağaza sayfasında yapay zekâ kullanımı bildirimi gerekebilir (lansman öncesi güncel kurallar kontrol edilir) \[Açık\].
- **Buck Vale görsel tasarımı \[Karar\]:** Nihai Buck Vale gerçek bir kişiye ya da tanınmış bir televizyon/oyun karakterine benzememeli (yüz hatları, saç, takım, kravat paleti ve rozet/mendil gibi imza detaylar özgün olmalı). Eldeki ilk konsept görseli yalnızca fikir referansıdır; nihai tasarım özgün üretilir (80'ler-90'lar tarzı, sade ve az detaylı yön, 8.4).

### 9.1 Mağara Yüzeyi ve Dekor Üretim Hattı \[Karar: v0.44; her mağara ve kat bu hatla yapılır\]

Bu bölüm 1. mağara (Lagoon Caves) üzerinde denenip oturtulan yöntemdir; sonraki katlar ve mağaralar aynı hattı kullanır. Amaç stil tutarlılığı ve tek kişilik ekip için tekrarlanabilirlik.

**1. Şekil ve doku ayrıdır \[Karar\]**
- **Tripo AI yalnızca geometri/şekil için kullanılır.** Tripo'nun kendi dokusu kullanılmaz: paketlenmiş UV dokusu düşük çözünürlüklü (ölçüldü: 136-318 texel/m) ve oyunun boyalı stiline uymuyor; detay haritası yalnızca bulanıklığı örter, çözmez.
- Doku kaynağı bizim görsel üreticiden aldığımız **boyalı, dikişsiz (seamless) 2048² dokulardır** (`Assets/Textures/CaveRock/`). Şekiller (106 model, `Resources/CaveModels`) yeniden üretilmeden bu dokularla giydirilir.
- Doku **dünya uzayında triplanar** uygulanır (`RockBottom/CaveRockTriplanar`): model UV'sine bağlı değildir, her model ve mağara kabuğu aynı dokuyu tam çözünürlükte paylaşır.

**2. Her mağara için doku seti \[Karar\]**
- **Zemin ×2, duvar ×2, tavan ×2** (A/B varyant), her biri 2048², sRGB, Repeat, trilinear, anisotropic 8, CompressedHQ. Kaya dekoru için ek ana (dikey damar) ve üst (toz+yosun) dokusu.
- **Normal map üretilir, ayrıca ürettirilmez:** boyalı dokunun parlaklığından (iki ölçekli bulanıklaştırma + Sobel, dikişsiz sarma) çıkarılır, güç yaklaşık 1,0-1,4. Kabartma ışık gelince çatlak, taş kenarı ve damlayı öne çıkarır; tek başına doku "düz kaplama" gibi durur.
- Mağaranın paleti (8.4) dokuların renginden ve materyalin Tint, Brightness, Saturation, Contrast ayarlarından verilir; yeni mağara = materyal kopyası + yeni dokular.

**3. Doku prompt kuralları (görsel üretici) \[Karar\]**
- Hepsi: dikişsiz, düz üstten (zemin/tavan) ya da düz önden (duvar) görünüm, düz eşit ışık, gömülü gölge/parlama yok, perspektif yok, odak noktası ya da dikkat çeken tek şekil yok, boyalı stilize oyun dokusu, düşük-orta kontrast, 4096.
- **Duvar:** dikey, düzgün kaya damarı; belirgin motif, simetrik desen, parlak renkli damar (turkuaz vb.) YOK. İlk duvar setinde ("duvar kâğıdı" etkisi) bu yüzden tekrar çok göze battı.
- **Zemin:** çatlak plaka/toz/çakıl, her yerde eşit yoğunluk. **Tavan:** koyu, düşük detay, hafif damla çıkıntıları (gölgeye karışsın).
- Her yüzey için 2 varyant üretilir.

**4. Yüzey tek materyaldir, eğime göre karışır \[Karar\]**
- Mağara kabuğu zemin/duvar/tavan alt-mesh'leri için **ayrı materyal kullanmak** birleşim çizgisinde sert doku değişimi yaptı. Çözüm: **tek materyal** (`CaveShell_All`), dokular yüzey normalinin y bileşenine göre yumuşak karışır: zemin n.y > ~0,35, tavan n.y < ~-0,3, geri kalan duvar; geçiş kenarları gürültüyle bozulur (düz çizgi yok).
- Karışım bölgesi hafif koyulaştırılır (`_JunctionDark` ~0,35; köşe gölgesi taklidi).
- **Tekrar kırma (stochastic tiling):** her doku karesi rastgele ofset ve 180° döndürmeyle okunur, 4 komşu kare karıştırılır; normal map aynı işlemden geçer. İsteğe bağlı A/B varyant karışımı (büyük gürültü yamaları).
- Normal map'ler triplanar "whiteout" karışımıyla dünya normaline eklenir.

**5. Dekor (sarkıt, dikit, kaya, çakıl, yosun...) \[Karar\]**
- 106 model `Resources/CaveModels`; taş türleri `CaveRock_Triplanar` materyaliyle, yosun/bitki/çimen/odun/altın/kristal kendi materyalleriyle. Dekor prefab'ları `Prefabs/Decor/Cave_<model>.prefab`.
- **Dekor başta çok seyrek, dalga dalga eklenir:** dalga 1 = zemin yoğunluğu %10, tavan %12, duvar 0 (`CaveGenerator` yoğunluk kaydırıcıları); kullanıcı oynayıp bakar, sonra dalga 2 (yosun, bitki, duvar kayaları).
- Dekoru mağara kabuğu **dokusu oturmadan** değerlendirme: uyumu ancak doku ile birlikte ölçülür; bu yüzden önce yüzey, sonra dekor.

**6. Bilinen açıklar ve sonraki adımlar \[Açık\]**
- Duvar-zemin geçişi: v0.44'te yükseklik tabanlı karışım eklendi (duvar dokusunun alfa kanalındaki yükseklik: çıkıntılar duvar kalır, çukurları zemin tozu doldurur; `Tools/Textures/pack_height.py`). Oyunda doğrulanacak; hâlâ sertse: kabuk normallerini yumuşatma, duvar tabanında dünya y'sine bağlı toz katmanı, fırınlanmış AO ya da vertex color, decal. Zemin dokusu Materialize ile zenginleştirildi (normal tanesi + AO; `Tools/Textures/combine_materialize.py`).
- Duvar dokusu "daha sakin" yeniden üretilebilir (3. madde kuralları).
- Shader ağır: doku okuma sayısı yüksek (stochastic 4 örnek × albedo+normal × 3 projeksiyon). Performans sorunu çıkarsa varyant B ve ikinci normal kapatılır, stochastic yalnız duvarda bırakılır.
- Kaya dekoru için ayrı normal map henüz yok (`_NormalStrength` 0).

**Çalışma notları (araç) \[Öneri\]:** Shader test render'ları Unity Editor'de çok sayıda `Camera.Render()` ile yapılmamalı (yeni shader derlenirken Editor çöktü); az kare, sis kapalı, önce tek çağrı. Prefab'larda materyal geçersiz kılma varsa model import eşlemesi (AddRemap) prefab'a yansımaz; prefab'lar ayrıca güncellenir.

---

## 10. Kararlar ve Açık Konular

**Lansman kapsamı (v0.55) \[Karar\]**

- Lansmanda yalnız **1. mağara ve 5 katı** vardır; lobi, otel, casino, borç/kira, parçalar, silahlar ve gizli dinamik zorluk bu kapsamdadır.
- **Oyun çıktıktan sonra güncellemeyle:** 2-5. mağaralar, reveal (3. mağara), Buck ara sahneleri, tekne sahnesi, otelin kapalı mekânları (güvenlik odası, müdür ofisi, personel odası, WC, Hall of Fame içi) ve Hall of Fame (etiket, barındırma, moderasyon).
- **Kaldırıldı:** Hapis (Quiet Wing) ve borçtan hapse düşme.

**Kesinleşen başlıca kararlar**

| Konu | Karar |
| --- | --- |
| Çekirdek döngü | Kişisel sipariş listesi + takas + günlük protokol (v0.7) |
| Kampanya | 5 mağara × 5 kat; lansmanda yalnız 1. mağara, 2-5. mağaralar güncellemeyle (v0.55) |
| Hikâye | Buck uzaylı, gemi onarımı, köle iş gücü + deney; reveal 3. mağarada (v0.14) |
| Sonlar | Gemiyle kaç / gemiyi Buck'a ver; 5 mağara sonrası gerçek sonlar; Employee Evaluation rengi belirler (v0.14) |
| Bölümler arası akış | Tekne sahnesi → Buck sahnesi → ana ekranda yeni mağara ve karakter seçimi (v0.14) |
| Karakter devamı | Oyuncu isterse aynı karakterle devam eder, isterse değiştirir; co-op'ta aynı karakter iki kez seçilmez |
| Oyuncu sayısı | En fazla 4 |
| Kat ilerlemesi | Anahtar yok; birikimli asansör uzatma çubuğu |
| Ana hedef | Buck belirler; bonus hedefi oyuncular seçer |
| Silahlar | Kazma kalır, kılıç yok; ateşli silahlar şimdilik kalır |
| Canavar öldürme | Zor ama mümkün; yeniden doğarlar; ödül düşmez (v0.13) |
| Takas | Oyuncu fiyatı belirler; teklife para eklenebilir; host'ta atomik |
| Takviyeler | Ayrı spa tezgâhı |
| Hapis | **Kaldırıldı** (v0.55) |
| Lansman kapsamı | Yalnız 1. mağara ve 5 katı; 2-5. mağaralar, reveal, Buck ara sahneleri, tekne sahnesi, kapalı otel mekânları ve Hall of Fame güncellemeyle (v0.55) |
| Oyun dili | İngilizce |
| Buck'ın görünürlüğü | Oyun içinde görünmez (yalnızca ses); bölümler arası sahnelerde görünür |

**Açık konular**

| Konu | Durum |
| --- | --- |
| Ertesi gün kayıp çantayı kim alır | Öneri: yalnızca sahibi |
| Geç check-out ücreti ve dinamik yardım sayıları | Prototipten sonra dengelenecek |
| Günün orta kısmı (olay listesi, sıklık) | Detaylandırılacak (3.10) |
| Parça ağırlıkları, boyut sınıfları, taşıma | Prototipte test edilecek (3.16) |
| Kat kaynaklarının yenilenmesi | Öneri: kısmen yenilenir, nadirler yenilenmez |
| "Bekle" oyunda pencerenin uzaması ve baskı artışı | Öneri |
| Asansörde makineli tüfek | Gözden geçirilecek (3.6) |
| Ateşli silahlar kalıcı mı | Şimdilik kalır; savunma testlerinden sonra karar |
| Liste/kira büyüme eğrisi (kat başına değer, mağara başı kademe, yenilik ücretleri) | Karar verildi (3.5); sayılar prototipte ayarlanacak |
| Borç eşiği ve hapse düşme koşulu | Prototipte belirlenecek |
| Karakter sayısı ve listesi | Prototip sonrası |
| Son sayısı, içerikleri ve çok oyunculuda son seçimi | Sezon tasarımında |
| Buck'ın ara sahnelerde ne kadar gösterileceği | Öneri: reveal'a kadar yüz yok |
| Mantar sayıları, halüsinasyon şansı ve süresi | Prototipte test edilecek |
| Ödül seti (Günün Çalışanı, terfi, yatırım) | Öneri; ilk dilimde yalnızca Günün Çalışanı |
| Değiştirici sayıları, Premium Experience Waiver | Prototipte test edilecek |
| Plasebo, birikimli doz, mutasyonlar | İleride |
| Hall of Fame etiketi, barındırma, moderasyon | Lansman sonrası güncelleme (3.23) |
| Görsel referans panosu | Toplanacak |
| Yerelleştirme | Lansman sonrası |
| Oyunun ticari adı | Seçildi; Steam ve marka kontrolü yapılacak |
| Ada Keşfi ve Otel İçi Döngü | Yedek (Ek A) |

---

## 11. Prototip 0

**Amaç:** Çekirdek döngünün eğlenceli olup olmadığını test etmek. Prototip 0 baştan **Netcode for GameObjects** ile yazıldı; **host yetkilidir** ve single player tek başına çalışan host'tur \[Karar\].

**Durum (11 Ekim 2026)**

| Sistem | Durum |
| --- | --- |
| NGO altyapısı (host/client, aynı PC'de iki kopya, prefab kaydı) | Bitti |
| Birinci şahıs hareket ve kamera | Bitti |
| Gerçek zamanlı saat (16 dk gün), gün geçişi | Bitti |
| Seed'li tek kat mağara (oda grafiği, yol bulma) | Bitti |
| Numuneler (yosun, kristal), ritimli kristal kırma, okunabilir ses ipucu | Bitti |
| Kişisel sipariş listesi (= kira), gün sonu sayım, borç, fazlalık satışı | Bitti |
| Örümcek (gürültüye gelir, ışıktan kaçar, ısırır; öldürülebilir, yeniden doğar), can | Bitti (öldürme son build'de elle denenmedi) |
| Savunma: kazma, Glow Stick, taş atma | Bitti |
| Yönetmen Kademe 1, 16:00-17:30 alarmları ve anonslar, F3 hata ayıklama | Bitti |
| 18:00 asansör penceresi, "bekle" oyu, geride kalma cezası | Bitti |
| Enerji, lamba pili, yenilebilir mantar, değiştirici çarpanları | Bitti (elle test için yeni build gerekli) |
| Elden takas (eşya ve para verme: bir takım arkadaşına bakıp G yosun, H kristal, J $10; host doğrular, atomik, iki tarafa bildirim) | Bitti |
| Canlandırma (5 sn) | Bitti |
| Kayıp çanta (aynı gün; ertesi güne kalma sonra) | Bitti |
| Kat yapısı: asansör çubuğu, kat seçimi, kata özgü düzen ve liste, 5. katta mağara sonu ekranı, sonraki mağaraya geçiş (F1 panelinden çubuğu %90 yap) | Bitti (editörde test edildi) |
| Mekanik parçalar, takımın ortak hedefi: küçük (1 birim) / orta (2 birim, yavaşlatır, alet kullandırmaz) / büyük (4 birim, iki oyuncu birlikte kaldırır, ayrılırlarsa düşer); E tut, F bırak, lobi asansör platformuna taşıyınca ortak havuza teslim olur; günlük hedef = 1 + oyuncu sayısı + seviye/2 birim, 1 birim = 30 değer, çubuk payına dahil; 2+ oyuncuda her gün bir büyük parça; F1 panelinden (host) test için büyük parça verilir | Bitti (editörde tek oyuncuyla test edildi; büyük parça ve iki kişilik taşıma elle test edilmeli) |
| Mantar halüsinasyonu (yalnızca yiyen oyuncunun ekranında, 30-60 sn: renk kayması ve titreyen ekran kenarı, nefes alan görüş açısı, gerçeğiyle aynı görünen sahte örümcekler (yana doğru doğup oyuncuya saldırır gibi koşar, hasar vermez; kazmayla vurunca ya da yaklaşınca dağılır) ve gerçeğiyle aynı görünen, "[E] Pick up" yazan ama kaybolan hayalet yosun/kristal; ekran rengi ve kenar titremesi güçlü; şans beyaz %10, kırmızı %35, mavi %20, F1 panelinden test) | Bitti (editörde tek oyuncuyla test edildi; ses ve yönetmen etkileşimi yok) |
| Yönetmen Kademe 2-3 (dört durumlu döngü, gizli stres, yanlış alarm, pusu, merhamet) | Bitti (editörde tek oyuncuyla açılış doğrulandı; çok oyunculu ayar testi bekliyor) |
| Hotbar (4 slot, 1-4/tekerlek/Q, sol tık kullanır; kazma slot 1; Glow Stick yığını) | Bitti (iki pencereyle kullanıcı denedi) |
| Otel Dilim 2: resepsiyon kredisi + minibar (4 ürün, hotbar'a) + ölünce hotbar eşyaları kayıp çantaya | Bitti (kullanıcı denedi) |
| Baret lambası (koni, uzak oyuncularda da) + karanlık mağara (Inspector'dan ayarlı) + parlayan kristal/mantar | Bitti (iki pencereyle kullanıcı denedi) |
| Otel havuzu (boş) + fizikli plaj topu | Bitti (iki pencereyle kullanıcı denedi) |
| Otel Dilim 3: spa takviyeleri (3 şişe, günde 1, Inspector'dan ayarlı) | Bitti (editörde doğrulandı; çok oyunculu test bekliyor) |
| Geliştirici paneli (F1): açılır kapanır IMGUI paneli; Cheats (+$100, borcu sil, günün listesini tamamla, yenile, canlandır, halüsinasyon, parça hedefini karşıla, çubuk %90, 18:00'e atla, inişe zorla, sabaha geç, büyük parça/örümcek doğur, ölümsüzlük, hedef oyuncu seçimi), Balance (tüm denge sayıları `GameBalanceProfile`'da), Director, Light, Supplements sekmeleri; değerler yalnız oturum boyu, sekme başına sıfırla düğmesi | Bitti (editörde tek pencereyle test edildi) |
| Koşma: Shift + hareket enerji harcar (0,5/sn), ~0,6 sn'de bir 8 m gürültü yayar (yalnızca mağara günü), enerji bitince yürümeye düşer; sayılar `GameBalanceProfile`'da | Bitti (derlendi; iki pencerede test edilmeli) |
| Günlük modifier (activity): beş modifier, host seçimi, duyuru (Buck anonsu, pano, HUD), F1 "Activities" sekmesi, `ModifierProfile` | Bitti (editörde doğrulandı; iki pencerede test edilmeli) |
| Otel Dilim 1: otel lobisi, iki asansör kabini (kol, düğme, kat paneli, kapı), sabah/iniş/gün/akşam akışı, yatakla gün bitirme | Bitti (tek oyuncuyla ve iki pencereyle 12 Ekim'de kullanıcı denedi) |

**Kapsam dışı (dikey dilim ve sonrası):** Takas paneli, istek çarkı, kiosk, takviyeler, değiştirici kataloğu, Subject Report, reveal, mekanik parçalar ve taşıma, gardiyan, Günün Çalışanı, karakterler, tekne/lobi sahneleri, ada molası ve ara sahneler, ana ekran ve mağara seçimi, Steam lobi/davet ve yakınlık sesi, sanat ve ses cilası, Hall of Fame.

**Bitti ölçütü:** 15-20 dakikalık bir günü baştan sona oynamak mümkün; 18:00'e doğru gerçek bir gerginlik hissediliyor; aynı bilgisayarda iki kopyayla bağlanıp temel döngü çalışıyor; arkadaşlarla yapılacak ilk testte tekrar oynama isteği oluşuyor.

---

## 12. Planlama (Haftada 15-20 Saat) \[Tahmin\]

| Aşama | Süre |
| --- | --- |
| Prototip 0 (kalan: takas, canlandırma, kat yapısı, arkadaş testi) | 2-4 hafta |
| Çevrimiçi co-op (Steam lobi, davet, yakınlık sesi) | 2-4 ay |
| Dikey dilim (1. mağaranın 5 katı, lobi, borç, parçalar, 2-3 karakter, görsel kimlik) | 3-5 ay |
| Lansman içeriği (ana ekran, karakterler, denge; 2-3. mağara, reveal, ara sahneler ve sonlar güncellemeye kaldı, süre yeniden hesaplanmalı) | 6-9 ay (eski tahmin) |
| Test, hata ayıklama, Steam sayfası, lansman hazırlığı | 2-4 ay |
| **Lansmana toplam** | **~14-22 ay (üzerine tampon eklenmeli)** |
| Sezon 1 ve Sezon 2 (her biri bir mağara + son içerikleri) | Her biri 3-4 ay |

Not (v0.55): Lansman artık yalnız 1. mağarayı içerir; yukarıdaki süreler 3 mağaralık eski kapsama göre yazılmıştı ve kısalacaktır. en büyük belirsizlikler çok oyunculu, sanat/ses ve ara sahne üretimidir.

---

## Fikirler \[Öneri; henüz karar değil, uygulama sırası belirsiz\]

Burası yeni oyun/pazarlama fikirlerinin ilk durağıdır. Bir fikir onaylanıp tasarlandığında ilgili bölüme taşınır ve burada yalnızca bağlantısı kalır.

### F.1 Buck'ı gerçek dünyaya taşımak: sosyal medya \[Fikir; kullanıcı önerisi\]

- **Fikir:** Rock Bottom Resort ve Mr. Buck Vale için gerçek sosyal medya hesapları açılır; Buck oyunun dışında da karakterinde konuşur. Amaç pazarlama, dikkat çekme ve oyun çıkmadan önce wishlist toplamaktır.
- **Neden iyi:** Oyunun mizahı zaten bir şirket sesine dayanıyor (anonslar, "Enjoy your stay. Indefinitely.", Cave Johnson/Portal tarzı kurumsal ton). Bu ses kısa metinlerde ve videolarda tek başına işe yarar; ekstra bir kampanya fikri gerekmez. Marka sesi hazır olduğu için içerik üretmek ucuzdur.
- **İçerik örnekleri \[Öneri\]:** Günlük "otel duyurusu" paylaşımları (oyundaki Buck satırlarının aynısı), "misafir şikâyetlerine" cevaplar, Hall of Fame (3.23) ve oyuncu başarılarının "resmi tebrikleri", güncelleme notlarının Buck ağzından yazılması, oyun içi olaylara (havuz, minibar fiyatları) göndermeler.
- **Kurallar \[Öneri\]:** (1) Buck'ın ses rehberi tek bir yerde yazılı olsun (üslup, yasak konular), oyundaki ve dışarıdaki metin aynı kalemden çıksın. (2) Hesap biyografisinde oyunun reklamı olduğu açık yazsın; gerçek bir otel ya da gerçek bir şirket sanılmasın. (3) Gerçek trajedilere, gerçek maden kazalarına ya da gerçek kişilere gönderme yapılmasın; mizah kurgusal şirketin kendisiyle dalga geçer. (4) Yalnızca 2-3 platformla başlanır; tek geliştirici için içerik haftalık toplu hazırlanıp zamanlanır. (5) Her paylaşımın bir yönlendirmesi olsun: Steam sayfası ve wishlist.
- **Risk:** Zaman. Tek geliştiricinin en pahalı kaynağı oyun geliştirme saatidir; sosyal medya bunun önüne geçmemeli. Hesaplar oyun vitrin sayfası hazır olduğunda açılır; öncesinde yalnızca ses rehberi ve birkaç hazır içerik biriktirilir.

### F.2 Otel havuzu: boş havuz, dolu havuz, piranhalar \[Aşama 1 Uygulandı: Prototip 0; aşama 2-3 Fikir\]

- **Aşama 1 \[Uygulandı\]:** Lobide boş bir havuz durur (sığ ucu eğimli, kolayca çıkılır; derin ucu düz). İçinde bir plaj topu vardır. Topa sol tıkla vurulur, yürürken hafifçe itilir. Top fizik oyuncağıdır, işlevsizdir; tabelada "Temporarily drained for your enjoyment" yazar. Top havuzdan ya da otelden çıkarsa kendi yerine döner.
- **Aşama 2 \[Fikir\]:** İlerleyen bir noktada (örneğin 2. mağaranın sonunda) Buck havuzu "müşterilerimiz için" doldurur ve bunun hicivli bir anonsu olur ("Pool is now open! Water quality is... enthusiastic."). Havuz dolunca top suyun üstünde yüzer.
- **Aşama 3 \[Fikir\]:** Havuzda piranhalar vardır. Girmek mümkündür ama piranhalar ısırır (saniyede hasar, ısırık sesi, kan yerine Buck'ın tabelası: "Swim at your own risk. Risk is included."). Otel güvenli bölge olduğundan öneri: ısırıklar oyuncuyu öldürmez, canı belli bir alt sınıra kadar düşürür ve geceyle iyileşir.
- **Oynanış fikirleri \[Fikir\]:** Dolu havuza düşen top "topu kurtar" cesaret görevi olur (ısırığı göze alıp alırsın); piranhalar takımın otel içi tek tehlikesidir ve oyunun "otel de güvenli değil" mesajını verir; havuz kenarına yerleştirilen bir şamandıra duyuru panosu olabilir. Piranha adı ve davranışı, ana canavar tasarımından bağımsız bir şaka olarak kalır.
- **Mizah bağı:** Havuz, "Enjoy your stay. Indefinitely." sözünün otel içindeki en küçük örneğidir: otel her zaman bir şey vaat eder, vaat edilen şey çalışmaz ya da ısırır.

### F.3 Hapis (Quiet Wing) yeniden tasarım notları \[Geçersiz: hapis kaldırıldı, v0.55; yalnız arşiv\]

Ham hâli (3.9, 3.21) kodlanmadı: "bir odada bekle" hissi ceza değil boş zaman gibi, ayrıca gecikmeli. Kullanıcının istediği etki: hapisteki oyuncu boş durmasın, takıma yardım etsin ya da hapisten kurtulmak için bir şeyler yapsın; yokluğu takımda hissedilsin. Konuşulan yönler:

- **Kendini kurtar mı, takıma yardım mı:** Kanat işlerinden "Wing kredisi" kazanılır; kredi ya kendi rest fee'sini tamamlar ya da takıma harcanır (telsiz/kameralar, mağara girişine oda servisi sandığı). Aynı kredi iki işe yarar, seçim gerilim yaratır.
- **Yokluk hissi:** hedef oyuncu sayısına göre hesaplanmaya devam eder (eleman azalır), büyük parça iki kişi ister, bileklikte "Quiet Wing" herkese görünür.
- **Diğer yönler:** borç arttıkça gün içinde hissedilen kademeli baskı ("tahsildar" kadrosu), kurtarmanın gerçek bir sefer olması, sosyal baskı (herkese görünen borç).
- **Öneri sayılar (kesin değil):** eşik = liste değerinin 2 katı borç (1 katında uyarı), süre en fazla 2 gün, rest fee ≈ hapistekinin liste değerinin %40'ı, hapiste kira işlemez.

## Ek A. Yedek Yönler, Fikir Havuzu ve Arşiv \[Kapsam Dışı\]

### A.1 Ada Keşfi \[Yedek\]

Mağaranın yerine ya da yanına, adanın açık bölgelerine "ekskürsiyon" çıkılır. Lethal Company'ye yakın olduğu için ayrışma katmanları gerekir.

- **Günün akışı:** Sabah lobide "Activity Desk"te yalan etiketli broşür (Relaxing, Family Friendly, Adventurous) → servisle bölgeye → Buck'ın günlük listesini toplama → 18:00 son servis.
- **Bölgeler:** Sunset Beach (gelgit, eşya çalan martılar), Jungle Trail (dar patikalar, "Welcome Crab"), Old Resort Wing (adanın eski, çürümüş otel kanadı).
- **Ayırıcı mekanikler:** kasten yanlış broşür haritası, gelgit, dalga gürültüsünün oyuncu gürültüsünü bastırması, hava durumu.
- **Riskler:** açık alan maliyeti. Çözüm: küçük bölgeler, sis ve gece, seed'li modüler üretim. Ada molası sahnelerinde küçük bir keşif alanı olarak kullanılabilir \[Öneri\].

### A.2 Otel İçi Döngü \[Yedek\]

Housekeeping Vardiyası (odaları temizle; her oda küçük korku bulmacası) + saçma "yenilik" inşaatı (Buck'ın duyurularını fizik tabanlı inşaat görevlerine dönüştürme).

### A.3 Fikir havuzu

| Fikir | Özet | Not |
| --- | --- | --- |
| Broşür Çekimi | Tehlikeli yerlerde sahte tatil fotoğrafları; Buck puanlar, iyi fotoğraf kiradan indirim getirir | Düşük maliyet; Hall of Fame (3.23) ile bağlanabilir |
| Kaçış Planı | Gizli bir kaçış aracı için parça toplama ve saklama | Gemi sonlarıyla (3.22) kısmen karşılandı |
| Ön Büro Vardiyası | Yeni gelen "talihlileri" karşılama, Overcooked benzeri servis | Yüksek maliyet |
| Ayın Çalışanı | Buck bir oyuncuya gizli sabotaj/ihbar teklifi yapar, karşılığında kira silinir | Lobi ayarıyla kapatılabilir olmalı |
| Zorunlu Eğlence Geceleri | Barda karaoke, blöf kart oyunu; kaybeden ertesi gün ekstra ücret öder | Mini oyun başına orta maliyet |
| Kırılgan antikalar | Taşırken hasar alan heykelcikler | Düşük-orta, fizik tabanlı |
| Gösteri Ekibi | Maskot kıyafetleriyle animasyon; kostümden çıkamama | Bölüm olarak |

### A.4 Arşiv: Eski "Altın Madeni" Dönemi \[Geçersiz\]

v0.6 ve öncesinde oyun "katlı altın madeninde taş kazmak" üzerineydi: kazma ve kılıç, labirentte taş kırarak altın/değerli taş/yemek/örümcek çıkarma, 5 maden (Yüzey Ocağı, Zehirli Galeriler, Sulu Mağaralar, Kızıl Derinlik, Eski Kent), gezici iskeletler, kat anahtarı, şirketin "en derindeki kadim şeyi" araması, görünmez patron ve tek "eve dönüş" sonu. Bu fikirlerin yerini mağara ağı, sipariş listesi, asansör uzatma çubuğu ve uzaylı Buck hikâyesi aldı. Tehlike temaları (gaz, su, lav) ileride mağara içeriğinde kullanılabilir.
