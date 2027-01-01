# AGENTS.md — MÜHTAS MN82 devir notları

Kullanıcı geliştirmeyi başka bir Windows bilgisayara taşıyor. Türkçe iletişim kur. Önce README.md ve bu dosyayı oku. Kurulum, derleme, fiziksel karta yazma ve aracı hareket ettirme farklı işlemlerdir. Kurulum istendiğinde donanımı hareket ettirme ve karta otomatik yazma.

## Yeni bilgisayarda yapılacaklar

1. Özel depo https://github.com/apeacefulduck/muhtas-mn82 . Hesabın erişimiyle klonla. Giriş bilgilerini dosyalara, loglara veya git uzak adresine yazma. git status ile yerel değişiklikleri koru.
2. Windows 10/11 x64 ve .NET Framework 4.8 ortamını kontrol et. Depo kökünde aşağıdaki adımları çalıştır. İlk komut Windows uygulamasını derler ve test eder. İkinci komut geliştirme araçlarını kurar, kaynaklardan tekrar derler. Sadece kumanda kullanımı için ilk komut yeterli.

~~~powershell
.\Baslat.cmd test
.\scripts\Setup.ps1 -Install
~~~

3. Betik sistemdeki Arduino CLI veya Arduino IDE 2 içindeki CLI'yi bulur. Yoksa WinGet ile ArduinoSA.IDE.stable kurar. Elle araç yolu için -ArduinoCli parametresi var. Arduino yapılandırmasına STM32 indeksini ekler ve STMicroelectronics:stm32@3.1.0 kullanır. Başka sürümü sessizce değiştirmez. Önceki ortam Arduino IDE 2.3.11 ve CLI 1.6.0 idi. İndeks https://raw.githubusercontent.com/stm32duino/BoardManagerFiles/main/package_stmicroelectronics_index.json
4. Yerel betik çalıştırma Windows ilkesiyle sınırlıysa kalıcı güvenlik ayarı değiştirme. İzinli PowerShell ortamı veya kurulu Arduino IDE ile aşağıdaki FQBN üzerinden derle. Çıktılar bin/Muhtas.exe ve work/firmware/Muhtas_Drive.ino.bin. Derleme ve test yalnızca yerel dosya üretir.
5. Sanal sürüş testi için Zig 0.13.0 kullan. Kurulu değilse isteğe bağlı olarak aşağıdaki yerel kurulumu yap. Python yalnızca bu indirme yöntemi için kullanılır.

~~~powershell
py -m pip install --target work/zigpkg ziglang==0.13.0
.\scripts\Setup.ps1 -Firmware -Zig .\work\zigpkg\ziglang\zig.exe
~~~

6. Betik, firmware içindeki gerçek komut çözümleme ve sürüş fonksiyonlarını test için work/drive_logic.hpp içine çıkarır. Kodun sınırları değişirse Setup.ps1 işaretlerini de güncelle. Test, C# uygulamasının ürettiği paketleri sanal pinlerle işler. 51 servo konumu, ileri/geri, gaz kesme, durdurma, zaman aşımı, paket sırası, tekrar ve 70–200 ms gecikmeleri sınar. Bunlar mekanik test değildir.
7. Bluetooth Classic SPP destekli adaptörle HC-05'i eşleştir. Windows cihaz ekleme ekranında gerekirse tüm cihazları göster. Windows'un giden COM portunu kullan. Aynı modülün önceki bilgisayardaki portu COM10, Nucleo sanal portu COM13 idi. Bunları sabit kodlama. Baslat.cmd ile uygulamayı çalıştır. Port seçimi ve bağlantı kullanıcı kontrolünde. Aynı portu Arduino Seri Monitör ile eş zamanlı açma.
8. Başarı ölçütü, derleme ve testlerin geçmesi, donanım varsa COM üzerinden Q2 durum satırları ve değişen I ölçümleri ile PWM 0 ve sürüş kilidinin görülmesidir. Kart yoksa donanım testini yapılmadı olarak belirt. Eski test yazılımları Q2 konuşmaz.

## ST-Link ile geliştirme

- MCU özel PCB üzerindeki STM32F103C8T6, LQFP48, 64 KB flash, 20 KB RAM ve 8 MHz harici kristal. Derleme hedefi **Generic F103C8Tx**. NUCLEO-F091RC üzerindeki ST-LINK/V2-1 sadece programlayıcı. FQBN aşağıdadır.

