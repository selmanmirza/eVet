# eVet — Veteriner Klinik Yönetim Sistemi

* **Öğrenci Numarası:** B241210045
* **Adı Soyadı:** Selman Mirza Demirtaş
* **Ders Grubu:** 1. Öğretim B
* **GitHub Bağlantısı:** https://github.com/selmanmirza/eVet

---

## 1. Proje Tanıtımı

**eVet**, veteriner kliniklerinin günlük işleyişini dijitalleştirmek amacıyla ASP.NET Core 10 (MVC + Web API) ve SQLite kullanılarak geliştirilmiş, rol tabanlı bir klinik yönetim sistemidir. Hayvan sahipleri evcil hayvanlarını kaydedebilir, uygun saatlere randevu alabilir ve aşı takvimlerini takip edebilir, veteriner hekimler randevu ve aşı kayıtlarını yönetebilir; Admin ise hekim, hizmet, çalışma saatleri tarzı hizmetleri tek panelden yönetebilir.

Projedeki tüm temel iş kuralları (müsaitlik hesabı, çakışan randevuların engellenmesi, aşı durumu takibi ve hizmet bazlı ciro raporlama) ortak servis katmanında (`IKlinikService` / `KlinikService`) toplanmıştır. Böylece **Web (MVC)** arayüzü, **REST API** uçları ve **MCP (Model Context Protocol)** sunucusu aynı iş mantığı ve yetkilendirme kurallarıyla çalışır.

