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

Üye, evcil hayvanına isteğe bağlı olarak fotoğraf ekleyebilir (JPG, PNG veya WEBP, en fazla 2 MB). Dosyanın türü
uzantısına göre değil ilk baytlarına göre denetlenir. Dosya `wwwroot/uploads/hayvanlar` klasörüne rastgele bir adla
kaydedilir; veritabanında yalnızca yolu tutulur. Bu klasör depoya eklenmez.

Uygulama ayrıca kendi işlevlerini bir yapay zekâ asistanının çağırabileceği araçlar olarak sunan bir
**MCP (Model Context Protocol) sunucusu** içerir.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- Entity Framework Core (Code First, Migration), LINQ
- SQLite
- ASP.NET Core Identity (rol bazlı yetkilendirme: Admin, Veteriner, Üye)
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Google.GenAI ve Microsoft.Extensions.AI (Gemini sohbet asistanı)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

### Klasör Yapısı

| Klasör | Ne işe yarar |
|---|---|
| `Controllers` | Tarayıcıdan gelen isteği karşılar, veriyi hazırlayıp sayfayı gösterir |
| `Controllers/Api` | JSON dönen REST API uçları |
| `Models` | Veritabanı tablolarının sınıfları, form modelleri ve doğrulama kuralları |
| `Views` | Sayfaların HTML'i (Razor); her controller'ın aynı adlı klasörü vardır, ortak parçalar `Shared` içindedir |
| `Data` | Veritabanı bağlantısı (`ApplicationDbContext`), başlangıç verileri ve `Migrations` |
| `Services` | İş kuralları: randevu çakışması ve müsaitlik (`RandevuService`), evcil hayvan fotoğrafları (`FotografService`), sohbet asistanları |
| `Mcp` | Yapay zekâ asistanlarının çağırdığı MCP araçları ve erişim anahtarı kontrolü |
| `wwwroot` | Tarayıcıya giden dosyalar: CSS, JavaScript, görseller, Bootstrap ve jQuery (`lib`) |
| `Properties` | Yalnızca geliştirme sırasındaki çalıştırma ayarları (port) |

Uygulama `Program.cs` dosyasından başlar.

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

Görüntüler örnek verilerle alınmıştır.

### Herkese açık sayfalar

**Ana sayfa:** isim yazılabilen künye, hizmetler ve ücretler, haftalık çalışma saatleri. Kaydırdıkça oynayan animasyonlar CSS ve kısa bir JavaScript dosyasıyla (`hareket.js`) yapılmıştır.

![Ana sayfa](docs/01-ana-sayfa.jpg)

**Giriş ve kayıt:** hayvan sahipleri `Uye` rolüyle kayıt olur. Zorunlu alanlar istemci ve sunucu tarafında doğrulanır.

![Giriş](docs/02-giris.png)

![Kayıt](docs/03-kayit.png)

### Üye (hayvan sahibi)

**Evcil hayvanlarım:** üye yalnızca kendi hayvanlarını görür, ekler, düzenler ve siler.

![Evcil hayvanlarım](docs/04-evcil-hayvanlarim.png)

**Aşı kayıtları:** geciken ve yaklaşan dozlar üstte, yapılan aşılar altta.

![Aşı kayıtları](docs/05-asi-kayitlari.png)

**Randevu alma:** hayvan, hizmet ve tarih seçilince uygun veterinerler ve saatler AJAX ile gelir. Çakışan veya müsait olmayan saatler listelenmez.

![Randevu alma](docs/06-randevu-alma.png)

**Randevularım:** durum (`Bekliyor`, `Onaylandı`, `Reddedildi`, `Tamamlandı`) ve ayrıntılar.

![Randevularım](docs/07-randevularim.png)

### Admin ve veteriner

**Admin paneli:** klinik özeti ve yönetim bağlantıları.

![Admin paneli](docs/08-admin-paneli.png)

