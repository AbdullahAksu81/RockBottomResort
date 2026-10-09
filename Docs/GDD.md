# Rock Bottom Resort: Paradise, Below — Game Design Document

**Sürüm:** 0.6 (çekirdek döngü, anahtar sistemi, dinamik zorluk ve geç check-out ücreti eklendi) · **Tarih:** 7 Ekim 2026 **Durum etiketleri:** **\[Karar\]** kesinleşti · **\[Öneri\]** önerildi, onay bekliyor · **\[Açık\]** henüz karar verilmedi

---

## 1. Genel Bakış

|  |  |
| --- | --- |
| **Oyun adı** | Rock Bottom Resort: Paradise, Below (önceki çalışma adı: Altın Madeni Simulator). Steam ve marka kayıtlarında çakışma kontrolü yapılacak \[Açık\] |
| **Tür** | Crafting-survival horror aksiyon |
| **Bakış açısı** | 3D birinci şahıs |
| **Görsel stil** | Low poly, Lethal Company ve Machine Party tarzı (karanlık, endüstriyel) |
| **Modlar** | Co-op (davet/lobi tabanlı) ve single player (ikincil mod) |
| **Oyuncu sayısı** | Maksimum 4 veya 6 **\[Açık\]**; ilk sürüm için 4 önerilir, kod değişkenle yazılır |
| **Platform** | PC (Steam) |
| **Geliştirme** | Tek kişi; Unity, Blender, Claude (MCP) · Windows · haftada 15-20 saat |
| **Hedef** | Ticari proje |

**Özet:** Gizemli bir tur şirketinden ücretsiz tatil kazanan sıradan insanlar, geldikleri adada köle olarak altın madeninde çalışmaya zorlanır. Katlı madende kazı yapıp canavarlardan, gazdan ve lavdan kaçarak günlük "konaklama bedelini" öder; tüm madenleri bitirerek eve dönmeye çalışır.

**Tema:** Sosyal adaletsizlik (kölelik, borç, sömürü) ile madenin altındaki doğaüstü gizemin karışımı.

---

## 2. Amaç ve Ana Döngü

**Nihai amaç \[Karar\]:** Eve dönmek. Eve dönmek, bütün madenleri bitirmektir: oyuncular bütün madenlerin en alt katındaki hedeflere ulaşırlar. Dönüş için bir ödeme yapılmaz.

**Günlük döngü**

1. Sabah: Oyuncular topluca asansöre biner ve birlikte karar verdikleri kata iner.
2. Gün içi: Labirent katta taş kazar, altın ve eşya toplar; canavarlar ve tehlikelerle uğraşır; kat çıkışını arar.
3. 16:00'dan itibaren alarmlar çalar; 18:00'de asansör kalkar.
4. Gün sonu: Asansör oyuncuları otel lobisine çıkarır. Her oyuncu kendi parasından günlük kirayı (konaklama bedeli) öder.
5. Kalan para lobide harcanır: resepsiyondan (mağaza) ekipman ve mermi, minibardan yemek alınır; ihtiyaç halinde borç alınır ya da verilir. Gün odada dinlenerek kapanır.

**Para bireyseldir \[Karar\].** Ilerleme (madenleri bitirmek) ortaktır, ekonomi (kira, borç, kurtarma ücreti) bireyseldir. Bu, "takım olarak kurtul ama kendi cebini koru" gerilimini kurar.

---

## 3. Oynanış Sistemleri

### 3.1 Kazı

- Başlangıç ekipmanı: kazma ve kılıç **\[Karar\]**.
- Her kat labirent yapısındadır; labirent sabittir, duvar ve zemin kazılamaz. Yalnızca yerlerde ve duvarlarda bulunan **taşlar** kırılır **\[Karar\]**.
- Taşlardan çıkabilecekler **\[Karar\]:** altın, değerli taşlar, yeni eşyalar, yemekler, canavarlar (örümcek), tehlikeler (gaz, lav, su).
- Taşın görünüşü, sesi veya çatlağı içindekine dair ipucu versin, böylece sürpriz haksız hissettirmez **\[Öneri\]**.
- Kazma sesi canavarları çekebilir **\[Öneri\]**.
- Kazılan altını **toplayan alır \[Karar\].**

### 3.2 Enerji

- Kazdıkça enerji azalır; yemekle kazanılır **\[Karar\].**
- Enerji bitince oyuncu kazamaz ve savaşamaz **\[Karar\].**
- Yemek hem satın alınır hem bulunur; ucuz/az enerjili ve pahalı/çok enerjili çeşitler vardır, bazı yemekler bozulabilir **\[Karar\].**
- Enerji azalırken kademeli uyarılar (ekran kararması, nefes sesi) **\[Öneri\].**

### 3.3 Işık ve Ekipman

- Lambalar sınırlı enerjiye sahiptir **\[Karar\].**
- Ekipmanlara sağlık/dayanıklılık eklenebilir **\[Karar\].**

### 3.4 Silahlar

- Kılıç, tabanca, tüfek, bomba **\[Karar\].**
- Tabanca ve tüfek mermisi az ve pahalıdır **\[Karar\].**
- Silahlar "son çare" olarak kalmalı, korku kıtlıktan gelmeli **\[Öneri\].**

### 3.5 Ekonomi, Kira ve Borç

