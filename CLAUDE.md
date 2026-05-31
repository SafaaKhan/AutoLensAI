# AutoLensAI

AI-powered vehicle inspection SaaS. Accepts 5 vehicle images (front, rear, left, right, chassis), verifies liveness via EXIF + Claude Vision, extracts VIN/plate via OCR, and detects damage.

## Architecture

Clean 3-layer architecture. Dependency direction: Web → Infrastructure → Core.

| Project | Role |
|---|---|
| `AutoLensAI.Core` | Entities, interfaces, DTOs — no dependencies |
| `AutoLensAI.Infrastructure` | EF Core, repositories, all services (EXIF, Vision, Storage, Inspection) |
| `AutoLensAI.Web` | Razor Pages UI, REST API controllers, DI wiring, middleware |

## Tech Stack

- **.NET 10** / **ASP.NET Core 10** / **Razor Pages**
- **EF Core 9** + **SQL Server LocalDB**
- **Claude Vision API** (Anthropic) — `VisionService.cs`
- **MetadataExtractor 2.8.1** — EXIF reading
- **Bootstrap 5** dark theme

## Run the App

```bash
cd AutoLensAI.Web
dotnet run
```

Listens on `http://localhost:5000`. The app auto-migrates on startup (`Program.cs` calls `dbContext.Database.Migrate()`).

## Configuration

`AutoLensAI.Web/appsettings.json`:

- `ConnectionStrings.DefaultConnection` — SQL Server LocalDB connection string
- `Anthropic.ApiKey` — Claude API key for vision analysis
- `App.MaxImageSizeMb` — max upload size (default: 20)
- `App.AllowedMimeTypes` — accepted image types

## EF Core Migrations

```bash
# Add a migration
dotnet ef migrations add <Name> --project AutoLensAI.Infrastructure --startup-project AutoLensAI.Web

# Apply to database
dotnet ef database update --project AutoLensAI.Infrastructure --startup-project AutoLensAI.Web
```

- DbContext: `AutoLensDbContext` in `AutoLensAI.Infrastructure/Data/`
- Migrations folder: `AutoLensAI.Infrastructure/Migrations/`
- Seed data: one demo API key (`al_live_demo_key_12345`, client: "Demo Client")

## Key Files

| File | Purpose |
|---|---|
| `AutoLensAI.Core/Entities/Entities.cs` | `InspectionSession`, `InspectedImage`, `ApiKey` + all enums |
| `AutoLensAI.Core/Interfaces/Interfaces.cs` | All service/repository interfaces + DTOs |
| `AutoLensAI.Infrastructure/Data/AutoLensDbContext.cs` | DbContext, model config, indexes |
| `AutoLensAI.Infrastructure/Repositories/Repositories.cs` | Session, Image, ApiKey repositories |
| `AutoLensAI.Infrastructure/Services/VisionService.cs` | Claude Vision API call, JSON parsing, `JsonEx` helpers |
| `AutoLensAI.Infrastructure/Services/InspectionService.cs` | Orchestrates upload, parallel analysis, session status |
| `AutoLensAI.Infrastructure/Services/ExifService.cs` | EXIF extraction (camera, GPS, timestamp) |
| `AutoLensAI.Web/Program.cs` | DI registration, middleware, auto-migration |
| `AutoLensAI.Web/Controllers/InspectionApiController.cs` | REST API v1 (create session, upload, analyze, get results) |
| `AutoLensAI.Web/Pages/App/Index.cshtml` | 5-slot inspection UI with JS upload + EXIF display |
| `AutoLensAI.Web/Pages/Admin/Index.cshtml` | Admin dashboard — sessions table, stats |

## Core Flow

1. **Create session** — `POST /api/v1/inspections` → generates `SES-XXXXXXXX` code
2. **Upload images** — `POST /api/v1/inspections/{code}/images` → saves to `wwwroot/uploads/{code}/`, reads EXIF
3. **Analyze** — `POST /api/v1/inspections/{code}/analyze` → parallel Claude Vision calls per image
4. **Results** — `GET /api/v1/inspections/{code}` → full session + per-image verdicts

## Image Slots

`ImageSlot` enum: `Front`, `Rear`, `Left`, `Right`, `Chassis`. All 5 required for a complete inspection.

## VisionService Notes

Uses `$$"""..."""` raw string literals (double-`$` prefix) so JSON braces `{` `}` are literal and variable interpolations use `{{variable}}` syntax. The `JsonEx` static class at the bottom of the file provides `JsonElement` extension helpers (`GetBoolOrDefault`, `GetStringOrNull`, `GetIntOrNull`, etc.) for both nullable and non-nullable `JsonElement`.

## Infrastructure .csproj

Requires `<FrameworkReference Include="Microsoft.AspNetCore.App" />` because `StorageService` uses `IWebHostEnvironment` — an ASP.NET Core type not available in a plain `Microsoft.NET.Sdk` class library by default.