**Kullanıcılar:** kayıtlı tüm hesaplar. Admin buradan üye siler; evcil hayvanlarının randevu veya aşı kaydı olan üye ve admin hesapları silinemez. Veteriner hesabı, Veterinerler sayfasından hekimle birlikte silinir. Silinen hesabın açık oturumu en geç bir dakika içinde kapanır.

![Kullanıcılar](docs/13-kullanicilar.png)

**Hizmetler:** süre ve ücretiyle hizmet listesi. Ekleme, düzenleme ve silme yalnızca `Admin` içindir.

![Hizmetler](docs/09-hizmetler.png)

**Veterinerler:** hekimler, uzmanlık alanları ve verebildikleri hizmetler.

![Veterinerler](docs/10-veterinerler.png)

**Randevu yönetimi:** admin tüm randevuları, veteriner yalnızca kendi randevularını görür. Bekleyen randevu onaylanır veya reddedilir, tamamlanan randevuya muayene notu girilir.

![Randevu yönetimi](docs/11-randevu-yonetimi.png)

**Hizmet raporu:** `/api/raporlar/hizmet-ozeti` ucunu jQuery AJAX ile çağırır. Randevu sayısı ve ciro gösterilir.

![Hizmet raporu](docs/12-raporlar.png)

MCP araçlarının ekran görüntüleri [MCP Araçları](#mcp-araçları) bölümündedir.

## REST API Uçları

Tüm uçlar JSON döner ve entity yerine **DTO** kullanır. Kimlik doğrulama, sitedeki giriş sayfasının verdiği oturum çerezidir; oturum yoksa uçlar giriş sayfasına yönlendirmek yerine `401`, yetki yoksa `403` döner. Hatalar [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) `ProblemDetails` biçimindedir (`title`, `status`, `detail`).

| Uç | Yetki | Durum kodları | Açıklama |
|---|---|---|---|
| `GET /api/veterinerler` | Herkes | 200 | Hekimler, uzmanlıkları ve verebildikleri hizmetler |
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Giriş yapmış kullanıcı | 200, 400, 401, 404 | Hizmet ve tarih için uygun hekim ve randevu saatleri |
| `GET /api/hayvanlar/{id}/asilar` | Hayvanın sahibi (Admin ve Veteriner hepsini görür) | 200, 401, 404 | Yapılmış, gecikmiş ve yaklaşan aşılar |
| `POST /api/randevular` | `Uye` | 201, 400, 401, 403 | `Bekliyor` durumunda randevu oluşturur |
| `POST /api/sohbet` | `Uye`, `Admin` | 200, 400, 401, 403, 429, 503 | Sohbet asistanının cevabı ve varsa randevu önerisi |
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

Yapılmış aşılar `gecmisAsilar`, tarihi geçtiği hâlde yapılmamış dozlar `gecikenAsilar`, tarihi bugün veya ileride olan dozlar `yaklasanAsilar` listesinde gelir. Aynı aşı sonradan yeniden yapıldıysa eski kaydın dozu beklenmez.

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
  "gecikenAsilar": [],
  "yaklasanAsilar": [
    { "asiAdi": "Kuduz", "tarih": "2026-12-20" },
    { "asiAdi": "Karma aşı", "tarih": "2027-03-01" }
  ]
}
```

Hayvan yoksa veya başkasına aitse `404` (`"detail": "Evcil hayvan bulunamadı."`).

### `POST /api/randevular`

Randevu kurallarının tamamı `IRandevuService` içindedir; sayfa, API ve MCP aynı servisi çağırır. Kurallar: geçmişe randevu verilmez, hekim o hizmeti vermeli, randevu hekimin müsaitliği ve klinik çalışma saati içinde kalmalı, 15 dakikalık adımlardan birinde başlamalı (13:00 olur, 13:07 olmaz), aynı hekimde çakışma olmamalı, hayvan randevuyu alan kullanıcıya ait olmalı.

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
| `asi_takvimi` | `hayvanAdi` | Yalnızca anahtar sahibinin aynı adlı hayvanına ait yapılmış, gecikmiş ve yaklaşan aşıları döndürür. |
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

![MCP Inspector ile aşı takvimi çağrısı](docs/a10-mcp-vaccine-inspector.png)

![MCP Inspector ile başarılı randevu oluşturma çağrısı](docs/a10-mcp-appointment-inspector.png)

Anahtarsız veya geçersiz anahtarlı HTTP isteği `401 Unauthorized` döndürür. Anahtarınızı README,
komut geçmişi veya ekran görüntülerine koymayın.

## Sohbet Asistanı: VetAI (Gemini)

Asistanın adı **VetAI**. Sağ altta **VetAI'ye sor** düğmesi vardır; sohbet için giriş gerekir. Üyenin asistanı hizmetleri, uygun saatleri, üyenin
evcil hayvanlarını ve aşı takvimini söyler, randevu önerir. Kod: [`SohbetService.cs`](VetKlinik/Services/SohbetService.cs).

- Gemini veritabanına doğrudan erişmez. Yalnızca tanımlı araçları çağırır; bunların çoğu MCP araçlarıyla aynı metotlardır.
- Asistan randevu oluşturamaz, yalnızca önerir. Randevu, üye **Onayla** düğmesine basınca `POST /api/randevular` ile oluşur.
- Üyenin mevcut randevularını görmez; değişiklik ve iptal için **Randevularım** sayfasına yönlendirir.
- Gemini yoğun olup 503 dönerse istek en fazla iki kez daha denenir.
- Üye yalnızca kendi hayvanlarının bilgisine ulaşır.
- Üye olmayan ziyaretçi kayıt sayfasına, hayvanı kayıtlı olmayan üye hayvan ekleme sayfasına yönlendirilir.
- Sohbet geçmişi sunucuda saklanmaz. Tarayıcıda (`sessionStorage`) tutulur; sayfa değişince kalır, sekme kapanınca veya
  çıkış yapınca silinir.

**Yönetim asistanı:** Admin hesabında aynı pencere **VetAI Yönetim** olarak açılır ve tüm kliniğin verisini okur:
bugünün veya haftanın randevuları, onay bekleyenler, yapılan, dozu gelen ve geciken aşılar. Kayıt değiştiremez.
Araçları [`YonetimAraclari.cs`](VetKlinik/Services/YonetimAraclari.cs) dosyasındadır ve modele yalnızca `Admin` rolünde verilir.
Kayıt listeleri ekrana doğrudan veritabanından basılır; model yalnızca özet cümlesini yazar.
"Gelecek hafta kaç randevu var?" sorusunun ardından gelen "Peki cuma günü?" gibi sorularda hangi haftanın konuşulduğunu
kod bulur (`KonusulanHafta`) ve gün adının tarihini modele hazır verir.
Üyelerin e-postası ve muayene notları Gemini'ye gönderilmez; hayvan ve sahip adları gönderilir.

Asistan için [Google AI Studio](https://aistudio.google.com) üzerinden ücretsiz bir API anahtarı alınır. Anahtar depoya
yazılmaz, user-secrets ile bilgisayarda saklanır:

```powershell
dotnet user-secrets set "Gemini:ApiKey" "ANAHTARINIZ" --project VetKlinik
```

Komuttan sonra uygulamayı yeniden başlatın. Anahtar yoksa uygulamanın geri kalanı normal çalışır, asistan
"yapılandırılmadı" mesajı verir. Model `appsettings.json` içindeki `Gemini:Model` ayarından değişir. Ücretsiz katmanda
gönderilen içerik Google tarafından ürün geliştirmede kullanılabilir; gerçek kişi verisi girmeyin.

## Kurulum ve Çalıştırma

Gereksinimler: .NET 10 SDK ve SQLite.

```powershell
dotnet ef database update --project VetKlinik
dotnet run --project VetKlinik --urls http://localhost:5244
```

Uygulama ilk çalıştırmada veritabanı migration'larını, rolleri ve [test hesaplarını](#test-hesapları) uygular.
MCP araçlarını denemek için `zeynep.kaya@ornek.com` hesabıyla giriş yapın (örnek hayvanları hazırdır) ve
`/Account/Profile` üzerinden MCP erişim anahtarı üretin.

## Test Hesapları

Tüm test hesaplarının parolası `sau`'dur. Hesaplar uygulama ilk açıldığında kendiliğinden oluşur
([`IdentitySeed.cs`](VetKlinik/Data/IdentitySeed.cs)); var olan hesapların parolasına dokunulmaz.
Bu sabit parolayı yerel geliştirme dışında kullanmayın.

Giriş sayfaları ayrıdır: admin hesapları **Yönetici girişi** (`/Account/AdminLogin`), veteriner ve üye hesapları
**Giriş yap** (`/Account/Login`) sayfasını kullanır. Bağlantı sayfaların altında ve giriş formunda vardır.

| Rol | E-posta | Not |
|---|---|---|
| Admin | `b241200060@sakarya.edu.tr` | Tüm yönetim sayfaları |
| Admin | `b241200004@sakarya.edu.tr` | Tüm yönetim sayfaları |
| Veteriner | `ayse.demir@ornek.com` | "Dr. Ayşe Demir" veteriner kaydına bağlıdır; yalnızca kendi randevularını görür |
| Üye (hayvan sahibi) | `zeynep.kaya@ornek.com` | Evcil hayvan ve randevu işlemleri; hayvanları Pamuk ve Karabaş |
| Üye (hayvan sahibi) | `emre.yildiz@ornek.com` | Hayvanı Boncuk |
| Üye (hayvan sahibi) | `elif.sahin@ornek.com` | Hayvanı Limon |

Kliniğin çalışma saatleri (Pazartesi–Cuma 09:00–18:00, Cumartesi 10:00–15:00, Pazar kapalı) ve Dr. Ayşe Demir'in
tanımları da hazır gelir: Pazartesi–Cuma 09:00–17:00 ve Cumartesi 10:00–15:00 müsaitlik, muayene, aşı, kısırlaştırma ve diş temizliği
hizmetleri, küçük hayvan ve cerrahi uzmanlık alanları. Bu tanımlar yalnızca tablo veya veteriner kaydı boşsa eklenir; admin sonradan değiştirdiğinde yeniden
yazılmaz.

Veritabanında hiç evcil hayvan yoksa örnek üyelere dört hayvan (Pamuk, Karabaş, Boncuk, Limon), aşı kayıtları
ve farklı durumlarda randevular da eklenir ([`OrnekVeriSeed.cs`](VetKlinik/Data/OrnekVeriSeed.cs)). Tarihler ilk açılış
gününe göre hesaplanır; yeniden güncel tarihli örnek veri için uygulamayı kapatıp `VetKlinik/vetklinik.db` dosyalarını silin ve
yeniden açın (bütün kayıtlar silinir).

Böylece ek bir tanımlama yapmadan şu sırayla denenebilir:

1. Üye hesabıyla giriş yapıp hayvanlardan biri için randevu alın. Randevu `Bekliyor` durumunda oluşur.
2. Veteriner hesabıyla giriş yapıp **Randevular** sayfasından randevuyu onaylayın ya da reddedin, tamamlanan randevuya
   muayene notu girin.
3. Admin hesabıyla tüm randevuları, hizmetleri ve raporu yönetin.

Başka bir veteriner hesabı gerekirse admin ile **Klinik → Veterinerler → Yeni veteriner** yolu kullanılır.
Yeni üyeler `/Account/Register` sayfasından kayıt olur.

MCP araçları evcil hayvan sahibi (`Uye`) hesabıyla denenmelidir.

## Fotoğraf Kaynakları

Fotoğrafların hepsi CC0 (kamu malı) lisanslıdır: [kedi-uyuyan.webp](https://images.rawpixel.com/editor_1024/czNmcy1wcml2YXRlL3Jhd3BpeGVsX2ltYWdlcy93ZWJzaXRlX2NvbnRlbnQvbHIvZnJjYXRfYWRpZGFzX3JlZF90b21jYXQtaW1hZ2Uta3liZTBmNjkuanBn.jpg), [kopek-yatakta.webp](https://images.rawpixel.com/editor_1024/czNmcy1wcml2YXRlL3Jhd3BpeGVsX2ltYWdlcy93ZWJzaXRlX2NvbnRlbnQvbHIvaXMxMzg0NC1pbWFnZS1rd3Z5ZzV5eS5qcGc.jpg), [yavru-kedi.webp](https://images.rawpixel.com/editor_1024/czNmcy1wcml2YXRlL3Jhd3BpeGVsX2ltYWdlcy93ZWJzaXRlX2NvbnRlbnQvbHIvdXB3azYxODU2Njc0LXdpa2ltZWRpYS1pbWFnZS1rb3dwaHc1bi5qcGc.jpg), [kedi-ve-kopek.webp](https://images.rawpixel.com/editor_1024/czNmcy1wcml2YXRlL3Jhd3BpeGVsX2ltYWdlcy93ZWJzaXRlX2NvbnRlbnQvbHIvdXB3azYxODYyMTkyLXdpa2ltZWRpYS1pbWFnZS1rb3djdnZyci5qcGc.jpg), [kapak.webp](https://commons.wikimedia.org/wiki/File:Animals-gfce1d0472_1280.jpg). Kapak fotoğrafı Wikimedia Commons'tan, diğerleri Openverse üzerinden rawpixel'den alınmıştır. `kesim-kopek.webp` ve `kesim-kedi.webp` kapak fotoğrafından kesildi; kapak fotoğrafının kendisi artık kullanılmadığı için projede yok.

Sayfa başlarındaki `grup-*.webp` görselleri ile `kesim-oturan.webp`, `kesim-dostlar.webp` ve `kesim-yatan.webp` de CC0 fotoğraflardan kesilip birleştirilmiştir. WordPress Photo Directory: [siyah beyaz köpek](https://wordpress.org/photos/photo/3046afa0b5/), [yavru köpek](https://wordpress.org/photos/photo/3269e8249e/), [çoban köpeği](https://wordpress.org/photos/photo/5086362711/), [dalmaçyalı](https://wordpress.org/photos/photo/1226481b4a/), [beyaz kedi](https://wordpress.org/photos/photo/7596b13099/), [siyam kedisi](https://wordpress.org/photos/photo/862666aff3/), [beyaz yavru kedi](https://wordpress.org/photos/photo/7486a16dd7/), [tekir kedi](https://wordpress.org/photos/photo/6406ae14ba/), [yatan kedi](https://wordpress.org/photos/photo/673653a011/), [border collie yavrusu](https://wordpress.org/photos/photo/46369052d2/), [üç renkli kedi](https://wordpress.org/photos/photo/49664a8238/), [siyah beyaz iri köpek](https://wordpress.org/photos/photo/4046a1f0f5/), [yukarı bakan yavru](https://wordpress.org/photos/photo/46765c45f7/), [gri beyaz kedi](https://wordpress.org/photos/photo/6996abf42b/), [esmer çoban köpeği](https://wordpress.org/photos/photo/1016af6824/), [kaniş](https://wordpress.org/photos/photo/1726ae9754/), [beyaz kahverengi köpek](https://wordpress.org/photos/photo/1476a5d095/), [pomeranian](https://wordpress.org/photos/photo/376af9411e/), [kahverengi beyaz köpek](https://wordpress.org/photos/photo/2716aed490/). Wikimedia Commons: [border collie](https://commons.wikimedia.org/wiki/File:Border_collie_sitting_on_the_grass.jpg), [kum rengi köpek](https://commons.wikimedia.org/wiki/File:Dog_resting_on_the_grass.jpg), [British Shorthair kedi](https://commons.wikimedia.org/wiki/File:British_shorthair_cat-3113513.jpg).
