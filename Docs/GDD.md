# Rock Bottom Resort: Paradise, Below — Game Design Document

**Sürüm:** 0.14 (hikâye ve kampanya yapısı: Buck uzaylı, gemi onarımı; 5 mağara × 5 kat, sezonluk içerik, ada molası ve çoklu son: 3.22; v0.13: kazmayla canavar öldürme eklendi, örümcekler zor ama öldürülebilir ve yeniden doğar: 3.20; v0.12: hapis "Quiet Wing" tasarımı: 3.21; takasa para, ayrı spa tezgâhı, ateşli silahlar şimdilik kalır; v0.11: kampanya yapısı, hedef kuralı, final ve oyuncu sayısı kesinleşti; mağarada savunma tasarımı eklendi: 3.20; v0.10: değiştirici/protokol sistemi ayrıntılandı: 3.19; v0.9: mantar yiyecek oldu, yosun numunesi listeye girdi, halüsinasyon sistemi eklendi; v0.8: kat anahtarı kaldırıldı; asansör uzatma ilerlemesi ve mekanik parçalar, başarılı oyuncuyu ödüllendirme ve yeni görsel karakter (PEAK / RV There Yet? tarzı) eklendi; v0.7: mağara ağı, deney hikâyesi, sipariş listesi, takas, protokoller, takviyeler, yönetmen) · **Tarih:** 10 Ekim 2026 **Durum etiketleri:** **\[Karar\]** kesinleşti · **\[Öneri\]** önerildi, onay bekliyor · **\[Açık\]** henüz karar verilmedi

---

## 0. v0.7 Yön Değişikliği \[Karar\]

**Ne değişti:** Çekirdek döngü "katlı altın madeninde taş kazmak" olmaktan çıktı. Yeni döngü: adanın altındaki **mağara ağında**, her oyuncuya verilen **kişisel sipariş listesini** toplamak, eksikleri **pazarlıkla takas etmek**, fazlalığı satmak ve her gün Buck'ın duyurduğu **protokole** (değiştiriciye) uyum sağlamak. Oyunun ortasında çalışmanın aslında bir **deney** olduğu ortaya çıkar (bkz. 3.13 ve 8.5).

**Neden:** Maden kazısı fazla tanıdık bir döngüydü. Yeni yapı hicvi (sahte tatil, deney) oynanışın içine taşıyor, oyuncular arasında doğal iletişim, pazarlık ve ihanet yaratıyor ve mağara yapısı (koridor, karanlık, modüler üretim) tek geliştirici için daha uygulanabilir.

**Terim eşlemesi**

| Eski | Yeni |
| --- | --- |
| Maden | **Mağara** (5 kattan oluşan bölüm, toplam 5 mağara) ve **kat** (mağara içi seviye); v0.14 |
| Altın / değerli taş | Sipariş listesindeki numune, eşya ve mekanik parçalar (yosun, kristal, fosil, yumurta, eski eşya, parça) |
| Taş kırma | Kristal kümesi gibi kaynak noktalarını kademeli kırma; rolü küçüldü |
| Kira ödemesi | Kişisel liste tamamlanınca kira karşılanır |

**Kuralı:** 3.1-3.10, 5 ve 6 numaralı bölümlerin metni yeni yönle çelişmediği yerde geçerlidir. Çelişki olursa **3.11 ve sonrası** geçerlidir. Revizyon bekleyen bölümler: 3.1 (Kazı), 3.4 (Silahlar), 5 (Madenler).

**Yedek yönler:** Ada Keşfi ve Otel İçi Döngü kaldırılmadı, Ek A'da yedek olarak duruyor.

### v0.8 Değişiklikleri \[Karar\]

- **Kat anahtarı kaldırıldı.** Alt katlar, ekibin sipariş listelerindeki **tamamlanma oranına** göre açılır; listelere eşya ve numunenin yanında **mekanik parçalar** da eklenir ve asansör bu parçalarla uzatılır (bkz. 3.16). Anahtara bağlı kurallar (taşıyıcı, gardiyan noktası, VIP bileklik) geçersizdir; taşıma ve kayıp-çanta gerilimi büyük parçalara devredildi.
- **Başarılı oyuncuyu ödüllendirme** tasarımı eklendi: Günün Çalışanı, terfi ve para yatırımı (bkz. 3.17). Para bireysel kaldığı için zayıf oyuncuyu ezmeyen, **güçten çok seçenek ve statü** veren ödüller öncelikli.
- **Görsel karakter değişti:** Lethal Company / Machine Party çizgisinden **PEAK ve RV There Yet?** çizgisine geçildi (parlak, sadeleştirilmiş, kalın hatlı, fizik komedisi güçlü). Korku, görsel karanlıktan çok ışık, ses ve katmanlar arası çözülmeden gelir (bkz. 8.4 ve Bölüm 9).

### v0.9 Değişiklikleri \[Karar\]

- **Mantar listeden çıktı, yiyecek oldu:** Mağarada bulunur, yenince **enerji ve can** verir ama belli bir olasılıkla **halüsinasyona** yol açar (bkz. 3.18). Mantar ertesi güne kalmaz (bozulur); düşük fiyata satılabilir.
- **Yosun numunesi** listedeki mantarın yerini aldı (bol, düşük değerli eşya).

### v0.10 Değişiklikleri \[Karar\]

- **Günlük değiştirici (modifier) sistemi ayrıntılandı** (bkz. 3.19): 12 değiştiricilik katalog, seçim kuralları, zorluk puanı, Deney Bonusu ve reveal sonrası Subject Report'a göre uyarlama. 3.13'teki 5 maddelik liste bu kataloğun başlangıç alt kümesidir.


### v0.11 Değişiklikleri \[Karar\]

- **Kampanya:** 5 katman, yaklaşık 15-20 gün (katman başına 3-4 gün).
- **Günün ana hedefini Buck belirler, bonus hedefi oyuncular seçer;** asansör uzatma çubuğu **birikimlidir** (azalmaz).
- **Maksimum 4 oyuncu.** **Tek ana son: kaçış;** sonucun rengini bireysel **Employee Evaluation** belirler (bkz. 3.17).
- **Kazma mağarada kalır.** Oyuncular yalnızca kaçmak zorunda kalmaz; kendilerini savunabilirler (bkz. 3.20). Savunma **caydırma ve sersemletme** ağırlıklıdır; küçük canavarlar kazmayla **öldürülebilir ama zordur** ve bir süre sonra yeniden doğarlar (v0.13).


### v0.14 Değişiklikleri \[Karar\]

- **Hikâye netleşti:** Buck Vale insan kılığında bir **uzaylıdır**; kendi gezegeninden diğer yaşam formlarını incelemeye gönderildi. Gemisi adaya düştü, onarıp gitmek istiyor. Bizi öldürmek istemiyor; **köle olarak çalıştırıyor** (kira ve borç hem deney hem kontrol aracı). Toplanan her şey geminin onarımına gidiyor. Canavarlar **geminin yan etkisidir** (sızan enerji ve biyolojik atık). Oyuncular malzemelerin gemiye gittiğini **oyunun ortasında (3. mağara)** öğrenir.
- **Kampanya yapısı değişti (bkz. 3.22):** 5 **mağara** × her biri **5 kat** (toplam 25 kat). Eski v0.11 "5 katman, 15-20 gün" kararı yerini bu yapıya bıraktı. Eski metinlerdeki **"katman" = mağara (1-5)**, **"kat" = mağara içi seviye** olarak okunur.
- **Ada molası:** Bir mağaranın 5 katı bitince oyuncular tekneyle adadan ayrılır; sonraki mağara için adaya döner. Karakterler değişebilir.
- **Sezonluk içerik:** Lansmanda 3 mağara; 4. ve 5. mağara sezon güncellemesiyle gelir. 5 mağara bitince **gerçek sonlar** açılır.
- **Çoklu son:** "Tek ana son: kaçış" kararı (v0.11) kalktı; yerine gemiyle kaçış / gemiyi Buck'a verme ve gerçek sonlar geldi (3.22).

### v0.13 Değişiklikleri \[Karar\]

- **Canavarlar kazmayla öldürülebilir** (oyuncu isteği: yalnızca sersemletme "tahmin hissini" zayıflatıyordu). Örümcek 6 isabetli vuruşla ölür; her vuruş yine sersemletir ve geri iter. Öldükten **60 sn sonra** yeni bir örümcek, oyunculardan uzak bir noktada doğar. Ayrıntı ve sayılar 3.20'de.

### v0.12 Değişiklikleri \[Karar\]

- **Hapis tasarlandı: "Quiet Wing"** (bkz. 3.21): Kanat işleri (kişisel mini oyun) ve isteğe bağlı telsiz görevi (kamera ile takıma destek). Ölü oyuncu aynı sistemi kullanır.
- **Takas tekliflerine para eklenebilir** (3.12).
- **Wellness takviyeleri ayrı bir spa tezgâhında satılır** (3.14), mağazadan ayrıdır.
- **Ateşli silahlar şimdilik kalır** (3.4); sonra çıkarılabilir.

---

## 1. Genel Bakış

|  |  |
| --- | --- |
| **Oyun adı** | Rock Bottom Resort: Paradise, Below (önceki çalışma adı: Altın Madeni Simulator). Steam ve marka kayıtlarında çakışma kontrolü yapılacak \[Açık\] |
| **Tür** | Crafting-survival horror aksiyon |
| **Bakış açısı** | 3D birinci şahıs |
| **Görsel stil** | PEAK ve RV There Yet? çizgisinde stilize low poly: parlak, sade, kalın hatlı, fizik komedisi; derinleştikçe renk ve ışıkla çözülen "broşür dünyası" (bkz. 8.4) |
| **Modlar** | Co-op (davet/lobi tabanlı) ve single player (ikincil mod) |
| **Oyuncu sayısı** | Maksimum 4 veya 6 **\[Açık\]**; ilk sürüm için 4 önerilir, kod değişkenle yazılır |
| **Platform** | PC (Steam) |
| **Geliştirme** | Tek kişi; Unity, Blender, Claude (MCP) · Windows · haftada 15-20 saat |
| **Hedef** | Ticari proje |

