# Veteriner Kliniği Randevu ve Hasta Takip Sistemi (VetClinic)

| | |
|---|---|
| **Öğrenci No** | B231200574 |
| **Ad Soyad** | Natnael Nigussu Tilahun |
| **Ders Grubu** | A |
| **GitHub** | https://github.com/Nannati/VetClinic |

Sakarya Üniversitesi · Web Programlama Dersi Proje Ödevi · 2026-2027 Güz

---

## Proje Hakkında

VetClinic, ASP.NET Core MVC ile geliştirilen bir veteriner kliniği randevu ve hasta takip sistemidir.

- **Klinik ve hizmetler:** Çalışma saatleri; muayene, aşı, kısırlaştırma, diş temizliği, tıraş ve bakım gibi hizmetler, süre ve ücretleriyle birlikte.
- **Veteriner hekimler:** Uzmanlık alanları, verebildikleri hizmetler ve müsaitlik saatleri.
- **Hayvan sahipleri ve evcil hayvanlar:** Üyelik, birden fazla evcil hayvan kaydı (tür, ırk, doğum tarihi, kilo), aşı kayıtları ve muayene notları.
- **Randevu sistemi:** Hekim müsaitliği, hizmet süresi ve çakışma kontrolü; "Bekliyor" durumunda oluşan ve Admin ya da veteriner tarafından onaylanan veya reddedilen randevular.
- **REST API:** LINQ ile filtreleme yapan ve DTO döndüren uç noktalar.
- **MCP sunucusu:** Bir yapay zekâ asistanının (Claude Desktop, VS Code vb.) çağırabileceği araçlar.

## Roller

- **Admin:** Tüm sistem yönetimi
- **Veteriner:** Kendi randevularını onaylar veya reddeder, muayene notu girer
- **Üye (hayvan sahibi):** Evcil hayvanlarını yönetir, randevu alır

## Kurulum ve Çalıştırma

1. Visual Studio 2026 ile `VetClinic.slnx` dosyasını açın ve **F5** ile çalıştırın.
2. Uygulama ilk açılışta veritabanını (`VetClinicDb`, SQL Server LocalDB) migration ile otomatik oluşturur ve örnek verileri ekler.

## Test Hesapları

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b231200574@sakarya.edu.tr | sau |
| Veteriner | ayse.yilmaz@vetclinic.com | vet123 |
| Veteriner | mehmet.kaya@vetclinic.com | vet123 |
| Üye | uye@vetclinic.com | uye123 |

Örnek üyenin "Pamuk" adında bir kedisi ve iki aşı kaydı vardır.

## Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS), C#
- SQL Server
- Entity Framework Core (Code First, Migration), LINQ
- ASP.NET Core Identity
- ModelContextProtocol.AspNetCore (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Veritabanı Modeli (ER Diyagramı)

_Geliştirme sürecinde eklenecektir._

## Ekran Görüntüleri

_Geliştirme sürecinde eklenecektir._

## REST API Uç Noktaları

_Geliştirme sürecinde eklenecektir._

## MCP Araçları

_Geliştirme sürecinde eklenecektir._
