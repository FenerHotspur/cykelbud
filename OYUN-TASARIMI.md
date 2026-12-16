# CYKELBUD — Oyun Tasarımı (çalışma adı)

**Tür:** 1–4 kişilik kanepe (aynı ekran) yarış / teslimat oyunu
**Mekân:** Kopenhag — Valby, Frederiksberg, Indre By, Nørrebro
**Görünüş:** 16-bit piksel sanatı, 1920×1080 (4K'ya ölçeklenir), siyah bant yok
**Motor:** Unity 6 (6000.6.9f1) + Xbox GDK PC paketleri (sonra konsol)
**Diller:** Türkçe, İngilizce, Danca
**Hedef platform sırası:** PC (itch.io → Steam / Microsoft Store) → Xbox (ID@Xbox sonrası)

## Tek cümlede
Kopenhag'ın bisiklet yollarında paket taşıyan kuryeler: en hızlı, en kibar (ya da en kaba) kurye kazanır.

## Temel döngü (bir tur ≈ 3 dakika)
1. Haritada paket noktası belirir (fırın, kitapçı, plak dükkânı…).
2. Kuryeler paketi alır, adrese yetişir.
3. Hızlı teslimat = çok puan. Bisiklet yolunda hızlısın, kaldırımda yavaş, parkta daha da yavaş.
4. Zil (DING!) ile yoldaki turistleri kenara çekersin.
5. Tur sonunda puan tablosu, sonraki semt.

## Kontroller (Xbox kolu)
| Tuş | İş |
|---|---|
| Sol çubuk | Gitmek istediğin yön (ne kadar itersen o kadar hızlı) |
| A | Pedala yüklen (sprint) |
| B | Fren |
| X | Zil |
| Menu (Start) | Katıl / duraklat |
| View (Select) | Dil değiştir |
Klavye: WASD/oklar, Shift sprint, Ctrl fren, Space zil, Enter katıl, Esc duraklat, Tab dil.
PS kolunda tuş adları otomatik değişir.

## Danimarka mizahı (ileride)
- Turist grupları bisiklet yolunda yürür → zil çal.
- Knippelsbro açılır, herkes bekler.
- Yağmur başlayınca herkes aynı anda yağmurluk giyer.
- Kanelsnegl = hız artışı, kırmızı ışıkta beklemezsen ceza puanı.

## Modlar
- **Yarış:** 1–4 kişi, herkes kendine.
- **Yoğun saat (co-op):** birlikte belli sayıda paketi yetiştir.
- **Kariyer (tek kişi):** semt semt ilerle, yeni bisiklet ve kıyafet aç.

## Xbox'a hazırlık
- Aynı ekranda 4 kol
- Xbox başarımları (GDK API paketi ile)
- Kayıt (bulut kayda hazır yapı)
- Erişilebilirlik: renk körlüğü için oyuncu renklerine ek şekil işaretleri
