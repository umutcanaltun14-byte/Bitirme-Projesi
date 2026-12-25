# Bitirme Projesi — BODOSLAMA FIGHT

**Bitirme Projesi (Bodoslama Fight)**, **Unity 6 (`6000.6.8f1`, URP)** ve **Blender 5.3** kullanılarak sıfırdan geliştirilmiş, **1. ve 3. şahıs kamera geçişli** aksiyon, gizlilik, parkur ve boss savaşı oyunudur.

---

## Öne Çıkan Özellikler

- **5 Özgün Dünya & 10 El Yapımı Bölüm + Atış Poligonu:**
  1. **Bölüm 1–2 (Cennet):** Şafak Tapınağı & Günbatımı Vadisi (Lazerler, Dikenler, Döner Bıçaklar, İlk Zipline)
  2. **Bölüm 3–4 (Doğa):** 20m Spiral Gece Ormanı Kulesi & Yağmurlu Kanyon Yüzen Adaları
  3. **Bölüm 5–6 (Hava):** Çift Zipline Gök Tapınağı & 18m Gece Fırtınası İniş Kalesi
  4. **Bölüm 7–8 (Su):** Ay Işığı Liman İskelesi & Yeraltı Kristal Mağarası (**750 HP Minigun Boss**)
  5. **Bölüm 9–10 (Cehennem):** Lav Zindanı (**1000 HP Samuray Boss**) & Kızıl Tutulma (**1350 HP Kızıl Şeytan Melek Final Boss**)
  6. **Deneme Alanı (Poligon):** Sabit/hareketli hedefler ve tüm 6 silahın anında test edilebildiği kapalı atış poligonu.
- **Blender 5.3 Özel 3D Üretim Hattı:**
  - Ana kahraman, parmaklı FPS boksör elleri, yüz detaylı 7 bot sınıfı, 3 özgün Boss, 6 silah modeli, 5 tema heykeli, mimari parkur/siper/portal/fener/tuzak/doğa FBX modelleri ve 36 adet 512×512 PBR (Albedo + Normal Map) yüzey dokusu.
- **Akıcı Hareket & Savaş Mekanikleri:**
  - Çift Zıplama (`Space x2`), havada ve yerde Takla (`C`, boss saldırılarına karşı kısa dodge penceresi), Eğilme (`Ctrl`), E tuşuyla Zipline, arkadan yakın dövüş tek atma (Stealth Backstab), kafa/gövde/bacak ayrı hitbox sistemi, mavi silah hologramları ve zorluğa göre ölçeklenen kalp can hologramları.
- **PC & Steam Performans Optimizasyonları:**
  - Paylaşımlı GPU mesh havuzu (`WorldTiledUV`), sıfır-GC önbellekli UI (`OnGUI`), URP SRP Batcher, gereksiz tam ekran kopya/ek gölge paslarının kapatılması, 3 kademeli gerçek zamanlı PC grafik ayarı (**Düşük / Orta / Yüksek**) ve FPS sınırlama.

---

## Kontroller

| Tuş | Eylem |
|---|---|
| `W / A / S / D` | Hareket |
| `Shift` | Koş (Stamina) |
| `Space` / `Space x2` | Zıpla / Çift Zıpla (Bölüm 3+) |
| `Ctrl` | Eğil (Yüksek lazerlerden geç / gizlen) |
| `C` | Takla / Dodge (Bölüm 2+) |
| `E` | Zipline ile karşıya geç |
| `Sol Tık` | Yumruk / Saldırı / Ateş |
| `Sağ Tık` | Nişan / Dürbün / Yay Ger / Blok |
| `R` | Şarjör Değiştir / Hızlı Tekrar |
| `1–7` veya `Tekerlek` | Silah Değiştir |
| `V` | 1. Şahıs / 3. Şahıs Kamera Geçişi |
| `ESC` | Duraklatma & Ses Menüsü |

---

## Kurulum & Windows PC (`.exe`) Build Alma

1. Projeyi **Unity 6 (`6000.6.8f1`)** ile açın.
2. Tüm sahneleri son hâliyle yenilemek için üst menüden **`Tools > Bodoslama Fight Sahnesi Kur`** seçeneğini çalıştırın.
3. Çalıştırılabilir Windows PC sürümü üretmek için **`Tools > Windows PC (.exe) Build Al (Hocaya & Steam)`** seçeneğine tıklayın — hazır klasör `Builds/BodoslamaFight_PC/Bodoslama Fight.exe` konumunda oluşturulur.
