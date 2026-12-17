# VetClinicSystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje Başlığı** | VetClinicSystem — Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci No** | B241210067 |
| **Ad Soyad** | Elizan Baba |
| **Ders Grubu** | 1. Öğretim B Grubu |
| **GitHub Bağlantısı** | https://github.com/elizannn06/VetClinicSystem |

---

## İçindekiler

1. [Proje Tanıtımı ve Teknolojiler](#1-proje-tanıtımı-ve-teknolojiler)
2. [Veritabanı Modeli (ER Diyagramı)](#2-veritabanı-modeli-er-diyagramı)
3. [Ekran Görüntüleri](#3-ekran-görüntüleri)
4. [REST API Uçları](#4-rest-api-uçları)
5. [MCP Araçları ve İstemci Testi](#5-mcp-araçları-ve-istemci-testi)
6. [Kurulum ve Çalıştırma](#6-kurulum-ve-çalıştırma)

---

## 1. Proje Tanıtımı ve Teknolojiler

VetClinicSystem, Web Programlama dersi proje ödevi kapsamında geliştirilen, tek klinikli bir veteriner randevu ve hasta takip sistemidir. Hayvan sahipleri sisteme üye olur, evcil hayvanlarını ve aşı kayıtlarını yönetir, uygun hekimi ve saati seçerek randevu alır. Hekimler yalnızca kendi randevularını onaylar ya da reddeder, tamamlanan randevulara muayene notu girer. Yönetici hizmetleri, hekimleri, müsaitlik saatlerini ve klinik ayarlarını yönetir. Uygulama ayrıca, işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir **MCP (Model Context Protocol)** sunucusu içerir. Böylece hayvan sahibi bir asistana "Pamuk'un bir sonraki aşısı ne zaman?" diye sorduğunda cevap doğrudan bu uygulamadan alınır.

### Teknolojiler

| Katman | Teknoloji |
|--------|-----------|
| Web çatısı | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veri erişimi | Entity Framework Core (Code First, Migration), LINQ |
| Veritabanı | SQLite (`Microsoft.EntityFrameworkCore.Sqlite`) |
| Kimlik ve yetki | ASP.NET Core Identity, rol bazlı yetkilendirme |
| Yapay zekâ entegrasyonu | ModelContextProtocol.AspNetCore (MCP C# SDK), Streamable HTTP |
| Arayüz | Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |

### Roller ve Yetkiler

| Rol | Yetkiler |
|-----|----------|
| **Admin** | Hizmet, veteriner, müsaitlik saatleri ve klinik ayarları CRUD; tüm randevuları listeleme, onaylama, reddetme; ciro raporu |
| **Veteriner** | Yalnızca kendi randevularını görme, onaylama, reddetme; muayene notu girip randevuyu tamamlama |
| **Üye** | Evcil hayvan ve aşı kaydı CRUD; randevu alma, düzenleme, iptal, silme; muayene geçmişini görme; yalnızca kendi verisi |

Kayıt formundan yalnızca **Üye** rolü verilir. Veteriner hesapları yalnızca admin panelinden oluşturulur.

### Temel Varlıklar İçin CRUD

| Varlık | Create | Read | Update | Delete | Yapan Rol |
|--------|:------:|:----:|:------:|:------:|-----------|
| Hizmet | ✓ | ✓ | ✓ | ✓ | Admin |
| Veteriner (Identity hesabı ve hizmet atamasıyla) | ✓ | ✓ | ✓ | ✓ | Admin |
| Müsaitlik saati | ✓ | ✓ | — | ✓ | Admin |
| Klinik ayarları (tek kayıt) | — | ✓ | ✓ | — | Admin |
| Evcil hayvan (fotoğraf isteğe bağlı) | ✓ | ✓ | ✓ | ✓ | Üye |
| Aşı kaydı | ✓ | ✓ | ✓ | ✓ | Üye |
| Randevu | ✓ | ✓ | ✓ | ✓ | Üye (onay/red: Admin ve ilgili Veteriner) |

### İş Kuralları

- **Randevu durumları:** Bekliyor → Onaylandı veya Reddedildi; Onaylandı → Tamamlandı; ayrıca İptal. Randevu her zaman **Bekliyor** durumunda oluşur. Üye randevusunu düzenlerse durum yeniden **Bekliyor** olur.
- **Çakışma ve müsaitlik:** Bitiş saati hizmet süresiyle hesaplanır. Hizmetin tamamı klinik çalışma saatleri ve hekimin tek bir müsaitlik aralığı içinde kalmalıdır. Çakışma kontrolü `başlangıç < diğer.bitiş && bitiş > diğer.başlangıç` biçimindedir. Yalnızca Bekliyor ve Onaylandı randevular saati bloklar. Uygunsuz seçimde sistem nedenini açıklayan bir uyarı gösterir.
- **Silme kuralları:** Randevusu olan hizmet ve evcil hayvan silinemez. Randevu geçmişi olan hekim silinmez, pasife alınır ve girişi kilitlenir. Yalnızca bekleyen, reddedilen veya iptal edilmiş randevu silinebilir. Tamamlanmış randevu muayene notu ve ciro geçmişi olduğu için silinemez.
- **Fiyat ve süre kopyası:** Randevu, oluşturulduğu andaki hizmet süresini ve ücretini kendi kaydında saklar. Hizmet fiyatı sonradan değişse de geçmiş ve ciro raporu bozulmaz.
- **Doğrulama:** Tüm formlarda hem istemci (jQuery Validation) hem sunucu (DataAnnotations ve servis kuralları) doğrulaması vardır.

### Mimari

```text
Controllers/   MVC, Admin ve Api controller'ları (iş kuralı içermez)
Data/          AppDbContext, Roles, DbSeeder
DTOs/          Servis, API ve MCP çıktıları
McpTools/      MCP araçları ve MCP kimlik doğrulama işleyicisi
Models/        Entity, enum ve ViewModel sınıfları
Services/      Tüm iş kuralları (tek katman)
Views/         Razor görünümleri
```

- **Ortak servis katmanı:** MVC controller'ları, REST API ve MCP araçları aynı `Services/` sınıflarını çağırır. İş kuralları tek yerde yazılmıştır. Örneğin randevu oluşturma kuralları MVC, API ve MCP için `AppointmentService.CreateAsync` ve `AvailabilityService.ValidateSlotAsync` içindedir.
- **Servis sonucu:** Servisler `ServiceResult` döner. `NotFound` API'de `404`, `Fail` ise `400` olarak karşılanır.
- **IDOR koruması:** Üyenin verisine erişen her sorgu sahiplik koşulunu içerir (`OwnerId == girişYapanId`, randevularda `Pet.OwnerId`). Üye adres çubuğunda Id değiştirerek başkasının hayvanını, aşısını veya randevusunu göremez, sistem `404` döner. Kullanıcı kimliği URL ya da formdan değil, doğrulanmış oturumdan alınır. Veteriner yalnızca kendi hesabına bağlı hekimin randevularını görür.
- **Hata sayfaları:** Sayfa istekleri için özel 404/403 sayfası vardır. `/api` ve `/mcp` yolları standart `ProblemDetails`/HTTP kodlarıyla yanıt verir.

---

## 2. Veritabanı Modeli (ER Diyagramı)

Aşağıdaki Mermaid diyagramı GitHub üzerinde otomatik olarak çizilir.

```mermaid
erDiagram
    ApplicationUser ||--o{ Pet : "sahip olur"
    ApplicationUser ||--o| Veterinarian : "giriş hesabıdır"
    Veterinarian ||--o{ VeterinarianService : "verir"
    Service ||--o{ VeterinarianService : "verilir"
    Veterinarian ||--o{ VeterinarianAvailability : "müsaittir"
    Pet ||--o{ VaccinationRecord : "aşı kaydı"
    Pet ||--o{ Appointment : "randevu"
    Service ||--o{ Appointment : "hizmet"
    Veterinarian ||--o{ Appointment : "hekim"

    ApplicationUser {
        string Id PK
        string Email
        string FullName
    }
    ClinicSettings {
        int Id PK
        string Name
        time OpenTime
        time CloseTime
        string WorkingDays
    }
    Service {
        int Id PK
        string Name
        int DurationMinutes
        decimal Price
    }
    Veterinarian {
        int Id PK
        string ApplicationUserId FK
        string FullName
        string Specialties
        bool IsActive
    }
    VeterinarianService {
        int VeterinarianId PK
        int ServiceId PK
    }
    VeterinarianAvailability {
        int Id PK
        int VeterinarianId FK
        int DayOfWeek
        time StartTime
        time EndTime
    }
    Pet {
        int Id PK
        string OwnerId FK
        string Name
        string Species
        string Breed
        date BirthDate
        decimal Weight
        string PhotoPath
    }
    VaccinationRecord {
        int Id PK
        int PetId FK
        string VaccineName
        date VaccinationDate
        date NextDoseDate
    }
    Appointment {
        int Id PK
        int PetId FK
        int ServiceId FK
        int VeterinarianId FK
        datetime StartTime
        datetime EndTime
        string Status
        int DurationMinutes
        decimal Price
        string ExaminationNote
        datetime CreatedAt
    }
```

### Varlıklar

| Varlık | Açıklama |
|--------|----------|
| `ApplicationUser` | Identity kullanıcısı (`IdentityUser` + `FullName`). Admin, veteriner ve üye aynı tabloda tutulur, rolle ayrılır. Identity'nin `AspNetRoles`, `AspNetUserRoles` vb. tabloları da otomatik oluşur. |
| `ClinicSettings` | Tek klinik için tek satırlık ayar: ad, açılış/kapanış saati, çalışma günleri (`"1,2,3,4,5"`). |
| `Service` | Hizmet: ad, süre (dakika), ücret. |
| `Veterinarian` | Hekim: giriş hesabı (`ApplicationUserId`), ad soyad, uzmanlık alanları, aktiflik. |
| `VeterinarianService` | Hekim–hizmet çoktan çoğa ilişkisi (bileşik anahtar). |
| `VeterinarianAvailability` | Hekimin haftalık müsaitlik aralıkları (gün, başlangıç, bitiş). |
| `Pet` | Evcil hayvan: sahibi, ad, tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf yolu. |
| `VaccinationRecord` | Aşı kaydı: aşı adı, yapıldığı tarih, bir sonraki doz tarihi. |
| `Appointment` | Randevu: hayvan, hizmet, hekim, başlangıç/bitiş, durum, randevu anındaki süre ve ücret, muayene notu. |

### İlişkiler ve Silme Davranışı

| İlişki | Tür | Silme Davranışı |
|--------|-----|-----------------|
| `ApplicationUser` → `Pet` | 1 – N | Restrict |
| `ApplicationUser` → `Veterinarian` | 1 – 0..1 | Restrict (servis hesabı ayrıca yönetir) |
| `Veterinarian` ↔ `Service` | N – N (`VeterinarianService`) | Cascade |
| `Veterinarian` → `VeterinarianAvailability` | 1 – N | Cascade |
| `Pet` → `VaccinationRecord` | 1 – N | Cascade |
| `Pet`, `Service`, `Veterinarian` → `Appointment` | 1 – N | Restrict (randevu geçmişi korunur) |

Ek olarak: `Price` ve `Weight` alanları SQLite'ta `Sum` işlemi yapılabilsin diye `double` olarak saklanır, C# tarafında `decimal` kalır. Randevu `Status` değeri veritabanında okunur metin olarak tutulur. `ClinicSettings` tek satırı migration ile (`HasData`, `Id = 1`) eklenir.

---

## 3. Ekran Görüntüleri

### Ana Sayfa
Klinik adı, çalışma saatleri ve günleri, hizmet listesi ve veritabanındaki aktif hekimler gösterilir. Düğmeler giriş yapan kullanıcının rolüne göre değişir.

![Ana Sayfa](docs/screenshots/ana_sayfa.png)

### Randevu Alma
Üye evcil hayvanını, hizmeti ve tarihi seçer. Sistem hizmet süresine, hekimin müsaitliğine ve mevcut randevulara göre uygun hekim/saat butonlarını listeler. Randevu **Bekliyor** durumunda oluşur.

![Randevu Al](docs/screenshots/randevu_al.png)

### Evcil Hayvan Detayı
Hayvan bilgileri, aşı kayıtları (Gecikmiş ve Yaklaşıyor rozetleriyle) ve tamamlanan randevulardaki hekim muayene notlarından oluşan **Muayene Geçmişi** bir arada görünür. Sayfa yalnızca hayvanın sahibine açıktır.

![Hayvan Detay](docs/screenshots/hayvan_detay.png)

### Hekim Paneli
Veteriner yalnızca kendi randevularını görür, bekleyenleri onaylar ya da reddeder, saati gelmiş onaylı randevuya muayene notu girerek randevuyu tamamlar.

![Hekim Paneli](docs/screenshots/hekim_paneli.png)

### Admin Randevu Yönetimi
Admin tüm randevuları durum filtresiyle listeler, bekleyen randevuları onaylar veya reddeder.

![Admin Randevular](docs/screenshots/admin_randevular.png)

---

## 4. REST API Uçları

API, tarayıcıda giriş yapıldığında verilen **oturum çerezi** ile kimlik doğrular. Giriş yapılmamışsa `401`, rol uygun değilse `403` döner (sayfaya yönlendirme yapılmaz). Tüm uçlar **entity yerine DTO** döndürür. Hatalar standart `ProblemDetails` gövdesiyle gelir. Enum değerleri metin olarak serileştirilir (`"Pending"`). JSON alan adları camelCase'tir.

### Uç Noktalar

| Metot ve Adres | Rol | Başarılı | Hata Kodları |
|----------------|-----|----------|--------------|
| `GET /api/services` | Giriş yapmış herkes | 200 | 401 |
| `GET /api/services/{id}` | Giriş yapmış herkes | 200 | 401, 404 |
| `GET /api/veterinarians?serviceId={id}` | Giriş yapmış herkes | 200 | 401 |
| `GET /api/veterinarians/available?serviceId={id}&date=yyyy-MM-dd` | Giriş yapmış herkes | 200 | 400, 401, 404 |
| `GET /api/pets` | Üye | 200 | 401, 403 |
| `GET /api/pets/{petId}/vaccinations` | Üye | 200 | 401, 403, 404 |
| `GET /api/appointments` | Üye | 200 | 401, 403 |
| `GET /api/appointments/{id}` | Üye | 200 | 401, 403, 404 |
| `POST /api/appointments` | Üye | **201** (+ `Location`) | 400, 401, 403, 404 |
| `GET /api/reports/services?from=&to=` | Admin | 200 | 400, 401, 403 |

### LINQ ile Filtreleme (Servis Katmanı)

| Uç | Sorgu Mantığı | Yer |
|----|---------------|-----|
| Hekim listesi | `Where(v => v.IsActive)` ve `serviceId` verilmişse `Where(v => v.VeterinarianServices.Any(vs => vs.ServiceId == serviceId))`, `OrderBy`, `Select` ile DTO | `VeterinarianManagementService.GetSummariesAsync` |
| Uygun hekimler | O gün müsaitliği olan, hizmeti veren aktif hekimler; dolu randevularla (`start < b.EndTime && end > b.StartTime`) çakışanlar elenir; sonuç hekime göre `GroupBy` ile toplanır | `AvailabilityService.GetAvailableSlotsAsync` / `GetAvailableVeterinariansAsync` |
| Aşı takvimi | `Where(v => v.PetId == petId && v.NextDoseDate >= bugün)` + `OrderBy(NextDoseDate)`; geçmiş için `OrderByDescending(VaccinationDate)` | `VaccinationService.GetScheduleAsync` |
| Hizmet bazlı rapor | Yalnızca Onaylandı/Tamamlandı randevular, isteğe bağlı tarih aralığı, `GroupBy(ServiceId)` ile `Count()` ve `Sum(Price)` | `ReportService.GetServiceReportAsync` |

### Örnek 1: Uygun Hekimleri Getirme

```http
GET /api/veterinarians/available?serviceId=1&date=2026-12-21
```

`200 OK`

```json
[
  {
    "veterinarianId": 1,
    "veterinarianName": "Dr. Ayşe Demir",
    "startTimes": [
      "2026-12-21T09:00:00",
      "2026-12-21T09:30:00",
      "2026-12-21T10:00:00"
    ]
  }
]
```

`serviceId` veya `date` eksik/geçersizse `400`, olmayan hizmette `404` döner.

### Örnek 2: Aşı Geçmişi ve Yaklaşan Aşılar

```http
GET /api/pets/1/vaccinations
```

`200 OK`

```json
{
  "petId": 1,
  "petName": "Pamuk",
  "history": [
    {
      "id": 2,
      "petId": 1,
      "vaccineName": "Kuduz",
      "vaccinationDate": "2026-06-15",
      "nextDoseDate": "2027-06-15"
    },
    {
      "id": 1,
      "petId": 1,
      "vaccineName": "Karma",
      "vaccinationDate": "2026-03-10",
      "nextDoseDate": "2026-12-30"
    }
  ],
  "upcoming": [
    {
      "vaccinationId": 1,
      "vaccineName": "Karma",
      "nextDoseDate": "2026-12-30",
      "daysLeft": 14
    },
    {
      "vaccinationId": 2,
      "vaccineName": "Kuduz",
      "nextDoseDate": "2027-06-15",
      "daysLeft": 181
    }
  ]
}
```

Başka bir üyeye ait hayvanın Id'si verilirse `404` döner (IDOR koruması).

### Örnek 3: Randevu Oluşturma

```http
POST /api/appointments
Content-Type: application/json

{
  "petId": 1,
  "serviceId": 1,
  "veterinarianId": 1,
  "startTime": "2026-12-21T10:00:00"
}
```

`201 Created` (`Location: /api/appointments/1`)

```json
{
  "id": 1,
  "petId": 1,
  "petName": "Pamuk",
  "serviceId": 1,
  "serviceName": "Muayene",
  "veterinarianId": 1,
  "veterinarianName": "Dr. Ayşe Demir",
  "startTime": "2026-12-21T10:00:00",
  "endTime": "2026-12-21T10:30:00",
  "durationMinutes": 30,
  "price": 350,
  "status": "Pending",
  "examinationNote": null
}
```

Aynı saate ikinci istek (çakışma) `400 Bad Request` döner:

```json
{
  "status": 400,
  "title": "Dr. Ayşe Demir için 10:00-10:30 arasında başka bir randevu var."
}
```

Olmayan veya başkasına ait `petId` için `404 Not Found`, doğrulamayı geçemeyen gövde için (`petId: 0` gibi) otomatik `400` döner.

### Örnek 4: Hizmet Bazlı Randevu Sayısı ve Ciro Raporu

```http
GET /api/reports/services?from=2026-12-01&to=2026-12-31
```

`200 OK` (yalnızca Admin)

```json
{
  "from": "2026-12-01",
  "to": "2026-12-31",
  "totalAppointments": 3,
  "totalRevenue": 950,
  "rows": [
    { "serviceId": 1, "serviceName": "Muayene", "appointmentCount": 2, "revenue": 700 },
    { "serviceId": 2, "serviceName": "Aşı", "appointmentCount": 1, "revenue": 250 }
  ]
}
```

`from` tarihi `to` tarihinden sonraysa `400` döner.

### REST API Test Çıktısı

Tarayıcı konsolu üzerinden doğrulanan `200`, `201`, `400`, `403`, `404`, `401` durum kodları ve rol/yetki kontrolleri:

![REST API Test Çıktısı](docs/screenshots/rest_api_test.png)

---

## 5. MCP Araçları ve İstemci Testi

MCP sunucusu `ModelContextProtocol.AspNetCore` paketiyle `/mcp` adresinde **Streamable HTTP** olarak (durumsuz mod) çalışır. Araçlar `McpTools/VetMcpTools.cs` içindedir ve MVC ile REST API'nin kullandığı **aynı servis katmanını** çağırır; iş kuralı tekrar yazılmamıştır.

### Araçlar

| Araç | Parametreler | İşlev | Tür | Çağırdığı Servis |
|------|--------------|-------|-----|------------------|
| `hizmetleri_listele` | yok | Hizmetleri id, süre ve ücretle listeler. Diğer araçlar için `hizmetId` buradan alınır. | Okuma | `IServiceCatalogService` |
| `uygun_saatler` | `hizmetId` (sayı), `tarih` (`yyyy-MM-dd`) | O gün boş olan hekimleri ve başlangıç saatlerini listeler. | Okuma | `IAvailabilityService` |
| `asi_takvimi` | `hayvanAdi` | Üyenin evcil hayvanının geçmiş ve yaklaşan aşılarını (kalan gün sayısıyla) döner. | Okuma | `IPetService`, `IVaccinationService` |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `hekimId`, `baslangic` (`yyyy-MM-dd HH:mm`) | **Bekliyor** durumunda randevu oluşturur; çakışma veya müsaitlik sorunu varsa nedenini açıklar. | **Yazma** | `IAppointmentService` |
| `randevularim` | yok | Üyenin randevularını durum ve muayene notuyla listeler. | Okuma | `IAppointmentService` |

"Pamuk'un bir sonraki aşısı ne zaman?" sorusunu `asi_takvimi(hayvanAdi: "Pamuk")` karşılar. Sonuçtaki `upcoming` listesi tarihe göre sıralıdır ve her kayıtta `daysLeft` bulunur.

### Yetkilendirme

- `/mcp` ucu **HTTP Basic** kimlik doğrulamasıyla korunur: `Authorization: Basic base64(e-posta:parola)`. `McpBasicAuthHandler`, bilgileri ASP.NET Core Identity ile doğrular; art arda hatalı denemede hesap kilitlenir, kilitli hesap reddedilir.
- Yalnızca **Üye** rolü erişebilir (`McpUser` politikası). Admin ve veteriner `403`, başlıksız veya hatalı istek `401` alır.
- Kullanıcı kimliği araç parametresinden değil, doğrulanmış istekten alınır. `hayvanAdi` yalnızca giriş yapan üyenin hayvanları arasında aranır; servis katmanındaki sahiplik kontrolleri ayrıca devrededir. Böylece araçlar yalnızca ilgili kullanıcının verisini döndürür.
- Basic kimlik doğrulama yalnızca **HTTPS** üzerinden kullanılmalıdır. Cookie kullanılmadığı için uç, tarayıcıdan CSRF ile tetiklenemez.

### MCP Inspector ile Test

1. Uygulamayı çalıştırın (örn. `https://localhost:7257`).
2. Başlık değerini üretin (PowerShell, test üye hesabıyla):
   ```powershell
   [Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("uye@ornek.com:parola"))
   ```
3. Inspector'ın `0.x` sürümünü başlatın. Node, yerel geliştirme sertifikasına güvenmediği için yalnızca yerel testte şu değişken verilir *(Windows PowerShell betik çalıştırma kısıtlaması verirse `npx` yerine `npx.cmd` kullanın)*:
   ```powershell
   $env:NODE_TLS_REJECT_UNAUTHORIZED=0
   npx @modelcontextprotocol/inspector@0
   ```
4. Terminalde yazan, **proxy oturum token'ı içeren adresi** (`...?MCP_PROXY_AUTH_TOKEN=...`) tarayıcıda açın.
5. **Transport Type:** `Streamable HTTP`, **URL:** `https://localhost:7257/mcp`, **Connection Type:** `Via Proxy`. **Authentication → Custom Headers** altına `Authorization` adıyla `Basic <base64>` değerini ekleyip anahtarını açın ve **Connect** deyin.
6. **Tools → List Tools** ile 5 aracı görün; sırasıyla `hizmetleri_listele`, `uygun_saatler`, `asi_takvimi`, `randevu_olustur` ve `randevularim` araçlarını çağırın. Aynı randevuyu ikinci kez oluşturmaya çalışarak çakışma nedeninin açıklandığını doğrulayın.

![MCP Inspector](docs/screenshots/mcp_inspector.png)

Doğrulanan senaryolar:

| Senaryo | Beklenen Sonuç |
|---------|----------------|
| Başlıksız istek | `401` ve `WWW-Authenticate: Basic` |
| Yanlış parola | `401` |
| Admin veya veteriner hesabı | `403` |
| Başka üyenin hayvanının adıyla `asi_takvimi` | "bulunamadı" mesajı |
| Dolu saate `randevu_olustur` | Çakışma nedeni açıklanır, randevu oluşmaz |
| Uygun saate `randevu_olustur` | Randevu **Bekliyor** durumunda oluşur, web arayüzünde görünür |

---

## 6. Kurulum ve Çalıştırma

### Gereksinimler
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Git
- (MCP testi için) Node.js

### Adımlar

```bash
git clone [https://github.com/elizannn06/VetClinicSystem.git](https://github.com/elizannn06/VetClinicSystem.git)
cd VetClinicSystem
dotnet run
```

*(Eğer `.csproj` dosyası bir alt klasörde yer alıyorsa `dotnet run --project VetClinicSystem` komutunu kullanın.)* Visual Studio'da `VetClinicSystem.sln` dosyasını açıp **F5** ile de çalıştırılabilir. Uygulama launch ayarlarındaki adreste açılır (örn. `https://localhost:7257`; port makineye göre değişebilir).

- **Veritabanı:** SQLite dosyası (`vetclinic.db`) ilk açılışta migration'lar uygulanarak **otomatik oluşur**. Ayrıca elle `Update-Database` çalıştırmak gerekmez.
- **Roller ve admin:** İlk açılışta `Admin`, `Veteriner` ve `Uye` rolleri ile admin hesabı otomatik eklenir.

### Giriş Bilgileri

| Rol | E-posta | Parola | Nasıl Oluşur |
|-----|---------|--------|--------------|
| Admin | `b241210067@sakarya.edu.tr` | `sau` | Otomatik (seed) |
| Veteriner | — | — | Admin panelinde **Veterinerler → Yeni Hekim** |
| Üye | — | — | **Kayıt Ol** sayfası |

Admin parolası ödevde verilen demo parolasıdır. İstenirse user-secrets ile değiştirilebilir:

```bash
dotnet user-secrets set "SeedAdmin:Password" "yeni-parola"
```

### Önerilen Deneme Akışı

1. Admin ile giriş yapın. **Klinik Ayarları**'nda çalışma saatlerini kontrol edin, birkaç **hizmet** ekleyin (örn. Muayene 30 dk).
2. **Veterinerler** sayfasından bir hekim ekleyin, hizmetleri atayın ve **Müsaitlik** butonuyla çalışma aralıklarını tanımlayın.
3. **Kayıt Ol** ile bir üye oluşturun, evcil hayvan ve aşı kaydı ekleyin.
4. Üye olarak **Randevu Al** ekranından uygun saati seçip randevu oluşturun (durum: Bekliyor).
5. Admin veya ilgili veteriner ile randevuyu onaylayın. Randevu saati geldikten sonra veteriner muayene notu girip randevuyu tamamlar. Not, üyenin hayvan detay sayfasındaki **Muayene Geçmişi**'nde görünür.

### Güvenlik ve Gizli Bilgiler

- Depoda parola, API anahtarı veya bağlantı dizesi parolası yoktur. `appsettings.json` yalnızca SQLite dosya adını ve admin e-postasını içerir.
- `.gitignore` ile `*.db`, `*.db-shm`, `*.db-wal` ve `wwwroot/uploads/` (yüklenen hayvan fotoğrafları) depoya alınmaz.
- Yüklenen fotoğraflar uzantı (JPG/PNG/WEBP), içerik türü ve boyut (en fazla 2 MB) kontrolünden geçer, dosya adı rastgele üretilir.
- Tüm formlar antiforgery token ile korunur, silme işlemleri GET ile yapılmaz, `returnUrl` yalnızca yerel adreslere izin verir.