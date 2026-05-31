# AutoLens AI — .NET 10 / ASP.NET Core / Razor Pages / SQL Server

A full-stack AI-powered vehicle inspection platform built with:

- **ASP.NET Core 10** — Web framework
- **Razor Pages** — Server-side UI with Bootstrap 5 dark theme
- **Entity Framework Core 9** — ORM with SQL Server
- **Claude Vision AI** — Image analysis (claude-sonnet-4)
- **MetadataExtractor** — EXIF forensics
- **REST API** — For external integrations

---

## Project Structure

```
AutoLensAI/
├── AutoLensAI.sln
├── AutoLensAI.Core/                  ← Domain (entities, interfaces, DTOs)
│   ├── Entities/Entities.cs
│   └── Interfaces/Interfaces.cs
├── AutoLensAI.Infrastructure/        ← Data access + services
│   ├── Data/AutoLensDbContext.cs
│   ├── Repositories/Repositories.cs
│   └── Services/
│       ├── ExifService.cs            ← EXIF reading via MetadataExtractor
│       ├── VisionService.cs          ← Claude Vision API calls
│       ├── StorageService.cs         ← File storage to wwwroot/uploads
│       └── InspectionService.cs      ← Orchestrates full inspection flow
└── AutoLensAI.Web/                   ← ASP.NET Core app
    ├── Program.cs                    ← DI, middleware, EF migration
    ├── appsettings.json              ← Connection string + API key
    ├── Controllers/
    │   └── InspectionApiController.cs ← REST API endpoints
    ├── Pages/
    │   ├── Index.cshtml              ← Landing page
    │   ├── App/Index.cshtml          ← 5-slot inspection web app
    │   ├── Admin/Index.cshtml        ← Admin dashboard
    │   └── Shared/_Layout.cshtml     ← Bootstrap 5 dark nav layout
    └── wwwroot/
        ├── css/autolens.css          ← Dark theme CSS
        └── js/app.js                 ← EXIF reader + AJAX + result rendering
```

---

## Quick Start

### 1. Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server (LocalDB is fine for dev — ships with Visual Studio)
- Claude API key from [console.anthropic.com](https://console.anthropic.com)

### 2. Configure

Edit `AutoLensAI.Web/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=AutoLensAI;Trusted_Connection=True"
  },
  "Anthropic": {
    "ApiKey": "sk-ant-api03-YOUR-KEY-HERE"
  }
}
```

### 3. Run

```bash
cd AutoLensAI/AutoLensAI.Web
dotnet run
```

The app auto-migrates on first run. Open https://localhost:5001.

### 4. Create EF Migrations (if you change entities)

```bash
dotnet ef migrations add InitialCreate --project AutoLensAI.Infrastructure --startup-project AutoLensAI.Web
dotnet ef database update              --project AutoLensAI.Infrastructure --startup-project AutoLensAI.Web
```

---

## Pages

| URL | Description |
|---|---|
| `/` | Marketing landing page |
| `/App` | 5-slot vehicle inspection web app |
| `/Admin` | Admin dashboard with sessions table and stats |

## REST API

| Method | URL | Description |
|---|---|---|
| POST | `/api/v1/inspections` | Create a new session |
| POST | `/api/v1/inspections/{code}/images` | Upload a base64 image |
| POST | `/api/v1/inspections/{code}/analyze` | Trigger AI analysis |
| GET  | `/api/v1/inspections/{code}` | Get session results |

**Auth:** `Authorization: Bearer al_live_demo_key_12345` (seeded in DB)

---

## How the Inspection Flow Works

1. Browser calls `/App?handler=CreateSession` → creates `InspectionSession` in SQL Server, returns `sessionCode`
2. For each uploaded file → `/App?handler=UploadImage`
   - Saves file to `wwwroot/uploads/{sessionCode}/`
   - Reads EXIF with `MetadataExtractor` (server-side)
   - Creates `InspectedImage` row in DB
3. Browser calls `/App?handler=Analyze`
   - `InspectionService.AnalyzeAllAsync()` runs all pending images in parallel
   - Each calls `VisionService.AnalyzeAsync()` → sends image to Claude Vision API
   - Results saved back to `InspectedImage` rows
   - Session status recalculated (Passed / Partial / Failed)
4. JSON response rendered in browser by `app.js`

---

## Publish to Production

```bash
dotnet publish AutoLensAI.Web -c Release -r linux-x64 --self-contained false -o ./publish
```

For IIS or Azure App Service, point to the `publish/` folder.
