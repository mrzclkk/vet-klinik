# Görevler

**Proje:** Veteriner Kliniği Randevu ve Hasta Takip Sistemi
**Ekip:** Melik (Klinik tarafı) · Agah (Hayvan sahibi tarafı)

Herkes kendi konusunu baştan sona yazar: model, sayfa, API ve MCP. Böylece ikimiz de her teknolojiyi anlatabiliriz.

## Takvim: son teslim 18 Aralık Cuma

Herkes her gün en az 1 commit atar. İşler 17 Aralık'ta biter, 18'i yalnızca teslim günüdür. Numaralar aşağıdaki görev listelerine aittir.

| Gün | Melik | Agah |
|---|---|---|
| 8 Salı | 1. DbContext, entity'ler, migration | Daveti kabul et, kurulum, sonra 1. Identity |
| 9 Çarşamba | 2. Hizmet CRUD | 2. Kayıt, giriş, çıkış |
| 10 Perşembe | 3. Çalışma saatleri | 3. Evcil hayvan CRUD |
| 11 Cuma | 4. Veteriner CRUD | 4. Sahiplik kontrolü |
| 12 Cumartesi | 5. Müsaitlik saatleri | 5. Aşı kaydı CRUD |
| 13 Pazar | 6. Randevu çakışma hesabı | 8. API: aşılar |
| 14 Pazartesi | 7. Onay/red, muayene notu | 6. Randevu alma ekranı |
| 15 Salı | 8. Admin paneli | 7. Randevularım |
| 16 Çarşamba | 9. API: hekimler, ciro | 9. MCP kurulumu ve yetki |
| 17 Perşembe | 10. `uygun_saatler` + README | 10. MCP araçları + README |
| 18 Cuma | Son kontrol, SABİS | Son kontrol, SABİS |

- **Commit:** Toplam en az 20, aranızda orantılı. 7 Aralık itibarıyla Melik 9, Agah 0. Agah her görevi en az 2 küçük commit'e bölsün.
- **Zaman dar:** İsteğe bağlı maddeler (fotoğraf yükleme) en sona kalır.
- **README raporu:** Bir iş bitince ekran görüntüsünü hemen al.
- **Teslim:** İkiniz de SABİS'e kendi `.txt` dosyanızı yükleyin (1. satır öğrenci no, 2. satır ad soyad, 3. satır depo adresi). Son teslimden sonra depoda değişiklik yapılmaz.

## Klinik tarafı: Melik

- [ ] 1. DbContext, tüm entity'ler, ilk migration _(başladı: EF Core paketleri ve `Hizmet` sınıfı hazır)_
- [ ] 2. Hizmet CRUD
- [ ] 3. Klinik çalışma saatleri
- [ ] 4. Veteriner CRUD, uzmanlık alanları ve verebildiği hizmetler
- [ ] 5. Veteriner müsaitlik saatleri
- [ ] 6. Randevu çakışma hesabı (hizmet süresi dahil)
- [ ] 7. Randevu onay/red ve muayene notu (Admin / Veteriner)
- [ ] 8. Admin paneli
- [ ] 9. REST API: hekim listesi, uygun hekimler, hizmete göre randevu sayısı ve ciro
- [ ] 10. MCP aracı: `uygun_saatler`

## Hayvan sahibi tarafı: Agah

- [ ] 1. Identity, 3 rol (Admin, Veteriner, Üye), admin hesabı
- [ ] 2. Kayıt, giriş, çıkış sayfaları
- [ ] 3. Evcil hayvan CRUD (fotoğraf isteğe bağlı)
- [ ] 4. Sahiplik kontrolü: üye, adresteki id'yi değiştirerek başkasının verisini görememeli
- [ ] 5. Aşı kaydı CRUD
- [ ] 6. Randevu alma ekranı
- [ ] 7. Randevularım: listele, güncelle, iptal et
- [ ] 8. REST API: aşı geçmişi ve yaklaşan aşılar
- [ ] 9. MCP kurulumu ve yetkilendirme
- [ ] 10. MCP araçları: `asi_takvimi`, `randevu_olustur`

## Ortak işler

- Tema ve arayüz (Bootstrap 5)
- README raporu: ER diyagramı, ekran görüntüleri, API örnekleri, MCP ekran görüntüsü (herkes kendi bölümünü yazar)
- Herkes kendi formlarında hem istemci hem sunucu doğrulaması yapar
- Tek klinik üzerinden ilerliyoruz (ödev kabul ediyor)

## Sıra ve bağımlılıklar

- Önce klinik tarafının 1. görevi biter, sonra hayvan sahibi tarafının 1. görevi başlar (Identity, DbContext'in üstüne kurulur).
- Randevu ekranı ve `randevu_olustur` çakışma servisini kullanır. Servisin metot adlarını ve parametrelerini baştan birlikte belirleriz.
- İş kuralları servis katmanında tek yerde yazılır; sayfalar, API ve MCP aynı servisi çağırır.

## Çalışma kuralları

1. Her görev ayrı dalda yapılır; başlamadan önce `git pull`.
2. Biten iş Pull Request ile `main`'e girer; diğer kişi okuyup onaylar.
3. Aynı anda iki kişi migration üretmez. Üretecek olan haber verir.
4. Herkes kendi GitHub hesabından commit atar (yaklaşık 10'ar, en az 10 farklı güne yayılmış).
5. Parola ve API anahtarı depoya konmaz.

## Agah için kurulum

1. Daveti kabul et: https://github.com/mrzclkk/vet-klinik/invitations
2. .NET 10 SDK kur: **10.0.404 veya daha yeni bir 10.0 sürümü** (`global.json` daha eskisini kabul etmez).
3. Projeyi indir:
   ```bash
   git clone https://github.com/mrzclkk/vet-klinik.git
   cd vet-klinik
   ```
4. Commit'lerin senin hesabında görünsün diye Git ayarını yap (GitHub hesabına kayıtlı e-postayla):
   ```bash
   git config user.name "Adın Soyadın"
   git config user.email "github-hesabindaki-epostan"
   ```
5. Araçları yükle ve çalıştır:
   ```bash
   dotnet tool restore
   dotnet run --project VetKlinik
   ```
   Uygulama http://localhost:5244 adresinde açılır.