**Özet:** Gizemli bir tur şirketinden ücretsiz ada tatili kazanan sıradan insanlar, geldikleri otelde "yeni bir deneyim" adı altında adanın altındaki mağara ağında çalıştırılır. Her gün kişisel bir sipariş listesindeki numuneleri toplayıp gerektiğinde birbirleriyle pazarlıkla takas ederek günlük "konaklama bedelini" öder; karanlıkta canavarlardan, çevre tehlikelerinden ve patronun günlük "protokollerinden" kurtulmaya çalışır. Oyun ilerledikçe işin aslında bir **deney** olduğu, "misafirlerin" denek olduğu ortaya çıkar. Nihai amaç eve dönmektir.

**Tema:** Kara mizahlı kurumsal hiciv (sahte tatil, borç, sömürü) ile derinlere indikçe gerçeğe dönüşen korku; sonunda "misafirlerin" aslında denek olduğunun ortaya çıkması.

---

## 2. Amaç ve Ana Döngü

**Nihai amaç \[Karar\]:** Eve dönmek. v0.14'te yol belli oldu: oyuncuların topladıkları Buck'ın gemisini onarır; sonda gemiyle kaçmak ya da gemiyi Buck'a verip adadan ayrılmak gibi birden çok son vardır (bkz. 3.22). Dönüş için bir ödeme yapılmaz.

**Günlük döngü \[Karar, ayrıntılar 3.11-3.14\]**

1. **Sabah (lobi):** Buck'ın anonsu günün protokolünü (ve varsa değiştiricisini) duyurur. Her oyuncuya **kendi sipariş listesi** verilir. İsteyen spa tezgâhından takviye alır, resepsiyondan ekipman satın alır.
2. Oyuncular topluca asansöre biner ve birlikte karar verdikleri kata iner.
3. **Gün içi:** Liste için numune ve eşya toplanır, gerekirse takım arkadaşlarıyla **pazarlıkla takas** edilir; canavarlar ve tehlikelerle uğraşılır; listedeki **mekanik parçalar** bulunup asansöre taşınır.
4. 16:00'dan itibaren alarmlar çalar; 18:00'de asansör kalkar.
5. **Gün sonu:** Her oyuncunun listesi sayılır. **Liste tamamlandıysa günlük kira karşılanmış sayılır; eksik kalan açık borca eklenir.** Liste dışı fazlalık satılır, para takviye, ekipman ve yemeğe harcanır. Gün "Subject Report" ekranı ve odada dinlenmeyle kapanır.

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
- **\[v0.9\]** Mağarada bulunan yiyecek **mantardır**: enerji ve can verir, halüsinasyon riski taşır (bkz. 3.18) **\[Karar\].**
- Enerji azalırken kademeli uyarılar (ekran kararması, nefes sesi) **\[Öneri\].**

### 3.3 Işık ve Ekipman

- Lambalar sınırlı enerjiye sahiptir **\[Karar\].**
- Ekipmanlara sağlık/dayanıklılık eklenebilir **\[Karar\].**

### 3.4 Silahlar

> **\[v0.11\]** Mağara savunması için geçerli tasarım **3.20**'dedir. Aşağıdaki kılıç/tabanca/tüfek satırları mine dönemine aittir; mağarada kılıç yok; ateşli silahlar **şimdilik kalır \[Karar\],** sonra çıkarılabilir (savunmayı canavar avına çevirme riski izlenecek).

- Kılıç, tabanca, tüfek, bomba **\[Karar\].**
- Tabanca ve tüfek mermisi az ve pahalıdır **\[Karar\].**
- Silahlar "son çare" olarak kalmalı, korku kıtlıktan gelmeli **\[Öneri\].**

### 3.5 Ekonomi, Kira ve Borç

- Günlük ödeme ve kira aynı kalemdir (hikâyede "konaklama bedeli"): **her oyuncu gün sonu günlük kirayı öder \[Karar\].**
- Kira her 3 günde bir yükselir **\[Karar\].**
- Oyuncular birbirine **altın, yemek ve borç** verebilir **\[Karar\].**
- Parası yetmeyen oyuncu borç isteyebilir; single player'da borç tefeciden yüksek faizle alınır **\[Karar\].**
- Borç bulunamazsa oyuncu hapse düşer **\[Karar\].**
- **\[v0.7\]** Kira kişiseldir; kişisel sipariş listesi tamamlanınca kira karşılanır, eksik kalan açık borca eklenir (bkz. 3.11) **\[Karar\].**

### 3.6 Gün, Saat ve Asansör

- Bir oyun günü **15-20 gerçek dakikadır; saat gerçek zamanlıdır \[Karar\].**
- **Alarm 16:00'da başlar ve her 30 dakikada bir çalar \[Karar\].**
- Asansör **18:00 olmadan yukarı çıkmaz.** Olumlu oy çıksa bile 18:00'de çıkar **\[Karar\].**
- 18:00 sonrası olumsuz oylamada asansör belli bir süre daha kalır, ancak **canavarlar asansördekilere de saldırır \[Karar\].**
- Oylamada eşitlik olursa asansör çıkar; asansördeki oyuncular bir tuşla oy verir **\[Karar\].**
- 18:00'den sonra asansörde olmayan canlı oyuncu hapse düşer **\[Karar\].**
- Asansörde büyük bir **makineli tüfek** vardır; aşırı ısınma süresi vardır, 17:00'den sonra erişilebilir **\[Karar\]** (alarm saatleri değiştiği için bu saat gözden geçirilecek).
- Bekleme süresi her olumsuz oyda uzatılabilir mi, canavar baskısı her turda artar mı? **\[Açık/Öneri: artsın\]**
- **Prototip 0 asansörü \[Öneri\]:** 18:00'de 45 sn'lik bir pencere açılır, saat durur. Tüm yaşayan oyuncular lobi platformundaysa (ve çoğunluk "bekle" demiyorsa; eşitlik çıkar) asansör erkenden kalkar, değilse süre dolunca kalkar. Platformda olmayanlar geride kalır ve taşıdıkları numuneleri kaybeder (hapis, 3.21 gelene kadar yerine geçer). Asansör beklerken canavarlar çalışmaya devam eder.
- Labirent boyutu: en uzak noktadan asansöre dönüş süresi yaklaşık 2-2,5 gerçek dakikayı geçmemeli **\[Öneri\].**

### 3.7 Kat Seçimi ve Asansör Uzatma \[Karar\]

- Herkes aynı katta çalışır; sabah topluca asansöre binip **ortak karar verdikleri kata** inerler **\[Karar\].**
- **Kat anahtarı kaldırıldı (v0.8).** Alt kata inebilmek için asansör uzatılır; ilerleme listelerin tamamlanma oranına ve mekanik parçaların tesliminden gelir (bkz. 3.16) **\[Karar\].**
- Açılan bir kata dönüldüğünde mağara aynı kalmalı (seed ve konum kaydı) **\[Öneri\].**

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
- **\[v0.12\]** Hapisteki (ve ölü) oyuncunun yapacağı şeyler **3.21 Quiet Wing**'de tasarlandı **\[Karar\].**
- Denge kuralı: kurtarma ücreti, hapistekinin beklenen günlük kazancından ve oluşan ek kira yükünden düşük olmalı **\[Öneri\].**

### 3.10 Çekirdek Döngü ve Denge

**Üç katmanlı döngü \[Karar\]**

| Katman | Döngü |
| --- | --- |
| **Dakikalık (kazı)** | Kaz → taştan altın, değerli taş, eşya, yemek ya da örümcek çıkar → enerji azalır → savaş ya da yemek ye → kazmaya devam et |
| **Günlük (15-20 dk)** | Sabah asansörle oyla ve kat seç → listeyi topla, parçaları bul ve takas et → 16:00'dan sonra alarmlar → 18:00 asansör → lobide kira (konaklama bedeli) → resepsiyon ve minibar → oda |
| **İlerleme** | Kira 3 günde bir artar → daha çok kazanmak gerekir → liste tamamlanma oranı asansör uzatma çubuğunu doldurur, alt katlara inilir → daha tehlikeli ama daha kazançlı |

**Kat anahtarı kaldırıldı \[Karar, v0.8\]**

Alt kata inmek için anahtar bulunmaz; asansör, listelerdeki **mekanik parçalarla** uzatılır ve çubuk **tamamlanma oranıyla** dolar (bkz. 3.16). Anahtarın verdiği taşıma, kayıp çanta ve "kim taşıyacak, asansöre yetişecek mi" gerilimi büyük mekanik parçalara devredildi.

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

- **Parça arayışı:** Günün asıl yönlendiricisi; "kendi listeme mi bakayım, ekibin asansör çubuğu için parça mı arayayım?" kararı.
- **Zengin damarlar:** Çok altın verir, ama gürültülü kazıldığı için canavar çeker.
- **Gardiyan bölgeleri:** Ödül ve risk yüksek.
- **Çevre tehlikeleri:** Zehirli gaz, lav, yer altı suyu.
- **Kısa süreli olaylar:** Örneğin Buck'tan "Happy Hour: kazı hızınız bugün iki katı" duyurusu; yan etkisi sonradan çıkar (enerji de iki kat hızlı biter).
- **Rol dağılımı:** Lamba taşıyan, kazan ve savaşan oyuncular doğal olarak ayrışır.
- **Kazı ödül çeşitliliği \[Karar\]:** Taşların boyutu, kırılma süresi ve sesli ipuçları (bazı taşlar belli bir ses çıkarır) risk ve ödülü oyuncuya okutur.
- **\[Açık\]:** Orta kısım için olay listesi, sıklıkları ve günün hangi anına yerleşecekleri.


### 3.11 Mağara Ağı ve Günlük Liste \[Karar: yön; ayrıntılar Öneri\]

**Mekân: Ada ve altındaki mağaralar.** Beş **mağara** vardır (her biri 5 kat; bkz. 3.22). Mağaralar ilerledikçe sahte broşür dünyası çöker (ton kararı, 8.4).

| Mağara | Görünüm | Karakter |
| --- | --- | --- |
| 1. Lagoon Caves | Süslü ışıklar, "scenic cave tour" tabelaları | Öğretici, tehlike az |
| 2. Crystal Grotto | Parlayan kristaller, yankı | Işık ve ses oyunu başlar |
| 3. Flooded Galleries | Su altı geçitleri, çökmeler | Yol bulma, su baskını |
| 4. Research Annex | Terk edilmiş laboratuvar, önceki grupların izleri | Hikâye katmanı |
| 5. The Below | Adanın altındaki gerçek tesis | Final |

