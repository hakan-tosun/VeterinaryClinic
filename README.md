# VeterinaryClinic | Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci bilgileri | |
|---|---|
| Öğrenci numarası | **[B231210018]** |
| Adı soyadı | **[HAKAN TOSUN]** |
| Ders grubu | **[2. ÖĞRETİM A GRUBU]** |
| GitHub deposu | [hakan-tosun/VeterinaryClinic](https://github.com/hakan-tosun/VeterinaryClinic) |

**Web Programlama · 2026–2027 Güz Dönemi**

## 1. Projenin amacı

VeterinaryClinic, tek bir veteriner kliniğinde randevu planlamasını, muayene kayıtlarını ve aşı takibini aynı uygulamada birleştirir. Hayvan sahibi birden fazla evcil hayvanın geçmişini ayrı ayrı takip edebilir. Veteriner hekim kendi takvimini yönetir ve tamamladığı muayeneleri kaydeder. Yönetici, kliniğin çalışma düzenini tanımlar ve hizmet bazında randevu sayılarını ve ciroyu inceler.

Örneğin bir üye, Pamuk’un bir sonraki aşı tarihini öğrenmek için hayvanın detay sayfasını açabilir veya asistana “Pamuk’un bir sonraki aşısı ne zaman?” diye sorabilir. Asistan, oturum açmış üyeye ait kayıtları MCP üzerinden sorgular.

## 2. Kullanıcı rolleri

| Rol | Yapabildiği işlemler |
|---|---|
| Yönetici (`Admin`) | Klinik bilgilerini ve çalışma saatlerini düzenler. Hizmetleri, uzmanlık alanlarını ve veterinerleri yönetir. Randevuları ve hizmet raporunu görüntüler. |
| Veteriner hekim (`Veterinarian`) | Haftalık müsaitliğini tanımlar. Kendisine ait randevuları onaylar veya reddeder. Muayene notu girer ve muayene ettiği hayvanların aşı kayıtlarını yönetir. |
| Hayvan sahibi (`Member`) | Hayvanlarını kaydeder, bilgilerini günceller, muayene ve aşı geçmişini inceler. Randevu alır, uygun koşullarda düzenler veya iptal eder. Asistanı kullanır. |

Kimlik doğrulama ve roller ASP.NET Core Identity ile yönetilir. Üye işlemlerinde hayvan veya randevu kimliği, oturumdaki kullanıcının kimliğiyle birlikte sorgulanır. Veterinerin onay ve ret işlemlerinde randevunun ilgili hekime ait olduğu kontrol edilir.

## 3. Randevu süreci

1. Üye evcil hayvanını ve hizmeti seçer. Form, REST API üzerinden o hizmeti sunan aktif hekimleri getirir.
2. Üye hekim, tarih ve saat seçer. Sistem hizmet süresinden bitiş saatini hesaplar. Randevunun tamamı kliniğin çalışma saatleri ve hekimin müsaitliği içinde kalmalıdır.
3. Sistem hem hekimin hem de hayvanın bekleyen ve onaylanmış randevularını kontrol eder. Uygun talep **Bekliyor** durumunda kaydedilir.
4. İlgili hekim talebi onaylar veya reddeder. Onaylanan randevunun başlangıç zamanı geldiğinde hekim muayene notunu girerek randevuyu tamamlayabilir.
5. Üye, tamamlanan muayenenin notunu ve hayvanın aşı kayıtlarını detay sayfasında görebilir.

### Çakışma hesabı

İki randevu, ilk randevunun başlangıcı diğerinin bitişinden önce ve bitişi diğerinin başlangıcından sonraysa çakışır. Böylece arka arkaya randevu alınabilir.

| Mevcut randevu | Yeni talep | Sonuç |
|---|---|---|
| 10.00–11.00 | 09.45–10.15 | 15 dakika çakıştığı için reddedilir. |
| 10.00–11.00 | 10.15–10.45 | Mevcut randevunun içinde kaldığı için reddedilir. |
| 10.00–11.00 | 11.00–11.30 | Diğer koşullar da uygunsa kabul edilir. |

Üye, başlangıcına en az bir saat kalan bekleyen randevuları düzenleyebilir. Aynı süre koşuluyla bekleyen veya onaylanmış randevuları iptal edebilir. İptal edilen randevu veritabanından silinir.

## 4. Uygulama ekranları

### Yönetici paneli

![Yönetici panelinde klinik ve hizmet yönetimi](docs/screenshots/admin.png)

### Üyenin randevu oluşturması

![Hayvan, hizmet, hekim ve tarih seçimi](docs/screenshots/randevu.png)

### Veterinerin randevu takibi

![Veterinerin kendi randevularını görüntülediği ve talepleri değerlendirdiği ekran](docs/screenshots/veteriner.png)

### Hayvanın sağlık geçmişi

![Evcil hayvanın detayları, muayene notları ve aşı geçmişi](docs/screenshots/hayvan-detay.png)

### Hizmet raporu

![Hizmetlere göre randevu sayıları ve tamamlanan işlemlerin cirosu](docs/screenshots/rapor.png)

## 5. Teknolojiler ve proje yapısı

| Katman | Teknolojiler |
|---|---|
| Sunucu | C#, ASP.NET Core MVC, .NET 10 |
| Veri erişimi | SQL Server, Entity Framework Core 10, Code First, Migration, LINQ |
| Kimlik yönetimi | ASP.NET Core Identity |
| Arayüz | Razor, HTML, CSS, Bootstrap 5.3.3, JavaScript, jQuery |
| Entegrasyon | REST API, ModelContextProtocol.AspNetCore, Gemini API |

MVC denetleyicileri, REST API ve MCP araçları randevu işlemleri için [AppointmentService](Services/AppointmentService.cs) sınıfından yararlanır. Aşı sorguları ve kayıt işlemleri [VaccinationService](Services/VaccinationService.cs) üzerinden yürütülür. [ApplicationDbContext](Data/ApplicationDbContext.cs) uygulama varlıklarını ve Identity verilerini SQL Server ile ilişkilendirir.

Formlarda veri ek açıklamaları ve jQuery Validation kullanılır. Sunucu tarafında model doğrulamasına ek olarak kayıt sahipliği, tarih, hizmet ve müsaitlik gibi iş kuralları denetlenir.

## 6. Veritabanı modeli

Aşağıdaki ER diyagramı temel varlıkları, anahtarları ve ilişkileri gösterir. Identity’nin yardımcı tabloları ve bazı açıklama alanları okunabilirlik için gösterilmemiştir. `ApplicationUser`, Identity’nin `AspNetUsers` tablosuna karşılık gelir.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinarian : "hekim profili"
    Clinic ||--o{ ClinicWorkingHour : "çalışma saatleri"
    Clinic ||--o{ Veterinarian : "çalıştırır"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaitlik"
    Veterinarian ||--o{ VeterinarianService : "sunar"
    Service ||--o{ VeterinarianService : "hekim eşlemesi"
    Veterinarian ||--o{ VeterinarianSpecialty : "uzmanlaşır"
    Specialty ||--o{ VeterinarianSpecialty : "uzmanlık eşlemesi"
    Pet ||--o{ Vaccination : "aşı geçmişi"
    Pet ||--o{ Appointment : "randevu alır"
    Veterinarian ||--o{ Appointment : "muayene eder"
    Service ||--o{ Appointment : "hizmet türü"

    ApplicationUser {
        string Id PK
        string FirstName
        string LastName
    }
    Clinic {
        int Id PK
        string Name
    }
    ClinicWorkingHour {
        int Id PK
        int ClinicId FK
        DayOfWeek DayOfWeek
        TimeOnly OpeningTime
        TimeOnly ClosingTime
        bool IsClosed
    }
    Veterinarian {
        int Id PK
        int ClinicId FK
        string UserId FK
        bool IsActive
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        DayOfWeek DayOfWeek
        TimeOnly StartTime
        TimeOnly EndTime
    }
    Service {
        int Id PK
        string Name
        int DurationInMinutes
        decimal Price
    }
    VeterinarianService {
        int VeterinarianId PK, FK
        int ServiceId PK, FK
    }
    Specialty {
        int Id PK
        string Name
    }
    VeterinarianSpecialty {
        int VeterinarianId PK, FK
        int SpecialtyId PK, FK
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        DateOnly BirthDate
        decimal Weight
    }
    Vaccination {
        int Id PK
        int PetId FK
        string VaccineName
        DateOnly VaccinationDate
        DateOnly NextDoseDate
    }
    Appointment {
        int Id PK
        int PetId FK
        int VeterinarianId FK
        int ServiceId FK
        DateTime AppointmentDate
        int DurationInMinutes
        decimal Price
        AppointmentStatus Status
        string ExaminationNotes
    }
```

- **Klinik ve hekim takvimleri** ayrı tutulur. Bir randevu için iki takvimin ortak zaman aralığı kullanılır.
- **Hekim–hizmet ve hekim–uzmanlık** ilişkileri çoktan çoğadır. Ara tablolarda iki yabancı anahtar birlikte birincil anahtarı oluşturur.
- **Randevu** hayvanı, hekimi ve hizmeti bir araya getirir. Ücret ve süre randevuda ayrıca saklanır. Sonradan yapılan tarife değişiklikleri geçmiş randevuların ücretlerini değiştirmez.
- **Aşı kaydı** doğrudan evcil hayvana bağlıdır. Uygulama tarihi ve varsa sonraki doz tarihi ayrı saklanır. Muayene notu ise ilgili randevuya kaydedilir.

## 7. REST API

Aşağıdaki istek ve yanıtlar temsili veriler içerir. İstekler ilgili rolle oturum açılmış bir tarayıcıdan yapılabilir.

| Yöntem ve uç | Rol | Kullanım |
|---|---|---|
| `GET /api/veterinarians?serviceId=1` | Member | Seçilen hizmeti sunan aktif hekimleri listeler. |
| `GET /api/reports/services` | Admin | Her hizmet için randevu sayılarını ve ciroyu döndürür. |

### Hizmete göre hekim filtreleme

[VeterinariansApiController](Controllers/VeterinariansApiController.cs), hizmet kimliğini doğrular. Servis katmanında LINQ ile aktif hekimler arasından hizmet eşleşmesi bulunanlar seçilir. Yanıtta `VeterinarianDto` kullanılır. Bu liste hekimin belirli bir saatte boş olduğunu göstermez.

**İstek**

```http
GET /api/veterinarians?serviceId=1 HTTP/1.1
Host: localhost:7198
Accept: application/json
```

**Yanıt · 200 OK**

```json
[
  { "id": 2, "name": "Deniz Kaya" },
  { "id": 5, "name": "Ece Demir" }
]
```

Sıfır veya negatif hizmet kimliği için `400 Bad Request`, kayıtlı olmayan bir hizmet için `404 Not Found` döner. Hizmet kayıtlıysa ve eşleşen hekim yoksa sonuç `200 OK` ve boş listedir.

### Hizmet bazında ciro

[ReportsApiController](Controllers/ReportsApiController.cs) sonuçları `ServiceReportDto` olarak döndürür. Toplam randevu sayısına ilgili hizmetin tüm mevcut randevuları dahildir. Ciro yalnızca tamamlanmış randevularda kayıtlı ücretlerin toplamıdır.

**İstek** — `GET /api/reports/services`

**Yanıt · 200 OK**

```json
[
  {
    "serviceId": 1,
    "serviceName": "Muayene",
    "totalAppointments": 8,
    "completedAppointments": 5,
    "revenue": 2500.00
  }
]
```

## 8. MCP sunucusu ve Gemini asistanı

Uygulama, HTTP üzerinden çalışan bir Model Context Protocol (MCP) sunucusu içerir. Yerel HTTPS profilindeki adres `https://localhost:7198/mcp` şeklindedir. `McpMember` politikası, kimliği doğrulanmış ve `Member` rolündeki kullanıcıların erişimine izin verir.

Bir üye asistana soru sorduğunda [McpClientService](Services/McpClientService.cs) kullanılabilir araçları sunucudan alır. Gemini kullanıcının isteğine uygun aracı ve parametreleri belirler. Uygulama içindeki asistan, randevu yazmadan önce hayvan, hizmet, hekim, tarih, saat, süre ve ücret bilgilerini üyeye gösterir. Üye “Onaylıyorum” yazarsa oluşturma aracı çağrılır. “Vazgeçtim” yazarsa bekleyen işlem temizlenir.

### Araçlar ve örnek çağrılar

Aşağıdaki JSON nesneleri araç parametrelerini gösterir. Tarih, hizmet ve hekim kimlikleri örnektir. Yazma aracı geçerli bir çağrıda gerçek randevu kaydı oluşturur.

#### `uygun_saatler` · Okuma

Seçilen hizmet için klinik ve hekim takvimlerini karşılaştırır. Hizmet süresinin tamamının sığdığı boş saatleri 15 dakikalık adımlarla önerir.

```json
{ "hizmetId": 1, "tarih": "2027-01-12" }
```

[fix/appointments sürümünde](https://github.com/hakan-tosun/VeterinaryClinic/commit/534dbf9) isteğe bağlı `hayvanAdi` parametresi de desteklenir. Bu alan verildiğinde ilgili hayvanın diğer hekimlerdeki randevuları da dikkate alınır.

![MCP istemcisinde uygun_saatler çağrısı ve dönen saatler](docs/screenshots/mcp-saatler.png)

#### `asi_takvimi` · Okuma

Üyenin kendi hayvanları arasında ada göre arama yapar. Aşı adını, uygulama tarihini, sonraki doz tarihini ve dozun durumunu döndürür.

```json
{ "hayvanAdi": "Pamuk" }
```

![MCP istemcisinde asi_takvimi çağrısı ve aşı geçmişi](docs/screenshots/mcp-asi.png)

#### `randevu_olustur` · Yazma

Hayvan sahipliğini, hizmeti, hekimi ve seçilen saati doğrular. Uygun talebi veteriner onayı bekleyen bir randevu olarak kaydeder. Uygun olmayan talepte hata nedenini döndürür. Uygulama içindeki sohbet onayı asistan katmanında alınır. Harici istemciden bu aracı doğrudan çağırmak kayıt işlemini başlatır.

```json
{
  "hayvanAdi": "Pamuk",
  "hizmetId": 1,
  "veterinerId": 2,
  "tarih": "2027-01-12",
  "saat": "10:30"
}
```

![MCP istemcisinde randevu_olustur çağrısı ve bekleyen randevu sonucu](docs/screenshots/mcp-randevu.png)

Araçların kaynak kodu [AppointmentTools.cs](McpTools/AppointmentTools.cs) ve [VaccinationTools.cs](McpTools/VaccinationTools.cs) dosyalarındadır.

## 9. Yerel kurulum

.NET 10 SDK, SQL Server ve EF Core 10 ile uyumlu `dotnet-ef` aracı gereklidir. Uygulama içindeki Gemini asistanı için ayrıca bir Gemini API anahtarı gerekir.

1. Depoyu indirip proje klasörüne geçin.

   ```bash
   git clone https://github.com/hakan-tosun/VeterinaryClinic.git
   cd VeterinaryClinic
   dotnet restore
   ```

2. Geliştirme ortamında Visual Studio’nun **Kullanıcı Gizli Dizilerini Yönet** seçeneği veya .NET User Secrets ile aşağıdaki ayarları tanımlayın. Gizli değerleri depoya eklemeyin.

   | Ayar | Açıklama |
   |---|---|
   | `ConnectionStrings:DefaultConnection` | Yeni bir yerel SQL Server geliştirme veritabanının bağlantı dizesi |
   | `AdminSettings:Email` | Ödev için belirlenen yönetici hesabının e-posta adresi |
   | `AdminSettings:Password` | İlk yönetici hesabı oluşturulurken kullanılacak parola |
   | `Gemini:ApiKey` | Gemini asistanının kullanacağı API anahtarı |

3. Bağlantının yeni geliştirme veritabanını gösterdiğini doğrulayın. Depodaki mevcut migration dosyalarını uygulayın ve HTTPS profilini başlatın.

   ```bash
   dotnet ef database update
   dotnet run --launch-profile https
   ```

4. Tarayıcıda [yerel uygulamayı](https://localhost:7198) açın. İlk çalıştırmada başlangıç verileri ve roller hazırlanır. Yönetici ayarları sağlandıysa ilk yönetici hesabı oluşturulur.
5. Randevu akışını denemek için bir hizmet tanımlayın, bir kullanıcıyı veteriner olarak kaydedip hizmetle eşleştirin ve hekim hesabından müsaitlik girin. Ayrı bir üye hesabına evcil hayvan ekleyerek randevu talebi oluşturun.

Uygulama içindeki MCP istemcisi HTTPS profilindeki 7198 numaralı bağlantı noktasını kullanır. Harici MCP istemcisiyle yapılan çağrılarda da geçerli üye kimlik doğrulaması gerekir.

