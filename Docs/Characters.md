# Oyuncu karakteri (güncel karar)

[Karar] Tek ortak karakter: gaz maskeli hazmat misafir (Mixamo iskeletli), üstüne her zaman takılı baret. Oyuncular yalnızca **tulum rengini** ve **baret rengini** değiştirebilir; seçim **hazır paletten** (serbest renk çemberi yok). Maske, bot, eldiven ve kemer rengi sabit.
- Model: tulum + maske tek mesh, baret ayrı nesne (kafa kemiğine bağlı). Baret rengi tulumdan bağımsız seçilir.
- Renk yöntemi (öneri, kodlama en sonda): tek 512 px doku, tulum bölgesi nötr gri + boyanabilir bölge maskesi; shader seçilen rengi yalnızca maskeli bölgeye uygular. Ağda yalnızca iki palet indeksi senkronize edilir. Aynı renk iki oyuncuda tekrar edemez.
- Palet renkleri henüz seçilmedi (test: lacivert, turuncu, kırmızı, yeşil, mor, sarı, siyah tulum; beyaz/sarı/turuncu/mavi/kırmızı baret).
- Eski yedi karakter (Gary, Brenda, Chad, Milo, Walt, Pearl, Tina) şimdilik kullanılmıyor, arşive taşındı: `Assets/Models/Players/_Archive/` (fbx, json, materyaller) ve `Assets/_Archive/Cast/` (prefablar; Resources dışında, build'e girmez). `PlayerCastBuilder` ve `CastLineup` dev araçları eski yola bağlı, yeniden kullanılacaksa güncellenmeli.

---

# Arşiv: eski oyuncu kadrosu (kullanılmıyor)

## Eski kadro (sabit, özelleştirme yok)

Ortak: tatilci misafir, her zaman takılı baret (lamba), "All Inclusive" bilekliği. Aynı iskelet ve animasyon paketi; fark gövde oranı, saç, kıyafet, renk.
Aynı oturumda bir karakteri yalnızca bir oyuncu seçebilir. İsimler çevrilmez.

| # | İsim | Tip | Siluet | Kıyafet | Replik |
|---|------|-----|--------|---------|--------|
| 1 | Gary | Aşırı iyimser baba | Orta boy, hafif göbekli, bıyıklı | Turuncu-sarı Hawaii gömleği, şort, beyaz çoraplı sandalet | "It's basically a cave spa!" |
| 2 | Brenda | Bedava büfe avcısı | Kısa, geniş omuzlu, kıvırcık kahverengi saç | Pembe çiçekli gömlek, yeşil pantolon, baretin üstünde güneş gözlüğü | "I paid for ALL of it." |
| 3 | Chad | Fitness meraklısı | Uzun, çok geniş omuz, dar bel, sarı saç | Neon yeşil atlet, dar şort, spor ayakkabı | "Cave cardio. Let's go." |
| 4 | Milo | Influencer | İnce, uzun, dağınık mavi saç | Pastel mavi-mor gömlek, bol pantolon, kulak çubuğu | "Guys, the lighting here is insane." |
| 5 | Walt | Gergin, fatura derdi | Zayıf, gözlüklü, kel | Soluk yeşil polo, kahverengi pantolon, fazla temiz ayakkabı | "This is not in my itinerary." |
| 6 | Pearl | Ciddi tatil eleştirmeni | Küçük, kalın çerçeveli gözlük, elinde defter | Pembe-turkuaz gömlek, kare şort | "One star. Possibly zero." |
| 7 | Tina | Selfie çeken genç gezgin | Küçük ve yuvarlak, yüksek at kuyruğu, kocaman sırt çantası | Kırmızı tişört, kot şort | "Is the cave on the map?" |
| – | Mr. Buckley (gizli, sonra) | Kılık değiştirmiş Buck | Çok uzun, ince | Siyah-beyaz takım, plaj terlikleri | Hall of Fame / 3. mağara sonrası kilit |

Dolores (emekli) listeden çıkarıldı.
