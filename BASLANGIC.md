# İlk çalıştırma

1. Unity Hub üzerinden bir **Unity 6 LTS Editor** kur; Hub'ın açılış/lisans adımlarını tamamla. Kesin sürüm, kurulu Editor'dan okunacak.
2. PowerShell'de `cd D:\Game\TowerDuel` komutunu çalıştır.
3. `.\Tools\Open-Unity.ps1` komutunu çalıştır. Birden fazla Editor varsa hata mesajındaki `-EditorPath` seçeneğine kurduğun Editor'ın `Unity.exe` yolunu yaz.
4. Unity açılıp dosyaları içe aktardıktan sonra **Tools > TowerDuel > Create or Open Battle Scene** seç.
5. **Play** düğmesine bas. Game penceresinde mümkünse **16:9** görünüm kullan.
6. Oyunun giriş kartında **Enter the Arena** düğmesine bas. Sen hazır olana kadar maç süresi işlemez.

Dosya kopyalaman veya Inspector'da alan bağlaman gerekmiyor. Başlatma betiği gerçek Editor sürümünü doğrulamadan proje sürümü yazmaz. Unity kurulu değilse betik açık bir hata verir.

## Nasıl oynanır?

- Kartı tıklayarak veya **1 / 2 / 3** tuşlarıyla seç.
- Mavi alanın içine tıkla; seçili birim oraya çıkar ve kendiliğinden savaşır.
- Tank 5, Fighter 3, Ranger 4 enerji harcar. Enerji saniyede 0,8 dolar; üst sınır 10.
- **Esc** duraklatır, **R** yeniden başlatır. Pencereden ayrılınca oyun duraklar; **Resume** ile devam et.
- **Space**, seçili kartı ön hatta (40 konumuna) bırakır. Fareyle arka tarafa bırakarak birlik toplamak için zaman kazanabilirsin.
- **Q / Rally**, sahadaki mevcut birliklerine 4 saniyeliğine %35 saldırı hızı ve %20 hareket hızı verir. 2 enerji harcar, 18 saniyede yeniden hazır olur. Sonradan çıkan birlikler eski Rally'yi almaz.
- **M** sesi açıp kapatır; **V** görsel hareketi azaltır. Bu seçeneklerin giriş, duraklatma ve sonuç ekranlarında düğmeleri de var. **Enter**, giriş ekranında maçı başlatır, duraklatılmış oyuna devam eder veya biten maçı yeniden açar.
- Son **30 saniyede** iki tarafın enerji yenilenmesi iki katına çıkar.
- Rakip kuleyi yık veya 90 saniye sonunda kule canında üstün ol.

## İlk oyun testi

1. Üç kartı ayrı ayrı seç ve mavi bölgeye bırak. Tankın yavaş, Fighter'ın hızlı, Ranger'ın uzaktan saldırdığını gözle.
2. Enerjin yetmiyorken kart bırakmayı dene: birim çıkmamalı, açıklama görünmeli.
3. Orta alana ve kırmızı bölgeye tıkla: birim çıkmamalı, enerji eksilmemeli.
4. Rakibin birim çıkardığını, birimlerin ve kulelerin can kaybettiğini gör.
5. Duraklat ve birkaç saniye bekle: süre, enerji ve birimler sabit kalmalı. Devam et.
6. Maç bitince sonucu kontrol et. **Play Again** veya **R** ile süre 90'a, enerji 5'e, kuleler 1000 cana dönmeli; eski birimler silinmeli.
7. Game penceresini yeniden boyutlandır: kartların ve mavi bölgenin tıklama alanları görselle aynı yerde kalmalı.

## Görsel geliştirmeler için kısa kontrol

