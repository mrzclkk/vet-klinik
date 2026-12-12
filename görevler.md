# Görevler

**Proje:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi (ASP.NET Core MVC, .NET 10)
**Depo:** https://github.com/mrzclkk/vet-klinik
**Son teslim:** 18 Aralık 2026 Cuma (saati SABİS'ten kontrol edin)

| Kişi | Taraf | Görevler |
|---|---|---|
| Melik Mirza Çelik (B241200060) | Klinik tarafı | M1–M10 |
| Agah Faruk Küçük (B241200004) | Hayvan sahibi tarafı | A1–A10 |

Herkes kendi konusunu baştan sona yazar: model, sayfa, API ve MCP. Böylece ikimiz de her teknolojiyi anlatabiliriz.

İçindekiler: [Takvim](#takvim) · [Ortak kararlar](#ortak-kararlar) · [Melik](#melik-klinik-tarafı) · [Agah](#agah-hayvan-sahibi-tarafı) · [Çalışma düzeni](#çalışma-düzeni) · [Kurulum](#kurulum) · [Rapor ve teslim](#rapor-ve-teslim) · [Ödev kontrol listesi](#ödev-kontrol-listesi)

## Takvim

İşler 17 Aralık'ta biter, 18'i yalnızca teslim günüdür.

| Gün | Melik | Agah |
|---|---|---|
| 8 Salı | M1 Veri modeli, migration | Kurulum, A1 Identity ve roller |
| 9 Çarşamba | M2 Hizmet CRUD | A2 Kayıt, giriş, çıkış |
| 10 Perşembe | M3 Çalışma saatleri | A3 Evcil hayvan CRUD |
| 11 Cuma | M4 Veteriner CRUD | A4 Sahiplik kontrolü |
| 12 Cumartesi | M5 Müsaitlik saatleri | A5 Aşı kaydı CRUD |
| 13 Pazar | M6 Randevu servisi, uygun saat API | A6 Aşı API |
| 14 Pazartesi | M7 Onay/red, muayene notu | A7 Randevu alma ekranı |
| 15 Salı | M8 Admin paneli, tema | A8 Randevularım |
| 16 Çarşamba | M9 Hekim API, ciro raporu | A9 MCP kurulumu ve yetki |
| 17 Perşembe | M10 MCP aracı, rapor | A10 MCP araçları, rapor |
| 18 Cuma | Son kontrol, SABİS | Son kontrol, SABİS |

**Birbirini bekleyen işler**

| Bu iş bitmeden | Şu başlayamaz |
|---|---|
| M1 (veri modeli) | A1 ve diğer her şey |
| A1 (roller) | `[Authorize]` kullanan sayfalar, M4'te hekim hesabı açma |
| M6 (randevu servisi) | A7, A10 |
| A9 (MCP kurulumu) | M10 |

Gecikeceğini anlayan aynı gün diğerine haber verir.

## Ortak kararlar

Bu isimleri iki taraf da aynen kullanır. Değiştirmek isteyen önce diğerine sorar. Tek klinik üzerinden ilerliyoruz (ödev kabul ediyor).

### Roller ve admin hesapları

- Roller: `Admin`, `Veteriner`, `Uye`
- Admin hesapları (ödevin verdiği test parolası `sau`): `b241200060@sakarya.edu.tr` ve `b241200004@sakarya.edu.tr`

### Veri modeli (taslak, M1'de netleşir)

| Sınıf | Alanlar |
|---|---|
| `ApplicationUser : IdentityUser` | `AdSoyad` |
| `Hizmet` (hazır) | `Id`, `Ad`, `SureDakika`, `Ucret` |
| `CalismaSaati` | `Id`, `Gun`, `Acilis`, `Kapanis` |
| `Veteriner` | `Id`, `AdSoyad`, `KullaniciId`, `Uzmanliklar`, `Hizmetler` |
| `UzmanlikAlani` | `Id`, `Ad` |
| `Musaitlik` | `Id`, `VeterinerId`, `Gun`, `Baslangic`, `Bitis` |
| `EvcilHayvan` | `Id`, `SahipId`, `Ad`, `Tur`, `Irk`, `DogumTarihi`, `Kilo`, `FotografYolu` (isteğe bağlı) |
| `AsiKaydi` | `Id`, `EvcilHayvanId`, `AsiAdi`, `YapildigiTarih`, `SonrakiDozTarihi` |
| `Randevu` | `Id`, `EvcilHayvanId`, `VeterinerId`, `HizmetId`, `Baslangic`, `SureDakika`, `Ucret`, `Durum`, `MuayeneNotu` |

`Randevu.SureDakika` ve `Ucret` randevu oluşurken `Hizmet`ten kopyalanır. Sonradan fiyat değişse de eski randevu değişmez.

`Durum` değerleri: `Bekliyor`, `Onaylandi`, `Reddedildi`, `Tamamlandi`, `Iptal`

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : sahibi
    ApplicationUser |o--o| Veteriner : "giris hesabi"
    EvcilHayvan ||--o{ AsiKaydi : asilari
    EvcilHayvan ||--o{ Randevu : randevulari
    Veteriner ||--o{ Randevu : bakar
    Hizmet ||--o{ Randevu : icerir
    Veteriner ||--o{ Musaitlik : musaitligi
    Veteriner }o--o{ Hizmet : verir
    Veteriner }o--o{ UzmanlikAlani : uzmanligi
```

### Randevu servisi (M6'da Melik yazar, Agah kullanır)

```csharp
public interface IRandevuService
{
    Task<List<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih);
    Task<RandevuSonuc> OlusturAsync(int evcilHayvanId, int veterinerId, int hizmetId, DateTime baslangic, string kullaniciId);
    Task<RandevuSonuc> GuncelleAsync(int randevuId, int veterinerId, DateTime baslangic, string kullaniciId);
}

public record UygunSaatDto(int VeterinerId, string VeterinerAdi, DateTime Baslangic);
public record RandevuSonuc(bool Basarili, string? Hata, int? RandevuId);
```

**Randevu kuralları** (yalnızca serviste yazılır; sayfa, API ve MCP aynı servisi çağırır):

1. Geçmiş bir zamana randevu verilmez.
2. Hekim o hizmeti veriyor olmalı.
3. Randevu (başlangıç + hizmet süresi) hekimin müsaitliği ve kliniğin çalışma saati içinde kalmalı.
4. Aynı hekimde çakışma olmamalı: `yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis`. `Reddedildi` ve `Iptal` randevular sayılmaz.
5. Evcil hayvan, randevuyu alan kullanıcıya ait olmalı.
6. Uygun değilse `Hata` alanında nedeni yazılır.

### REST API uçları

| Uç | Kim | Yetki | Durum kodları |
|---|---|---|---|
| `GET /api/veterinerler` | Melik (M9) | Herkes | 200 |
| `GET /api/veterinerler/uygun?hizmetId=&tarih=` | Melik (M6) | Giriş | 200, 400, 401, 404 |
| `GET /api/raporlar/hizmet-ozeti` | Melik (M9) | Admin | 200, 401, 403 |
| `GET /api/hayvanlar/{id}/asilar` | Agah (A6) | Hayvanın sahibi | 200, 401, 404 |
| `POST /api/randevular` | Agah (A7) | Üye | 201, 400, 401, 404 |

API entity değil **DTO** döndürür.

### MCP araçları

| Araç | Kim | Not |
|---|---|---|
| `uygun_saatler(hizmetId, tarih)` | Melik (M10) | Okuma |
| `asi_takvimi(hayvanAdi)` | Agah (A10) | Okuma, yalnızca kendi hayvanı |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | Agah (A10) | **Yazma**; `Bekliyor` oluşturur, olmazsa nedenini söyler |
| `hizmetleri_listele()` | Melik (M10) | İsteğe bağlı; asistan `hizmetId` öğrenebilsin |

### Kim hangi dosyada çalışır?

| Melik | Agah |
|---|---|
| `HizmetlerController`, `CalismaSaatleriController` | `AccountController` |
| `VeterinerlerController`, `RandevuYonetimController` | `EvcilHayvanlarController`, `AsiKayitlariController` |
| `AdminController` | `RandevularController` |
| `Controllers/Api/VeterinerlerApiController`, `RaporlarApiController` | `Controllers/Api/HayvanlarApiController`, `RandevularApiController` |
| `Services/RandevuService` | MCP kimlik doğrulama |
| `Mcp/KlinikTools` | `Mcp/HayvanSahibiTools` |

**Ortak dosyalar:** `Program.cs`, `Data/ApplicationDbContext.cs`, `Views/Shared/_Layout.cshtml`, `appsettings.json`, `README.md`. Bunlarda küçük değişiklik yapıp hemen gönderin.

## Bir görev ne zaman bitti sayılır?

1. Derleme hatasız.
2. Tarayıcıda denendi.
3. Form varsa hem tarayıcıda (istemci) hem sunucuda doğrulama çalışıyor.
4. Yetkisi olmayan biri erişemiyor.
5. Ekran görüntüsü alındı.
6. Pull Request `main`'e birleşti ve aşağıdaki kutu işaretlendi.

## Melik: Klinik tarafı

- [ ] **M1 · 8 Aralık · Veri modeli ve ilk migration** _(EF Core paketleri ve `Hizmet` hazır)_
  - Yukarıdaki tüm sınıflar `Models/` altında
  - `Microsoft.AspNetCore.Identity.EntityFrameworkCore` paketi, `Data/ApplicationDbContext : IdentityDbContext<ApplicationUser>`
  - `appsettings.json`'a `Data Source=vetklinik.db`, `Program.cs`'e `AddDbContext`
  - `.gitignore`'a `*.db`
  - İlk migration ve `database update`
  - Bitti: tablolar oluştu, `main`'de (Agah bunu bekliyor)

- [ ] **M2 · 9 Aralık · Hizmet CRUD**
  - Listele, ekle, düzenle, detay, sil; değiştirme yalnızca `Admin`
  - Doğrulama: ad zorunlu, süre 5–480 dakika, ücret 0 veya üzeri
  - Başlangıç verisi: muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım

- [ ] **M3 · 10 Aralık · Klinik çalışma saatleri**
  - Gün, açılış, kapanış (`Admin`)
  - Doğrulama: kapanış açılıştan sonra, bir güne tek kayıt

- [x] **M4 · 11 Aralık · Veteriner CRUD**
  - Ad soyad, uzmanlık alanları (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji), verebildiği hizmetler
  - Veteriner eklenince giriş hesabı açılır ve `Veteriner` rolü verilir
  - Randevusu olan hekim silinemez, uyarı gösterilir

- [ ] **M5 · 12 Aralık · Müsaitlik saatleri**
  - Hekim başına gün, başlangıç, bitiş
  - Doğrulama: klinik saatleri içinde, aynı gün aralıklar çakışmaz

- [ ] **M6 · 13 Aralık · Randevu servisi ve uygun saat API'si**
  - `IRandevuService`, `RandevuService` ve yukarıdaki 6 kural
  - `GET /api/veterinerler/uygun`
  - Bitti: çakışan, mesai dışı ve geçmiş tarihli denemeler reddediliyor

- [ ] **M7 · 14 Aralık · Onay/red ve muayene notu**
  - `Admin` tüm randevuları, `Veteriner` **yalnızca kendi** randevularını görür
  - `Bekliyor` → `Onaylandi` / `Reddedildi`; `Onaylandi` → `Tamamlandi` ve muayene notu
  - `Admin` randevu silebilir

- [ ] **M8 · 15 Aralık · Admin paneli ve tema**
  - Yönetim sayfalarına bağlantılar, bekleyen randevu sayısı
  - Bootstrap 5 tema, Türkçe menü (role göre), ana sayfa

- [ ] **M9 · 16 Aralık · Hekim API'si ve ciro raporu**
  - `GET /api/veterinerler`, `GET /api/raporlar/hizmet-ozeti` (LINQ `GroupBy`: randevu sayısı ve ciro)
  - Rapor sayfası bu API'yi **jQuery AJAX** ile çağırır
  - SQLite'ta `decimal` toplamayı erkenden deneyin

- [ ] **M10 · 17 Aralık · MCP aracı ve rapor**
  - `uygun_saatler` (`IRandevuService` kullanır), istenirse `hizmetleri_listele`
  - README: tanıtım, ER diyagramı, kendi ekran görüntüleri ve API örnekleri

## Agah: Hayvan sahibi tarafı

- [ ] **A1 · 8 Aralık · Identity, roller, admin hesabı**
  - Önce [Kurulum](#kurulum)
  - `Program.cs`'e Identity (`ApplicationUser`, `IdentityRole`, EF deposu)
  - `sau` parolası kabul edilsin diye parola kuralları gevşetilir
  - Başlangıçta 3 rol ve 2 admin hesabı oluşturulur (seed)

- [ ] **A2 · 9 Aralık · Kayıt, giriş, çıkış**
  - `AccountController` (`UserManager`, `SignInManager`), kendi view'larımız
  - Kayıt olan `Uye` rolünü alır
  - Menüde giriş/çıkış, "erişim reddedildi" sayfası

- [ ] **A3 · 10 Aralık · Evcil hayvan CRUD**
  - Bir üye birden fazla hayvan kaydedebilir
  - Ad, tür, ırk, doğum tarihi, kilo
  - Doğrulama: doğum tarihi gelecekte olamaz, kilo 0'dan büyük
  - Fotoğraf yükleme isteğe bağlı, en sona bırakın

- [ ] **A4 · 11 Aralık · Sahiplik kontrolü**
  - Her sorgu giriş yapan kullanıcıya göre süzülür
  - Başkasının hayvanına `id` ile gidilince 404
  - Bitti: iki ayrı üye hesabıyla denendi

- [ ] **A5 · 12 Aralık · Aşı kaydı CRUD**
  - Aşı adı, yapıldığı tarih, sonraki doz tarihi
  - Üye kendi hayvanı için; `Admin` ve `Veteriner` hepsi için
  - Doğrulama: sonraki doz, yapıldığı tarihten sonra

- [ ] **A6 · 13 Aralık · Aşı API'si**
  - `GET /api/hayvanlar/{id}/asilar`: geçmiş ve yaklaşan aşılar (LINQ, DTO)

- [ ] **A7 · 14 Aralık · Randevu alma**
  - Hayvan, hizmet, tarih seçilir; uygun hekim ve saatler **jQuery AJAX** ile `/api/veterinerler/uygun` adresinden gelir
  - Kayıt `IRandevuService` ile `Bekliyor` olarak oluşur; uygun değilse neden gösterilir
  - `POST /api/randevular` (başarıda 201)

- [ ] **A8 · 15 Aralık · Randevularım**
  - Listele, detay (muayene notu görünür), düzenle (yalnızca `Bekliyor`), iptal
  - Yalnızca kendi randevuları

- [ ] **A9 · 16 Aralık · MCP kurulumu ve yetkilendirme**
  - `ModelContextProtocol.AspNetCore` paketi, `/mcp` ucu
  - Kullanıcıya özel erişim anahtarı (profil sayfasından üretilir, veritabanında hash'i tutulur)
  - Anahtarsız istek reddedilir; MCP Inspector ile denenir
  - Yeni migration gerekir: önce Melik'e haber ver

- [ ] **A10 · 17 Aralık · MCP araçları ve rapor**
  - `asi_takvimi` ve `randevu_olustur` (yalnızca o kullanıcının verisi)
  - README: MCP araçları ve istemciden çağrı ekran görüntüsü, kurulum, test hesapları, kendi ekran görüntüleri

## Çalışma düzeni

### Her görevde

```bash
git switch main
git pull
git switch -c agah/1-identity
```

Dal adı: `kişi/görevNo-kısa-ad` (örnek: `melik/2-hizmet-crud`). Çalışırken küçük commit'ler atın:

```bash
git add .
git commit -m "Ne yaptığını anlatan kısa mesaj"
git push -u origin agah/1-identity
```

Sonra GitHub'da **Pull Request** açın. Diğeri aynı gün bakıp **Create a merge commit** ile birleştirir.

> **Squash and merge kullanmayın.** Commit'leri tek commit'e indirir, sayınız ve günleriniz azalır.

### Veritabanı (migration)

Aynı anda iki kişi migration üretmez. Üretecek olan haber verir, birleşince diğeri `git pull` yapar.

```bash
dotnet ef migrations add YaptiginDegisikliginAdi --project VetKlinik
dotnet ef database update --project VetKlinik
```

Başkasının migration'ını çektikten sonra yalnızca ikinci komut yeterli.

### Commit kuralları

- En az **10 farklı günde** commit, toplam en az **20**, aranızda orantılı.
- İkiniz de **her gün** en az 1 commit atın.
- 7 Aralık itibarıyla commit'lerin tamamı Melik'in. Agah her görevi en az 2 küçük commit'e bölsün.
- Herkes kendi GitHub hesabından, çalıştığı gün commit atar.
- Parola ve API anahtarı depoya konmaz (ödevin verdiği admin test hesabı hariç).

## Kurulum

1. Daveti kabul et: https://github.com/mrzclkk/vet-klinik/invitations
2. .NET 10 SDK: **10.0.404 veya daha yeni bir 10.0 sürümü** (`global.json` daha eskisini kabul etmez).
3. Projeyi indir:
   ```bash
   git clone https://github.com/mrzclkk/vet-klinik.git
   cd vet-klinik
   ```
4. Git ayarı (GitHub hesabına kayıtlı e-postayla, yoksa commit'ler hesabında görünmez):
   ```bash
   git config user.name "Adın Soyadın"
   git config user.email "github-hesabindaki-epostan"
   ```
5. Araçlar ve çalıştırma:
   ```bash
   dotnet tool restore
   dotnet run --project VetKlinik
   ```
   Uygulama http://localhost:5244 adresinde açılır. M1 birleştikten sonra çalıştırmadan önce `dotnet ef database update --project VetKlinik`.

## Rapor ve teslim

Rapor, depodaki `README.md` dosyasıdır; ayrı rapor dosyası istenmiyor.

| README bölümü | Kim |
|---|---|
| Başlık, numara, ad soyad, grup, GitHub bağlantısı | Hazır |
| Projenin tanıtımı, ER diyagramı | Melik |
| Ekran görüntüleri | Herkes kendi sayfaları |
| REST API uçları ve örnek istek/cevap | Herkes kendi uçları |
| MCP araçları ve istemci ekran görüntüsü | Agah (Melik kendi aracını ekler) |
| Kurulum ve test hesapları | Agah |

**SABİS:** İkiniz de yalnızca bir `.txt` dosyası yüklersiniz, üç satır:

```text
B241200060
Melik Mirza Çelik
https://github.com/mrzclkk/vet-klinik
```

```text
B241200004
Agah Faruk Küçük
https://github.com/mrzclkk/vet-klinik
```

- Yükledikten sonra dosyayı ve bağlantıyı tekrar kontrol edin.
- Son teslimden sonra depoda **hiçbir değişiklik** yapılmaz.
- Son hafta ikiniz de yüz yüze sunum yaparsınız. **Açıklanamayan kod puan almaz**; birbirinizin Pull Request'lerini okuyun.

## Ödev kontrol listesi

| Ödevin istediği | Görev |
|---|---|
| Çalışma saatleri; hizmetlerin süre ve ücreti | M2, M3 |
| Veterinerler, uzmanlık alanları, verebildiği hizmetler | M4 |
| Müsaitlik; yalnızca bu saatlere randevu | M5, M6 |
| Üyelik; birden fazla evcil hayvan | A2, A3 |
| Tür, ırk, doğum tarihi, kilo (fotoğraf isteğe bağlı) | A3 |
| Aşı kayıtları | A5 |
| Muayene notu | M7 (yazar), A8 (görür) |
| Randevu alma; hizmet süresi dahil çakışma uyarısı | M6, A7 |
| Randevu ayrıntılarının saklanması | M1, A7 |
| `Bekliyor` durumu ve onay/red | M7 |
| CRUD: Hizmet, Veteriner, Evcil Hayvan, Aşı Kaydı, Randevu | M2, M4, A3, A5, A7 + A8 + M7 |
| İstemci ve sunucu doğrulaması | Form içeren her görev |
| Admin paneli | M8 |
| Kayıt sayfası | A2 |
| En az 3 rol; admin hesabı | A1 |
| Üye başkasının verisini göremez | A4, A8, M7 |
| REST API, LINQ filtreleme, DTO, doğru durum kodları | M6, M9, A6, A7 |
| Uygulamada API üzerinden veritabanı iletişimi | A7, M9 |
| MCP: en az 3 araç, biri veri yazan | M10, A10 |
| MCP aynı servis katmanını kullanır, yetkiyle korunur | A9, A10, M10 |
| Bootstrap 5, HTML, CSS, JavaScript, jQuery | M8, A7, M9 |
