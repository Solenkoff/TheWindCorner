# TheWindCorner

TheWindCorner is my ASP.NET Core MVC project for people who enjoy windsurfing, kitesurfing and wingfoiling. The idea is to bring the wind sports community in Bulgaria together in one place, where people can find second-hand equipment, post what they are looking for and keep up with events and interesting articles.

The application is a classifieds platform, not an online shop. There are no online payments or transactions between users through the website.

## Live Demo

TheWindCorner is deployed on Railway and is available at:

[Visit TheWindCorner](https://thewindcorner-production.up.railway.app/)

### Demo accounts

The following temporary accounts are provided for project evaluation on the live deployment. Sign in using the **email address and password**, not the username.

| Role | Username | Email | Password |
| --- | --- | --- | --- |
| User | `gana` | `gana@gmail.com` | `123qwe*U` |
| Moderator | `pesho` | `pesho@gmail.com` | `123qwe` |
| Administrator (Admin) | `admin` | `admin@thewindcorner.com` | `*4StrongWind*` |

The User account demonstrates regular listing management and favorites. The Moderator account also provides access to listing moderation and event and blog management. The Administrator account additionally provides access to user role management.

Please use these accounts responsibly and preserve the sample content for other evaluators. These credentials are intended for the live demo only and will be changed after the evaluation period.

## What you can do

- **For Sale:** browse equipment, filter listings by sport, create and edit your own listings, delete them or mark them as sold.
- **Wanted:** post equipment you are looking for and mark your listing as found when you no longer need it.
- **Favorites:** save equipment listings and manage your personal favorites list.
- **Contact:** contact a seller or the author of a wanted listing through a dedicated form. Sending messages is simulated in this version; no real email is sent and personal contact details are not exposed.
- **Events:** browse upcoming, ongoing, finished and cancelled events.
- **Blog:** read articles related to wind sports.
- **Home:** discover the latest available equipment and blog posts.

Listings support image uploads, previews, image ordering and selection of a main image. The equipment and wanted catalogs use pagination.

## User roles

| Role | Permissions |
| --- | --- |
| Guest | Browse public listings, events and blog posts. |
| User | Create and manage personal listings, save favorites and use contact forms. |
| Moderator | User permissions, plus moderation of listings and management of events and blog posts. |
| Admin | Moderator permissions, plus user role management. |

The administration section is implemented as a separate MVC Area. Ownership and role checks are also performed on the server.

## Technologies and structure

- C#, .NET 8, ASP.NET Core MVC and Razor views
- Entity Framework Core 8 and Microsoft SQL Server
- ASP.NET Core Identity
- Bootstrap, HTML, CSS and JavaScript
- NUnit, Moq, MockQueryable, Coverlet and ReportGenerator

The solution is divided into projects to keep the web layer, data access and business logic separate:

| Project | Purpose |
| --- | --- |
| `TheWindCorner.Web` | Controllers, views, Identity pages and administration area |
| `TheWindCorner.Web.ViewModels` | Models used by the web layer |
| `TheWindCorner.Web.Infrastructure` | Application configuration, extensions and image storage |
| `TheWindCorner.Data` | DbContext, repositories, configurations, migrations and seeding |
| `TheWindCorner.Data.Models` | Database entities, enums and mappings |
| `TheWindCorner.Data.Common` | Entity validation constants |
| `TheWindCorner.Common` | Shared application constants and validation |
| `TheWindCorner.Services.Core` | Main business logic |
| `TheWindCorner.Services.Core.Data` | Service contracts, request and response models, image validation |
| `TheWindCorner.Services.Common` | Shared service utilities |
| `TheWindCorner.Services.AutoMapping` | Mapping infrastructure |
| `TheWindCorner.Services.Tests` | Unit tests |

## Running the project locally

You will need the .NET 8 SDK and a running SQL Server instance. I used Visual Studio and SQL Server running in Docker during development, but a local SQL Server instance works as well.

Clone the repository and open a terminal in the solution root:

```powershell
git clone https://github.com/solenkoff/TheWindCorner.git
cd TheWindCorner
dotnet restore
```

Configure the database connection using User Secrets. Replace the example connection string with your own SQL Server settings:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=TheWindCorner;User Id=sa;Password=YOUR_SQL_PASSWORD;TrustServerCertificate=True" --project TheWindCorner.Web
```

Configure an administrator account before starting the application:

```powershell
dotnet user-secrets set "Administrator:UserName" "admin" --project TheWindCorner.Web
dotnet user-secrets set "Administrator:Email" "admin@example.com" --project TheWindCorner.Web
dotnet user-secrets set "Administrator:Password" "YOUR_STRONG_PASSWORD" --project TheWindCorner.Web
```

Use a real password of at least eight characters with uppercase and lowercase letters, digits and a special character, satisfying the configured Identity password rules. Do not commit database credentials or private account passwords to the repository.

### Database and demo data

Install the EF Core CLI tool if it is not already available:

```powershell
dotnet tool install --global dotnet-ef --version 8.0.24
```

Apply the existing migrations before running the application:

```powershell
dotnet ef database update --project TheWindCorner.Data --startup-project TheWindCorner.Web
```

To populate the application with sample users, listings, events and articles, enable demo seeding in the Development environment:

```powershell
dotnet user-secrets set "Seeding:EnableDemoData" "true" --project TheWindCorner.Web
dotnet user-secrets set "Seeding:DemoUserPassword" "YOUR_DEMO_PASSWORD" --project TheWindCorner.Web
```

Choose a demo password that also meets the Identity password rules. Demo accounts use `windsurfer@example.com` and `kitesurfer@example.com` as their login emails, with the password you configured above. The administrator uses the email and password configured separately.

Start the application:

```powershell
dotnet run --project TheWindCorner.Web --launch-profile https
```

Open `https://localhost:7162` (or the address shown in the terminal). If needed, trust the local HTTPS development certificate with `dotnet dev-certs https --trust`.

## Testing

The project currently has **241 passing unit tests**, covering the four main services and shared validation logic. The tests use mocked repositories and storage, so a running database is not required.

| Class | Line coverage |
| --- | ---: |
| ItemService | 99.5% |
| WantedItemService | 100% |
| EventService | 100% |
| BlogPostService | 100% |
| BasicModelValidator | 100% |
| ImageUploadValidator | 100% |

The `TheWindCorner.Services.Core` assembly has **99.8% line coverage**, exceeding the course requirement of 65% service business logic coverage. These results are from the test run on 18 December 2026. They refer to service line coverage, not coverage of the entire application or all possible execution paths.

Run the tests and generate coverage results:

```powershell
dotnet test --collect:"XPlat Code Coverage"
```

To generate an HTML report, install ReportGenerator if needed:

```powershell
dotnet tool install --global dotnet-reportgenerator-globaltool
```

Generate the report using the latest coverage XML file:

```powershell
$coverage = Get-ChildItem ./TheWindCorner.Services.Tests/TestResults -Recurse -Filter coverage.cobertura.xml | Sort-Object LastWriteTime -Descending | Select-Object -First 1
reportgenerator "-reports:$($coverage.FullName)" "-targetdir:CoverageReport/Services" "-reporttypes:Html;TextSummary" "-assemblyfilters:+TheWindCorner.Services.Core"
Start-Process ./CoverageReport/Services/index.html
```

## Current limitations and future plans

This version focuses on the main classifieds functionality. Uploaded images are currently stored locally, and contact forms simulate message delivery. I would like to add a surf spot directory, comments, real message delivery and further improvements to the image handling in the future. The application is currently hosted on Railway. Persistent storage for uploaded images and further improvements to the deployment workflow are planned.

## About the project

I developed TheWindCorner as my ASP.NET Advanced course project at SoftUni. I chose this topic because I wanted to build something around wind sports that could eventually become useful to the community, rather than just an application for the course.
