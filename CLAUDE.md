# Rock Bottom Resort: Paradise, Below

3D birinci şahıs co-op korku komedi, crafting-survival oyunu. Oyuncular "bedava ada tatili" kazanır, otele varır ve adanın altındaki mağaralarda çalıştırılır. Patron Mr. Buck Vale, imza cümlesi: "Enjoy your stay. Indefinitely." Buck aslında insan kılığında bir uzaylıdır; gemisi adaya düşmüştür ve oyuncuları köle iş gücü olarak kullanıp gemiyi onarır (aynı zamanda insan davranışını inceler). Reveal 3. mağarada. Oyun metinleri İngilizce; geliştirici iletişimi Türkçe.

Tam tasarım: `Docs/GDD.md` (tek doğruluk kaynağı, v0.17). Çelişki olursa GDD geçerlidir. Bölüm 0 terimleri ve sürüm geçmişini, Bölüm 11 Prototip 0 durumunu içerir.

## Terimler
- **Mağara:** büyük bölüm (tema, palet, canavar seti, gemi bölümü); toplam 5, lansmanda 3, 4-5 sezon güncellemesi.
- **Kat:** mağara içi seviye; her mağarada 5. Yeni kat asansör uzatma çubuğu dolunca ertesi gün açılır.
- **Ada molası:** 5. kat bitince tekneyle ayrılış, sonraki mağara için dönüş.
- Eski "maden" ve "katman" terimleri kullanılmaz (katman = mağara).