- Kartların kalkanlı Tank, kılıçlı Fighter ve yaylı Ranger çizimleri birbirinden ayırt edilebilmeli.
- İmleç mavi alandayken yerleştirme önizlemesi görünmeli; enerji yetmezse kırmızı uyarı vermeli. Tıklanan yatay konum esas alınır; oyun tek koridorda ilerler.
- Ok/kule atışları hedefe gitmeli, yakın dövüşte kısa çizgi efekti ve hasar sayıları görünmeli. Efektler görseldir; hasarı simülasyon hesaplar.
- Yeni birimlerde halka, kaybolan birimlerde parçacık; kule vurulduğunda kısa parlama görünmeli.
- Son 15 saniyede sayaç kırmızıya dönmeli. Duraklatınca su animasyonu ve savaş efektleri de durmalı.
- Sonuç kartında kule canları, oynanan süre ve yerleştirdiğin kart sayısı görünmeli. Yeniden başlayınca eski efektler temizlenmeli.

Hata bildirirken Unity sürümünü, yaptığın işlemi ve Console'daki ilk kırmızı hatayı paylaş. Unity 6000.3.29f1 ile derleme, Windows oyuncu build'i ve otomatik maç çalıştırma geçti. Gerçek oyundan alınan 1280×720 ekranlar `docs/screenshots` içinde; insan tarafından oynanış ve sesi dinleme kontrolü hâlâ gerekli.

## Yeni taktikler

| Kart | Avantajı | Dikkat et |
| --- | --- | --- |
| Tank | Ranger saldırılarından %30 az hasar alır | Fighter, Tank'a %35 fazla hasar verir |
| Fighter | Tank'ı daha hızlı eritir | Ranger, Fighter'a %25 fazla hasar verir |
| Ranger | Fighter'a karşı etkilidir, uzaktan saldırır | Canı düşük; önüne Tank koymak faydalı olabilir |

Bu bonuslar birimlerin birbirine saldırısında geçerli; kule saldırısının hasarı sabit. Düşman da enerji ödeyerek Tank + destek dizilimi kurar ve karşılaşmada Rally kullanabilir. Değerler ilk oyuncu testlerinden sonra dengelenecek.

## Üçüncü sürümün kısa testi

1. Giriş ekranındaki üç taktik satırını ve kart yazılarını kontrol et; kesilen metin varsa bildir. **Enter** ile başla.
2. Tank ile Ranger'ı peş peşe çıkar; tek birim göndermekle birlik göndermenin farkını gözle.
3. Sahada birliğin ve 2 enerjin varken **Q** bas: enerji düşmeli, altın işaret görünmeli, yeniden kullanım sayacı başlamalı. Peş peşe Q basmak ekstra enerji harcamamalı.
4. Son 30 saniyede **Final Push / 2x Energy** bildirimi görünmeli; enerji daha hızlı dolmalı.
5. **M** ve **V** seçeneklerini dene. Hareket azaltıldığında su/asker salınımı ve parçacıklar durmalı; atış hedefleri anlaşılır kalmalı.
6. Sonuç ekranındaki birlik, yenilgiye uğratılan düşman ve kule hasarı sayılarını kontrol et. **Enter** ile yeni maç aç; eski birlikler, buff'lar ve sayaçlar taşınmamalı.

Ses modülü eklendiği için önceki sürümü açmış olsan bile `Tools\Open-Unity.ps1` betiğini yeniden kullan. Betik modül sürümünü kurulu Editor'dan okur; mevcut diğer paketleri korur.

## Unity kavramları

**Scene**, oyunun açılacağı sahne dosyasıdır. Menü komutu bunu otomatik oluşturur. **GameObject**, sahnedeki nesnedir; `TowerDuel` nesnesi oyunu başlatır. Üzerindeki **MonoBehaviour** (`BattleGame`) Unity'nin `Update` ve `OnGUI` çağrılarını alır. Java'daki sıradan sınıflara benzeyen `BattleSimulation` ise Unity'den bağımsızdır; savaş kuralları oradadır. **Play Mode**, Editor içinde oyunu çalıştırdığın moddur; Play'den çıkınca çalışma anındaki maç silinir.
