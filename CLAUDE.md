# Rock Bottom Resort: Paradise, Below

3D birinci şahıs co-op crafting-survival korku oyunu. Oyuncular "bedava ada tatili" kazanır, otel lobisine varır ve altın madenlerinde çalıştırılır. Patron Mr. Buck Vale, imza cümlesi: "Enjoy your stay. Indefinitely." Oyun dili İngilizce (uluslararası hedef); geliştirici iletişimi Türkçe.

Tam tasarım: `Docs/GDD.md` (tek doğruluk kaynağı). Çelişki olursa GDD geçerlidir.

## Teknik
- Unity 6000.3 LTS, URP, Linear renk uzayı, Input System.
- Netcode for GameObjects 2.x. İlk günden ağ kodu yazılır; host-authoritative (saat, para, enerji, canavar AI host'ta). Tek oyuncu = tek başına host.
- Oyuncu hareketi owner-authoritative (ClientNetworkTransform).
- Labirent seed tabanlı; kırılan taş listesi senkronize edilir.
- Steam lobi / proximity voice sonra.

## Klasör düzeni
`Assets/Scripts/{Core,Player,World,Monsters,UI}`; her alan için gerekirse ayrı asmdef. Sahne ve prefab'lar `Assets/Scenes`, `Assets/Prefabs`.

## Çalışma kuralları
- Git: ana dal `main`. Küçük, anlamlı commit'ler; Unity `.meta` dosyaları commit edilir. `Library/`, `Temp/` commit edilmez.
- Büyük binary'ler (blend, fbx, ses) için ileride Git LFS düşünülecek.
- Dinamik zorluk ve yönetmen (director) değerleri oyuncuya gösterilmez; HUD'da stres barı yok. Ayarlar `ScriptableObject` (`DirectorProfile`) ile tutulur.
- Cave Johnson sadece ilham; Buck Vale'in repliklerini kopyalama.
- Ton: tekne/lobi hiciv, madenler ciddi korku; Buck madende nadir ve bozulan sesle konuşur.

## Prototip 0 kapsamı
Seed'li labirent, kırılabilir taşlar (kademeli kırılma, okunabilir/sessiz taş), gürültü sistemi, enerji/lamba, örümcek, gerçek zamanlı saat, 18:00 asansör ve geç check-out ücreti, kira ekranı, yönetmen Tier 1 (zaman eğrisi + bütçe).
