# AspNetCoreIdentityApp

[![CI](https://github.com/Anilduz/AspNetCoreIdentityApp.Web/actions/workflows/ci.yml/badge.svg)](https://github.com/Anilduz/AspNetCoreIdentityApp.Web/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![ASP.NET Core Identity](https://img.shields.io/badge/ASP.NET%20Core-Identity-5C2D91)
![SQL Server](https://img.shields.io/badge/SQL%20Server-CC2927?logo=microsoftsqlserver&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-compose-2496ED?logo=docker&logoColor=white)

A membership system built on **ASP.NET Core Identity** with MVC: sign-up, sign-in with lockout, password reset by e-mail,
profile management, a role-protected admin area, and claim/policy-based authorization. It runs with one
`docker compose up` and has an integration test suite that drives the real app in memory.

🇹🇷 [Türkçe açıklama](#türkçe)

## Features

- **Authentication**: cookie auth with sliding expiration, lockout after 3 failed attempts, optional Facebook login
  (enabled only when an App ID and secret are configured), open-redirect safe `returnUrl` handling
- **Custom validation**: custom `IUserValidator` and `IPasswordValidator`, Turkish error messages via a custom `IdentityErrorDescriber`
- **Password reset**: Identity token sent by e-mail. The same answer is returned whether or not the address exists, so the form cannot be used to discover accounts
- **Pluggable e-mail**: `IEmailService` with an SMTP sender and a **pickup-directory sender** that writes messages to
  `mail-pickup/*.html` (default in Development, so the reset flow works without SMTP credentials)
- **Roles**: admin area (`admin`) and role management (`admin`, `role-action`). Only admins can assign roles
- **Claims and policies**:
  | Policy | Rule | Claim source |
  |---|---|---|
  | `AnkaraPolicy` | `city` claim equals `ankara` | profile city, added by a custom `UserClaimsPrincipalFactory` |
  | `ExchangePolicy` | `ExchangeExpireDate` is in the future | user claim added at sign-up (10 day trial) |
  | `ViolencePolicy` | user is 18 or older | profile birth date |
- **Profile**: edit profile, upload a picture (jpg/png only), change password (security stamp refresh)
- **Security**: global antiforgery validation on every POST, no credentials prefilled in forms, secrets only in user-secrets or environment variables
- **KVKK**: the sign-up form links to a privacy notice (*aydınlatma metni*). The notice is information, so there is no forced "I accept" box. Marketing messages (İYS) have their own optional checkbox. It is never pre-checked, and the consent time is stored. The notice page is a clearly marked **template**: fill it in and have it reviewed by legal counsel before real use
- **Operations**: `/health` endpoint (EF Core database check), automatic migrations and seeding in Development, Dockerfile and docker compose

## Architecture

```mermaid
flowchart LR
    Browser -->|HTTP| Web

    subgraph Web["AspNetCoreIdentityApp.Web (MVC)"]
        Controllers["Controllers<br/>Home · Member · Admin area"]
        Auth["Authorization<br/>policies + requirement handlers"]
        Claims["AppUserClaimsPrincipalFactory"]
        Init["DatabaseInitializer<br/>(Development: migrate + seed)"]
        Health["/health"]
    end

    subgraph Service["AspNetCoreIdentityApp.Service"]
        Member["MemberService"]
        Email["IEmailService<br/>SMTP · PickupDirectory"]
    end

    subgraph Repository["AspNetCoreIdentityApp.Repository"]
        Db["AppDbContext<br/>IdentityDbContext + migrations"]
    end

    Core["AspNetCoreIdentityApp.Core<br/>view models · options"]

    Controllers --> Member
    Controllers --> Email
    Controllers --> Auth
    Member --> Db
    Claims --> Db
    Init --> Db
    Health --> Db
    Db --> SQL[(SQL Server)]
    Web -.-> Core
    Service -.-> Core
```

```
src/
├── AspNetCoreIdentityApp.Core         view models, option classes
├── AspNetCoreIdentityApp.Repository   AppDbContext (IdentityDbContext), AppUser/AppRole, migrations
├── AspNetCoreIdentityApp.Service      MemberService, SMTP and pickup-directory e-mail senders
└── AspNetCoreIdentityApp.Web          MVC app, Admin area, policies, validators, tag helpers
tests/
└── AspNetCoreIdentityApp.Tests        xUnit integration + unit tests
```

## Run with Docker (no setup)

Requirements: Docker.

```bash
docker compose up --build
```

Open http://localhost:8080. The compose file starts SQL Server 2022 and the app in the `Development` environment, which:

- applies EF Core migrations on startup,
- creates the `admin` and `role-action` roles,
- creates a **development-only** admin user,
- writes e-mails (for example password reset links) to `/app/mail-pickup` inside the container instead of sending them.

| Dev-only admin | |
|---|---|
| E-mail | `admin@identityapp.local` |
| Password | `DevOnly-ChangeMe-42` |

These credentials exist only for local development. The password comes from configuration
(`Seed:AdminPassword`, set by `DEV_ADMIN_PASSWORD` in compose) and the seeder never runs outside Development.
To use different local passwords, copy `.env.example` to `.env` and edit it (`.env` is git-ignored).

Read a password reset e-mail:

```bash
docker compose exec web sh -c 'cat mail-pickup/*.html'
```

Stop and remove everything, including the database volume: `docker compose down -v`.

## Run with the .NET SDK

Requirements: .NET 10 SDK and a SQL Server instance. LocalDB works on Windows, or start only the database with
`docker compose up -d sqlserver`.

```bash
# Point the app at your database (the compose SQL Server is shown here)
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "ConnectionStrings:SqlCon" \
  "Server=localhost,1433;Database=IdentityDb;User Id=sa;Password=Local_Dev_Only_Sa1;TrustServerCertificate=True"

dotnet run --project src/AspNetCoreIdentityApp.Web
```

In Development the database is migrated and seeded automatically. Otherwise run the migrations yourself:

```bash
dotnet tool install --global dotnet-ef
dotnet ef database update --project src/AspNetCoreIdentityApp.Repository --startup-project src/AspNetCoreIdentityApp.Web
```

## Configuration

| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:SqlCon` | SQL Server connection string | LocalDB |
| `Database:MigrateOnStartup` / `Database:SeedOnStartup` | Development-only startup tasks | `true` in Development |
| `Seed:AdminEmail` / `Seed:AdminUserName` / `Seed:AdminPassword` | Dev admin user (skipped when the password is empty) | see `appsettings.Development.json` |
| `EmailSettings:DeliveryMethod` | `PickupDirectory` or `Smtp` | `PickupDirectory` in Development, `Smtp` otherwise |
| `EmailSettings:PickupDirectory` | Folder for development e-mails | `mail-pickup` |
| `EmailSettings:Host` / `Port` / `EnableSsl` / `Email` / `Password` | SMTP server | placeholders |
| `Authentication:Facebook:AppId` / `AppSecret` | Facebook login (button is hidden when empty) | empty |

Real secrets never go into `appsettings*.json`. Use user-secrets locally and environment variables
(`EmailSettings__Password`, ...) in deployments:

```bash
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "EmailSettings:DeliveryMethod" "Smtp"
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "EmailSettings:Host" "smtp.example.com"
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "EmailSettings:Email" "you@example.com"
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "EmailSettings:Password" "<app password>"
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "Authentication:Facebook:AppId" "<app id>"
dotnet user-secrets --project src/AspNetCoreIdentityApp.Web set "Authentication:Facebook:AppSecret" "<app secret>"
```

## Tests

```bash
dotnet test
```

The suite (50 test cases) hosts the real app with `WebApplicationFactory<Program>`:

- **SQLite in memory** replaces SQL Server for the fast integration tests, and a fake `IEmailService` captures reset links
- forms are submitted like a browser would: the antiforgery token is read from the rendered page first
- covered areas: registration (validation, duplicate e-mail, KVKK notice link, unchecked optional marketing consent),
  sign-in, lockout, open-redirect protection, logout, the full password reset flow and tampered tokens,
  role/claim/policy authorization, antiforgery rejection, the health check and development seeding
- `SqlServerTests` start **SQL Server in Docker with Testcontainers**. They check that the migrations apply and match the model,
  and that the Development startup path (migrate, seed, sign in as the dev admin) works end to end. These tests need Docker.
  Without it, run the rest with `dotnet test --filter "Category!=Docker"`

CI runs the whole suite on every push, then builds the Docker image and smoke-tests `docker compose up` through `/health`.

## Türkçe

**AspNetCoreIdentityApp**, **ASP.NET Core Identity** ve MVC üzerine kurulmuş bir üyelik sistemidir: kayıt, hesap kilitleme destekli giriş, e-postayla şifre sıfırlama, profil yönetimi, role göre korunan bir admin alanı ve claim/policy tabanlı yetkilendirme. Tek bir `docker compose up` ile çalışır ve gerçek uygulamayı bellekte ayağa kaldıran bir entegrasyon test paketi vardır.

### Öne çıkanlar

- **Kimlik doğrulama**: Sliding expiration'lı cookie auth, 3 hatalı denemede kilitleme, isteğe bağlı Facebook girişi (App ID ve secret tanımlıysa açılır), open redirect'e karşı güvenli `returnUrl` kontrolü.
- **Özel doğrulama**: Özel `IUserValidator` / `IPasswordValidator` ve `IdentityErrorDescriber` ile Türkçe hata mesajları.
- **Şifre sıfırlama**: Adres kayıtlı olsun ya da olmasın aynı yanıt döner; form, hangi e-postaların kayıtlı olduğunu öğrenmek için kullanılamaz.
- **Takılabilir e-posta servisi**: SMTP gönderici ya da mesajları `mail-pickup/*.html` dosyalarına yazan pickup-directory gönderici (Development'ta varsayılan; SMTP bilgisi olmadan sıfırlama akışı denenebilir).
- **Roller ve policy'ler**: `admin` ve `role-action` rolleri; şehir claim'ine (`AnkaraPolicy`), deneme süresine (`ExchangePolicy`) ve yaşa (`ViolencePolicy`) dayalı örnek policy'ler.
- **Profil**: Profil düzenleme, resim yükleme (sadece jpg/png), şifre değiştirme.
- **Güvenlik**: Her POST'ta global antiforgery doğrulaması, formlarda önceden doldurulmuş kimlik bilgisi yok, gizli bilgiler yalnızca user-secrets veya ortam değişkenlerinde.
- **KVKK**: Kayıt formunda aydınlatma metni bağlantısı var. Aydınlatma bir bilgilendirme olduğu için zorunlu "kabul ediyorum" kutusu konmadı. Ticari ileti (İYS) onayı için ayrı, isteğe bağlı ve hiçbir zaman önceden işaretlenmemiş bir onay kutusu var; onay zamanı kaydediliyor. Aydınlatma metni sayfası açıkça **şablon** olarak işaretlidir: gerçek kullanımdan önce doldurulmalı ve bir hukuk danışmanına kontrol ettirilmelidir.
- **Operasyon**: `/health` endpoint'i, Development'ta otomatik migration ve seed, Dockerfile ve docker compose.

### Docker ile çalıştırma

```bash
docker compose up --build
```

http://localhost:8080 adresini açın. Compose, SQL Server 2022'yi ve uygulamayı `Development` ortamında başlatır: migration'lar uygulanır, roller ve **yalnızca geliştirme için** bir admin kullanıcısı oluşturulur, e-postalar gönderilmek yerine container içinde `/app/mail-pickup` klasörüne yazılır.

**Önemli:** Yukarıdaki tabloda yer alan admin bilgileri sadece yerel geliştirme içindir. Şifre yapılandırmadan (`Seed:AdminPassword`) gelir ve seed işlemi Development dışında hiç çalışmaz. Farklı yerel şifreler için `.env.example` dosyasını `.env` olarak kopyalayıp düzenleyin (`.env` git'e girmez). Her şeyi veritabanıyla birlikte silmek için: `docker compose down -v`.

### .NET SDK ile çalıştırma

.NET 10 SDK ve bir SQL Server gerekir (Windows'ta LocalDB olur ya da sadece veritabanını `docker compose up -d sqlserver` ile başlatabilirsiniz). Bağlantı cümlesini `dotnet user-secrets` ile `ConnectionStrings:SqlCon` anahtarına yazıp `dotnet run --project src/AspNetCoreIdentityApp.Web` ile çalıştırın. Development dışında migration'ları `dotnet ef database update` ile kendiniz uygulamanız gerekir.

Gerçek SMTP şifresi, Facebook secret gibi bilgiler asla `appsettings*.json` dosyalarına yazılmaz; yerelde user-secrets, sunucuda ortam değişkenleri (`EmailSettings__Password` gibi) kullanılır.

### Testler

```bash
dotnet test
```

50 test senaryosu gerçek uygulamayı `WebApplicationFactory<Program>` ile ayağa kaldırır. Hızlı testlerde SQL Server yerine bellek içi SQLite kullanılır; formlar tarayıcının yaptığı gibi antiforgery token'ı okunarak gönderilir. `SqlServerTests` Testcontainers ile Docker'da gerçek SQL Server başlatır; Docker yoksa geri kalanını `dotnet test --filter "Category!=Docker"` ile çalıştırabilirsiniz.

## License

[MIT](LICENSE)