- Günlük ödeme ve kira aynı kalemdir (hikâyede "konaklama bedeli"): **her oyuncu gün sonu günlük kirayı öder \[Karar\].**
- Kira her 3 günde bir yükselir **\[Karar\].**
- Oyuncular birbirine **altın, yemek ve borç** verebilir **\[Karar\].**
- Parası yetmeyen oyuncu borç isteyebilir; single player'da borç tefeciden yüksek faizle alınır **\[Karar\].**
- Borç bulunamazsa oyuncu hapse düşer **\[Karar\].**

### 3.6 Gün, Saat ve Asansör

- Bir oyun günü **15-20 gerçek dakikadır; saat gerçek zamanlıdır \[Karar\].**
- **Alarm 16:00'da başlar ve her 30 dakikada bir çalar \[Karar\].**
- Asansör **18:00 olmadan yukarı çıkmaz.** Olumlu oy çıksa bile 18:00'de çıkar **\[Karar\].**
- 18:00 sonrası olumsuz oylamada asansör belli bir süre daha kalır, ancak **canavarlar asansördekilere de saldırır \[Karar\].**
- Oylamada eşitlik olursa asansör çıkar; asansördeki oyuncular bir tuşla oy verir **\[Karar\].**
- 18:00'den sonra asansörde olmayan canlı oyuncu hapse düşer **\[Karar\].**
- Asansörde büyük bir **makineli tüfek** vardır; aşırı ısınma süresi vardır, 17:00'den sonra erişilebilir **\[Karar\]** (alarm saatleri değiştiği için bu saat gözden geçirilecek).
- Bekleme süresi her olumsuz oyda uzatılabilir mi, canavar baskısı her turda artar mı? **\[Açık/Öneri: artsın\]**
- Labirent boyutu: en uzak noktadan asansöre dönüş süresi yaklaşık 2-2,5 gerçek dakikayı geçmemeli **\[Öneri\].**

### 3.7 Kat Seçimi ve Kat Çıkışı

- Herkes aynı katta kazar; sabah topluca asansöre binip **ortak karar verdikleri kata** inerler **\[Karar\].**
- Bir alt kata inebilmek için katın labirentinde **kat anahtarı bulunmalıdır \[Karar\]** (ayrıntılar: Bölüm 3.10).
- Anahtarı bir gardiyan canavar korusun **\[Öneri\].**
- Anahtar bulunup asansörle yukarı çıkarılırsa alt kat **ertesi gün** seçilebilir olur **\[Karar\].**
- Aynı kata dönüldüğünde labirent aynı kalmalı (tohum/seed ve konum kaydı) **\[Öneri\].**

### 3.8 Ölüm ve Canlandırma

- Başka bir oyuncu ölen oyuncunun yanına gelip **5 saniyede canlandırabilir \[Karar\].**
- Canlandırılmayan oyuncu günü **0 kazançla** tamamlar; birikmiş parası varsa kira ondan kesilir **\[Karar\].**
- Ölü oyuncu 18:00'de asansörde değilse, asansör çıkınca yukarıda doğar ama gün boyu kazandığı paradan mahrum kalır **\[Karar\].**
- Ölen oyuncu eşyalarını ve altınını düşürür; bunlar cesedin yanındaki **kayıp çantada** kalır **\[Karar\].**
- Aynı gün başka oyuncu çantayı alabilir ya da ölüyü canlandırabilir **\[Karar\].**
- Ertesi gün aynı kata inilirse çanta yerinde durur, sonrasında kaybolur **\[Karar\].**
- Her sabah ücretsiz temel kazma ve kılıç verilir **\[Karar\].**
- Çantayı ertesi gün **kimin alacağı \[Açık\]:** sahibi mi, herkes mi? Öneri: sahibi.
- Canlanan oyuncu düşük can ve enerjiyle kalkar; canavar hasarı canlandırmayı keser **\[Öneri\].**
- Denge kuralı: Ölmek, geride kalıp hapse düşmekten daha avantajlı olmamalı; aksi halde oyuncular 17:55'te bilerek ölmeyi seçer. Çözüm: asansörde olmayan herkesten **geç check-out ücreti** alınır (bkz. 3.10) **\[Karar\].**

### 3.9 Hapis

- Hapse düşen oyuncu **1 gün oyun dışı** kalır; parası yetse bile **\[Karar\].**
- Diğer oyuncular ertesi gün ücret ödeyerek kurtarabilir; yoksa hapis sürer **\[Karar\].**
- Hapisteki oyuncunun yükü kalanlara biner; bu bilinçli bir teşviktir: daha çok oyuncu daha çok kazanç demektir **\[Karar\].**
- Hapisteki oyuncu için bir görev veya mini oyun tasarlanabilir; ölü oyuncu da aynı sistemi kullanabilir **\[Öneri\].**
- Denge kuralı: kurtarma ücreti, hapistekinin beklenen günlük kazancından ve oluşan ek kira yükünden düşük olmalı **\[Öneri\].**

### 3.10 Çekirdek Döngü ve Denge

**Üç katmanlı döngü \[Karar\]**

| Katman | Döngü |
| --- | --- |
| **Dakikalık (kazı)** | Kaz → taştan altın, değerli taş, eşya, yemek ya da örümcek çıkar → enerji azalır → savaş ya da yemek ye → kazmaya devam et |
| **Günlük (15-20 dk)** | Sabah asansörle oyla ve kat seç → kaz, anahtarı ara → 16:00'dan sonra alarmlar → 18:00 asansör → lobide kira (konaklama bedeli) → resepsiyon ve minibar → oda |
| **İlerleme** | Kira 3 günde bir artar → daha çok kazanmak gerekir → anahtarla alt katlara ve yeni madenlere inilir → daha tehlikeli ama daha kazançlı |

