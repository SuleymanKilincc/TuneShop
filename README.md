# TuneShop

Bir modifiye atölyesinin yönetim sistemi ve araç performans hesaplama motoru.
Müşteri arabasını getirir; atölye parça takar ya da çıkarır; program gücü, 0-100 süresini, son hızı, freni ve yol tutuşunu
hesaplar, fiyatı çıkarır, teklif PDF'i verir ve her şeyi veri tabanına kaydeder.

![Modifiye Atölyesi](docs/images/garage.png)

> Nesne Tabanlı Programlama (YMH219) dönem projesi. C# / .NET 10, WinForms, DevExpress, PostgreSQL.

## Neler yapıyor?

- **Müşteri ve araç kaydı:** müşteri ekle / düzenle / sil / ara, müşterinin plakalı araçları. Telefon ve plaka doğrulanır, tekrar edemez.
- **Araç ve parça kataloğu:** 6 örnek araç, 44 örnek parça (15 parça türü: motor, turbo, intercooler, egzoz, fren, jant, lastik, boya, spoiler, body kit...). Her parçanın fiyatı, ağırlığı ve işçilik saati var.
- **Modifiye Atölyesi:** araç seç, parça tak, sonucu anında gör. Motor uyumsuz kombinasyonları engeller ya da uyarır (ör. 1,0 bar üstü turbo için intercooler gerekir; 17 inç lastik 18 inç janta uymaz).
- **Hesaplama motoru:** güç, tork, ağırlık, 0-100 km/s, son hız, fren mesafesi, yol tutuşu, performans sınıfı ve dyno eğrisi.
- **Garaj görünümü:** araba kodla çizilir; boya, jant, spoiler, body kit ve alçaltma çizime yansır.
- **Teklif ve iş emri:** modifiye teklife dönüşür, veri tabanına yazılır, A4 PDF olarak alınır. Durum akışı: Teklif → Onaylandı → Tamamlandı (ya da İptal). Teklifteki fiyatlar katalog fiyatı değişse bile sabit kalır.
- **Yapay zekâ danışmanı:** müşterinin isteğini (bütçe, kullanım şekli) dinler, kataloğa bakar, kombinasyonları **hesaplama motoruna hesaplatır** ve denetlenmiş bir modifiye önerir. Tek tıkla araca takılır.
- **Randevu takvimi:** hangi araç ne zaman gelecek (DevExpress Scheduler). Atölyede iki lift var; üçüncü araç aynı saate yazılamaz.
- **Panel:** tamamlanan ciro, bekleyen teklifler, iş emirlerinin durumu ve en çok istenen parçalar grafikle.

## Ekran görüntüleri

| | |
| --- | --- |
| ![Özet](docs/images/summary.png) **Özet:** fabrika ile şimdiki değerler | ![Dyno](docs/images/dyno.png) **Dyno:** güç ve tork eğrisi |
| ![Danışman](docs/images/advisor.png) **Yapay zekâ danışmanı** | ![İş emirleri](docs/images/orders.png) **İş emirleri** |
| ![Müşteriler](docs/images/customers.png) **Müşteriler** | ![Parça kataloğu](docs/images/parts.png) **Parça kataloğu** |
| ![Randevular](docs/images/calendar.png) **Randevu takvimi** | ![Panel](docs/images/dashboard.png) **Panel** |

Teklif PDF'i:

![Teklif](docs/images/quote.png)

## Nasıl çalışıyor?

Projeler tek yönlü bağlanır; hesaplama çekirdeği ekranı ve veri tabanını bilmez:

```
TuneShop.WinForms  ──►  TuneShop.Data  ──►  TuneShop.Core
   (ekranlar)        (EF Core, PostgreSQL)   (model, hesaplama, danışman)
                                              ▲
TuneShop.Tests ───────────────────────────────┘
```

| Proje | Ne var? |
| --- | --- |
| `TuneShop.Core` | Parça sınıf ağacı, `Vehicle`, `Build`, `WorkOrder`, hesaplama (`DynoCalculator`, `PerformanceCalculator`), katalog içe aktarma, yapay zekâ danışmanı. Arayüz ve veri tabanı bağımlılığı yok. |
| `TuneShop.Data` | Entity Framework Core + PostgreSQL: bağlam, tablolar, migration'lar, repository'ler. |
| `TuneShop.WinForms` | DevExpress ekranları, teklif PDF'i (DevExpress Reporting), araba çizimi. |
| `TuneShop.Tests` | xUnit birim testleri (motor, doğrulama, iş emri, randevu, panel özeti, danışman). |
| `TuneShop.ConsoleApp` | Projenin ilk günlerinden kalma küçük konsol denemesi. |
| `CatalogData/Sample` | Örnek araç ve parçalar (JSON). Uydurma markalar. |

**OOP:** `Part` soyut sınıfından 15 parça türü türer; güç, yol tutuşu ve son hızı etkileyen parçalar `IPowerModifier`, `IHandlingModifier`, `ITopSpeedModifier` arayüzlerini uygular; hesaplama `Build` üzerinde tür sorusu sormadan çok biçimlilikle çalışır. Ekranlar veri tabanını doğrudan değil `I...Repository` arayüzleriyle kullanır.

**Veri tabanı:** parçaların hepsi tek `Parts` tablosunda tutulur (`PartType` sütunu hangi sınıf olduğunu söyler).