### Öne Çıkan Özellikler
* **Rol Tabanlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veteriner` ve `Kisi` rolleriyle kullanıcı bazlı veri izolasyonu.
* **Randevu ve Çakışma Kontrolü:** Veterinerin çalışma gün/saatleri ve seçilen hizmetin süresi dikkate alınarak uygun saatlerin otomatik hesaplanması ve çakışan randevuların engellenmesi.
* **Aşı Takvimi Yönetimi:** Yapılan aşıların ve sonraki doz tarihlerinin kaydı; geçmiş, yaklaşan ve gecikmiş aşı durumlarının otomatik hesaplanması.
* **REST API ve LINQ Raporlama:** Entity sınıflarını doğrudan dışarı açmadan DTO (`DTOs/KlinikDtos.cs`) üzerinden JSON yanıtları ve standart HTTP durum kodları (`200`, `201`, `400`, `401`, `403`, `404`) döndüren servisler.
* **MCP Sunucusu (`/mcp`):** Yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector vb.) HTTP Basic Auth + Identity doğrulamasıyla doğrudan uygulama verilerini sorgulayabilmesi ve randevu oluşturabilmesi.

### Kullanılan Teknolojiler
* **Backend:** ASP.NET Core 10, C#, Entity Framework Core, LINQ
* **Veritabanı:** SQLite (Code-First)
* **Kimlik Doğrulama:** ASP.NET Core Identity (Web için Cookie, MCP için HTTP Basic Auth)
* **MCP Entegrasyonu:** `ModelContextProtocol.AspNetCore` (Streamable HTTP)
* **Önyüz:** Razor Views, Bootstrap 5 (Koyu Tema)

### Kurulum ve Çalıştırma
```bash
git clone [https://github.com/selmanmirza/eVet.git](https://github.com/selmanmirza/eVet.git)
cd eVet/eVet
dotnet ef database update
dotnet run
```
*İlk çalıştırmada roller ve varsayılan Admin hesabı `DbInitializer` tarafından otomatik olarak oluşturulur.*

---

## 2. Veritabanı Modeli (ER Diyagramı)

Veritabanı `ApplicationDbContext` (`IdentityDbContext<ApplicationUser>`) üzerinden Code-First yaklaşımıyla oluşturulmuştur. `VeterinerService` ara tablosunda `VeterinerId` ve `ServiceId` alanlarından oluşan bileşik birincil anahtar (Composite Primary Key) tanımlanmıştır.

```mermaid
erDiagram
    ApplicationUser ||--o| Veteriner : "hekim profili"
    ApplicationUser ||--o{ Pet : "sahip olur"
    Veteriner ||--o{ VeterinerService : "verir"
    Service ||--o{ VeterinerService : "kapsanir"
    Veteriner ||--o{ VetMusaitlik : "calisma saatleri"
    Veteriner ||--o{ Randevular : "bakar"
    Pet ||--o{ Randevular : "randevu alir"
    Service ||--o{ Randevular : "uygulanir"
    Pet ||--o{ AsiKayitlari : "asi gecmisi"
    Veteriner ||--o{ AsiKayitlari : "uygular"

    ApplicationUser {
        string Id PK
        string Ad
        string Soyad
        string Email
    }

    Veteriner {
        int Id PK
        string UserId FK
        string UzmanlikAlani
        string Biyografi
    }

    Pet {
        int Id PK
        string UserId FK
        string Ad
        string Tur
        string Cins
    }

    Service {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }

    VeterinerService {
        int VeterinerId PK, FK
        int ServiceId PK, FK
    }

    VetMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time BaslangicSaati
        time BitisSaati
    }

    Randevular {
        int Id PK
        int PetId FK
        int VeterinerId FK
        int ServiceId FK
        date Tarih
        time BaslangicSaati
        string Durum
    }

    AsiKayitlari {
        int Id PK
        int PetId FK
        int VeterinerId FK
        string AsiAdi
        date YapilmaTarihi
        date SonrakiDozTarihi
    }
```

### Tablo (DbSet) Açıklamaları
* **`ApplicationUser` (`AspNetUsers`):** Sistemdeki tüm kullanıcıların (`Admin`, `Veteriner`, `Kisi`) kimlik, ad-soyad ve e-posta bilgileri.
* **`Veteriner` (`Veterinerler`):** `Veteriner` rolündeki hekimlerin kullanıcı bağlantısı, uzmanlık alanı ve biyografi bilgileri.
* **`Pet` (`Hayvanlar`):** Hayvan sahiplerine bağlı evcil hayvan kayıtları.
* **`Service` (`Servisler`):** Klinikte sunulan muayene, aşı ve operasyon hizmetleri (süre ve ücret bilgileriyle).
* **`VeterinerService` (`VeterinerServis`):** Hangi veterinerin hangi hizmetleri verebildiğini tutan çoka-çok ilişki tablosu (`HasKey(vs => new { vs.VeterinerId, vs.ServiceId })`).
* **`VetMusaitlik` (`Musaitlik`):** Veterinerlerin gün bazlı çalışma saat aralıkları.
* **`Randevular` (`Randevular`):** Hayvan, veteriner, hizmet, tarih/saat ve durum bilgisini tutan randevu kayıtları.
* **`AsiKayitlari` (`AsiKayitlar`):** Evcil hayvanlara yapılan aşılar ve bir sonraki doz tarihleri.

---

## 3. Uygulama Ekran Görüntüleri

### Ana Sayfa / Dashboard
![Dashboard](doc/images/dashboard.png)

### Admin Dashboard
![Admin Dashboard](doc/images/admin-dashboard.png)

### Evcil Hayvanlar
![Evcil Hayvanlar](doc/images/pets.png)

### Aşı Kayıtları
![Aşı Kayıtları](doc/images/asi-kayitlari.png)

### Randevular
![Randevular](doc/images/randevular.png)

### Veterinerler
![Veterinerler](doc/images/veterinerler.png)

### Hizmetler
![Hizmetler](doc/images/hizmetler.png)

---

## 4. REST API Uçları

REST API uçları `Controllers/Api/KlinikApiController.cs` altında `/api` ön ekiyle sunulur. Tüm sorgular ortak `KlinikService` katmanındaki LINQ ifadeleriyle çalışır ve yalnızca `DTOs/KlinikDtos.cs` içindeki DTO nesnelerini döner. `/api` ve `/mcp` isteklerinde yetkisiz erişimlerde giriş sayfasına yönlendirme (`302`) yerine doğrudan `401 Unauthorized` / `403 Forbidden` durum kodu döndürülür.

| Metot | Uç Nokta (Endpoint) | Yetki | Açıklama |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/veterinerler?uzmanlik=` | Herkese Açık | Veterinerleri ve verdikleri hizmetleri LINQ `Include`/`Join` sorgularıyla listeler. |
| `GET` | `/api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21` | Herkese Açık | Seçilen hizmet ve tarih için çalışma saatleri ile mevcut randevuları karşılaştırıp boş saatleri hesaplar. |
| `POST` | `/api/randevular` | `Kisi`, `Admin` | Çakışma ve müsaitlik kontrolü yaparak yeni randevu oluşturur (`201 Created`). |
| `GET` | `/api/asilar?hayvanAdi=` | Giriş Yapmış (`[Authorize]`) | Kullanıcının yetkili olduğu hayvanların aşı geçmişini ve yaklaşan aşı durumlarını döndürür. |
| `GET` | `/api/rapor/ciro` | `Admin` | Hizmet bazlı randevu sayısı ve toplam ciro raporunu LINQ gruplamasıyla döndürür. |

### Örnek İstek ve Cevap

**İstek:**
```http
GET http://localhost:5257/api/veterinerler
Accept: application/json
```

**Cevap (`200 OK`):**
```json
[
  {
    "id": 3,
    "adSoyad": "Selman Mirza DEMİRTAŞ",
    "email": "selman@gmail.com",
    "uzmanlikAlani": "Kedi Tedavisi",
    "biyografi": null,
    "hizmetler": [
      "Aşı",
      "Kısırlaştırma",
      "Ameliyat"
    ]
  }
]
```

---

## 5. MCP (Model Context Protocol) Sunucusu

Uygulama, `ModelContextProtocol.AspNetCore` kütüphanesi ile `/mcp` uç noktasında **Streamable HTTP** protokolünde çalışan bir MCP sunucusu içerir.

* **Güvenlik ve Yetkilendirme:** Depoda herhangi bir sabit API anahtarı veya şifre tutulmaz. `/mcp` ucu `McpBasicAuthHandler` aracılığıyla **HTTP Basic Auth** kabul eder ve gelen kimlik bilgilerini doğrudan **ASP.NET Core Identity** üzerinden doğrular. Yetkisiz çağrılar `401 Unauthorized` ile reddedilir; yetkili kullanıcıların rol bazlı erişim sınırları (`Admin`, `Veteriner`, `Kisi`) aynen korunur.
* **Ortak Servis Mimarisi:** `Mcp/KlinikMcpTools.cs` içindeki araçlar doğrudan veritabanına erişmek yerine `IKlinikService` metodlarını çağırır.

### Sunulan MCP Araçları

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`YYYY-AA-GG`) | Belirtilen hizmet ve tarih için uygun veteriner hekimleri ve boş randevu saatlerini döndürür. |
| `asi_takvimi` | Okuma | `hayvanAdi` *(opsiyonel)* | Giriş yapan kullanıcının yetkisi dahilindeki evcil hayvanın geçmiş ve yaklaşan aşı kayıtlarını döndürür. |
| `randevu_olustur` | Yazma | `petId`, `veterinerId`, `serviceId`, `tarih`, `baslangicSaati` | `Bekliyor` durumunda yeni randevu oluşturur; çalışma saati dışındaysa veya saat çakışması varsa nedenini açıklayarak reddeder. |

### MCP Inspector Test Ekran Görüntüleri

#### MCP Sunucu Bağlantısı ve Araç Listesi
![MCP Inspector Araçlar](doc/images/mcp-tools.png)

#### MCP Üzerinden Araç Çağrısı ve Yanıtı
![MCP Araç Çağrısı](doc/images/mcp-call.png)