- Mağara ve kat sayısı ile kampanya uzunluğu **3.22**'de kesinleşti. Katların açılması asansör uzatma çubuğuna bağlıdır (3.16) **\[Karar\]**. Her mağara kendi teması, canavar seti, paleti ve gemi parçasıyla bir veri varlığıdır (`CaveSeriesProfile`) **\[Öneri\]**.
- Mağara seed'li, modüler odalardan üretilir (giriş, geçit, büyük oda, su altı geçidi, dikey şaft, yuva, eski kamp, hedef odası); seed host'ta üretilir ve senkronlanır **\[Öneri\]**.
- Çevre tehlikeleri: karanlık, su baskını, çökme, zehirli gaz cepleri, dar geçit (büyük eşya taşınamaz), yankı **\[Öneri\]**.

**Sipariş listesi \[Karar\]**

- Her sabah **her oyuncuya farklı, kişisel bir liste** verilir (örnek: 2 kristal, 3 yosun numunesi, 1 fosil). Başkasının listesi görünmez; ne gerektiğini sormak gerekir.
- **Liste tamamlanınca kira karşılanır; eksik kalan açık borca eklenir** (anında ceza yok).
- **Eşyaların sahibi yoktur:** eşya teslim eden oyuncunun listesine yazılır.
- **Tek oyunculu modda liste basit tutulur.**
- Listedeki öğeler Buck'ın siparişi olarak sabit fiyattan sayılır.

**Liste dışı fazlalık \[Karar\]:** Listede olmayan değerli eşyalar gün sonunda **piyasa fiyatıyla satılır**; kazanılan para oyuncunun cebine girir ve takviye, ekipman ve yemek gibi geliştirmelere harcanır.

**Denge kuralları \[Öneri\]**

- **Arz yeterli olur:** Mağara, tüm listelerin toplamının en az yaklaşık %20 fazlasını üretir; imkânsız liste çıkmaz.
- Listenin yaklaşık yarısı tek başına tamamlanabilir olur; takas kalan kısmı tamamlamanın ve kâr etmenin yoludur.
- Gizli dinamik zorluk (3.10) listenin sertliğini ve nadir eşya şansını ayarlar.
- Günün piyasa fiyatları lobide ve asansörde görünür ("Buck's market"); pazarlık bu fiyatların etrafında şekillenir.
- Altın, broşürdeki "altın madeni deneyimi" yalanı olarak dekorda ve esprilerde kalabilir; oyunun para birimi değildir.

**Toplanan eşyalar \[Öneri\]**

| Eşya | Nerede | Özellik |
| --- | --- | --- |
| **Yosun numunesi** | Nemli odalar | Bol, düşük değer; ışıkta ve zamanla bozulur **\[Karar\]** |
| Kristal / elmas | Derin odalar | Az, yüksek değer, kırılgan |
| Fosil | Duvar içi | Orta değer, ağır |
| Yumurta | Yuvalar | Yüksek değer, canavarın dikkatini çeker |
| Eski eşya | Önceki grupların kampı | Hikâye ve bonus |
| **Mekanik parça** | Eski laboratuvar kalıntıları, terk edilmiş asansör yedekleri, önceki grupların kampları | Ağır ve çok değerli; ilerleme çubuğunu doldurur (bkz. 3.16) |

**Yiyecek listede yer almaz:** Mantar günlük listede bulunmaz, yenilebilir kaynaktır (bkz. 3.18).

**Tehditler \[Öneri\]:** Örümcekler ve "Welcome Crab" gibi zararsız görünenler üst katmanlarda; sese göre avlanan kör "Listener" 3. katmanda; 4-5. katmanlarda Buck'ın "başarısız projeleri". Hepsi gürültü ve ışık sistemine bağlanır.

**Buck's Exchange kiosku \[Öneri\]:** Mağarada eşyaları kötü bir kurla değiştiren bir kiosk; tek oyuncuyu ve takım arkadaşı yanında olmayan oyuncuyu kilitlenmekten korur.

### 3.12 Takas ve Pazarlık \[Karar: oyuncu fiyatı belirler\]

- Oyuncular birbirleriyle **kendi belirledikleri fiyattan** takas eder. Örnek: "1 elmasa karşılık 2 yosun" ya da "2 yosun ve 1 yumurta". Mantar da takas edilebilir (örneğin yaralı bir arkadaşa).
- **Listeler gizli olduğu için bir eşyanın değeri herkese göre farklıdır.** Listesinde elmas olan oyuncu için elmas piyasa fiyatından değerlidir. Bu blöfe ve pazarlığa alan açar **\[Öneri\]**.

**Kademeli uygulama \[Öneri\]**

1. **İlk sürüm:** Eşyayı elden vermek (bırak, al); pazarlık sesli yapılır, panel yok.
2. **Sonra:** Teklif paneli. Yakındaki bir oyuncuyla etkileşince iki taraflı panel açılır; her iki taraf eşya (ve isteğe bağlı para) koyar. Biri paneli değiştirirse onaylar sıfırlanır. Panel oyunu durdurmaz, mağarada canavar gelebilir.
3. **Son:** İstek çarkı. "İhtiyacım var: elmas" ve "Bende fazla: yosun" simgeleri takım arkadaşlarında görünür; sesli iletişimin kısıtlı olduğu **Sessiz gün** değiştiricisinde takasın yürümesini sağlar.

**Teknik \[Öneri\]:** Takas host'ta tek bir işlem (atomik) olarak doğrulanır; eşyalar kopyalanmaz ya da kaybolmaz. Teklife **para eklenebilir** (3.5'te onaylanan birbirine para verme kuralıyla uyumlu) **\[Karar\].**

### 3.13 Deneyler ve Günlük Protokoller \[Karar: yön; ayrıntılar Öneri\]

**Hikâye fazları \[Karar: reveal ortada\]**

| Faz | Oyuncu ne yaşar |
| --- | --- |
| 0. Karşılama | Normal "tatil iş yeri"; gün sonu "memnuniyet anketi" |
| 1. Gözlem | Oyun hâlâ "iş" gibi oynanır, ipuçları birikir (8.5) |
| **Reveal** | Oyuncular çalışmanın bir deney olduğunu öğrenir |
| 2. Protokol | Aynı görevler yeni isimlerle gelir; bileklerde denek numarası; Buck "veri" konuşur |

- Reveal zamana değil **ilerlemeye** bağlanır (öneri: 2. kat açıldıktan sonraki ilk gün) **\[Öneri\]**, böylece her grup hikâyeyi aynı noktada yaşar.

**Günlük değiştiriciler (modifier) \[Karar: mantık beğenildi; ayrıntılar Öneri\]**

Aynı mağara üretimi, her gün farklı bir koşulla farklı hissettirir. Reveal öncesi "aktivite günü", sonrası "test koşulu" olarak sunulur; içerik aynı, çerçeve farklıdır.

| Değiştirici | Etki | Reveal öncesi adı |
| --- | --- | --- |
| Sessiz gün | Konuşmak ceza (ses gürültü üretir) | Silent Retreat |
| Zincirli gün | Oyuncular çiftler halinde bağlı | Team Building |
| Karanlık gün | Lamba sınırlı | Candlelight Experience |
| Yankı günü | Sesler iki kat uzağa gider | Acoustic Wellness |
| Ağır gün | Taşıma kapasitesi düşer | Detox Program |

- Günde bir değiştirici (ileride etiketleri çakışmıyorsa iki); ilk 2-3 günde yok; art arda aynısı gelmez **\[Karar\]**. Tam katalog, seçim kuralları ve Deney Bonusu için bkz. **3.19**.

**Subject Report \[Öneri\]:** Gün sonunda hız, gürültü, takım çalışması gibi ölçümlerle komik bir özet ekranı. Reveal sonrası **Buck'ın ertesi günün koşulunu bu rapora göre seçtiği** hissi verilir; böylece gizli dinamik zorluk "Buck deneyi grubun zayıf yönlerine göre uyarlıyor" şeklinde hikâyeye bağlanır.

**Günlük hedef \[Öneri\]:** Ana hedefi (protokolü) Buck belirler; bonus hedefi oyuncular seçer **\[Açık\]**.

### 3.14 Wellness Takviyeleri \[Karar: kavram; ayrıntılar Öneri\]

- Lobideki **spa tezgâhında** satılan tek günlük, tüketilebilir takviyeler. Lamba, ip, fişek gibi ekipmanlar mağazada kalır **\[Öneri\]**.
- Her takviyenin bir **faydası** ve mevcut bir sisteme dokunan bir **yan etkisi** vardır.
- Sabah içilir, 18:00'de biter; oyuncu başına 1 slot (ilerledikçe 2); kiraya ek masraftır **\[Öneri\]**.
- Etiketteki "ince yazı" okunarak yan etki öğrenilir (kurumsal dille gizlenmiş) **\[Öneri\]**.

| Takviye | Fayda | Yan etki | Sistem |
| --- | --- | --- | --- |
| Vitality Shot | Koşu dayanıklılığı uzar | Adımlar iki kat gürültülü | Gürültü |
| Night Sight Drops | Karanlıkta uzağı görürsün | Lamba ışığı gözünü bulanıklaştırır | Işık |
| Calm Blend | Panik efektleri bastırılır | Tehdit uyarı sesleri kısılır | Ses |
| Strongman Smoothie | Taşıma kapasitesi artar | Taşırken yavaşlarsın | Taşıma |
| Glow Gel | Takım arkadaşları seni karanlıkta görür | Canavarlar da görür | Işık |
| Second Wind Capsule | Ölümcül hasarda bir kez 1 can kalır | Ertesi gün zayıf başlarsın | Enerji |

- İki takviye birlikte alınabilir; ince yazıda "etkileşim uyarısı" olur, bazı çiftler birbirini güçlendirir, bazıları komik bir yan reaksiyon yaratır **\[Öneri\]**.
- **Reveal sonrası:** Menü "Experimental Series" olur (daha güçlü, daha riskli, "Compound X-14" gibi adlar); sabahları rastgele bir oyuncuya "ücretsiz" zorunlu doz verilebilir (test grubu / kontrol grubu) **\[Öneri\]**.
- **İleride düşünülebilir \[Açık\]:** Plasebo (bazı oyuncular etkisiz takviye alır, gün sonu raporuyla ortaya çıkar), birikimli doz ve kozmetik mutasyonlar.
- Teknik: her takviye bir `ScriptableObject` (`SupplementDefinition`); etkiler host'ta ya da sahip oyuncuda NetworkVariable ile uygulanır; ilk prototip için 3 takviye yeter (Vitality, Night Sight, Glow Gel). Yönetmen takviyelerin toplam gücünü bütçeye hafifçe yansıtır **\[Öneri\]**.