## Çekirdek döngü (özet)
- Her sabah her oyuncuya **kişisel sipariş listesi** verilir (yosun, kristal, fosil, yumurta, mekanik parça...). **Liste = kira (GDD 3.5):** listenin değeri o günün kirasıdır, ayni ödenir; eksik kalan değer açık borç olur. Artış kata/mağaraya göre listenin büyümesidir (gün sayacına bağlı değil); 3 günde bir "yenilik" kalemi faturaya eklenir. Para fazlalık satışından gelir, takviye/ekipman/yemek/kurtarmaya gider. Kira ve para kişiseldir, ilerleme ortaktır.
- Eşyaların sahibi yok; teslim eden oyuncunun listesine yazılır. Tek oyuncuda liste basit.
- Oyuncular eksikleri **pazarlıkla takas eder** (fiyatı kendileri belirler, para eklenebilir; host'ta atomik). Liste dışı fazlalık satılır.
- **Kat anahtarı yok.** Asansör uzatma çubuğu liste tamamlanma oranıyla dolar, birikir ve azalmaz; mekanik parçalar (küçük/orta/büyük; büyüğü iki kişi taşır) çubuğu doldurur. Yeni mağarada çubuk ve kat ilerlemesi sıfırlanır; borç ve para korunur.
- Gün gerçek zamanlıdır (08:00-18:00, ~16 dk); 16:00'dan itibaren her 30 dk alarm ve Buck anonsu; 18:00'de 45 sn asansör penceresi ("bekle" oyu, eşitlikte kalkar). Geride kalan numunelerini kaybeder ve geç check-out ücreti öder; ölmek asla geride kalmaktan avantajlı olmamalı.
- **Kristal ritimli kırılır** (3 vuruş, vuruşlar arası ≥0,8 sn = 2 kristal, acele = 1). Her vuruş gürültü.
- **Mantar yiyecektir:** enerji ve can verir, ihtimalle halüsinasyon (yalnızca o oyuncuya özel, zararsız ama yanıltıcı). Ertesi gün bozulur.
- Günlük **değiştirici** (GDD 3.19): `ModifierDefinition` SO, 12'lik katalog, zorluk ortalaması ~0, ilk 2-3 gün yok, tekrar yok, listeyi imkânsız yapmaz. Sistemler `RunModifiers` çarpanlarını okur.
- Wellness takviyeleri (ayrı spa tezgâhı): fayda + yan etki.
- Savunma (GDD 3.20): kazma kalır (vur-sersemlet; küçük canavarlar zor ama öldürülebilir ve 60 sn sonra yeniden doğar), kılıç yok; Safety Amenities (Glow Stick, Air Horn, Pest Control Spray, taş, bagaj arabası). Ateşli silahlar şimdilik tasarımda.
- Test kolaylıkları (tasarım değil): hepsi F1 geliştirici panelinde (`UI/DevPanel.cs`); eski F5-F10 tuşları kaldırıldı. Tüm denge sayıları `Assets/Settings/GameBalanceProfile.asset` (kodda `Balance.P`).
- KARAR (GDD 3.24, henüz kodlanmadı): sabit kat parça listesi (çubuk yüzdesi kalkar), günlük liste kalkar ve kira doğrudan para olur, ödeyemeyen yerde uyur (~%30 düşük enerji), her oyuncunun kendi odası; hapis borçtan çıkarıldı. Mağaralar sabit/elle tasarlanıp SDF ile organik mesh olacak (NavMesh).
- Hapis "Quiet Wing" (GDD 3.21): Kanat işleri + isteğe bağlı telsiz görevi; ölü oyuncu da kullanır.
- Gizli yönetmen: stres HUD'da görünmez, host'ta çalışır; Sakin → Birikim → Tepe → Rahatlama.
- Kampanya (GDD 3.22): 5 mağara × 5 kat; mağara sonu akışı: tekne ara sahnesi → Buck'ın makineyi tamir ettiği sahne (gemi olduğu 3. mağaraya kadar anlaşılmaz) → ana ekranda sonraki mağara ve karakter seçimi (aynı karakterle devam ya da değiştir). Sonlar: gemiyle kaç / gemiyi Buck'a ver; 5 mağara sonrası gerçek sonlar; Employee Evaluation rengi belirler. En fazla 4 oyuncu.
- Buck oyun içinde görünmez (yalnızca hoparlör); yalnızca bölüm arası sahnelerde görünür.
- Hall of Fame "Peak Amusement Wing" (GDD 3.23): topluluğun komik klipleri otelde sergilenir, Steam başarımı; lansman sonrası.

## Teknik
- Unity 6000.3 LTS, URP, Linear renk uzayı, Input System.
- Netcode for GameObjects 2.x. Host-authoritative (saat, para, enerji, canavar AI, takas host'ta). Tek oyuncu = tek başına host.
- Oyuncu hareketi owner-authoritative (ClientNetworkTransform).
- Kat seed tabanlı ve modüler; oda grafiği üzerinde yol bulma (NavMesh yok); toplanan/kırılan nesne listesi senkronize edilir.
- `DirectorProfile`, ileride `SupplementDefinition`, `ModifierDefinition`, `CaveSeriesProfile` ScriptableObject.
- OnGUI içinde `wasPressedThisFrame` okunmaz; girdi `Update`'te okunur.
- Steam lobi / proximity voice sonra.

## Klasör düzeni
`Assets/Scripts/{Core,Player,World,Monsters,UI,Editor}`. Sahne `Prototype0SceneBuilder` (menü: Rock Bottom/Build Prototype 0 Bootstrap) ile kurulur.

## Çalışma kuralları
- Git: ana dal `main`. Küçük, anlamlı commit'ler; Unity `.meta` dosyaları commit edilir. `Library/`, `Temp/` commit edilmez.
- Büyük binary'ler (blend, fbx, ses) için ileride Git LFS düşünülecek.
- Dinamik zorluk ve yönetmen değerleri oyuncuya gösterilmez; HUD'da stres barı yok.
- Cave Johnson / Portal'dan yalnızca ilham: test odası bulmacası, yapay zekâ, portal yok; çerçeve "turizm ve konaklama" kalır. Buck'ın repliklerini kopyalama. Uzaylı çizgisi klişe istila olmamalı.
- Ton: tekne/lobi hiciv; 1. mağara renkli ve komik-gerilimli, sonraki mağaralarda ciddi korku; Buck mağarada nadir ve bozulan sesle konuşur.
- **Görsel karakter: PEAK ve RV There Yet? çizgisi.** Stilize low poly, parlak, kalın hatlı, fizik komedisi, vertex color + küçük palet dokusu, URP'de basit stilize gölgeleme. Korku ışık, ses ve mağaralar arası palet çözülmesinden gelir.

## Prototip 0 durumu (GDD 11)
Bitti: NGO altyapısı, oyuncu, saat, seed'li tek kat, numuneler ve ritimli kristal kırma, liste/kira/borç/satış, örümcek (öldürülebilir, yeniden doğar), can, kazma + Glow Stick + taş, yönetmen Kademe 1 ve alarmlar, 18:00 asansör penceresi, enerji/lamba/mantar, değiştirici çarpanları.
Kat yapısı da bitti: `CaveProgress` (kat, açık katlar, çubuk, mağara sonu), kata özgü seed, seviyeye (kat+mağara) bağlı liste/kira ve örümcek sayısı, host kat seçimi (ok tuşları), F1 panelinden debug.
Günlük modifier (activity) ilk dilimi bitti: 5 modifier, `DayModifierState` (host seçer, kampanya günü 3'ten itibaren), sayılar ModifierProfile'da, F1 'Activities' sekmesinde zorlanabilir; Mağara yüksekliği Dilim 1 bitti: `CaveGenerator` odaları seviyelere (`roomLevel`, 1 seviye = `levelHeight` 3,5 m) yerleştirir, farklı seviyedeki bağlı odalar `BuildRamp` ile bağlanır (kama mesh + MeshCollider), tavan komşu yüksek zemine göre yükselir, boyut `CaveSpec` (seed + seviye, tek NetworkVariable) ile derinliğe göre büyür; lobi yalnız aynı yükseklikteki odalara açılır; `RandomSamplePoint`/`RoomCenterByIndex` artık zemin y'si döndürür, `SampleSpawner` y'yi ona ekler. Sıradaki dilimler: şaft/çıkıntı/çukur + düşme hasarı. Karakter özelleştirme bitti (kozmetik): `AvatarLook` (PlayerPrefs "avatarLook", paletler, `AvatarBuilder` ilkel model), `PlayerAppearance` (oyuncu prefab'ında, sahibin yazdığı NV'ler, diğerleri için model + isim etiketi, `NameOf(clientId)` tüm "Player N" yerlerinde), `AppearanceEditor` (lobi paneli + Esc menüsü "Customize", dönen RenderTexture önizleme; isim alanı odaktayken [R] kapalı: `AppearanceEditor.Typing`). Kayıt sistemi bitti: `SaveSystem` (3 yuva JSON, `Application.persistentDataPath/saves/slotN.json`, host her sabah `RequestNextDay` sonunda kaydeder, oyuncular kurulum GUID'iyle tanınır: bağlantı onayı `SaveSystem.Approve`), menüde yuva ekranı; mağara seçimi `CaveWrapUp` fazı Select (`CaveProgress.CompletedMask`, `PlayableCaves=3`). Başlangıç akışı bitti: ana menü (`MainMenu`), doğrudan IP bağlantısı (`GameBootstrap.StartHost/StartClient`, bayraklar `-host`/`-client`; bayraksız açılış menüyü gösterir), tekne lobisi + Ready + varış (`SessionFlow`, oyuncu girişi `SessionFlow.PlayerBlocked` ile kapalı), ortak tekne sahnesi (`BoatScene`), Esc menüsü (`PauseMenu`, "Leave" sahneyi yeniden yükler). Mağara sonu sekansı bitti: `CaveWrapUp` (Evaluation + Buck ara sahnesi + tekne geçişi (faz Boat, sinematik); açılış teknesi sonra; `DayManager.RequestNextDay` kapıyı tutar, `ServerWrapUpDone` devam ettirir; mağara boyu sayaçlar `PlayerStats.Cave*`; tekne sonra). Subject Report (Dilim B) bitti: `PlayerStats` (host yazar, herkes okur, kabin inince sıfırlanır), ödülleri `DayManager.PickAwards` seçer, HUD sayım ekranında "SUBJECT REPORT" bölümü. Koşma bitti: Shift enerji harcar (0,5/sn) ve ~0,6 sn'de bir 8 m gürültü yayar (`PlayerEnergy.RunTickRpc`, sayılar GameBalanceProfile). Geliştirici paneli (F1) bitti: sekmeler Cheats/Balance/Director/Light/Supplements, değişiklikler yalnız oturumluk; denge sayıları tek `GameBalanceProfile` asset'inde. Baret lambası (spot koni) ve karanlık mağara bitti: ayarlar `Assets/Settings/CaveLightingProfile.asset` içinde (caveDarkness vb.; builder bu asset'i yalnızca yoksa oluşturur). Otelde boş havuz + plaj topu bitti. GDD'de "Fikirler" bölümü açıldı (Buck sosyal medyası, havuz piranha planı). Otel Dilim 3 bitti (spa: Vitality/Night Sight/Glow Gel, günde 1, sayılar `Assets/Settings/SupplementProfile.asset`). Otel Dilim 2 bitti (resepsiyon $20 kredi, minibar 4 ürün hotbar'a, ölünce eşyalar kayıp çantaya; sıradaki Dilim 3 spa). Elden takas bitti (arkadaşa bakıp G/H/J). Canlandırma bitti (E basılı tut, 5 sn). Kayıp çanta bitti (aynı gün). Mekanik parçalar bitti: takımın ortak hedefi (kişisel listede değil), E tut, F bırak, platforma taşı, çubuk payına dahil; F1 panelinden test için büyük parça. Halüsinasyon bitti (F1 panelinden test). Yönetmen Kademe 2-3 bitti (dört durumlu döngü, gizli stres, yanlış alarm, pusu, merhamet; sayılar DirectorProfile asset'inde). Otel Dilim 1 bitti: otel lobisi + iki fiziksel asansör kabini (kol/düğme/panel/kapı, ışınlanma kapı kapalıyken), sabah-iniş-gün-akşam-yatak akışı (CabinController, Cabin, Hotel). Hotbar bitti (4 slot, 1-4/tekerlek/Q, sol tık kullanır; PlayerHotbar). Sırada: Dilim 2 resepsiyon + minibar (ürünler hotbar'a girer), sonra Dilim 3 spa; gerçek oyuncu testi.
Sonra: Günün Çalışanı, takas paneli, takviyeler, değiştirici kataloğu, reveal, hapis, Steam lobi, sanat ve ses.

- Sabit mağaralar (v0.31): `Editor/CaveBaker.cs` (menü: Rock Bottom/Bake Cave 1 Floor 1) SDF + Surface Nets ile `Assets/Resources/Caves/Cave_<cave>_<floor>.asset` (`World/CaveLayout`) üretir; `CaveGenerator.LayoutFor` varsa sabit mod (MeshCollider + sunucuda runtime NavMesh, `NextWaypoint` NavMesh yolu), yoksa prosedürel. Zemin kabin altında y=0 düz olmalı. Rampalar katı kama (Wedge) + hava tüneli ile kurulur; plato katı kutu. Test: CharacterController ile waypoint yürüyüşü (cc.enabled=false iken konum ver).
- Kat 1 (v0.32): 12 oda `CaveBaker.BuildShapes` içinde; yeni oda eklerken Room/Tunnel/Wedge/Plateau/Pit/Pillar yardımcıları + `layout.rooms` listesi + bounds güncellenir; yükseltilmiş alan hava odasının dışına taşmalı (içeride zemin oluşmaz), rampalar Wedge + gerekirse post Tunnel. Test: waypoint yürüyüşü + NavMesh yolu.
- Mağara sanatı (v0.33): CaveBaker alt mesh 3 = sütunlar (pillarMaterial); `CaveLayout.decor` noktaları -> `CaveGenerator.SpawnDecor` (decorFloor/Wall/Ceiling prefab listeleri, builder yer tutucuları `Assets/Prefabs/Decor`'a üretir). Dokular `Assets/Textures/Cave` (menü: Generate Placeholder Cave Textures yer tutucuları ezer). Baker'ı değiştirince: Bake menüsü + builder menüsü.