**Kat anahtarı \[Karar\]**

- Alt kata inmek için bir **anahtar** bulunur; **anahtarı bulan oyuncu taşır.** Anahtar asansörle yukarı çıkarılırsa alt kat ertesi gün seçilebilir olur.
- Taşıyıcı ölürse anahtar **kayıp çantaya** düşer. Yukarı çıkarılamazsa kat açılmaz.
- **Anahtar kaybolursa** (taşıyıcı ölür, hapse düşer ya da asansörü kaçırırsa) ertesi gün **orijinal yerine geri gelir** (kalıcı kilitlenme olmaz) **\[Karar\].**
- Anahtarın orijinal noktası gardiyan bölgesidir; geri geldiğinde gardiyan yeniden başındadır **\[Öneri\].**
- Aynı gün başka bir oyuncu anahtarı çantadan alıp asansöre yetiştirirse kat o gün açılır **\[Öneri\].**
- Anahtar başka bir oyuncuya devredilebilir **\[Öneri\].**
- Taşımanın bir bedeli olur: taşıyan yavaşlar ya da eli meşgul olur (kazma veya silahtan birini bırakır) **\[Öneri\].**
- Bu yapı işbirliği ve ihanet için alan açar: anahtarı kimin taşıyacağı, taşıyıcının 18:00'de asansörde olup olmayacağı günün asıl gerilimidir.

**Gizli dinamik zorluk \[Karar\]**

- Kira kaybetme sarmalını önlemek için zorluk oyuncuya hissettirilmeden ayarlanır: hapisteki ya da kazancı düşük oyuncunun altın ve değerli taş çıkarma olasılığı yükseltilir.
- Taşın içeriği, kırıldığı anda **host'ta kıran oyuncunun durumuna göre** belirlenir; labirent herkes için aynı kalır **\[Öneri\].**
- Ayar **kısa vadeli kazanca değil, kira karşılama durumuna** (borç, hapis, birkaç günlük trend) bağlanır ve **kademeli** olur; böylece bilerek düşük kazanarak sömürülemez **\[Öneri\].**
- Ayarın **tavanı** vardır: oyuncuyu batmaktan kurtarır, zenginleştirmez **\[Öneri\].**
- Hiciv bağlantısı: Buck bunu "Misafir Sadakat Programı" olarak anons edebilir, kimin ne aldığını hiç söylemez **\[Öneri\].**

**Geç check-out ücreti \[Karar\]**

- 18:00'de asansörde olmayan herkes (geride kalan canlı ya da canlandırılmamış ölü oyuncu) **geç check-out ücreti** öder.
- Genel ilke: **ölmek asla geride kalmaktan avantajlı olmamalıdır.** Ölen oyuncunun kayıp geliri artı ücret, hapsin toplam bedelinden az olmamalıdır **\[Karar\].**
- Ücret ve gizli dinamik yardım **aynı denklemde birlikte** dengelenir; aksi hâlde borç sarmalı yeniden başlayabilir **\[Öneri\].**
- Sayılar Prototip 0 sonrasında dengelenir **\[Açık\].**

**Günün orta kısmı \[Öneri\]** (taslak, detaylandırılacak)

- **Anahtar arayışı:** Günün asıl yönlendiricisi; "biraz daha kazayım mı, anahtarı mı arayayım?" kararı.
- **Zengin damarlar:** Çok altın verir, ama gürültülü kazıldığı için canavar çeker.
- **Gardiyan bölgeleri:** Ödül ve risk yüksek.
- **Çevre tehlikeleri:** Zehirli gaz, lav, yer altı suyu.
- **Kısa süreli olaylar:** Örneğin Buck'tan "Happy Hour: kazı hızınız bugün iki katı" duyurusu; yan etkisi sonradan çıkar (enerji de iki kat hızlı biter).
- **Rol dağılımı:** Lamba taşıyan, kazan ve savaşan oyuncular doğal olarak ayrışır.
- **Kazı ödül çeşitliliği \[Karar\]:** Taşların boyutu, kırılma süresi ve sesli ipuçları (bazı taşlar belli bir ses çıkarır) risk ve ödülü oyuncuya okutur.
- **\[Açık\]:** Orta kısım için olay listesi, sıklıkları ve günün hangi anına yerleşecekleri.

---

## 4. Dünya ve İlerleme

- Final sürümde **5 maden, her madende 5 kat** vardır (toplam 25 kat) **\[Karar, sayılar tartışılabilir\].**
- Yeni maden, bir önceki madenin **en alt kattaki hedefine ulaşılınca** açılır **\[Karar\].**
- Katların kaynakları sınırlıdır; bir süre sonra daha derine inmek gerekir **\[Karar\].**
- Kat yenilenmesi **\[Açık\]:** biten katın kaynağı yenilenir mi? Hedef "en alta ulaşmak" olduğu için yenilenmeme daha tutarlı görünüyor.
- Kampanya süresi tahmini: kat başına 1-2 gün varsayımıyla 25-50 oyun günü, yaklaşık 8-17 saat oynanış **\[Tahmin\].**

---

## 5. Madenler (Taslak)

