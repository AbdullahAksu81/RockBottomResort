# Canavar Kadrosu (taslak, 23 Ekim 2026)

**Durum etiketleri:** [Karar] kesinleşti · [Öneri] onay bekliyor · [Açık] karar verilmedi
**Kaynak:** GDD 6 ve 6.1'in yerine geçecek taslak; onaylanınca GDD'ye işlenir.

## İlkeler [Karar]
- Canavarlar uzay gemisinden kaynaklandığı için insansı olmak zorunda değiller.
- Her canavar oyuna **tek bir mekanik** ekler (Lethal Company mantığı). Modeli basit, eğlencesi yüksek olmalı.
- Her canavarın okunabilir bir uyarısı ve zayıflığı olur (istisna: Ruh Değiştirici uyarısızdır, bkz. kendi bölümü).
- Canavar hasarı ölümcül olabilir. Canlandırma 5 sn, ölünce hotbar eşyaları kayıp çantaya düşer.
- Önce tüm canavarlar tasarlanır, sonra katlara dağıtılır. Dikey dilim dolu olmalı [Karar].
- Bellboy ve Animatör olduğu gibi kalır, bu belgede yeniden tasarlanmaz [Karar].

## Mevcut kadro (değişmiyor)
| Canavar | Mekanik |
| --- | --- |
| Örümcek | Gürültüye gelir, ışıktan kaçar, kazmayla 6 vuruşta ölür, 60 sn sonra yeniden doğar [Uygulandı] |
| Bellboy | Gruptan kopanı hedefler, zil çalar, 8 sn sonra sürükleyip götürür; zayıflık gruba/ışığa dönmek [Karar] |
| Animatör | Günde bir kez, gizli saatte gelir; Deve-Cüce ve Kırmızı Işık-Yeşil Işık oynatır; hata = ölümcül olmayan darbe, kaçmak = o gün ölüm [Karar] |

## Yeni canavarlar

