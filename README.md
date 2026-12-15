# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| Öğrenci No | Ad Soyad |
|---|---|
| B241200060 | Melik Mirza Çelik |
| B241200004 | Agah Faruk Küçük |

- **Ders Grubu:** A Grubu
- **GitHub:** https://github.com/mrzclkk/vet-klinik

## Projenin Tanıtımı

Bu proje, ASP.NET Core MVC ile geliştirilen bir **veteriner kliniği randevu ve hasta takip sistemidir**.
Sistem; kliniğin sunduğu hizmetleri, veteriner hekimleri ve uzmanlık alanlarını, evcil hayvanların
muayene ve aşı geçmişini ve hayvan sahiplerinin randevularını yönetir.

Uygulama ayrıca kendi işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir
**MCP (Model Context Protocol) sunucusu** içerir.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Durum

Proje geliştirme aşamasındadır. Aşağıdaki bölümler çalışma ilerledikçe doldurulacaktır.

## Veritabanı Modeli (ER Diyagramı)

Veritabanı SQLite, şema EF Core Code First migration'larıyla oluşur. Kullanıcı tablosu ASP.NET Core Identity'ye aittir (`ApplicationUser`, `AdSoyad` alanıyla genişletilmiştir).

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahibi"
    ApplicationUser |o--o| Veteriner : "giriş hesabı"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "randevuları"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "içerir"
    Veteriner ||--o{ Musaitlik : "müsaitliği"
    Veteriner }o--o{ Hizmet : "verir"
    Veteriner }o--o{ UzmanlikAlani : "uzmanlığı"

    ApplicationUser {
        string Id PK
        string Email
        string AdSoyad
    }
    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu "isteğe bağlı"
    }
    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        date YapildigiTarih
        date SonrakiDozTarihi "isteğe bağlı"
    }
    Hizmet {
        int Id PK
        string Ad
        int SureDakika
        decimal Ucret
    }
    UzmanlikAlani {
        int Id PK
        string Ad
    }
    Veteriner {
        int Id PK
        string AdSoyad
        string KullaniciId FK "isteğe bağlı, tekil"
    }
    Musaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        time Baslangic
        time Bitis
    }
    CalismaSaati {
        int Id PK
        int Gun "tekil"
        time Acilis
        time Kapanis
    }
    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Baslangic
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu "isteğe bağlı"
    }
