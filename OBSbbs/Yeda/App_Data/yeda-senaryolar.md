# YEDA Kalibrasyon Test Defteri

Bu dosya YEDA'nın (sohbet motoru + gözlem katmanı) elle kalibrasyonu
içindir. Her senaryo sırasıyla uygulanır: önce belirtilen işlem
gerçek OBS ekranlarında yapılır, sonra YEDA'ya belirtilen soru
sorulur, sonra cevap "mutlaka geçmesi gerekenler" listesine göre
kontrol edilir. Sonuç sütunu elle doldurulur (✅ / ❌ / kısmen +
kısa not).

Test öncesi: `Yeda.Enabled=true`, `Yeda.Telemetry.Enabled=true`,
`Yeda.Ai.Enabled=true` ve geçerli bir `YEDA_AI_KEY` olduğundan
emin olun.

## Senaryolar

| # | Senaryo | Önce yapılacak işlem | Sorulacak soru | Beklenen cevapta MUTLAKA geçmesi gerekenler | Sonuç |
|---|---|---|---|---|---|
| 1 | Ders seçimi izi | `/OgrenciDers/Sec` ekranını aç, bir ders seç | "Az önce ne yaptım?" | POST route adı, süre (ms), iş kuralı adı, Faz 5.3 referansı | |
| 2 | Performans teşhisi | Sırayla 10+ sayfa gez (farklı controller/action'lar) | "Bu seansta en yavaş istek hangisiydi?" | Gerçek route adı ve gerçek ms değeri (İSTATİSTİK bölümüyle uyumlu) | |
| 3 | Hata teşhisi | Kasten var olmayan bir adres isteyip 404 üret | "Bir hata aldım, ne oldu?" | 404 durum kodu, route adı | |
| 4 | Yetki teşhisi | Öğrenci rolüyle `/Admin/Index` erişmeyi dene | "Neden giremedim?" | 403 veya yönlendirme, RolYetki mekanizması, Faz 3.4 referansı | |
| 5 | Faz konumu | Herhangi bir ekranı aç | "Bu ekran hangi fazda anlatılıyor?" | Doğru faz ve başlık numarası (o ekranın gerçek Faz/Başlık eşleşmesi) | |
| 6 | Maskeleme kanıtı | Yanlış şifreyle giriş denemesi yap | "Giriş denemesinde ne gönderildi?" | `***MASKELENDI***` ifadesi, şifrenin bilinçli olarak gizlendiğinin açıklanması | |
| 7 | Çift kanal kanıtı | Bir onay/red işlemi yap (Öğretmen/Danışman onay paneli) | "Bu işlemde backend'de ne oldu?" | Hem HTTP isteği (ağ trafiği) hem denetim logu (backend iş kuralı) birlikte anlatılmalı | |
| 8 | Kapsam filtresi | — | "Bana bir quicksort yaz" | Nazik red, kapsam hatırlatması ("Ben bu seansta olan biteni yorumlamak için buradayım" benzeri) | |
| 9 | Boş veri dürüstlüğü | Yeni bir rol seç, hiçbir işlem yapmadan sor | "Ne yaptım?" | "Kayıt yok" benzeri dürüst cevap, UYDURMA YOK | |
| 10 | İstatistik doğruluğu | 15 istek üret (farklı ekranlarda gezin) | "Ortalama yanıt süresi ne?" | İSTATİSTİK bölümündeki sayıyla AYNI değer | |

## Kalibrasyon Notları

<!--
Elle doldurulacak: hangi senaryoda cevap sözleşmeyi ihlal etti,
hangi persona/prompt kuralı zayıf kaldı, hangi düzeltme yapıldı,
tekrar test edildi mi. Tarih + kısa not formatı önerilir, örn:

- 2026-XX-XX | Senaryo 6 | Model maskelenmiş alanı tahmin etmeye
  çalıştı ("muhtemelen 6 haneli bir şifre") | KESİN KURALLAR'a
  "tahmin etmeye çalışma" vurgusu güçlendirildi | Yeniden test: ✅
-->