### 3.15 Yönetmen (Director) ve Okunabilir İpuçları \[Karar\]

**Yönetmen** gün boyu canavar yoğunluğunu ve gerilimin ritmini yönetir.

- **Stres değeri gizlidir**, host'ta çalışır ve oyuncunun HUD'ında görünen bir bar **değildir \[Karar\].**
- Dört durum: **Sakin → Birikim → Tepe → Rahatlama**; süreleri rastgele **\[Karar\].**
- **Yanlış alarm** yaklaşık %25, **pusu** yaklaşık %15 **\[Karar\].**
- **Yuvalardaki** kazıntı ipuçları gerçektir; yuva sesi duyan oyuncu yanılmaz **\[Karar\].**
- **Tehdit bütçesi** günün saatine (16:00'dan sonra artar), oyuncu sayısına ve stres değerine göre ölçeklenir **\[Karar\].**
- **Adalet kuralları \[Karar\]:** lamba görüşünde canavar doğmaz; oyuncu başına yaklaşık 45 sn bekleme; eşzamanlı canavar sınırı; merhametli ölçekleme.
- Üç kademede uygulanır **\[Karar\]:** (1) zaman eğrisi ve bütçe, (2) dört durumlu döngü, (3) stres girdileri. Stres girdileri için örnekler: ışıksız geçen süre, gürültü, oyuncuların dağınıklığı, düşük can ve enerji **\[Öneri\].**
- Ayarlar bir `ScriptableObject` (`DirectorProfile`) ile tutulur; geliştirme sırasında hata ayıklama HUD'ı (gizli stresi geliştirici için gösterir) bulunur **\[Karar\].**

**Okunabilir ipuçları ve gürültü \[Karar: mantık; ayrıntılar Öneri\]**

- Mağara sesleri ve görüntüler içindekine dair ipucu verir: kazıntı sesi yuva, damlama sesi su, yankı büyük oda anlamına gelir; **sessiz** kaynak noktalarının ipucu yoktur. Sürpriz haksız hissettirmemeli.
- Eylemler **gürültü** üretir (kırma, koşma, eşya düşürme, **Yankı günü** gibi değiştiriciler); gürültü canavarları çeker. Büyük odalarda yankı etkisi yarıçapı artırır.


### 3.16 Asansör Uzatma ve Mekanik Parçalar \[Karar: yön; ayrıntılar Öneri\]

Alt katlara inmenin tek yolu asansörün uzatılmasıdır. Uzatma, ekibin **teslim ettiği liste değerinin** toplam liste değerine oranıyla ilerler.

**Listelerde mekanik parçalar \[Karar\]**

- Sipariş listelerine yosun ve kristalin yanında **mekanik parçalar** da eklenir: kablo makarası, dişli, motor bobini, fren, ray, kontrol kartı.
- **Parça teslim edilince iki şey olur:** oyuncunun kendi listesi tamamlanır (kira) ve ekibin **asansör uzatma çubuğu** dolar.
- Parçalar eski laboratuvar kalıntılarında, terk edilmiş asansör yedeklerinde ve önceki grupların kamplarında bulunur **\[Öneri\].**

**Tamamlanma oranı ve çubuk \[Karar: oran; birikim Öneri\]**

- Günün toplam liste değeri 100 sayılır; öğeler **ağırlıklıdır** (öneri: yosun 1, kristal 2, mekanik parça 4).
- Gün sonunda ekibin teslim ettiği değerin toplama oranı çubuğa eklenir; çubuk dolunca alt kat **ertesi gün** açılır.
- **Çubuk günler arası birikir ve hiç azalmaz** (kötü bir gün boşa gitmez, kira sarmalını beslemez). Eşikli model (ör. %80 altı kat açılmaz) alternatif olarak değerlendirilebilir **\[Açık\].**
- Hedef tempo: mükemmel gün bir katı tek günde açar, ortalama gün 1-2 gün sürer **\[Öneri\].**
- Derindeki katlar daha yüksek fiyatlı eşya ve daha ağır parça içerir; kira artışı (3 günde bir) ilerleme baskısını korur **\[Öneri\].**

**Boyut sınıfları ve taşıma \[Öneri\]**

| Boyut | Taşıma |
| --- | --- |
| Küçük | Cepte taşınır |
| Orta | Tek elle taşınır, koşamazsınız |
| Büyük | **İki oyuncu birlikte** taşır (R.E.P.O. ve Chained Together hissi) |

- Taşıyan ölürse parça **kayıp çantaya** düşer (3.8). Gün sonuna kadar kurtarılmazsa **ertesi gün orijinal yerine geri gelir.** Büyük parçaları gardiyan canavar koruyabilir.
- Herkes herhangi bir parçayı teslim edebilir; teslim eden oyuncunun listesine yazılır (3.11). Böylece parça biriktirerek ekibi bekletmek mümkün olmaz.
- Mağara, tüm parça taleplerinin üzerinde parça üretir (3.11'deki %20 arz kuralı geçerli) **\[Öneri\].**

**Hikâye bağı \[Öneri\]:** Buck "Asansör genişletme projemize katkınız için teşekkürler!" der. Reveal'dan sonra asıl amaç ortaya çıkar: parçalar oyuncuların kurtulması için değil, **Buck'ın The Below'a inmesi** içindir (bkz. 8.5).

### 3.17 Başarılı Oyuncuyu Ödüllendirme \[Öneri\]

Para bireysel olduğu için başarılı oyuncunun hem kendini hem de takımın ilerleyişini ödüllendiren bir yapıya ihtiyaç var. İlke: ödüller **güçten çok seçenek ve statü** vermeli; zayıf oyuncuyu ezmemeli, parayı harcanacak yere de sahip kılmalı.

**1. Günün Çalışanı (kısa vadeli)**

- Gün sonu Subject Report'ta öne çıkan oyuncu seçilir. Ölçüt yalnızca kendi listesi değildir; **yardım da sayılır** (adil takas, başkasına eşya devri, parça teslimi, kurtarma).
- Ödül: küçük para bonusu ve ertesi sabah **iki listeden birini seçme hakkı.** Lobide "Employee of the Day" panosuna adı asılır.

**2. Terfi (orta vadeli)**

- Kümülatif performansa göre rütbe: Intern → Associate → Senior → Manager.
- Rütbe **yatay ayrıcalıklar** açar: ek takviye slotu, kişisel dolap, mağazada indirim, isim etiketi.
- Hiciv fırsatı: terfi teklifi kabul edilirse **liste de uzar** ("Congratulations on your promotion!"). Terfi hem ödül hem yüktür; oyuncu kabul edip etmemeyi seçer.

**3. Para yatırımı (uzun vadeli)**

- Daha pahalı, kademeli üst düzey geliştirmeler (sınırsız ölçeklenmez).
- **Borç verip faiz almak** (3.5'teki borç kuralına dayanır): zengin oyuncu "banka" olur.
- Hapisteki ya da borçlu takım arkadaşını kurtarmak.

**4. Final \[Açık: "Finalde bireysel paranın karşılığı"\]:** Dönüş ücretsiz kalır; final ekranında bireysel **"Employee Evaluation"** (toplam kazanç, yardım, sadakat) gösterilir. Hall of Fame panosu ve Steam başarımlarıyla bağlanabilir.

**Kapsam \[Öneri\]:** İlk prototipte yalnızca Günün Çalışanı olur; terfi ve para yatırımı sonra eklenir.


### 3.18 Mantar ve Halüsinasyon \[Karar: kavram; sayılar Öneri\]

**Rol:** Mantar mağarada bulunan **yiyecektir.** Günlük listede yer almaz. Yenince **enerji ve can** verir, ama belli bir olasılıkla **halüsinasyona** yol açar. Bedava iyileşme, mağazadaki yemeğe bağımlılığı azaltır ve parası biten oyuncuya çıkış sağlar (kira sarmalına karşı bir valf); halüsinasyon riski bunu bedelsiz bırakmaz.

**Kurallar \[Karar\]**

- **Ertesi güne kalmaz:** Mantar gün sonunda bozulur, biriktirilemez.
- **Satılabilir, ama çok düşük fiyata:** Ana kullanım yemektir.
- Mantar takas edilebilir (3.12).

**Çeşitler \[Öneri\]** (sayılar prototipte test edilecek)

| Çeşit | Enerji / can | Halüsinasyon şansı | Görünüm ipucu |
| --- | --- | --- | --- |
| Beyaz mantar | Küçük enerji | Düşük (~%10) | Düz, sade |
| Kırmızı benekli | Yüksek enerji ve can | Yüksek (~%35) | Benek sayısı |
| Parlayan mavi | Ağırlıklı can | Orta (~%20), kısa | Karanlıkta parlar |

**Halüsinasyon neler yapar? \[Öneri\]** Hepsi yalnızca o oyuncuya özeldir (ağ senkronu gerekmez), zararsız ama yanıltıcıdır:

- Renk kayması ve psychedelic ışıklar (stile uyar).
- Köşede görünen sahte siluetler, sahte adım ve fısıltı sesleri.
- Listesindeki bir eşya gibi görünen hayalet nesneler (alınmaya çalışılınca kaybolur; zaman ve gürültü harcatır).

**Adalet kuralları \[Öneri\]**

- Halüsinasyon gerçek hasar vermez ve gerçek canavar doğurmaz.
- Kısa sürer (yaklaşık 30-60 sn).
- Çok ince bir ipucu bırakılır (ekran kenarında hafif renk titremesi); deneyimli oyuncular ayırt etmeyi öğrenir.
- Yönetmenin yanlış alarmlarıyla üst üste binmesin diye halüsinasyon sırasında yanlış alarm şansı düşürülür (3.15).

**Takım dinamiği \[Öneri\]:** Diğer oyuncular halüsinasyonu görmez; "Orada canavar var!" ile "Yok, mantar yedin" tartışması proximity voice ile komedi ve güven problemi yaratır.

**Yanlış rehber \[Öneri\]:** Lobide dağıtılan "Mushroom Field Guide" broşürü kısmen yanlış bilgi verir (yanlış broşür haritası esprisiyle aynı çizgi). Oyuncu denemeyle öğrenir.

**Deney bağlantısı \[Öneri\]**

- Reveal sonrası Subject Report'a **"Perception Score"** eklenir; Buck'ın asıl ilgisi halüsinasyonlardır.
- Derin katmanlarda (Research Annex, The Below) halüsinasyon bazen **gerçeği gösterir:** gizli mesajlar, önceki grupların silüetleri. Mantar hem risk hem hikâye anahtarı olur.


### 3.19 Günlük Değiştirici (Modifier) Sistemi \[Karar: mantık; katalog ve sayılar Öneri\]

**Amaç:** Aynı mağara ve aynı sipariş listesi, her gün farklı bir koşulla farklı hissettirsin; ekip her sabah plan değiştirsin. Reveal öncesi bir "otel aktivitesi", sonrası bir "test koşulu" olarak sunulur; mekanik aynıdır, çerçeve değişir.

**Veri modeli \[Öneri\]:** `ModifierDefinition` ScriptableObject

- Reveal öncesi ad, reveal sonrası ad, kısa açıklama, HUD simgesi
- Etkiler (çarpanlar): gürültü yarıçapı, lamba tüketimi, taşıma kapasitesi, yerçekimi, sis yoğunluğu, dayanıklılık tüketimi, yiyecek enerjisi, pazar oynaklığı...
- **Zorluk puanı** (−2…+3)
- **Etiketler** (aynı etikete sahip iki değiştirici birlikte seçilmez)
- Asgari mağara katmanı

**Katalog \[Öneri\]**

| Reveal öncesi adı | Etki | Zorluk |
| --- | --- | --- |
| Candlelight Experience | Lamba tüketimi ×0,5 (daha az ışık süresi) | +2 |
| Acoustic Wellness | Gürültü yarıçapı ×2 | +2 |
| Detox Program | Taşıma kapasitesi düşer | +1 |
| Cardio Challenge | Dayanıklılık tüketimi ×1,5, yiyecek enerjisi ×1,5 | +1 |
| Float Therapy | Düşük yerçekimi (zıplama ve düşme komedisi) | −1 |
| Team Building | Oyuncular çiftler halinde zincirli | +2 |
| Buddy System | Liste yalnızca eşe görünür; takas zorunlu hale gelir | +1 |
| Flash Sale | Saatlik fiyat dalgalanmaları (takas ve satış) | 0 |
| Happy Hour | İlk yarıda buff, ikinci yarıda çöküş | +1 |
| Water Feature | Yükselen su ~16:00'da alt geçitleri kapatır | +2 |
| Mushroom Festival | Bol mantar, halüsinasyon şansı ×2 | 0 |
| Silent Retreat | Yüksek ses gürültü sayılır (yakınlık sesi gerekir) | +3 |

**Seçim kuralları \[Karar\]**

- Günde bir değiştirici; takım alıştıktan sonra, etiketleri çakışmıyorsa iki.
- İlk 2-3 günde yok; art arda aynısı gelmez.
- Host seçer: seed + gün numarası belirler, kimlik `NetworkVariable` ile senkronlanır.
- **Zorluk ortalaması ~0:** Zor günün ardından hafif gün gelir (dinlenme ritmi). Takım zorlanıyorsa (borç, ölüm, tamamlanmayan liste) hafif değiştirici seçilir.
- Değiştirici listeyi **asla imkânsız** yapmaz (arz ≥ talep ×1,2 kuralı geçerli kalır).
- Her sabah duyurulur: Buck'ın anonsu, lobi panosu ve HUD simgesi.

**Deney Bonusu \[Öneri\]:** Zor günlerde liste fiyatları +%10-20 artar; riskli koşul kendi ödülünü getirir. (Ücretle değiştirici atlama, "Premium Experience Waiver", şimdilik kapsam dışı **\[Açık\]**.)

**Reveal sonrası uyarlama \[Öneri\]:** Buck, gün sonu Subject Report'a bakarak ertesi günün değiştiricisini seçer:

| Rapordaki zayıflık | Seçilen değiştirici |
| --- | --- |
| Gürültülü ekip | Silent Retreat / Acoustic Wellness |
| Dağınık ekip | Team Building |
| Az yardımlaşma | Buddy System |
| Aşırı mantar kullanımı | Mushroom Festival / Cardio Challenge |
| Kolay ilerleme | Detox Program / Candlelight Experience |

Böylece gizli dinamik zorluk hikâyeye bağlanır ("deney grubun zayıf yönüne göre ayarlanıyor"). HUD'da zorluk değeri gösterilmez.

**Teknik kademeler \[Öneri\]**

| Kademe | İçerik |
| --- | --- |
| 1 | Çarpan altyapısı + Candlelight, Acoustic, Detox |
| 2 | Float Therapy, Mushroom Festival, Cardio, Buddy System, Happy Hour |
| 3 | Team Building, Water Feature, Flash Sale, Silent Retreat |

**Prototip 0 notu:** Gürültü, lamba ve taşıma sistemleri çarpanları baştan dışarıdan okuyacak şekilde yazılır; değiştirici sonra eklenmesi kolay bir veri işi olur.


### 3.20 Savunma ve Direnç \[Karar: kazma kalır, savunma olacak; ayrıntılar Öneri\]

**İlke:** Yalnızca kaçmak "ne yapsam kaybederim" hissini ve gerilimi zayıflatır. Oyuncu kendini savunabilmeli, ama **canavarlar avlanacak hedef değil, yönetilecek tehdit** olmalı. Savunma çoğunlukla **caydırır, sersemletir, yön değiştirir ve zaman kazandırır;** her biri bedel ister (ses, enerji, tek kullanımlık, ortak çalışma).

**Kazma \[Karar\]**
- Hem kristal çıkarma aleti hem yakın dövüş silahıdır.
- Canavara vurmak onu **sersemletir ve geri iter;** yeterince vuruşla **öldürür \[Karar, v0.13\].** Her savuruş **gürültü** ve **enerji** harcar.
- **Örümcek \[Karar; sayılar prototipte ayarlanır\]:** 6 can, kazma vuruşu 1 can alır. Öldürmek mümkündür ama zordur: vururken ısırılma riski vardır, bu yüzden taş (yönlendirme) ve Glow Stick (ışık kenarından vurma) ile birlikte kullanmak ödüllüdür. Ölen örümceğin yerine **60 sn sonra** yenisi doğar (oyunculara en az 25 m uzak, lobiye yakın değil); gün bitince bekleyen doğuşlar iptal olur.
- Büyük canavarlara karşı kazma yalnızca kaçış için zaman kazandırır; onlar öldürülebilir değildir ya da çok daha zordur \[Öneri\].

**Yan ekipman: "Safety Amenities" \[Öneri\]** Otelin "güvenlik hizmeti" olarak sattığı, tek kullanımlık veya şarjlı komik ekipmanlar (resepsiyondan alınır, parayla):

| Ekipman | Etki | Bedeli / Riski |
| --- | --- | --- |
| Glow Stick | Atılır, ışık alanı yaratır; ışıktan kaçan canavarları geri iter | Kısa süre; ışık başka şeyleri çekebilir |
| Complimentary Air Horn | Yakındaki canavarı şaşırtır ve yönünü değiştirir | **Çok gürültülü;** uzaktaki canavarları çeker |
| Pest Control Spray | Bulut bırakır; örümceklere ve böceklere etkilidir | Kısa süre, dar alan, az sayıda doz |
| Rock Throw (taş) | Gürültüyle canavarı bir noktaya çeker | Bedava, ama yönetmeni de besler |
| Luggage Cart (kaçış bagaj arabası) | Dar geçide itilerek yolu geçici kapatır | İki oyuncu gerekir, sonra kullanılamaz |

**Takım savunması \[Öneri\]:** Çift kişilik eylemler (örnek: biri ışık tutar, öteki kazmayla iter; ikisi arabayı iter). Yaralı oyuncuyu savunmak için yem olma ve yön çevirme davranışları ödüllendirilir (Günün Çalışanı'nda yardım olarak sayılır, 3.17).

**Dengeleme kuralları \[Öneri\]**
- Canavarların her birinin **okunabilir bir zayıflığı** vardır (ışık, ses, alan); oyuncu denemeyle öğrenir.
- Öldürme **zor, geçicidir ve ödülsüzdür** (eşya düşmez, yeniden doğar); amaç numune toplamaya devam etmektir \[v0.13\].
- Derin katmanlarda savunma etkisi azalır, kaçış ve gizlenme ağırlık kazanır; derin korku "güçsüzlük" hissini geri getirir.
- Savunma araçları **gürültü üretir;** bu, yönetmen (3.15) ve Acoustic Wellness / Silent Retreat (3.19) ile birlikte çalışır.

**Prototip 0 \[Karar\]:** Kazma (vur-sersemlet-öldür) + Glow Stick (Q, günde 2 adet, 30 sn, 5,5 m itme) + taş atma (sağ tık, bedava, 22 m gürültü). Uygulandı ve test edildi.


### 3.21 Hapis: Quiet Wing \[Karar: yön; ayrıntılar Öneri\]

**Amaç:** Hapse düşen (ya da ölen) oyuncu boş ekrana bakmasın, takımın parçası kalsın; ama hapiste olmak asla cazip olmasın. Sunum olarak hapis "ceza" değil otelin **"dinlenme kanadı"dır** ("One of our guests has chosen to extend their rest").

**Kim girer \[Karar\]:** Borcunu kapatamayan oyuncu (3.5, 3.9). Ölü oyuncu da aynı sistemi kullanır.

**Hapistekinin yapabileceği iki iş (ikisi de isteğe bağlı)**

1. **Kanat işleri \[Öneri\]:** Çamaşır sıralama, form damgalama, anahtar eşleştirme gibi 2-3 dakikalık kısa mini oyun turları. Kazanç küçüktür, **günlük tavanı vardır;** borcu azaltır ama mağarada çalışmaktan her zaman daha kötüdür.
2. **Telsiz görevi \[Karar\]:** Mağaranın birkaç noktasının (giriş, asansör, ana geçitler) **bozuk kamera görüntüsü** hapistekine verilir.
   - Gördüğü tehlikeyi **Hotel Notice** simgeleriyle takıma işaretler; takım arkadaşları ona sesle ya da simgeyle soru sorabilir.
   - Görüntüler **gecikmeli, kısmi ve bazen yanlıştır;** bir "duvar hilesi" olmaz, yönetmenin okunabilir ipuçlarıyla çakışmaz (3.15).
   - Telsizle yardım **Günün Çalışanı'nda yardım olarak sayılır** (3.17); hapisteyken de katkıyla ödül kazanılabilir.

**Kurtarma \[Karar: kural 3.9; sayılar Öneri\]:** Takım arkadaşı resepsiyonda "rest fee" öder ya da hapistekinin Kanat işlerinden biriktirdiği miktar ücreti tamamlar. Ücret, hapistekinin beklenen günlük kazancından ve ek kira yükünden düşüktür.

**Tek oyunculu mod \[Karar\]:** Hapis yalnızca Kanat işlerinden oluşur ve **ertesi sabah otomatik biter;** telsiz görevi yoktur.

**Kaçış denemesi \[Açık\]:** Şimdilik yok. İleride "tünel kazma" gibi riskli ek mini oyun olarak düşünülebilir.

**Reveal sonrası:** Kanat **Observation Ward** olur; işler test turlarına, telsiz görevi gözlemci rolüne dönüşür ("your data is very valuable").

**Prototip 0 dışında:** Hapis dikey dilimde gelir.

### 3.22 Hikâye ve Kampanya Yapısı: Mağaralar, Katlar ve Sezonlar \[Karar: yapı; sayılar ve ayrıntılar Öneri\]

**Hikâye \[Karar\]**

- **Buck Vale insan kılığında bir uzaylıdır.** Gezegeninden diğer yaşam formlarını incelemek için gönderildi; gemisi adaya düştü ve mahsur kaldı. Gemiyi onarıp gitmek istiyor.
- Oyuncuları **öldürmek istemez**; onarım için **köle olarak çalıştırır.** Kira ve borç döngüsü hem insan davranışı deneyi hem de kontrol aracıdır ("Enjoy your stay. Indefinitely." = gemi onarılana kadar buradasın).
- **Toplanan her şey geminin onarımı içindir** (yosun, kristal, mekanik parçalar). Her mağara geminin **bir bölümünü** onarır.
- **Canavarlar geminin yan etkisidir:** Sızan enerji ve biyolojik atık mağaradaki canlıları değiştirmiştir. Gemiye yaklaştıkça güçlenirler. Halüsinasyon (3.18) da aynı etkinin parçası olabilir **\[Öneri\]**.
- **Reveal (oyunun ortası):** Oyuncular malzemelerin gemiye gittiğini **3. mağarada** öğrenir (ilk parçanın uzaylı teknolojisi olduğu fark edilir; önceki ipuçları geriye dönük anlam kazanır). 1-2. mağarada yalnızca ipuçları vardır (garip anonslar, bilek bandı izleme cihazı, önceki grupların kalıntıları).

**Yapı \[Karar\]**

| Kavram | Tanım |
| --- | --- |
| **Mağara** | Kendi teması, paleti, canavar seti ve gemi parçası olan bölüm. Toplam 5. |
| **Kat** | Mağara içi seviye; her mağarada 5. Yeni kat asansör uzatma çubuğu dolunca açılır (3.16). |
| **Ada molası** | Bir mağaranın 5 katı bitince oyuncular tekneyle adadan ayrılır, sonraki mağara için geri gelir. |
| **Sezon** | Lansman sonrası güncelleme: yeni bir mağara (5 kat). |

**Ada molası \[Öneri\]**
- Oyuncular **özgürdür;** geri dönmek zorunda kalmazlar. Geri dönmeleri (borç, bilek bandı, merak) deneyin ölçtüğü şeydir.
- **Borç ve para korunur** (geri dönüşün nedeni budur). Asansör uzatma çubuğu yeni mağarada sıfırlanır.
- **Karakterler değişebilir:** Her mağarada yeni bir "çekiliş kazananı" grubu ya da aynı karakter seçilebilir. Önceki gruplar sonraki mağaralarda iz olarak görülebilir.
- Bölüm arası ada, lobi ve mağaza alanıdır (hikâye diyalogları, Subject Report özeti).

**Mağara listesi ve gemi bölümleri \[Öneri\]**

| Mağara | Tema (3.11) | Gemi bölümü | Lansman |
| --- | --- | --- | --- |
| 1 | Lagoon Caves | Gövde yaması | Evet |
| 2 | Crystal Grotto | Güç bobini | Evet |
| 3 | Flooded Galleries | Yön bulma (reveal burada) | Evet |
| 4 | Research Annex | İletişim kulesi (önceki grupların izi) | Sezon 1 |
| 5 | The Below | Çekirdek (final) | Sezon 2 |

**Süre ve ölçek \[Tahmin\]**
- Kat başına ortalama 1,3 gün (1-2), mağara başına yaklaşık 6,5 gün (5-8 gün), bir oyun günü 16 dakika.
- **Lansman (3 mağara): ≈ 20 gün ≈ 6-7 saat. Tam oyun (5 mağara): ≈ 33 gün ≈ 10-11 saat.**
- Kira artışı 3 günde bir olduğundan 33. günde kira ≈ 350 (kural: `100 + 25 × ((gün-1)/3)`).
- Mağaralar **veri odaklıdır:** kat sayısı, tema, canavar havuzu, palet, değiştirici havuzu ve gemi bölümü bir `CaveSeriesProfile` varlığında durur; yeni mağara eklemek çoğunlukla içerik işidir **\[Öneri\]**.

**Sonlar \[Karar: kavram; ayrıntılar Açık\]**
- **Lansman sonu (3 mağara sonrası):** Gemi kısa menzilli uçabilir hâle gelir. İki yol: **gemiyle kaç** (Buck adada kalır) ya da **gemiyi Buck'a ver** (o gider, oyuncular tekneyle adadan ayrılır). Employee Evaluation (3.17) sonucun rengini belirler.
- **Gerçek sonlar (5 mağara sonrası):** Çekirdek ve iletişim kulesi gemiyi gezegen dışına çıkarabilir kılar; Buck'ın amacı, önceki grupların akıbeti ve canavarların kaynağı ortaya çıkar. Sonların sayısı ve içeriği sezon tasarımı sırasında netleşir **\[Açık\]**.
- Bir son kötü ya da yarım bırakılabilir: borç içinde adada kalmak gibi **\[Öneri\]**.

**Bölümler arası akış (ara sahneler ve ana ekran) \[Karar: akış; ayrıntılar Öneri\]**

1. **Mağaranın 5. katı biter** → oyuncular tekneyle adadan ayrılır (ara sahne; oyuncular özgür görünür).
2. **Buck sahnesi (oyuncuların bulunmadığı sahne):** Buck bir makineyi tamir eder ve test sonuçlarını inceler. **Makinenin uzay gemisi olduğu bu sahnelerde anlaşılmaz** (3. mağaraya kadar sıradan, tuhaf bir cihaz gibi görünür); her bölümde makine biraz daha ayrıntılı ve ilerlemiş görünür, 3. mağaranın sahnesinde gemi olduğu açıkça belli olur.
3. **Ana ekran:** Bir sonraki mağara seçilebilir hâle gelir. Oyuncular **karakter seçer** ve adaya gelir (yeni bir mağara başlar).
4. Sezonlar aynı akışla devam eder; yeni mağara = yeni sezon içeriği.

**Notlar \[Öneri\]**
- **Test sonuçları kişiselleştirilir:** Buck'ın incelediği veri, oyuncuların o mağaradaki davranışıdır (borç, geride kalma, mantar yeme, takas, hız, gürültü). Subject Report (3.12/3.14) ve Employee Evaluation (3.17) bu sahnede özetlenir.
- **Üretim:** Sahneler kısa ve atlanabilir olur (tek mekân, birkaç kamera açısı, ses). Çok oyunculuda host başlatır, herkes aynı anda izler; atlamak için çoğunluk oyu gerekir.
- **Kayıt ve seçim:** Kampanya kaydı host'tadır; mağara seçimi host'un açtığı mağaralarla sınırlıdır, client'lar bunlara katılır. Karakter seçimi ve görünüm herkese özeldir; oyuncu **isterse aynı karakterle devam eder, isterse değiştirir \[Karar\]**.
- **Mağara seçim ekranı:** Kilitli/açık mağaralar, tamamlanma durumu ve geminin onarılan bölümleri gösterilir.

**Üretim notu \[Öneri\]:** Prototip ve ilk tam dilim yalnızca 1. mağaranın ilk katlarını içerir. Ada molası, tekne ve karakter seçimi sonra gelir. Mevcut sistemler (seed'li mağara, günlük liste, asansör, yönetmen) kat başına yeniden kullanılır.

### 3.23 Hall of Fame: "Peak Amusement Wing" \[Öneri; pazarlama ve topluluk özelliği, prototip kapsamı dışı\]

**Amaç:** Co-op korku komedi oyununun en güçlü pazarlama aracı, oyuncuların komik anları paylaşmasıdır. Hall of Fame bu paylaşımı oyunun içinde ödüllendirir: topluluğun en çok beğenilen anları otelin lobisinde sergilenir.

**Hikâye bağı \[Öneri\]:** Buck insan davranışını inceler; mizah da "veri"dir. Salon, Buck'ın "Most Statistically Amusing Guest Moments" arşivi gibi sunulur (örnek anons: "Our guests laugh the most when something goes wrong. We find this fascinating. Enjoy your stay. Indefinitely.").

**Akış \[Öneri\]**
1. Oyuncu komik anı kendi kaydeder (OBS, yayın, platformun kayıt özelliği) ve resmî etiketle sosyal medyada paylaşır (etiket sonra belirlenir).
2. **Seçim:** Faz 0'da geliştirici, etiketli paylaşımlar arasından periyodik olarak seçer; Faz 1'de oyun içi oylama eklenir.
3. **Salona ekleme:** Seçilen kliplerin **oyun için hazırlanmış kısa kopyaları** (izinle) salonda duvar ekranlarında gösterilir; bir ekrana etkileşince klip oynar, yaratıcının adı yazar. Salon tüm oyuncuların lobisinde erişilebilir.
4. **Steam kazanımı "Hall of Famer":** Listeye girenlere verilir. Doğrulama için paylaşım sırasında oyundan alınan bir kod (Steam kimliğine bağlı) kullanılır; oyun, listede kendi kimliğini görünce kazanımı açar.

**Zorunlu kurallar ve riskler \[Öneri\]**
- **İzin ve hak:** Klibi yapan kişi, salonda gösterilmesine açıkça izin verir (başvuru formu). Diğer oyuncuların görüntüsü ve **yakın sesli sohbet** (proximity voice) için onların da rızası gerekir.
- **Telif ve uygunluk:** Klipte lisanslı müzik olmamalı, içerik oyunun yaş sınırına uymalı; moderasyon geliştirici elindedir.
- **Platform sınırları:** YouTube, TikTok ve benzeri videolar Unity'de gömülü oynatılamaz ve beğeni sayılarını otomatik çekmek API kısıtları ve maliyet getirir. Bu yüzden klipler kendi barındırmamızda, kısa ve küçük dosyalar olarak tutulur ya da dış bağlantı olarak tarayıcıda açılır.
- **Manipülasyon:** Sahte beğeni ve bot riski nedeniyle seçim yalnızca beğeni sayısına bağlanmaz; küratör onayı vardır.
- **Maliyet:** Faz 0 neredeyse sıfır altyapıyla çalışır (klipler yamayla ya da küçük bir CDN ile gelir).

**Fazlar \[Öneri\]**

| Faz | Kapsam |
| --- | --- |
| 0 (lansman) | Resmî etiket + geliştirici seçimi, 6-12 ekranlı salon, Steam kazanımı |
| 1 | Oyun içi aday gösterme (Steam kimlikli kod) ve oyun içi oylama |
| 2 | İsteğe bağlı otomatik "komik an" yakalama / tekrar tamponu **\[Açık, teknik maliyet yüksek\]** |

---

## 4. Dünya ve İlerleme

> **v0.14:** Yapı yeniden kesinleşti: **5 mağara × 5 kat** (3.22). Yeni bir kat, asansör uzatma çubuğu dolunca açılır (3.16).

- Tam oyunda **5 mağara, her mağarada 5 kat** vardır (toplam 25 kat); lansmanda 3 mağara **\[Karar\].**
- Yeni mağara, bir önceki mağaranın **5. katı tamamlanınca** açılır; arada **ada molası** vardır (3.22) **\[Karar\].**
- Katların kaynakları sınırlıdır; bir süre sonra daha derine inmek gerekir **\[Karar\].**
- Kat yenilenmesi **\[Açık\]:** biten katın kaynağı yenilenir mi? Hedef "en alta ulaşmak" olduğu için yenilenmeme daha tutarlı görünüyor.
- Kampanya süresi tahmini (3.22): lansmanda 3 mağara ≈ 20 gün ≈ 6-7 saat; tam oyunda 5 mağara ≈ 33 gün ≈ 10-11 saat **\[Tahmin\].**

---

## 5. Madenler (Taslak)

> **v0.7:** Bu tablo eski maden fikrinin taslağıdır. Tehlike temaları (gaz, su, lav, kadim kent) mağara katmanlarına (3.11) uyarlanabilir **\[Öneri\]**.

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
| **Gardiyanlar** | Belli bir bölgeyi korur | Büyük mekanik parçaların bekçisi olabilir **\[Öneri\]** |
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

**Görsel kimlik notu \[Öneri\]:** Tatil broşürü estetiği (parlak renkler, plastik çiçekler, hoş geldin tabelaları) ile derinleştikçe solan, bakımsız mağara arasındaki zıtlık kimliği güçlendirir. Asansör girişinde "Cave Tour Experience" gibi tabelalar ucuz ve etkili bir ayrıntıdır.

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

**Hiciv ve korku dağılımı \[Karar: lobi; Öneri: mağara\]**

- **Tekne ve otel lobisi hiciv yüklüdür:** Kurumsal dil, euphemism'ler, kalem kalem fatura, tabelalar ve Buck Vale'in anonsları burada yoğunlaşır. Oyuncu burada güler, rahatlar, hatta Buck'ı sever.
- **Mağarada sahte dünyanın arkası kademeli görülür:** Üst katmanlar (Lagoon Caves) hâlâ renkli, komik ve gerilimlidir; derinleştikçe korku ciddileşir. Canavarların kendisi komik değildir; mizah anonslar, tabelalar ve fizik komedisiyle sızar.
- **Korku görsel karanlıktan değil, kontrasttan gelir:** Sevimli ve parlak görünüm korkuyu bastırmaz; ışığın kesilmesi, sesin kesilmesi ve tanıdık şeylerin yanlış görünmesi korkutur (sevimli ama tehlikeli).

**Görsel dil: PEAK ve RV There Yet? çizgisi \[Karar: referans; ayrıntılar Öneri\]**

> Not: Bu iki oyunun görsel stilini tarif eden kaynaklar sınırlıydı; aşağıdaki özellikler oyunların genel izlenimine dayanır. Gerçek ekran görüntülerinden bir **referans panosu** toplanacak **\[Açık\].**

| Öğe | Yön \[Öneri\] |
| --- | --- |
| **Şekil dili** | Sade, kalın ve yuvarlatılmış hacimler; düşük poligon; küçük detay yok; siluet ilk bakışta okunur |
| **Karakterler** | Abartılı oranlar, basit ve ifadeli yüzler, tatil kıyafetleri (hawai gömleği, şapka, çanta); yumuşak/yaylanan animasyon |
| **Fizik komedisi** | Eşyalar, parçalar ve karakterler fiziğe tepki verir; kazalar ve yuvarlanma mizah kaynağıdır |
| **Renk** | Doygun ve sıcak; her katman kendi paletine sahip (biyom hissi) |
| **Işık** | Yumuşak, renkli ışık; mağarada lamba konisi ve parlayan mantar/kristal ışıkları; siyah kuyu yerine mor/mavi derinlik |
| **Doku ve gölgeleme** | Düz renk / vertex color ve çok az doku; basit stilize (toon ya da rampa) gölgeleme; sis |

**İki görsel dünya \[Öneri\]**

| | Broşür dünyası (tekne, lobi) | Gerçek dünya (mağara, derinlere doğru) |
| --- | --- | --- |
| **Renk ve ışık** | Parlak, doygun, plastik görünümlü; pastel turkuaz, sarı ve mercan tonları | Katmandan katmana solan palet, yerel renkli ışıklar, derinlerde tek renk |
| **Estetik** | 60'lar-70'ler tatil afişi havası, plastik çiçekler, güneşli hoş geldin panoları | Aynı sade şekil dili, ama lekeli, paslı, bakımsız |
| **Ses** | Neşeli lift müziği, tatil jingle'ları | Müzik yok; ortam sesi, uzak yankılar, damlayan su |
| **Hissi** | Fazla temiz, fazla parlak, fazla düzenli | Terk edilmiş, bakımsız, tehlikeli |

Asıl etki iki dünya birbirine karıştığında doğar: mağaranın içinde solmuş bir "Welcome!" tabelası, paslı duvarda gülümseyen bir maskot, tatil gömleği giymiş iskeletler.

**Broşür dünyası katman katman çözülür \[Öneri\]**

| Mağara | Palet ve broşür dünyasının durumu |
| --- | --- |
| **1. Lagoon Caves** | Turkuaz, mercan, sıcak sarı; sahte renkli turistik spotlar; "scenic cave tour" tabelaları düzgün |
| **2. Crystal Grotto** | Mor, camgöbeği, parlayan kristaller; tabelalar solmaya başlar, eski misafirlerin eşyaları görünür |
| **3. Flooded Galleries** | Koyu mavi-yeşil, ıslak parlaklık, sis; boyalar soyulur, broşür estetiği çökmüş |
| **4. Research Annex** | Soğuk beyaz-yeşil floresan, solmuş turuncu uyarı işaretleri; steril ve ürkütücü laboratuvar |
| **5. The Below** | Neredeyse tek renk, kırmızı/amber ışık; broşür paleti tamamen kaybolmuş, logo çok eski taşlarda bile görünür |

**Anlatı araçları \[Öneri\]:** Önceki misafirlerin yarım kalmış günlükleri, otel defterine yazılmış yorumlar, kullanılmamış kuponlar ve Buck Vale'in çok daha eski, daha acemi ve daha içten eski anons kayıtları. Hikâye oyuncuya anlatılmaz, bulduklarıyla çözdürülür.

**Maskot \[Öneri\]:** Şirketin gülümseyen bir maskotu (örneğin altın külçesi şeklinde) olabilir. Lobide sevimlidir, madende yıpranmış hâlde çıkar ve her yerde oyuncuyu izler. Buck Vale'in sesine bir yüz verir ve ucuz, etkili bir görsel motiftir.

**Ses ve geçiş \[Öneri\]**

- Asansör kapısı kapanınca lobinin neşeli müziği kesilir ve maden sessizlikle karşılar; gün sonu yukarı çıkarken müzik geri gelir. Bu geçiş hem rahatlama hem rahatsızlık hissi verir.
- Lobi bilerek fazla temiz ve parlak tutulur; yorgun ve kanlı bir günün ardından lobiye dönüş, kontrastın kendisini komik ve tedirgin edici yapar.

**Buck Vale'in madendeki anonsları \[Karar\]**

- Buck Vale madende de bazen duyulur, ancak lobiye kıyasla çok daha az anons yapılır.
- Anonslar olaylara bağlanır \[Öneri\]: 16:00 ve 17:30 alarmları, 18:00 asansör çağrısı, bir oyuncunun ölümü, asansörün uzatılması, yeni katın açılması. Rastgele anonslar çok nadirdir (günde en fazla bir iki).
- Ses kalitesi derine indikçe düşer \[Öneri\]: ilk katlarda net, sonra cızırtılı ve kesik, çok derinlerde yarım kalan anonslar ya da eski kayıtlar. Zaman zaman hoparlör tamamen susar ve sessizlik fark edilir.
- Madendeki anonsların tonu lobiye göre daha uzak, kısa ve soğuktur. Mizah canavardan değil, anonsun yerinden doğar (ör. canavar saldırısı sırasında gelen kibar bir "Please remain calm" anonsu).

**Görsel üretim ilkesi \[Öneri\]:** Stilize low poly Blender ile tek kişilik ekip için en uygun yöntemdir: modüler mağara parçaları, vertex color ve tek bir küçük gradyan/palet dokusu, URP'de basit stilize gölgeleme (Shader Graph), sis ve 1-2 gerçek zamanlı ışık. Sade şekil ve renk paleti ile kimlik kazanılır. İlk aylarda gri kutularla çalışılır; görsel kimlik mekanik eğlenceli olduktan sonra uygulanır (bkz. Bölüm 9).


### 8.5 Deney Gerçeği ve Reveal \[Karar: reveal ortada; ipuçları Öneri\]

**Gerçek:** "Ücretsiz tatilin" misafirleri Buck'ın adadaki deneyleri için getirilen **deneklerdir.** İş, kira ve borç denekleri kontrol altında tutan ve veri üreten araçlardır.

**Reveal öncesi ipuçları \[Öneri\]**

- Takviye etiketlerinin ince yazısında "Cohort", "Subject ID", "Trial Phase" gibi kelimeler.
- Mağarada zaten kurulu sensörler.
- Buck'ın ağzından kaçanlar ("our data, I mean, your satisfaction").
- Geri dönmeyen eski misafirler; Research Annex'te önceki grupların izleri.
- Dikkatli oyuncular reveal'dan önce şüphelenebilir.

**Reveal sonrası:** Aynı raporlar ve anketler ürkütücüleşir; Buck hâlâ nazik ama artık "veri" konuşur.

**Mekanik parçaların gerçek amacı \[Öneri\]:** Reveal'dan sonra oyuncular asansör uzatma parçalarının Buck'ın The Below'a inmesi için toplandığını anlar. Final için ikilem açılır: aynı parçalarla ya Buck'ın asansörünü bitirmek ya da bir kaçış aracı kurmak **\[Açık\].**

**Dikkat:** Deney ve komik patron figürü Portal'daki Aperture/Cave Johnson'a yaklaşmamalı. Test odası bulmacası, yapay zekâ ve portal yok; çerçeve her zaman "turizm ve konaklama" (aktivite, wellness programı, memnuniyet anketi) kalır.

---

## 9. Görsel ve Ses

- **PEAK ve RV There Yet? çizgisinde stilize low poly:** parlak, sade, kalın hatlı, fizik komedisi; korku ışık, ses ve katmanlar arası çözülmeden gelir **\[Karar: referans; ayrıntılar Öneri\]** (bkz. 8.4).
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
| Parça ağırlıkları, boyut sınıfları ve taşıma kuralları (3.16) | Prototipte test edilecek |
| Kat yenilenmesi | Büyük ihtimalle yenilenmez |
| Maksimum oyuncu sayısı | **Kesinleşti: 4** |
| Bekleme süresinin uzatılması ve canavar baskısı artışı | Önerildi |
| Tüfeğin açılma saati (17:00) | Alarm değişikliğiyle gözden geçirilecek |
| Finalde bireysel paranın karşılığı | Öneri: Employee Evaluation ve Hall of Fame (bkz. 3.17) |
| Hapis mini oyunu | **Tasarlandı:** Quiet Wing (3.21); Kanat işlerinin türleri ve kurtarma ücretinin sayıları prototipte test edilecek |
| Kira eğrisi, mermi/yemek fiyatları, envanter | Prototipte test edilecek |
| Karakter sayısı ve listesi | Prototip aşamasında |
| Birden fazla son | Emin değil |
| Oyuncu gelişimi (yükseltmeler, mağaza, atölye) | Konuşulacak |
| Çok oyunculu ve teknik altyapı | Sıradaki konu |
| Oyunun ticari adı | Seçildi: Rock Bottom Resort: Paradise, Below; Steam ve marka kontrolü yapılacak |
| Mağara ve kat sayısı, kampanya uzunluğu | **Kesinleşti (v0.14):** 5 mağara × 5 kat; lansmanda 3 mağara, sezonla 4-5; ~20 gün (lansman), ~33 gün (tam) |
| Asansör uzatma çubuğu: birikimli mi, eşikli mi | **Kesinleşti:** birikimli |
| Mantar çeşitleri, enerji/can değerleri, halüsinasyon şansı ve süresi (3.18) | Prototipte test edilecek |
| Ödül seti: Günün Çalışanı + terfi + para yatırımı (ilk prototipte yalnızca Günün Çalışanı) | Öneri |
| Görsel yön için referans panosu (PEAK ve RV There Yet? ekran görüntüleri) | Toplanacak |
| Reveal sonrası final ikilemi (Buck'ın asansörü mü, kaçış aracı mı) | Fikir |
| Ana hedefi kim belirler | **Kesinleşti:** Buck ana hedef, bonusu oyuncular seçer |
| Final | **Kesinleşti:** tek ana son (kaçış) + Employee Evaluation sonucu; ek sonlar sonra düşünülür |
| Kazma ve kılıç mağarada kalır mı | **Kazma kalır, kılıç yok;** savunma için 3.20 (Safety Amenities, sayılar Öneri); ateşli silahlar Açık (öneri: yok) |
| Takas tekliflerine para eklenmesi | **Kesinleşti: evet** |
| Wellness takviyeleri ayrı spa tezgâhı mı, mağazada mı | **Kesinleşti: ayrı spa tezgâhı** |
| Plasebo, birikimli doz ve mutasyonlar | İleride düşünülecek |
| Ada Keşfi ve Otel İçi Döngü (yedek yönler) | Ek A |
| Değiştirici kataloğunun sayıları, Premium Experience Waiver (ücretle atlama), günde ikinci değiştiricinin zamanı (3.19) | Prototipte test edilecek |

---

## 11. Prototip 0

**Amaç:** Çekirdek döngünün eğlenceli olup olmadığını test etmek. Prototip 0 baştan **Netcode for GameObjects (NGO)** ile yazılır; **host yetkilidir** ve single player, tek başına çalışan host olarak çalışır **\[Karar\].** Böylece çok oyunculu altyapı sonradan eklenen bir yama değil, projenin temeli olur.

**Kapsam içi**

1. NGO altyapısı: host tek başına çalışır; saat, para, enerji ve canavar yapay zekâsı host'ta yürür; yerel testler aynı bilgisayarda iki kopyayla yapılır
2. Birinci şahıs hareket ve kamera
3. Tek kat mağara (basit, yer tutucu kutularla); seed ile üretilir, toplanan ve kırılan nesneler liste olarak senkronlanır
4. Toplanabilir numuneler (yosun, kristal; kristal kırılgan) ve kademeli kırılan kristal kümeleri; kazma (vur-sersemlet), Glow Stick ve taş atma (3.20); **okunabilir ipucu** (ses/görüntü) korunur \[Açık: kazma kalacak mı\]
5. Enerji ve lamba; yenilebilir mantar (enerji ve can; halüsinasyon sonra); gürültü/lamba/taşıma çarpanları dışarıdan okunur (değiştirici altyapısı, 3.19)
6. Bir canavar türü (örümcek) ve **yönetmen Kademe 1** (zaman eğrisi ve bütçe); gürültü sistemi
7. Gerçek zamanlı saat (15-20 dakikalık gün), 16:00'dan itibaren alarmlar
8. 18:00 asansör sekansı (host tek başına; oylama arayüzü altyapıya hazır)
9. **Kişisel sipariş listesi** (basit/yer tutucu), **elden verme ile takas** (1. kademe), gün sonu sayım ve kira ekranı (liste tamamlanması kirayı karşılar, eksik açık borca eklenir, fazlalık satışı)

**Kapsam dışı (sonraya)** Takas paneli, istek çarkı, Buck's Exchange kiosku, wellness takviyeleri, günlük değiştiriciler ve Subject Report, reveal ve deney hikâyesi, Steam lobi/davet ve Facepunch transport (Prototip 0'dan sonra eklenir), yakınlık sesi (dikey dilimde; o zamana kadar Discord), tekne ve otel lobisi sahneleri, hapis ve borç, canlandırma ve kayıp çanta, karakterler, ikinci katman ve asansör uzatma (mekanik parçalar, ilerleme çubuğu), gardiyan ve iskelet, Günün Çalışanı, hikâye, sanat ve ses cilası.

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

---

## Ek A. Yedek Yönler ve Fikir Havuzu \[Kapsam Dışı\]

### A.1 Ada Keşfi \[Yedek\]

Mağaranın yerine ya da yanına, adanın açık bölgelerine "ekskürsiyon" çıkılır. Lethal Company'ye yakın olduğu için ayrışma katmanları gerekir.

- **Günün akışı:** Sabah lobide "Activity Desk"te yalan etiketli broşür (Relaxing, Family Friendly, Adventurous) → servisle bölgeye → Buck'ın günlük alışveriş listesini toplama → 18:00 son servis (geç check-out kuralı aynen).
- **Bölgeler:** Sunset Beach (gelgit, eşya çalan martılar), Jungle Trail (dar patikalar, "Welcome Crab"), Lagoon & Caves (mevcut labirent çalışması), Old Resort Wing (adanın eski, çürümüş otel kanadı), The Below (final).
- **Ayırıcı mekanikler:** kasten **yanlış broşür haritası** (oyuncular haritayı düzeltir), **gelgit** (yollar gün içinde kapanır), dalga gürültüsünün oyuncu gürültüsünü bastırması, hava durumu (yönetmen girdisi), bölge geçişi için mekanik parça (3.16).
- **Riskler:** açık alan maliyeti (büyük arazi, NavMesh, görsel yük). Çözüm: küçük bölgeler (3-5 dk), sis ve gece, seed'li modüler üretim.

### A.2 Otel İçi Döngü \[Yedek\]

Housekeeping Vardiyası (odaları temizle; her oda küçük korku bulmacası) + Saçma İyileştirme İnşaatı (Buck'ın "yenilik" duyurularını fizik tabanlı inşaat görevlerine dönüştürme). Tek bir ortam üretildiği için dekor yükü düşük; kira, servis/asansör, yönetmen ve anahtar kuralları aynen taşınır.

### A.3 Fikir havuzu

| Fikir | Özet | Not |
| --- | --- | --- |
| Broşür Çekimi | Madende/mağarada tehlikeli yerlerde sahte tatil fotoğrafları çekilir; Buck puanlar, iyi fotoğraf konaklama bedelinden indirim getirir | Düşük maliyet, paylaşılabilir anlar |
| Kaçış Planı | Gizli bir kaçış aracı için parça toplama; Buck'ın habersiz "housekeeping inspection"ında saklama | Finale bağlanabilir, orta maliyet |
| Ön Büro Vardiyası | Yeni gelen "talihlileri" karşılama, Overcooked benzeri servis | Yüksek maliyet |
| Ayın Çalışanı | Buck bir oyuncuya gizli sabotaj/ihbar teklifi yapar, karşılığında kira silinir | Lobi ayarıyla kapatılabilir olmalı |
| Zorunlu Eğlence Geceleri | Barda karaoke, blöf kart oyunu; kaybeden ertesi gün ekstra ücret öder | Mini oyun başına orta maliyet |
| Kırılgan Altın | Taşırken hasar alan "antika" heykelcikler | Düşük-orta, fizik tabanlı |
| Gösteri Ekibi | Maskot kıyafetleriyle animasyon; kostümden çıkamama | Tek başına oyun değil, bölüm olarak |