```

**Tasarım notları**

- `Veteriner` ile `Hizmet` ve `UzmanlikAlani` arasındaki çoka çok ilişkiler EF Core'un otomatik ara tablolarıyla (`HizmetVeteriner`, `UzmanlikAlaniVeteriner`) tutulur.
- `Randevu.SureDakika` ve `Randevu.Ucret`, randevu oluşurken `Hizmet`ten kopyalanır. Hizmetin fiyatı sonradan değişse de eski randevu değişmez.
- `Randevu.Durum` değerleri: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `Iptal`.
- Randevusu olan hizmet, veteriner ve evcil hayvan silinemez (`Restrict`). Uygulama silmeden önce uyarı gösterir.
- Veterinerin giriş hesabı silinirse `KullaniciId` boşalır (`SetNull`). Evcil hayvan silinirse aşı kayıtları da silinir (`Cascade`).
- `CalismaSaati` kliniğin gün bazlı mesaisidir ve başka tabloya bağlı değildir. `Gun` alanı tekildir, bir güne tek kayıt girilir. Randevu kuralları bu saatleri `Musaitlik` ile birlikte denetler.

## Ekran Görüntüleri

_Yapılacak._

## REST API Uçları

Tüm uçlar JSON döner ve entity yerine **DTO** kullanır. Kimlik doğrulama, sitedeki giriş sayfasının verdiği oturum çerezidir; oturum yoksa uçlar giriş sayfasına yönlendirmek yerine `401`, yetki yoksa `403` döner. Hatalar [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) `ProblemDetails` biçimindedir (`title`, `status`, `detail`).

| Uç | Yetki | Durum kodları | Açıklama |
|---|---|---|---|
| `GET /api/veterinerler` | Herkes | 200 | Hekimler, uzmanlıkları ve verebildikleri hizmetler |
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Giriş yapmış kullanıcı | 200, 400, 401, 404 | Hizmet ve tarih için uygun hekim ve randevu saatleri |
| `GET /api/hayvanlar/{id}/asilar` | Hayvanın sahibi (Admin ve Veteriner hepsini görür) | 200, 401, 404 | Geçmiş ve yaklaşan aşılar |
| `POST /api/randevular` | `Uye` | 201, 400, 401, 403 | `Bekliyor` durumunda randevu oluşturur |
| `GET /api/raporlar/hizmet-ozeti` | `Admin` | 200, 401, 403 | Hizmet başına randevu sayısı ve ciro |

Başkasının evcil hayvanı sorulursa `403` yerine `404` döner, böylece kaydın var olduğu bile sızmaz.

Aşağıdaki örnekler çalışan uygulamadan alınmıştır (`curl -b cerez.txt` giriş yapılmış oturum çerezini gönderir).

### `GET /api/veterinerler`

```bash
curl http://localhost:5244/api/veterinerler
```

```json
[
  {
    "id": 3,
    "adSoyad": "Dr. Ayşe Demir",
    "uzmanliklar": ["Cerrahi", "Küçük hayvan"],
    "hizmetler": [
      { "id": 2, "ad": "Aşı" },
      { "id": 1, "ad": "Muayene" }
    ]
  }
]
```

### `GET /api/veterinerler/uygun`

Hekimin müsaitliği, kliniğin çalışma saati ve hizmet süresi birlikte hesaplanır. Aynı hekimde başka randevusu olan saatler listelenmez.

```bash
curl -b cerez.txt "http://localhost:5244/api/veterinerler/uygun?hizmetId=2&tarih=2026-12-14"
```

```json
[
  { "veterinerId": 3, "veterinerAdi": "Dr. Ayşe Demir", "baslangic": "2026-12-14T09:00:00" },
  { "veterinerId": 3, "veterinerAdi": "Dr. Ayşe Demir", "baslangic": "2026-12-14T09:15:00" },
  { "veterinerId": 3, "veterinerAdi": "Dr. Ayşe Demir", "baslangic": "2026-12-14T09:30:00" }
]
```

(Yanıt kısaltıldı; her çeyrek saat için bir kayıt gelir.)

Hata örnekleri:

```bash
# tarih eksik -> 400
curl -b cerez.txt "http://localhost:5244/api/veterinerler/uygun?hizmetId=2"
```

```json
{ "title": "One or more validation errors occurred.", "status": 400,
  "errors": { "tarih": ["tarih zorunludur (yyyy-AA-gg)."] } }
```

```bash
# olmayan hizmet -> 404
curl -b cerez.txt "http://localhost:5244/api/veterinerler/uygun?hizmetId=99&tarih=2026-12-14"
```

```json
{ "title": "Not Found", "status": 404, "detail": "Hizmet bulunamadı." }
```

Oturum yoksa `401`, geçmiş bir tarih sorulursa `400` döner.

### `GET /api/hayvanlar/{id}/asilar`

Yapılmış aşılar `gecmisAsilar`, sonraki doz tarihi bugün veya ileride olanlar `yaklasanAsilar` listesinde gelir.

```bash
curl -b cerez.txt http://localhost:5244/api/hayvanlar/4/asilar
```

```json
{
  "evcilHayvanId": 4,
  "evcilHayvanAdi": "Pamuk",
  "gecmisAsilar": [
    { "asiAdi": "Lösemi", "tarih": "2026-10-05" },
    { "asiAdi": "Karma aşı", "tarih": "2026-03-01" },
    { "asiAdi": "Kuduz", "tarih": "2025-12-20" }
  ],
  "yaklasanAsilar": [
    { "asiAdi": "Kuduz", "tarih": "2026-12-20" },
    { "asiAdi": "Karma aşı", "tarih": "2027-03-01" }
  ]
}
```

Hayvan yoksa veya başkasına aitse `404` (`"detail": "Evcil hayvan bulunamadı."`).

### `POST /api/randevular`

Randevu kurallarının tamamı `IRandevuService` içindedir; sayfa, API ve MCP aynı servisi çağırır. Kurallar: geçmişe randevu verilmez, hekim o hizmeti vermeli, randevu hekimin müsaitliği ve klinik çalışma saati içinde kalmalı, aynı hekimde çakışma olmamalı, hayvan randevuyu alan kullanıcıya ait olmalı.

```bash
curl -b cerez.txt -X POST http://localhost:5244/api/randevular \
  -H "Content-Type: application/json" \
  -d '{"evcilHayvanId":4,"veterinerId":3,"hizmetId":2,"baslangic":"2026-12-14T10:00:00"}'
