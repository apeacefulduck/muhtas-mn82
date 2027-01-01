# MÜHTAS · MN82

MN82 aracını Windows bilgisayardan HC-05 üzerinden sürmek, BNO055 verilerini izlemek ve direksiyonun iki uç noktasını ayrı ayarlamak için kullanılan uygulama ve STM32F103C8T6 yazılımı.

**Yeni bilgisayarda bir ajanla devam edeceksen [AGENTS.md](AGENTS.md) dosyasını okut.** Kartta Q2 yazılımı zaten yüklüyse tekrar programlama gerekmez.

## Hızlı başlangıç

1. Windows 10/11 x64 üzerinde depoyu klonla veya GitHub ZIP dosyasını ayıkla. Gizli depoya erişim için GitHub hesabınla oturum aç.
2. Kartın motor beslemesini ayır. HC-05'i Windows Bluetooth ayarlarından eşleştir. Görünmezse cihaz ekleme ekranında tüm cihazları göster. Bağlantı için HC-05'in **giden** COM portunu seç. ST-Link'in sanal COM portu farklıdır.
3. Arduino Seri Monitör açıksa kapat. **Baslat.cmd** dosyasına çift tıkla. Windows ile gelen .NET Framework 4.x derleyicisiyle uygulamayı derler, test eder ve açar. Visual Studio, Python veya Arduino IDE yalnızca kumanda için gerekmez.
4. Port listesinden HC-05'i seçip **Bağlan** düğmesine bas. Listeyi açınca portlar yenilenir. İlk bilgisayarda COM10 kullanıldı. Yeni bilgisayarda farklı olabilir. Başarılı bağlantıda COM numarası, canlı ölçümler ve kilitli durum görünür.
5. Sonraki açılışlarda üretilen `bin\Muhtas.exe` tek başına çalışır. Kaynak değişince açık uygulamayı kapatıp Baslat.cmd ile tekrar derle.

## Kumanda

| Kontrol | İşlev |
|---|---|
| Sürüşü aç | Tuşlar bırakılmışken etkinleştirir. Servo merkeze dönebilir. |
| W / S | İleri / geri. Tuş bırakılınca gaz kesilir, araç bir süre yuvarlanabilir. |
| A / D | Sol / sağ. Tuş bırakılınca merkez komutu gönderilir. |
| 1–5 | PWM üst sınırı %12, %18, %25, %32, %40. Her açılışta %12. |
| Space veya Esc | Komutu keser ve sürüşü kilitler. Fiziksel güç kesici değildir. |
| Sadece direksiyon | Kalibrasyon sırasında uygulama sıfır gaz gönderir. |

Önce aracı sağlam bir desteğe al ve tekerlekleri serbest bırak. Hareketli parçalardan uzak dur. İlk hareket denemesini düşük kademede, fiziksel güç kesme imkânıyla yap. Bağlantı kaybında kart 300 ms geçerli komut alamazsa kilitlenir. Arayüz odağı kaybederse durdurma gönderir.

## Direksiyon kalibrasyonu

Sürüş kilitliyken **Sadece direksiyon** seç. Başlangıçta sol 1800 µs, merkez 1500 µs, sağ 1200 µs. PWM frekansı 50 Hz. Artı her yönde hareketi 20 µs artırır, sağdaki sayı bu yüzden azalır. Uygulama 1000–2000 µs aralığını aşmaz. Bunlar mekanik sınır garantisi değildir.

Tekerleğe paralel bir cetvel ve iletkiyle merkezden sapmayı ölç. Sağ ve sol tekerleği ayrı kaydet. Her adımda merkeze dön. Hareket artmazsa, sürtme, esneme veya sürekli vızıltı olursa hemen bırak ve önceki rahat konuma dön. Ayarları kilitliyken değiştir. Değerler oturumlar arasında saklanmaz. Deney kaydı için [CSV şablonunu](tests/epa.csv) kopyala.

## Geliştirme

Depo kökünde PowerShell kullan. Kurulum komutları motora komut göndermez ve kartı programlamaz.

~~~powershell
# Yalnızca Windows uygulamasını derle ve test et
.\Baslat.cmd test
# Arduino IDE veya CLI ve STM32 çekirdeği yoksa kur, ardından derle
.\scripts\Setup.ps1 -Install
# Mevcut geliştirme ortamında yeniden derle
.\scripts\Setup.ps1 -Firmware
# İsteğe bağlı, Zig 0.13.0 ile sanal pin testleri
.\scripts\Setup.ps1 -Firmware -Zig 'C:\tools\zig\zig.exe'
~~~

- [Windows kaynak kodu](app/Muhtas.cs) · [Kart yazılımı](firmware/Muhtas_Drive/Muhtas_Drive.ino) · [Şema ve PCB](hardware/) · [Kurulum ve proje geçmişi](AGENTS.md)
- Sensör ekranı ham AMG ölçümlerini gösterir. EKF, mutlak yönelim ve deneysel hata istatistikleri henüz uygulanmadı.

## Sağ dönüş deneyi

1. Zeminde aracın boyuna eksenini iki sabit gövde işaretiyle çiz. Başlangıç ve bitiş kağıtlarına birbirine paralel birer referans çizgisi koy. Kayma payı dahil parkuru boşalt. Önce tekerlekler havadayken dene.
2. Giden HC-05 portunu seç ve bağlan. Sağ sınırı mekanik zorlanma olmadan ayarla. Sadece direksiyon seçimini kapat. Sürüşü aç ve araç hareketsizken WASD tuşlarını bırak.
3. Sarı **Sağ deneyi** düğmesine bas. Düğme seçilen manuel kademeden bağımsız %25 hedefler. 0,5 s gazsız sağ komutundan sonra 1 s sağa, ardından 2 s merkeze komut verilir. Gaz kesilip kilitlenir. Motor boşa çıkınca araç biraz ilerleyebilir. Space, Esc, WASD veya pencere odağının kaybı deneyi iptal eder.
4. Araç durunca aynı gövde eksenini tekrar işaretle. İki gövde doğrultusu arasındaki açı yönelim değişimidir. Başlangıç ve bitiş noktalarını birleştiren çizgi tek başına bu açıyı vermez. En az üç tekrar yap.
5. CSV dosyaları Windows Belgeler/Muhtas/Deneyler klasöründedir. Faz 0 hazırlık, 1 sağ dönüş, 2 düz, 3 bitiş. Q2 satırları kartın bildirdiği PWM ve servo komutu, I satırları ham IMU ölçümleridir. pc_ms bilgisayarda geçen süre, board_query_ms kartın sorgu zamanıdır. Bunlar sensör örneğinin donanımsal zaman damgası değildir. tam/iptal dosya adı yazılım dizisinin durumudur.

Süreler bilgisayar saatine göre yaklaşık değerlerdir. Q2 periyodu, Bluetooth gecikmesi, motor rampası ve servo tepkisi gerçek hareket sürelerini etkiler. Gaz yüzdesi kuvvet veya hız ölçümü değildir. Net kuvvet bağımsız ölçülmeden F=ma tek başına teorik ivme vermez.