```mermaid
erDiagram
    Customers ||--o{ CustomerVehicles : "sahip"
    Vehicles ||--o{ CustomerVehicles : "model"
    Vehicles ||--o{ Parts : "fabrika parçası"
    CustomerVehicles ||--o{ WorkOrders : "iş emri"
    WorkOrders ||--|{ WorkOrderLines : "satır"
    Parts |o--o{ WorkOrderLines : "katalog parçası"
    Customers {
        int Id PK
        string FullName
        string Phone UK
        string Email
        datetime CreatedAt
    }
    Vehicles {
        int Id PK
        string Model
        int Year
        string Type
        int Horsepower
        int Torque
        double Weight
    }
    CustomerVehicles {
        int Id PK
        int CustomerId FK
        int VehicleId FK
        string Plate UK
    }
    Parts {
        int Id PK
        string PartType
        string Name
        decimal Price
        double Weight
        decimal LaborHours
        int StockForVehicleId FK
    }
    WorkOrders {
        int Id PK
        int CustomerVehicleId FK
        datetime CreatedAt
        decimal HourlyRate
        string Status
    }
    WorkOrderLines {
        int Id PK
        int WorkOrderId FK
        int PartId FK
        string PartName
        decimal Price
        decimal LaborHours
    }
```

## Kurulum

Gerekenler: Windows, **.NET 10 SDK**, **PostgreSQL** ve **DevExpress WinForms 26.1** (lisanslı kurulum; DevExpress dosyaları bu depoda yoktur, paketler DevExpress'in kurulumunun eklediği yerel NuGet kaynağından gelir).

1. Depoyu al:

   ```powershell
   git clone https://github.com/SuleymanKilincc/TuneShop.git
   cd TuneShop
   ```

2. PostgreSQL'de boş bir veri tabanı oluştur (`tuneshop`) ve bağlantı bilgisini **user secrets**'a yaz. Parola repoya girmez:

   ```powershell
   dotnet user-secrets set "ConnectionStrings:TuneShop" "Host=localhost;Database=tuneshop;Username=postgres;Password=<parolanız>" --project TuneShop.Data
   ```

3. (İsteğe bağlı) Yapay zekâ danışmanı için bir Google Gemini API anahtarı:

   ```powershell
   dotnet user-secrets set "Gemini:ApiKey" "<anahtarınız>" --project TuneShop.Data
   ```

   Anahtar yoksa program yine çalışır; danışman sekmesi sadece anahtarın nasıl ekleneceğini söyler.

4. Çalıştır:

   ```powershell
   dotnet run --project TuneShop.WinForms
   ```

   İlk açılışta tablolar kendiliğinden oluşur; katalog boşsa örnek araç ve parçaların yüklenip yüklenmeyeceği sorulur.

5. Testler:

   ```powershell
   dotnet test
   ```

### Kurulum dosyası (.exe)

Kaynak kodu derlemek istemeyenler için bir Windows kurulum sihirbazı üretilir (Inno Setup, yönetici izni gerekmez, .NET ayrıca kurulmaz):

```powershell
dotnet publish TuneShop.WinForms -c Release -r win-x64 --self-contained true -o publish
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" /DSourceDir="$PWD\publish" installer\TuneShop.iss
```

Çıktı `installer/Output/TuneShop_Kurulum.exe` olur (yaklaşık 90 MB; DevExpress dosyaları içerdiği için repoya konmaz, ayrıca teslim edilir). Kurulu programda veritabanı bilgisi, ilk açılışta çıkan **Veritabanı bağlantısı** penceresine yazılır ve `%AppData%\TuneShop\settings.json` içinde, yalnızca o kullanıcının klasöründe saklanır.

## Güvenlik

- API anahtarı, veri tabanı parolası ve bağlantı dizesi **projede ve repoda hiçbir dosyada** tutulmaz; geliştirirken .NET user secrets, kurulu programda kullanıcının kendi `%AppData%\TuneShop` klasörü kullanılır (ikisi de proje klasörünün dışındadır).
- Anahtar yalnızca HTTP başlığında gider; hata mesajlarına ve günlüklere yazılmaz (testle doğrulandı).
- DevExpress dosyaları ve lisansı depoda yoktur.
- Depodaki katalog **uydurma** marka ve modellerden oluşur; gerçek marka adı, logo veya fotoğraf yoktur.

## Yapay zekâ

**Uygulamanın içinde:** danışman (Gemini; Anthropic Claude da desteklenir) sohbet kutusundan ibaret değildir. Model rakam uydurmasın diye hesabı kendisi yapmaz; atölyenin hesaplama motorunu **araç olarak çağırır**: `list_parts`, `evaluate_build`, `propose_build`. Önerisi uygulanmadan önce motor tarafından yeniden denetlenir; uyarılı ya da katalogda olmayan öneri geri çevrilir. Kuralları [`AdvisorPrompt.cs`](TuneShop.Core/Advisor/AdvisorPrompt.cs) içinde düz metindir.

**Geliştirme sürecinde:** proje, yapay zekâ kodlama yardımcısı (Claude Code) ile birlikte geliştirilmiştir. Kod parça parça yazılıp denenmiş ve küçük commit'lerle kaydedilmiştir.

## Lisans

Ders projesidir. Örnek veriler ve çizimler bu proje için üretilmiştir.