~~~text
STMicroelectronics:stm32:GenF1:pnum=GENERIC_F103C8TX,upload_method=swdMethod
~~~

- Flash işlemi gerekirse [ST kurulum kılavuzundan](https://dev.st.com/stm32cube-docs/stm32cubecli/latest/en/docs/markup/STM32CubeCLI_Getting_Started/STM32CubeCLI_Installation.html) STM32CubeCLI kur. Yeni terminalde aşağıdakileri çalıştır. Alternatif olarak ST'nin [CubeProgrammer](https://www.st.com/en/development-tools/stm32cubeprog.html) ve [ST-Link sürücüsü](https://www.st.com/en/development-tools/stsw-link009.html) paketleri kullanılabilir. İlk bilgisayarda CubeProgrammer CLI 2.24.0 doğrulandı.

~~~powershell
cube --version
cube bundle install programmer stlink-usb-driver
cube bundle list
cube programmer -l st-link
~~~

- USB sürücü paketini indirmek tek başına Windows'a sürücü kaydetmez. Gerekiyorsa bundle list çıktısındaki stlink-usb-driver klasörünün bin altındaki imzalı INF dosyalarını yönetici onayıyla pnputil /add-driver "<bin-yolu>\*.inf" /install komutuyla kur. Arduino IDE üzerinden yükleme için STM32_Programmer_CLI.exe dizini PATH üzerinde olmalı.
- Güç kapalıyken CN2 üzerindeki iki jumperı çıkar. Nucleo CN4 ve kart J5 arasında 1→1 hedef gerilim referansı, 2→2 SWCLK, 3→3 GND, 4→4 SWDIO. Kart kendi regülatöründen beslenir. Nucleo 3V3 çıkışını ayrıca bağlama. 5 NRST için SB12 açık olmalı, 6 kullanılmıyor. [UM1724 s.19–20](https://www.st.com/resource/en/user_manual/um1724-.pdf#page=20)
- Yalnızca yükleme istendiğinde motor gücünü ayır, kumandayı kapat ve tek doğru probu seç. Önce kimlik ve gerilimi oku. Bu kartta 0x410, 64 KB, 3,26–3,27 V görüldü. Hedefi doğrulamadan yazma. Dört kabloyla NORMAL mod ve düşük SWD hızı kullanıldı. HOTPLUG yazma denemesinde hata yaşandı. Aşağıda ilk satır kimlik kontrolü, ikinci satır yazma, doğrulama ve reset yapar. Bunlar kurulum komutu değildir.

~~~powershell
cube programmer -c port=SWD mode=NORMAL freq=240 -r16 0x1FFFF7E0 2
cube programmer -c port=SWD mode=NORMAL freq=240 -d work/firmware/Muhtas_Drive.ino.bin 0x08000000 -v -rst
~~~

## Bağlantılar ve çalışan sürüm

| Bileşen | Bağlantı |
|---|---|
| J6 BNO055 | 1 VIN 3V3, 2 boş, 3 GND, 4 PB6 SCL, 5 PB7 SDA, 6 PA7 reset. I²C 100 kHz, 0x28 görüldü, 0x29 da taranır. |
| J7 HC-05 | 2 +5 V modül beslemesi, 3 GND, 4 PA10 RX, 5 PA9 TX. STATE ve KEY bağlı değil. UART 9600 8N1. |
| J8 IBT-2 / BTS7960 | 1 RPWM PA0, 2 LPWM PA1, 3 R_EN PB0, 4 L_EN PB1, 5–6 akım algılama bağlı değil, 7 +5 V, 8 GND. PB12 → Q1 → 74AHCT125 OE. Motorun B+/B− güç hattı ayrıdır. |
| J9 servo | 1 kare ped GND kahverengi, 2 +5 V kırmızı, 3 PA6 PWM sarı. Direkt batarya bağlama. |

- hardware/ altında kayıtlı KiCad 9 şema ve PCB kopyaları var. Açık editördeki kaydedilmemiş değişiklikleri içermez. Kart üretildi. 2,93 V besleme sorununun kullanıcı tarafından çözüldüğü bildirildi. ST-Link ile gerilim tekrar kontrol edildi.
- İlk testte PB12 LOW fiziksel ölçüldü. BNO055 AMG verileri SWD'den ve HC-05 üzerinden okundu. Eski test kodunda PING/PONG iki yönlü doğrulandı. Eski COM13 çıktısı Nucleo tarafındaydı. Şimdiki sürüş protokolü PING kullanmaz.
- Önceki 85 ms tek paket kuralı bağlantıyı düşürüyordu. Şimdi yaklaşık 85 ms arayla Q2, zaman etiketi, kilit durumu, işaretli PWM ve direksiyon komutu gönderilir. Son üç sorgu saklanır, en fazla 200 ms eski ve tekrar kullanılmamış yanıtlar kabul edilir. Komutlar A (nötr açma), D (sürüş), ! (kilit). A ve D için ASCII gövde, yıldız, iki haneli CRC-8 (0x07) ve LF kullanılır. Uygulama ve firmware birlikte güncellenmeli.
- Kart 300 ms geçerli komut almazsa kilitlenir. Yön değişiminde 500 ms nötr, hız kademeleri %12–40, PWM 16 kHz. Arayüz odağı kaybederse durdurma gönderir. Donanım geri bildirimi yok. Ekrandaki PWM ve servo değerleri komuttur, ölçülen hız veya açı değildir.
- Kullanıcı ilk yönlerin ters olduğunu bildirdi. Güncel kartta W→LPWM, S→RPWM, A→1800 µs, D→1200 µs. TIM3 50 Hz, merkez 1500 µs, iki taraf ayrı 20 µs adımlı. Yazılım 1000–2000 µs ile sınırlı. Kilitliyken servo darbesi kapalı. Yönleri tekrar varsayılan olarak tersleme. Kullanıcı sistemin çalıştığını söyledi. Yeni PC sürümünde otomatik COM10 açılışı kaldırıldı.

## Bir sonraki deney

Öncelik direksiyon uç noktası (EPA). En son ekranda sol 1900 ve sağ 1100 µs görüldü. Bunlar kesinleşmiş maksimumlar değil. Başlangıç hâlâ 1800 ve 1200. Basit cetvel, kâğıt ve iletkiyle iki ön tekerleğin merkezden sapmasını ayrı ölç. Zorlayarak sınır arama. Üç tekrar yapıp tests/epa.csv kopyasına kaydet. Servo mili, tekerlek ve aracın yönelim açıları farklı büyüklüklerdir.

Amaç MN82 ile ham IMU ve EKF yönelim hatalarını bağımsız bir referansa karşı ölçmek. Örneğin gövdeye sabit doğrultu işaretiyle zeminde 0°, 30° ve 60° dönüşler ölçülecek. Direksiyon açısı ile gidilen mesafe sadece kinematik tahmin sağlar. Manyetik parazit, jiroskop ofseti, durağan sürüklenme, açı RMSE ve tekrarlanabilirlik değerlendirilecek. Henüz EKF veya 100 Hz veri kaydı yok. Mevcut I paketi yaklaşık 340 ms arayla ivme, manyetik alan ve açısal hızın üçer ham bileşenini taşır. Ölçekler sırasıyla 100, 16, 16. 100 Hz çalışmaya geçmeden önce MCU zaman damgası, UART kapasitesi ve sensör güncelliğini ele al. BNO055 NDOF bağımsız referans sayılmaz.

## Sağ dönüş deneyi güncellemesi

app/TurnTrial.cs ve app/Muhtas.cs birlikte derlenir. Baslat.cmd test, bilgisayardaki deney fazlarını ve CSV kolonlarını da sınar. Mevcut Q2 ile çalışır, karta yeni yükleme gerekmez. Deney yalnızca sürüş açık, gaz ve direksiyon sıfır, seçim kalibrasyon dışında ve bağlantı güncelken başlatılır. Sağ komut onayı görülmezse gaz gönderilmez. Ekrandaki sağ sınır kullanılır. Donanım konumu ölçülmüyor. Otomatik deneyi kullanıcı başlatır. Fiziksel süreleri bağımsız ölçmeden tam zamanlama veya yönelim doğruluğu iddiasında bulunma. BNO055 AMG örnekleri yaklaşık 3 Hz hızındadır. İlk kıyas için gerçek gövde açısını işaretle. Sonrasında MCU üzerinde yüksek hızlı zaman damgalı gyro kaydı eklemeyi değerlendir.