### 1. Stone Shark (zemin yüzücüsü) [Karar]
- **Mekanik:** Zeminden yavaşça çıkan yüzgeçle yüzer (aynı soda yüzer gibi), bir süre dolaşıp tekrar dalar. Her görünüşünde saldırmak zorunda değil; amaç korku. Görünen bölgede gürültü yapılırsa saldırır.
- **Hedef:** Bölgedeki en çok gürültü yapan oyuncu; bazen rastgele biri seçilir.
- **Uyarı (saldırı hazırlığı):** Hedefin altında zemin titrer/çatlar, ses artar (~1,5 sn).
- **Karşı oyun:** Görününce sessiz kal ve uzaklaş. Hazırlık sırasında hızlı hareket eden hedef kaçabilir; ıskalarsa balık geri dalar.
- **Uyarısız saldırı:** Balık göründükten sonra herkes ses yapmaya devam ederse titreşim uyarısı olmadan saldırabilir (ısrarlı gürültü cezası; süre/eşik GameBalanceProfile'da).
- **Saldırı:** Hedefin tam altından çıkar, ağzından kan fışkırır, oyuncuyu zemine çeker.
- **Hasar:** Ölümcül. Revive yok. Ceset 20–30 sn sonra balığın çıktığı yerde tükürülür (revive edilemez); eşya çantası düşer.
- **Model:** `StoneShark_Static.fbx` (rig'siz, statik; kesik gövde zeminden yükselir, ağzı açık). Çene animasyonu yok; ağız hareketi kan püskürtme efektiyle gizlenir.
- **Kod:** NoiseEvents dinleyicisi; yarıçap, gürültü eşiği, hazırlık süresi, kaçış hız eşiği, tükürme süresi GameBalanceProfile'a; NavMesh yerine zemine yapışık hareket.

### 2. Amber Scorpion (reçine akrebi) [Öneri]
- **Mekanik:** Oyuncuya sertleşen turuncu reçine atar; oyuncu donar ve ağır bir kehribar heykele dönüşür (konuşabilir, hareket edemez).
- **Karşı oyun:** Takım arkadaşı heykeli ağır parça gibi taşır ve kazmayla kırar. Reçine 45 sn sonra kendiliğinden çözülür; akrep o sırada uzaklaşır.
- **Hasar:** Doğrudan yok; donmuşken diğer canavarlar öldürebilir.
- **Model:** 6 bacaklı yassı gövde, kuyruk, reçine kesesi. Basit rig.
- **Eşyalar [Karar]:** Donan oyuncunun eşyaları (hotbar, taşıdığı numune) üzerinde kalır; heykel kırılınca ya da çözülünce hepsi yerinde durur.
- **Kabuk [Karar]:** Yarı saydam, köşeli (yumuşatılmış kristal) kehribar kabuk, tabansız. Oyuncu koştuğu pozda donuk kalır (animasyon durur), kabuk kısa sabit bir devrilme animasyonuyla (~0.5 sn, fizik yok) yan yatar. Donmuş oyuncunun kamerası hafif devrilir (~30° roll), bakış kontrolü çalışır, konuşabilir. Kazmayla kırılınca kırık parçalar saçılır.
- **Model (hazır):** `Assets/Models/Monsters/AmberScorpion/` içinde `AmberScorpion_Rigged.fbx` (8 bacaklı, 15 kemik), `ResinBlob.fbx` (mermi), `AmberShell.fbx`, `ResinShards.fbx`. Materyal `Resin_Amber` Unity'de transparent + hafif emisyon olacak.
- **Çözüldü:** 45 sn çözülme yeterli.

### 3. Neural Tick (kukla paraziti) [Öneri]
- **Mekanik:** Grup içindeki bir oyuncuya (özellikle parça taşıyana) yapışır, **WASD kontrolünü ele geçirir** ve onu çukura, suya ya da canavara yürütür. Kurban fare bakışını ve sesini korur.
- **Karşı oyun:** Takım arkadaşları kazmayla parazite vurur.
- **Hasar:** Doğrudan yok; ölümcül olan çevre.
- **Model (hazır):** `Assets/Models/Monsters/NeuralTick/NeuralTick_Rigged.fbx` + `NeuralTick_tex.png` (boyalı 512 px doku; yarı saydam çok bacaklı izopod, basit rig). Materyal Unity'de hafif transparent + emisyon.
- **Kod:** Ruh Değiştirici ile aynı "oyuncu girdisi" katmanını kullanır.

### 4. Disco Eye (hipnoz küresi) [Öneri]
- **Mekanik:** Asılı dönen ayna küre; bakış hattındaki oyuncuyu kendine doğru yürütür (çoğu zaman uçuruma).
- **Karşı oyun:** Yere bakmak, lambayı kapatmak (güvenli ama karanlık), takım arkadaşının görüş hattını kapatması.
- **Kural:** Yalnızca yürüyüşü çeker, kamerayı zorla döndürmez (mide bulandırır).
- **Hasar:** Doğrudan yok; ölümcül olan çevre.
- **Dans [Karar, kodlanmadı]:** Hipnotize olan oyuncu dans ederek küreye doğru sürüklenir (hız düşmez, ayak hareketi dansın parçası). Dans herkese görünür, takım arkadaşları durumu hemen anlar. Plan: `PlayerHealth` içinde senkron `Hypnotized` durumu; Mixamo dans klibi Hazmat avatarına bağlanır (klibi kullanıcı indirecek, indirilmezse koddan geçici sallanma); oyuncunun kendi kamerasında çok hafif ritmik sallanma, kamera serbest kalır. Hazmat avatarı oyuna bağlanınca yapılacak.
- **Baret lambası [Not]:** Baret lambası ileride el fenerine çevrilecek; "lambayı kapat" karşı oyunu o zaman fenere göre yeniden yazılır.
- **Model (hazır):** `Assets/Models/Monsters/DiscoEye/DiscoEye.fbx` + `DiscoEye_tex.png` (çok yüzeyli ayna küre, gözü topa gömülü, zincir). Hipnoz anında göz bebeği dokusu UV v-offset ile (+0.5) halka resmine geçer. Rig yok.

### 5. Anti-Gravity Foam (helyum baloncuğu) [Öneri]
- **Mekanik:** Yüzen şeffaf küreler; değen oyuncunun (ve taşıdığı parçanın) yerçekimini 15 sn tersine çevirir, tavana düşer; balon patlayınca düşer.
- **Karşı oyun:** Balonlardan kaçınmak; kazmayla ya da taşla patlatmak.
- **Hasar:** Tavan çarpması ve düşme hasarı verir ama öldürmez (en az 1 can bırakır).
- **Model (hazır):** `Assets/Models/Monsters/AntiGravityFoam/AntiGravityFoam.fbx` + `BubbleIridescence.png` (sabun baloncuğu küresi). Esneme/titreşim Unity shader'ında vertex wobble + squash/stretch ile yapılır; materyal transparent. Rig yok. `RunModifiers.Gravity` altyapısı hazır.
- **Kod:** Tavan çarpışması ve çıkış yolu test edilecek.

### 6. Acoustic Crystal (sesi yiyen küre) [Öneri]
- **Mekanik:** Gürültü olaylarını (koşma 8 m, kristal 12 m, taş 22 m) emerek büyür ve dar geçidi tıkar. Proximity voice gelince mikrofona da bağlanır.
- **Karşı oyun:** Sessiz kalmak (5 sn sessizlik küçültür), kazmayla kırmak. Tek yolu asla tamamen kapatmaz.
- **Hasar:** Yok; yol kapatır.
- **Model (hazır):** `Assets/Models/Monsters/AcousticCrystal/AcousticCrystal.fbx` + `AcousticCrystal_tex.png` (parlayan kristal küme, merkez çekirdek ve dikenler ayrı parçalar). Ses emdikçe çekirdek ve dikenler Unity'de ölçeklenerek büyür. Rig yok.

### 7. Alarm Lambası (eski adı Gossip Pyramid) [Karar: kullanıcı tasarımı]
- **Mekanik:** Helikopter gibi süzülür, en gürültülü oyuncuya yapışır ve aralıklı siren çalar. Her siren o oyuncunun konumunda büyük yarıçaplı bir gürültü olayıdır; diğer canavarları ona çeker. Alt tarafındaki lamba kırmızı-beyaz yanıp söner ve oyuncunun yerini görsel olarak da belli eder.
- **Karşı oyun:** Kırılgandır, kazmayla 1-2 vuruşta ya da taşla düşer (düzensiz uçtuğu için isabet zor). Sessiz kalınırsa 20-30 sn sonra ilgisini kaybeder. Atılan taş onu başka yöne çeker.
- **Hasar:** Yok; tehlikeyi yanındakilerin üstüne çeker.
- **Model (hazır):** `Assets/Models/Monsters/AlarmLamp/AlarmLamp.fbx` (kullanıcının Tripo alarm modeli: montaj kulakları silindi, ~0.55 m, 180° çevrildi: lamba aşağı bakar, korna önde). Parçalar: `AlarmLamp_Body`, `AlarmLamp_Detail` (gözler, direk, kuyruk, ayaklar), `AlarmLamp_Rotor` (4 kanat, Z ekseni), `AlarmLamp_TailRotor` (4 kanat, X ekseni). Rig yok. Kodda: lambaya spot ışık, flaş, siren sesi; rotorlar döner.

### 8. Sahte Misafir [Karar: kullanıcı tasarımı]
- **Mekanik:** Yalnız kalan oyuncunun yanına, o anda mağarada bulunan **başka bir oyuncunun kopyası** olarak gelir. Normal bir oyuncu gibi davranır; arkanı dönünce vurur.
- **Ayırt etme ipuçları:** Sırt numarası farklıdır (yanlış numara). Gerçek oyuncu başka yerdeyse aynı kişi iki yerde görünür. [Öneri] Baret lambası gecikmesiz/titrek, adımlar fazla düzenli, eşyaya ve parçaya dokunmaz.
- **Hasar:** Vuruş başına **30 can**, 4. vuruşta ölür [Karar].
- **Zayıflık:** Kazmayla **bir vuruşta kafası yok olur**, yerinde siyah bir duman bulutu ve iki parlayan göz çıkar (içinde bir hayalet varmış gibi); gerçek hâli ortaya çıkar [Karar]. [Öneri] Işığa uzun bakılırsa huzursuzlanıp çekilir.
- **Tek oyunculu:** Çıkmaz [Karar]. Co-op'ta en az 2 oyuncu gerekir (biri hedef, biri kopya kaynağı).
- **Model (hazır):** Hazmat oyuncu modeli aynen kullanılır (maske yok, kopya olduğu için aynı görünüm). `Assets/Models/Players/Hazmat/Hazmat_Rigged.fbx` içinde ayrıca kafasız gövde (`Hazmat_Body_Headless`, boyun kapaklı) var: ilk vuruşta normal gövde ve baret kapanır, kafasız gövde açılır; boyunda duman parçacık sistemi ve iki göz (emisyon) Unity'de efekt olarak eklenir.

### 9. Ruh Değiştirici [Karar: kullanıcı tasarımı]
- **Mekanik:** Yan yana duran iki oyuncunun (yaklaşık 5 m) girdilerini birbirine verir: A'nın klavye ve mouse'u B'nin bedenini sürer, B'nin ekranı kendi kamerasıyla A'nın mouse'uyla döner. **Kameralar değişmez.**
- **Uyarısızdır:** Sinsice havada süzülür, bir anda takas yapar. İki oyuncunun ekranına da "ruh değişti" mesajı gelir [Karar].
- **Süre:** 20-30 sn [Karar]. Biri ölürse ya da canavar öldürülürse erken biter.
- **Takas edilenler:** Hareket, bakış, zıplama, koşma, çömelme, vurma, taş atma, etkileşim. Hotbar seçimi ve menüler (Esc, F1) herkesin kendisinde kalır [Karar].
- **Bakış hızı sınırı:** Ekran başkası tarafından döndürüldüğü için mide bulandırmasın diye konur [Karar].
- **Karşı oyun:** [Öneri] Yarı saydam ve havada süzüldüğü için lamba ışığında seçilebilir; kazmayla 1-2 vuruşta kaçar ya da ölür; ışığa tutulunca takas yapamaz. Takastan sonra kaybolur (ya da en az 60 sn bekler).
- **Tek oyunculu:** Çıkmaz.
- **Model (hazır) [Karar]:** Yarı saydam denizanası (`Assets/Models/Monsters/RuhDegistirici/RuhDegistirici.fbx`, ~5 bin poligon, çan çapı 0,55 m, boy ~1,06 m, rig yok; kullanıcının Tripo asma lamba modeli, ipi silindi). Doku: `RuhDegistirici_tex.png` (renkli) ve `RuhDegistirici_tex_gray.png` (shader tint için gri). Materyal Unity'de transparent (alfa dokudan), emisyonlu; dokunaçlar shader vertex wobble ile sallanır.
- **Renk [Karar]:** Mor, mavi, beyaz arasında yumuşakça dalgalanır; renk çandan dokunaç uçlarına dalga gibi akar. Takas anında kısa süre beyaza patlar.
- **Takas efekti [Karar]:** Dokunaçlar uzanmaz. Takas sırasında iki oyuncunun göğsünden birer ışık hüzmesi (ruh) çıkıp birbirinin yerine uçar; hüzme renkleri oyuncuların palet renginden gelir. Efekt Unity VFX (trail/line). Açık: takas süresince ince bir bağ çizgisi kalsın mı?
- **Kod:** Sahiplik değişmez; girdi bir yapıyla karşı istemciye gider, `FirstPersonPlayer` onu okur. `Keyboard.current`/`Mouse.current` okuyan dosyalar (PlayerPickaxe, PlayerHotbar, PlayerInteractor, PlayerThrower, PlayerBallPlay...) tek bir girdi katmanına bağlanmalı.

## Beklemede
- **Maskot:** Listeden şimdilik çıkarıldı, sonra bakılacak [Karar].
- **Tuzak Bitki:** Sabit, yaklaşık 2,5 m'de vuran bekçi canavar. Paketteki modeller beğenilmedi; kullanıcı model araştıracak, fikir not edildi [Açık].

## Ortak altyapı ihtiyaçları
| İhtiyaç | Kullanan canavarlar |
| --- | --- |
| Oyuncu girdi katmanı (girdiyi başka kaynağa yönlendirme) | Ruh Değiştirici, Neural Tick |
| Oyuncuya özel yerçekimi çarpanı | Anti-Gravity Foam |
| Donma durumu (hareketsiz, taşınabilir) | Amber Scorpion |
| Gürültü olayı dinleyicisi | Acoustic Crystal, Alarm Lambası, Stone Shark |
| Görüş hattı kontrolü | Disco Eye, Sahte Misafir |
| Yönetmen bütçesine entegrasyon | Hepsi |

## Birleşim kombinasyonları (eğlence)
- Stone Shark + Neural Tick / Disco Eye: kontrol edilen oyuncu güvenli yerden yürütülür.
- Amber Scorpion + Anti-Gravity Foam: donmuş oyuncu tavana yükselir.
- Acoustic Crystal + Alarm Lambası: çığlıklar geçidi kapatır.
- Sahte Misafir + Ruh Değiştirici: aynı katta karıştırılmamalı (kimin kim olduğu anlaşılmaz hâle gelir).

## Sıradaki adımlar [Öneri]
1. Bu taslağı onayla; değişenleri işle.
2. Canavarları katlara dağıt (dikey dilim).
3. Oyuncu girdi katmanını kur (Ruh Değiştirici ve Neural Tick için).
4. Modelleri tek Blender betiğiyle üret (ilk dalga: Stone Shark, Alarm Lambası, Anti-Gravity Foam, Acoustic Crystal, Disco Eye: hepsi rig'siz).

## Update 2026-10-23: melee weapon system + Neural Tick attack
- Melee hits are now `IMeleeTarget.ServerMeleeHit(in MeleeHit)` (damage, attacker, position, weapon id). `MeleeWeapons` / `MeleeWeaponDef` hold reach, cooldown, noise and damage; the pickaxe is the only entry for now. Shovel, stick etc. become new entries. Monsters take hit points off instead of counting hits.
- Neural Tick: the carried player now attacks teammates. The victim is walked toward the nearest living teammate (via `CaveGenerator.NextWaypoint`, i.e. NavMesh on hand-designed floors, room doors elsewhere) and the host applies `tickAttackDamage` (12) every `tickAttackCooldown` (1.2 s) within `tickAttackRange`. With nobody within `tickSeekRange` it keeps the old behaviour (walk toward water, drops, monsters). The tick's collider ignores the victim's character controller so it no longer shoves the victim around.