| # | Maden | Tema | Ana tehlikeler | Ödül |
| --- | --- | --- | --- | --- |
| 1 | **Yüzey Ocağı** | Eski, ahşap destekli, fenerli maden | Küçük göçükler, basit sular, zayıf canavarlar | Düşük (öğrenme) |
| 2 | **Zehirli Galeriler** | Kükürtlü, sarı dumanlı tüneller | Zehirli gaz, maske/filtre yönetimi | Orta |
| 3 | **Sulu Mağaralar** | Su basmış, yankılı, yer altı gölleri | Yer altı suları, kayganlık, sudan gelen canavarlar | Orta-yüksek |
| 4 | **Kızıl Derinlik** | Lavlı, sıcak, kızıl ışıklı | Lav, aşırı sıcak, ateşten doğan canavarlar | Yüksek |
| 5 | **Eski Kent** | Madenin altında gömülü kadim uygarlık | Doğaüstü varlıklar, kaybolma, mantıksız mimari | En yüksek |

Her maden belirli bir ekipman türünü anlamlı kılabilir (gaz maskesi, pompa, ısı kalkanı). İlk madenler kısa, sonrakiler uzun olabilir.

---

## 6. Canavarlar

| Tür | Davranış | Not |
| --- | --- | --- |
| **Örümcekler** | Taşlardan çıkar, basit ve zayıf, sürü halinde | Prototipte ilk canavar **\[Öneri\]** |
| **Gardiyanlar** | Belli bir bölgeyi korur | Kat çıkışının bekçisi olabilir **\[Öneri\]** |
| **Gezici iskeletler** | Oyunculara saldırır; ses/ışığa gelir | 16:00 sonrası artar, 18:00 sonrası saldırı dalgasını oluşturur **\[Öneri\]**; eski kaçırılmış madenciler olabilir |

Canavar çeşitliliği ve her madene özgü yaratıklar sonraki aşamada tasarlanacak.

---

## 7. Karakterler

- Oyunda farklı karakterler vardır; her birinin arka plan hikâyesi vardır ve oynanış özellikleri bu hikâyeden doğar **\[Karar\].**
- Hepsi **sıradan insanlardır:** gizemli tur şirketinin çekilişinde ücretsiz tatil kazanıp adaya gelmişlerdir (bkz. Bölüm 8). Her karakterin çekilişe neden katıldığı ve neden bir tatile ihtiyaç duyduğu, hem hikâyesini hem özelliklerini belirler **\[Öneri\].**
- Co-op'ta **aynı karakter iki kez seçilemez \[Karar\].**
- Karakter sayısı prototip aşamasında netleşecek **\[Açık\].** Aşağıdaki liste taslaktır.
- Her güçlü özelliğin bir zayıflığı olur **\[Öneri\].**

**Karakter taslakları (değişebilir)**

| Karakter | Tatile nasıl geldi? | Güçlü yanlar | Zayıflıklar |
| --- | --- | --- | --- |
| **Tamirci usta** | Yıllardır tatil yapmamış, atölyesi zor durumda. Çekiliş kuponunu müşterisinden hediye aldı. | Yüksek can, çok taşır, ekipman onarımı ucuz | Yavaş kazar, 18:00'de asansöre yetişmekte zorlanır |
| **Hırsız** | Kuponu bir başkasının cebinden çaldı; tatili hak etmediğini kendisi de biliyor. | Hızlı, sessiz, tehlikeyi erken sezer | Düşük can; kapalı yer ve hapis korkusu (hapiste paniğe kapılır) |
| **Emekli asker** | Doktoru ve ailesi "artık dinlen" dedi, kuponu ona aldılar. | Ateşli silah ve tüfek ustalığı, mermi tasarrufu, sakin | Gürültü ve patlama sesleri onu tetikler; bomba kullanırken panikler |
| **Hemşire** | Uzun vardiyalardan tükenmiş, ilk kez tatile çıkıyor. Kuponu iş yerindeki çekilişten kazandı. | Canlandırmayı hızlı yapar, yemek ve ilaç eşyalarından daha çok fayda alır | Enerjisi hızlı düşer, savaşta zayıf |
| **Gezi yazarı** | Tatil broşürü yazmayı meslek edinmiş; çekilişteki vaatlerin "fazla iyi" olduğunu daha ilk gün sezdi. | Yönünü kaybetmez, kısayol ve altın damarı sezgisi | Zayıf bünye, az taşır, savaşta etkisiz |

**Yedek fikirler (listeye sonradan eklenebilir):** aşçı (yemekten fazla enerji alır, yemek geç bozulur), borçlu esnaf (tefeciden daha ucuza borç alır), eski sporcu (hızlı ve dayanıklı, ama enerji ihtiyacı yüksek).

**Tasarım notları \[Öneri\]**

- Hemşirenin hızlı canlandırması, 5 saniyelik canlandırma kuralını (Bölüm 3.8) takım rolüne dönüştürür.
- Hoparlörden duyulan patron sesi karaktere özel hitaplar kullanabilir ("Sayın Hemşire, paketinize ek bir vardiya eklenmiştir!"), böylece hikâye ve karakter birbirine bağlanır.
- Başlangıç için 4-5 karakter yeterlidir. Bu karakterlerin özellikleri dengelenirken kimsenin "en iyi karakter" olmaması hedeflenir.

---

## 8. Hikâye