```

```http
HTTP/1.1 201 Created

{ "randevuId": 7 }
```

Kurala takılırsa nedeni `detail` alanında söylenir (`400`):

```json
{ "title": "Bad Request", "status": 400, "detail": "Veterinerin bu saatte başka bir randevusu var." }
```

```json
{ "title": "Bad Request", "status": 400, "detail": "Randevu klinik çalışma saatleri (09:00–18:00) dışında kalıyor." }
```

Zorunlu alan eksikse (`400`):

```json
{ "title": "One or more validation errors occurred.", "status": 400,
  "errors": {
    "EvcilHayvanId": ["Evcil hayvan zorunludur."],
    "VeterinerId": ["Veteriner zorunludur."],
    "Baslangic": ["Başlangıç zamanı zorunludur."]
  } }
```

### `GET /api/raporlar/hizmet-ozeti`

`randevuSayisi` reddedilen ve iptal edilen randevular hariç sayılır. `ciro` yalnızca `Tamamlandi` durumundaki randevuların ücretidir. Sonuç ciroya göre azalan sıralıdır. Rapor sayfası (`/Raporlar`) bu uca jQuery AJAX ile bağlanır.

```bash
curl -b yonetici-cerez.txt http://localhost:5244/api/raporlar/hizmet-ozeti
```

```json
[
  { "hizmetId": 1, "hizmetAdi": "Muayene", "randevuSayisi": 2, "tamamlananSayisi": 2, "ciro": 1000.0 },
  { "hizmetId": 2, "hizmetAdi": "Aşı", "randevuSayisi": 3, "tamamlananSayisi": 1, "ciro": 400.0 }
]
```

Üye hesabıyla `403`, oturumsuz `401` döner.

## MCP Araçları

Sunucu, Streamable HTTP üzerinden `http://localhost:5244/mcp` adresinde çalışır. MCP endpoint'ine
her istekte `Authorization: Bearer <anahtar>` başlığı eklenmelidir. Anahtar, giriş yaptıktan sonra
`/Account/Profile` sayfasından üretilir; yalnızca üretildiği isteğin yanıtında gösterilir. Veritabanında
anahtarın SHA-256 özeti tutulur. Yenileme, önceki anahtarı hemen geçersiz kılar.

