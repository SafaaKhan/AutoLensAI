using AutoLensAI.Core.Interfaces;
using AutoLensAI.Infrastructure.Data;
using AutoLensAI.Infrastructure.Repositories;
using AutoLensAI.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Services ───────────────────────────────────────────────────────────────
builder.Services.AddRazorPages();
builder.Services.AddControllers();

// EF Core → SQL Server
builder.Services.AddDbContext<AutoLensDbContext>(opts =>
    opts.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Repositories
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<IImageRepository,   ImageRepository>();
builder.Services.AddScoped<IApiKeyRepository,  ApiKeyRepository>();

// Services
builder.Services.AddScoped<IStorageService,    StorageService>();
builder.Services.AddScoped<IExifService,       ExifService>();
builder.Services.AddScoped<IVisionService,     VisionService>();
builder.Services.AddScoped<IInspectionService, InspectionService>();

// HttpClient for Claude API
builder.Services.AddHttpClient<VisionService>();

// Session (for flash messages)
builder.Services.AddSession(o => o.IdleTimeout = TimeSpan.FromMinutes(30));

var app = builder.Build();

// ── Middleware ─────────────────────────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapRazorPages();
app.MapControllers();

// Auto-migrate on startup (dev only — use EF CLI in production)
if (app.Environment.IsDevelopment())
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AutoLensDbContext>();
    db.Database.Migrate();
}

app.Run();