**Çekirdek fikir \[Karar\]:** Oyuncular gizemli bir tur şirketinden **ücretsiz tatil kazanır.** Geldikleri adada köle olarak madende çalışmaya zorlanırlar. **Eve dönmek oyunu bitirmektir.**

**Hikâye ve mekanik bağlantısı \[Öneri\]**

- **Kira = konaklama bedeli.** Kira artışı "sezon farkı", borç "ek hizmet ücreti" gibi sunulur. Tatil paketinin küçük harfli koşulları, borç ve kira sisteminin hikâyedeki açıklamasıdır.
- **Görünmez patron = tur şirketi \[Karar: patron görünmezdir\].** Sesi hoparlörden duyulur: neşeli, pazarlamacı, tehditkâr bir ton ("Tatil keyfinizi uzatmak için paketinize yeni bir hizmet eklendi!"). Bildirimler, faturalar ve duyurular anlatı aracıdır.
- **Karakterler sıradan insanlardır.** Her karakterin çekilişe neden katıldığı ve neden bir tatile ihtiyaç duyduğu, arka plan hikâyesini ve oynanış özelliklerini besler.
- **Madenin gizemi.** Şirketin asıl amacı altın değil, en derindeki kadim şeydir; altın masrafı karşılayan bir bahanedir. Sosyal (sömürü) ve doğaüstü (madenin sırrı) çizgi tek hikâyede birleşir.
- **İskeletler.** Önceki "tatilciler" olabilir: tatil kıyafetli, solmuş iskeletler. "Bu daha önce de oldu" hissini verir.
- **Final.** Eve dönüş sahnesi (iskele, tekne ya da havaalanı).

**Opsiyonel bükülme \[Açık\]:** Eve dönenler son sahnede yeni bir "ücretsiz tatil" çekilişi görür; dönüşün gerçek mi, döngü mü olduğu sorusu açık kalır. Birden fazla son sorusunu da bu çözebilir. Şimdilik karar verilmedi.

**Birden fazla son \[Açık\].** İlk sürümde tek son yeterli.

**Anlatı araçları \[Öneri\]:** Madenlerde bulunan notlar, önceki tatilcilerin izleri, tefeci/gardiyan/tamirci NPC'leri, gün sonu olayları ve hoparlör duyuruları.

**Görsel kimlik notu \[Öneri\]:** Tatil broşürü estetiği (parlak renkler, plastik çiçekler, hoş geldin tabelaları) ile karanlık, endüstriyel maden arasındaki zıtlık kimliği güçlendirir. Asansör girişinde "Tatil Köyü Maden Turu" gibi tabelalar ucuz ve etkili bir ayrıntıdır.

### 8.1 Mekân: Tekne ve Otel Lobisi \[Karar\]

- **Açılış sahnesi tekne:** Oyuncular teknede toplanır (ilk lobi). Hepsi hazır olunca tekne adaya yanaşır ve oyuncular tatil köyünün otel lobisine girer. Tekne bir daha görünmez; dönüş ancak oyun bitince mümkündür.
- **Otel lobisi gün sonu merkezidir:** Her gün sonunda oyuncular burada toplanır.
  - **Resepsiyon = mağaza** (ekipman, mermi, yükseltmeler; borç ve kurtarma ücreti işlemleri de burada yapılabilir \[Öneri\]).
  - **Minibar = yemek satışı.**
  - **Oda = gün sonu dinlenme** (gün kapanışı, kira ekranı ve ertesi güne hazırlık).
  - Asansör girişi ("Tatil Köyü Maden Turu" tabelası) lobidedir; sabah buradan inilir.
- **Tatil bilekliği \[Öneri\]:** Herkes çıkarılamayan "her şey dahil" bileklik takar; para, borç ve hapis durumu bileklikte görünür.

### 8.2 Kira, Yenilikler ve Patron Üslubu \[Karar\]

- **Ada tatili çerçevesi:** Ücretsiz tatil bir ada tatilidir. Kölelik, oyunculara "yeni bir deneyim, yeni bir etkinlik" olarak sunulur; şirket hiçbir zaman "kölelik", "hapis" ya da "ölüm" demez.
- **Kira = konaklama bedeli.** Kira her 3 günde bir artar ve artış, hoparlörden duyurulan "yeniliklerle" gerekçelendirilir. Bu yeniliklerin çoğu işe yaramazdır; ücrete "önemsiz bir güncelleme" olarak yansıtılır. Örnek: *"Merhaba değerli misafirler, sizin rahatınız ve mutluluğunuz için tüm gücümüzle çalışıyoruz. Duşunuzu sıcak suyla yapabilirsiniz. Bu yenilik konaklama ücretinize önemsiz bir güncelleme olarak yansıyacaktır."*
- **İlk geliş anonsu (örnek):** *"Merhaba değerli misafirlerimiz, yarın eşsiz bir macera sizi bekliyor. Adamızdaki eşsiz madenlerde unutamayacağınız deneyimler sizi bekliyor."*
- **Patron sesi:** Portal 2'deki Cave Johnson'dan yalnızca ilham alınır (birebir replik, ses veya karakter kopyası yoktur). Üslup: karizmatik, esprili, kurumsal, nazik ama şakaların altında tehditkâr. Patronun kendi adı, imza cümlesi ve sesi olacaktır.
- **Üslup ilkeleri \[Öneri\]:** Maske zamanla düşer (ilk günler nazik, kira arttıkça tehdit belirginleşir). Karaktere özel hitaplar kullanılır. Euphemism sözlüğü: madencilik "Altın Keşif Etkinliği", hapis "Sessiz Kanat", ölüm "erken check-out", borç "Esnek Ödeme Planı", iskeletler "kalıcı misafirlerimiz".
- **Kira ekranı \[Öneri\]:** Kalem kalem otel faturası gibi tasarlanır; her 3 günde bir yeni bir kalem eklenir.
- **Yeniliklerin sahnede izi \[Öneri\]:** Anonsta duyulan yenilikler lobide ve madende görünür (boş havuz, çalışmayan duş, asansör müziği, memnuniyet anketi kutusu); bazıları küçük yan etkiler taşıyabilir.
- **Ses üretimi \[Açık\]:** Ticari projede patron için ses oyuncusu ya da lisanslı ses çözümü gerekir.