| Araç | Girdiler | Davranış |
|---|---|---|
| `asi_takvimi` | `hayvanAdi` | Yalnızca anahtar sahibinin aynı adlı hayvanına ait geçmiş ve yaklaşan aşıları döndürür. |
| `randevu_olustur` | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarihSaat` | Yalnızca anahtar sahibinin hayvanı için `IRandevuService.OlusturAsync` çağırır; başarılı randevuyu `Bekliyor` durumunda açar, kural hatasını açıklar. |
| `hizmetleri_listele` | — | Kliniğin hizmetlerini `id`, `ad`, `sureDakika` ve `ucret` ile listeler (salt okunur). Asistan `hizmetId` değerini buradan öğrenir. |
| `uygun_saatler` | `hizmetId`, `tarih` (`yyyy-AA-gg`) | Hizmeti veren hekimlerin o gün için uygun başlangıç saatlerini 15 dakikalık adımlarla döndürür (salt okunur). `IRandevuService.UygunSaatleriGetirAsync` çağırır; yani `GET /api/veterinerler/uygun` ile aynı sonucu verir. Geçmiş tarih veya olmayan hizmet için açıklayıcı hata döner. |

Klinik araçları ortak bir klinik bilgisini okur; hayvan sahibine özel veri döndürmez. Yine de `/mcp` ucuna
erişim için geçerli bir MCP anahtarı gerekir. Araçlar [VetKlinik/Mcp/KlinikTools.cs](VetKlinik/Mcp/KlinikTools.cs)
ve [VetKlinik/Mcp/HayvanSahibiTools.cs](VetKlinik/Mcp/HayvanSahibiTools.cs) dosyalarındadır.

Örnek `uygun_saatler` çağrısı (JSON-RPC):

```json
{ "jsonrpc": "2.0", "id": 4, "method": "tools/call",
  "params": { "name": "uygun_saatler", "arguments": { "hizmetId": 1, "tarih": "2026-12-17" } } }
```

Örnek sonuç:

```json
[
  { "veterinerId": 5, "veterinerAdi": "Dr. Test", "baslangic": "2026-12-17T09:00:00" },
  { "veterinerId": 5, "veterinerAdi": "Dr. Test", "baslangic": "2026-12-17T09:15:00" }
]
```

Hayvan adı, yalnızca anahtar sahibinin kayıtları içinde aranır. Başka kullanıcıya ait hayvanlar
görünmez; hayvan bulunamazsa veya aynı ad birden fazla kayıtta varsa araç açıklayıcı hata döndürür.
Randevu oluşturma; geçmiş tarih, veterinerin hizmeti vermesi, çalışma saatleri, müsaitlik ve çakışma
kuralları dahil mevcut randevu servisi kurallarını kullanır.

### MCP Inspector ile deneme

1. Uygulamayı başlatın ve bir `Uye` hesabıyla giriş yapın.
2. `/Account/Profile` sayfasında MCP erişim anahtarı üretin ve güvenli biçimde kopyalayın.
3. MCP Inspector'da **Streamable HTTP** taşımasını, `http://localhost:5244/mcp` adresini ve
   `Authorization: Bearer <anahtar>` özel başlığını ayarlayın.
4. `tools/list` ile dört aracı görün. Önce `hizmetleri_listele` ile `hizmetId` öğrenin, sonra `uygun_saatler`
   ile boş saatlere bakın; `asi_takvimi` ve `randevu_olustur` araçlarını kendi hayvan kayıtlarınızla deneyin.

Örnek çağrılar (MCP anahtarı ekran görüntülerine dahil edilmemiştir):

![MCP Inspector ile aşı takvimi çağrısı](docs/screenshots/a10-mcp-vaccine-inspector.png)

![MCP Inspector ile başarılı randevu oluşturma çağrısı](docs/screenshots/a10-mcp-appointment-inspector.png)

Anahtarsız veya geçersiz anahtarlı HTTP isteği `401 Unauthorized` döndürür. Anahtarınızı README,
komut geçmişi veya ekran görüntülerine koymayın.

## Kurulum ve Çalıştırma

Gereksinimler: .NET 10 SDK ve SQLite.

```powershell
dotnet ef database update --project VetKlinik
dotnet run --project VetKlinik --urls http://localhost:5244
```

Uygulama ilk çalıştırmada veritabanı migration'larını ve başlangıç Identity rollerini uygular.
MCP araçlarını denemek için `/Account/Register` üzerinden bir üye hesabı oluşturun; ardından
evcil hayvan kaydedip `/Account/Profile` üzerinden MCP erişim anahtarı üretin.

Geliştirme/test ortamı için başlangıç admin hesapları (parola: `sau`):

- `b241200060@sakarya.edu.tr`
- `b241200004@sakarya.edu.tr`

Bu sabit test parolasını yerel geliştirme dışında kullanmayın. MCP araçları evcil hayvan sahibi
hesabıyla denenmelidir.