### 8.3 Patron: Buck Vale ve Anons Havuzu \[Karar\]

- **Ad:** Mr. Buck Vale, tur şirketinin görünmez patronu. Yalnızca hoparlörden duyulur. "Buck" hem klişe bir Amerikan şirket müdürü ismidir hem de "dolar" anlamına gelir; "The buck stops here" kalıbı nadir ve doğru anlarda kullanılabilir \[Öneri\].
- **İmza cümlesi:** *"Enjoy your stay. Indefinitely."* Her anonsun sonunda tekrar eder; bazı anonslarda ilk kelime duruma göre değişebilir (ör. "Enjoy your rest. Indefinitely.") \[Öneri\].
- **Dil:** Oyun yurtdışı odaklı olduğu için tüm anonslar önce İngilizce yazılır; Türkçe yerelleştirme sonradan eklenir \[Karar\].
- **Üslup kuralları \[Öneri\]:**
  - Hiçbir anons açık tehdit içermez; her şey sıradan bir hizmet duyurusu gibi okunur, tehdit ancak ikinci okumada fark edilir.
  - Maske zamanla düşer: ilk günlerde nazik ve neşeli, kira arttıkça ironik ve baskıcı.
  - "Buck" şakası ve "buck stops here" kalıbı aşırı kullanılmaz.
  - Karaktere özel hitaplar kullanılabilir (bkz. Bölüm 7).

**Anons havuzu (taslak, İngilizce) \[Öneri\]**

| Durum | Örnek anonslar |
| --- | --- |
| **Tekne: varış** | "Good morning, valued guests! This is Buck Vale, your host. Please keep your hands inside the vessel and your expectations firmly at ground level. Enjoy your stay. Indefinitely." / "Welcome aboard! Your luggage has been taken to a safe place. You won't be needing it. Enjoy your stay. Indefinitely." |
| **Otel lobisi: ilk giriş** | "Welcome to paradise! Please accept your complimentary wristband. It's all-inclusive, and it does not come off. Enjoy your stay. Indefinitely." / "Tomorrow, our world-class mines will be yours to explore. No experience necessary, no refunds available. Enjoy your stay. Indefinitely." |
| **Kira artışı (3 günde bir)** | "Our new heated showers are fully operational! Water temperature may vary. This improvement will be reflected in your accommodation fee as a minor adjustment. Enjoy your stay. Indefinitely." / "We've installed a pool! It's currently empty, but the potential for happiness is enormous. That potential is billed daily. Enjoy your stay. Indefinitely." / "Thanks to your feedback, we've added soothing elevator music. You didn't give any feedback, and that's why it's soothing. Enjoy your stay. Indefinitely." |
| **Sabah, asansöre biniş** | "Rise and shine! The mines are open and the day is yours. Not literally, but we appreciate your enthusiasm. Enjoy your stay. Indefinitely." / "Today's forecast: sunshine up top, opportunity below. Please dress for opportunity. Enjoy your stay. Indefinitely." |
| **16:00 / 17:30 alarmı** | "Dinner approaches, dear guests. Late arrivals may find the buffet closed, and the staff... hungry. Enjoy your stay. Indefinitely." / "A friendly reminder: the elevator departs at six sharp. Guests who prefer to stay on the premises should know we love having them. Enjoy your stay. Indefinitely." |
| **18:00: asansör kalkıyor / olumsuz oy** | "The elevator is now departing. Departures are final, as are arrivals. Enjoy your stay. Indefinitely." / "I see the vote was not unanimous. Democracy is wonderful. The creatures downstairs are very democratic too. Enjoy your stay. Indefinitely." |
| **Hapis (Sessiz Kanat)** | "One of our guests has chosen to extend their rest. Their rest fee will be shared fairly among their friends. Enjoy your stay. Indefinitely." / "Our Quiet Wing is now at capacity... plus one. We appreciate your understanding and your payment. Enjoy your stay. Indefinitely." |
| **Ölüm (erken check-out)** | "A guest has checked out early. We're sorry to see them go, and their personal belongings have been transferred to our Lost and Found. Enjoy your stay. Indefinitely." / "Tragedy strikes the best resorts. Fortunately, we can offer the rest of you a 0% discount on grief. Enjoy your stay. Indefinitely." |
| **Yeni maden açılması** | "Congratulations! You've been upgraded to a deeper, richer, more expensive experience. Enjoy your stay. Indefinitely." |
| **Borç (Esnek Ödeme Planı)** | "I see you're short on funds. Not to worry, our Flexible Payment Plan has no end date. Enjoy your stay. Indefinitely." |
| **Kira itirazı (nadir)** | "Your comfort is my responsibility. The buck stops here. Billing, however, is handled separately. Enjoy your stay. Indefinitely." |

Not: Bu liste ilk taslaktır; anons sayısı, seviyelendirme (hangi gün aralığında hangi ton) ve ses kaydı kararları Prototip 0 sonrasında netleşir.

### 8.4 Ton ve Görsel Kimlik \[Karar\]

**Tür ve ton \[Karar\]:** Kara komedi ve hiciv yüklü co-op hayatta kalma korku oyunu. Referans çizgisi Portal 2'deki Cave Johnson ve Aperture Science'tır: şirketin parlak vaatleri ile tesisin derinliklerindeki karanlık, korku ve gerilim arasındaki çelişki oyunun ana motoru olur.

**Hiciv ve korku dağılımı \[Karar\]**

- **Tekne ve otel lobisi hiciv yüklüdür:** Kurumsal dil, euphemism'ler, kalem kalem fatura, tabelalar ve Buck Vale'in anonsları burada yoğunlaşır. Oyuncu burada güler, rahatlar, hatta Buck'ı sever.
- **Madenlerde sahte dünyanın arkası görülür:** Korku, karanlık ve gerilim ciddi kalır; canavarların kendisi komik değildir. Mizah madene yalnızca anonslar, tabelalar ve dekor yoluyla sızar.

**İki görsel dünya \[Öneri\]**

| | Broşür dünyası (tekne, lobi) | Gerçek dünya (maden) |
| --- | --- | --- |
| **Renk ve ışık** | Parlak, doygun, plastik görünümlü; pastel turkuaz, sarı ve mercan tonları | Soluk, kirli, paslı; tek ışık konisi ve derin gölgeler |
| **Estetik** | 60'lar-70'ler tatil afişi havası, plastik çiçekler, güneşli hoş geldin panoları | Lethal Company ve Machine Party'ye yakın karanlık, endüstriyel low poly |
| **Ses** | Neşeli lift müziği, tatil jingle'ları | Müzik yok; ortam sesi, uzak yankılar, damlayan su |
| **Hissi** | Fazla temiz, fazla parlak, fazla düzenli | Terk edilmiş, bakımsız, tehlikeli |

Asıl etki iki dünya birbirine karıştığında doğar: madenin içinde solmuş bir "Welcome!" tabelası, paslı duvarda gülümseyen bir maskot, tatil gömleği giymiş iskeletler.

**Broşür dünyası maden derinleştikçe çözülür \[Öneri\]**

| Maden | Broşür dünyasının durumu |
| --- | --- |
| **Yüzey Ocağı** | Hâlâ yarı bakımlı: "Maden Turu" tabelaları düzgün, fenerler yeni, şirket görünür. |
| **Zehirli Galeriler, Sulu Mağaralar** | Tabelalar solmuş, boyalar soyuluyor; eski misafirlerin eşyaları görünmeye başlar. |
| **Kızıl Derinlik** | Broşür estetiği neredeyse yok; tatil gömlekli iskeletler, yarım kalmış "Hoş geldiniz" panoları. |
| **Eski Kent** | Şirketin asıl sırrı: logo binlerce yıllık taşlarda da vardır; şirket yeni değil, bu işi çok eski zamandan beri yapıyor. |

**Anlatı araçları \[Öneri\]:** Önceki misafirlerin yarım kalmış günlükleri, otel defterine yazılmış yorumlar, kullanılmamış kuponlar ve Buck Vale'in çok daha eski, daha acemi ve daha içten eski anons kayıtları. Hikâye oyuncuya anlatılmaz, bulduklarıyla çözdürülür.

**Maskot \[Öneri\]:** Şirketin gülümseyen bir maskotu (örneğin altın külçesi şeklinde) olabilir. Lobide sevimlidir, madende yıpranmış hâlde çıkar ve her yerde oyuncuyu izler. Buck Vale'in sesine bir yüz verir ve ucuz, etkili bir görsel motiftir.

**Ses ve geçiş \[Öneri\]**

- Asansör kapısı kapanınca lobinin neşeli müziği kesilir ve maden sessizlikle karşılar; gün sonu yukarı çıkarken müzik geri gelir. Bu geçiş hem rahatlama hem rahatsızlık hissi verir.
- Lobi bilerek fazla temiz ve parlak tutulur; yorgun ve kanlı bir günün ardından lobiye dönüş, kontrastın kendisini komik ve tedirgin edici yapar.

**Buck Vale'in madendeki anonsları \[Karar\]**

- Buck Vale madende de bazen duyulur, ancak lobiye kıyasla çok daha az anons yapılır.
- Anonslar olaylara bağlanır \[Öneri\]: 16:00 ve 17:30 alarmları, 18:00 asansör çağrısı, bir oyuncunun ölümü, katın bitmesi, yeni madenin açılması. Rastgele anonslar çok nadirdir (günde en fazla bir iki).
- Ses kalitesi derine indikçe düşer \[Öneri\]: ilk katlarda net, sonra cızırtılı ve kesik, çok derinlerde yarım kalan anonslar ya da eski kayıtlar. Zaman zaman hoparlör tamamen susar ve sessizlik fark edilir.
- Madendeki anonsların tonu lobiye göre daha uzak, kısa ve soğuktur. Mizah canavardan değil, anonsun yerinden doğar (ör. canavar saldırısı sırasında gelen kibar bir "Please remain calm" anonsu).

**Görsel üretim ilkesi \[Öneri\]:** Low poly Blender ile tek kişilik ekip için en uygun yöntemdir. Düşük çözünürlüklü dokular ve sis ile kimlik kazanılır. İlk aylarda gri kutularla çalışılır; görsel kimlik mekanik eğlenceli olduktan sonra uygulanır (bkz. Bölüm 9).

---

## 9. Görsel ve Ses

- Low poly, karanlık, endüstriyel atmosfer; sınırlı ışık ve ses odaklı korku **\[Karar\].**
- İlk aylarda gri kutular ve yer tutucu varlıklarla çalışılır; sanat mekanik eğlenceli olduktan sonra yapılır **\[Öneri\].**
- Alarmlar, asansör sesleri, kazma vuruşları ve canavar sesleri gerilimin ana taşıyıcıları olacak.
- Hazır varlık kullanılırsa ticari lisansları kaydedilmelidir.

---

## 10. Açık Kararlar

| Konu | Durum |
| --- | --- |
| Ertesi gün kayıp çantayı kim alır | Sahibi (öneri) |
| Ölüm ve geride kalma dengesi (17:55 ölme açığı) | Geç check-out ücretiyle çözülecek (bkz. 3.10); sayılar prototipte dengelenecek |
| Günün orta kısmı (olay listesi, sıklık, yerleşim) | Detaylandırılacak (bkz. 3.10) |
| Anahtar sisteminin ince ayarları (ağırlık, devir, gardiyan) | Prototipte test edilecek |
| Kat yenilenmesi | Büyük ihtimalle yenilenmez |
| Maksimum oyuncu sayısı | 4 (öneri) veya 6 |
| Bekleme süresinin uzatılması ve canavar baskısı artışı | Önerildi |
| Tüfeğin açılma saati (17:00) | Alarm değişikliğiyle gözden geçirilecek |
| Finalde bireysel paranın karşılığı | Belirlenecek |
| Hapis mini oyunu ve kurtarma ücreti | Belirlenecek |
| Kira eğrisi, mermi/yemek fiyatları, envanter | Prototipte test edilecek |
| Karakter sayısı ve listesi | Prototip aşamasında |
| Birden fazla son | Emin değil |
| Oyuncu gelişimi (yükseltmeler, mağaza, atölye) | Konuşulacak |
| Çok oyunculu ve teknik altyapı | Sıradaki konu |
| Oyunun ticari adı | Seçildi: Rock Bottom Resort: Paradise, Below; Steam ve marka kontrolü yapılacak |

---

## 11. Prototip 0

**Amaç:** Çekirdek döngünün eğlenceli olup olmadığını test etmek. Prototip 0 baştan **Netcode for GameObjects (NGO)** ile yazılır; **host yetkilidir** ve single player, tek başına çalışan host olarak çalışır **\[Karar\].** Böylece çok oyunculu altyapı sonradan eklenen bir yama değil, projenin temeli olur.

**Kapsam içi**

1. NGO altyapısı: host tek başına çalışır; saat, para, enerji ve canavar yapay zekâsı host'ta yürür; yerel testler aynı bilgisayarda iki kopyayla yapılır
2. Birinci şahıs hareket ve kamera
3. Tek kat labirent (basit, yer tutucu kutularla); labirent tohumla (seed) üretilir, kırılan taşlar liste olarak senkronlanır
4. Kırılabilir taşlar, altın toplama, taş içeriği (altın / örümcek)
5. Enerji ve lamba
6. Bir canavar türü (örümcek)
7. Gerçek zamanlı saat (15-20 dakikalık gün), 16:00'dan itibaren alarmlar
8. 18:00 asansör sekansı (host tek başına; oylama arayüzü altyapıya hazır)
9. Gün sonu kira ekranı (basit; fatura kalemleri ve ilk patron anonsu yer tutucu metinle test edilebilir)

**Kapsam dışı (sonraya)** Steam lobi/davet ve Facepunch transport (Prototip 0'dan sonra eklenir), yakınlık sesi (dikey dilimde; o zamana kadar Discord), tekne ve otel lobisi sahneleri, hapis ve borç, canlandırma ve kayıp çanta, karakterler, ikinci maden, kat çıkışı, gardiyan ve iskelet, hikâye, sanat ve ses cilası.

**Bitti ölçütü:** 15-20 dakikalık bir günü baştan sona oynamak mümkün; 18:00'e doğru gerçek bir gerginlik hissediliyor; aynı bilgisayarda iki kopyayla bağlanıp temel döngü çalışıyor; arkadaşlarla yapılacak ilk testte tekrar oynama isteği oluşuyor.

---

## 12. Planlama (Haftada 15-20 Saat, Tahmin)

| Aşama | Süre |
| --- | --- |
| Solo çekirdek prototip (Prototip 0) | 2-3 ay |
| Çevrimiçi co-op (lobi, davet, senkronizasyon) | 2-4 ay |
| Dikey dilim (bir maden, tam günlük döngü, borç/hapis, kimlik) | 3-4 ay |
| İlk sürüm içeriği (2. maden, canavarlar, karakterler, denge) | 4-6 ay |
| Test, hata ayıklama, Steam sayfası, lansman hazırlığı | 2-4 ay |
| **Toplam** | **\~12-18 ay (üzerine tampon eklenmeli)** |

Not: Süreler tahmindir; çok oyunculu ve sanat/ses işleri en büyük belirsizliklerdir.