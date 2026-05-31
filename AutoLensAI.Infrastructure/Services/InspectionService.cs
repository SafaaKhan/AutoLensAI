using AutoLensAI.Core.Entities;
using AutoLensAI.Core.Interfaces;
using Microsoft.AspNetCore.Hosting;
using System.Text.Json;

namespace AutoLensAI.Infrastructure.Services;

// ── StorageService ─────────────────────────────────────────────────────────

public class StorageService(IWebHostEnvironment env) : IStorageService
{
    private string UploadsRoot => Path.Combine(env.WebRootPath, "uploads");

    public async Task<string> SaveImageAsync(Stream stream, string fileName, string sessionCode)
    {
        string folder = Path.Combine(UploadsRoot, sessionCode);
        Directory.CreateDirectory(folder);

        string safe   = Path.GetFileNameWithoutExtension(fileName)
            .Replace(" ", "_")
            .Replace("..", "") + Path.GetExtension(fileName);
        string unique = $"{Guid.NewGuid():N}_{safe}";
        string full   = Path.Combine(folder, unique);

        await using var fs = File.Create(full);
        stream.Position = 0;
        await stream.CopyToAsync(fs);

        return Path.Combine("uploads", sessionCode, unique);   // relative to wwwroot
    }

    public string GetPublicUrl(string relativePath) =>
        "/" + relativePath.Replace('\\', '/');

    public void DeleteImage(string relativePath)
    {
        string full = Path.Combine(env.WebRootPath, relativePath);
        if (File.Exists(full)) File.Delete(full);
    }
}

// ── InspectionService ──────────────────────────────────────────────────────

public class InspectionService(
    ISessionRepository sessions,
    IImageRepository   images,
    IStorageService    storage,
    IExifService       exif,
    IVisionService     vision) : IInspectionService
{
    public async Task<InspectionSession> CreateSessionAsync(
        string? vehicleRef, string? clientRef, string? clientIp, string? webhookUrl)
    {
        var session = new InspectionSession
        {
            SessionCode = GenerateCode(),
            VehicleRef  = vehicleRef,
            ClientRef   = clientRef,
            ClientIp    = clientIp,
            WebhookUrl  = webhookUrl,
            Status      = InspectionStatus.Pending,
        };
        return await sessions.CreateAsync(session);
    }

    public async Task<InspectedImage> AddImageAsync(
        int sessionId, Stream stream, string fileName, string mime, ImageSlot slot)
    {
        var session = await sessions.GetByIdAsync(sessionId)
            ?? throw new InvalidOperationException("Session not found");

        // Read EXIF before saving (stream must be readable)
        var exifResult = exif.ReadExif(stream, mime);

        string path = await storage.SaveImageAsync(stream, fileName, session.SessionCode);

        var img = new InspectedImage
        {
            SessionId    = sessionId,
            Slot         = slot,
            FileName     = fileName,
            StoragePath  = path,
            FileSizeBytes= stream.Length,
            MimeType     = mime,
            HasExif      = exifResult.HasExif,
            HasGps       = exifResult.HasGps,
            CameraModel  = exifResult.CameraModel,
            CapturedAt   = exifResult.CapturedAt,
            Verdict      = ImageVerdict.Pending,
            UploadedAt   = DateTime.UtcNow,
        };

        return await images.CreateAsync(img);
    }

    public async Task AnalyzeAllAsync(int sessionId)
    {
        var session = await sessions.GetByIdAsync(sessionId)
            ?? throw new InvalidOperationException("Session not found");

        session.Status = InspectionStatus.Analyzing;
        await sessions.UpdateAsync(session);

        // Analyze all pending images in parallel
        var pending = session.Images.Where(i => i.Verdict == ImageVerdict.Pending).ToList();

        await Task.WhenAll(pending.Select(img => AnalyzeImageAsync(img)));

        // Recalculate session status
        var allImgs   = await images.GetBySessionAsync(sessionId);
        int accepted  = allImgs.Count(i => i.Verdict == ImageVerdict.Valid);
        int rejected  = allImgs.Count(i => i.Verdict == ImageVerdict.Invalid);
        int total     = allImgs.Count;

        session.AcceptedImages = accepted;
        session.RejectedImages = rejected;
        session.TotalImages    = total;
        session.LivenessScore  = total > 0 ? allImgs.Average(i => i.IsLivePhoto ? 1.0 : 0.0) : 0;
        session.DamageDetected = allImgs.Any(i => i.DamageDetected);

        // VIN / plate from chassis image
        var chassis = allImgs.FirstOrDefault(i => i.Slot == ImageSlot.Chassis);
        session.VinExtracted   = chassis?.VinNumber
            ?? allImgs.FirstOrDefault(i => i.VinNumber is not null)?.VinNumber;
        session.PlateExtracted = allImgs.FirstOrDefault(i => i.LicensePlate is not null)?.LicensePlate;

        session.Status = (accepted, total) switch
        {
            _ when accepted == 5        => InspectionStatus.Passed,
            _ when accepted == 0        => InspectionStatus.Failed,
            _                           => InspectionStatus.Partial,
        };
        session.CompletedAt = DateTime.UtcNow;

        await sessions.UpdateAsync(session);
    }

    public Task<InspectionSession?> GetSessionAsync(string code) =>
        sessions.GetByCodeAsync(code);

    // ── Private helpers ────────────────────────────────────────────────

    private async Task AnalyzeImageAsync(InspectedImage img)
    {
        try
        {
            var exifResult = new ExifResult(img.HasExif, img.HasGps, img.CameraModel, img.CapturedAt,
                img.HasExif ? "EXIF present" : "No EXIF");

            string fullPath = Path.Combine(
                Directory.GetCurrentDirectory(), "wwwroot", img.StoragePath);

            var result = await vision.AnalyzeAsync(fullPath, img.Slot, exifResult);

            img.IsLivePhoto     = result.IsLivePhoto;
            img.IsVehicle       = result.IsVehicle;
            img.QualityScore    = result.QualityScore;
            img.IsScreenshot    = result.IsScreenshot;
            img.IsBlurry        = result.IsBlurry;
            img.DetectedView    = result.DetectedView;
            img.MatchesSlot     = result.MatchesExpected;
            img.ViewConfidence  = result.ViewConfidence;
            img.VinNumber       = result.VinNumber;
            img.VinConfidence   = result.VinConfidence;
            img.LicensePlate    = result.LicensePlate;
            img.PlateConfidence = result.PlateConfidence;
            img.PlateCountry    = result.PlateCountry;
            img.VehicleMake     = result.VehicleMake;
            img.VehicleModel    = result.VehicleModel;
            img.VehicleYear     = result.VehicleYear;
            img.VehicleColor    = result.VehicleColor;
            img.DamageDetected  = result.DamageDetected;
            img.DamageSeverity  = Enum.TryParse<DamageSeverity>(result.DamageSeverity, true, out var ds)
                ? ds : DamageSeverity.None;
            img.DamagedAreas    = result.DamagedAreas.Length > 0
                ? JsonSerializer.Serialize(result.DamagedAreas) : null;
            img.RejectionReason = result.RejectionReason;
            img.AnalysisNotes   = result.AnalysisNotes;
            img.Verdict         = result.OverallVerdict switch
            {
                "VALID"   => ImageVerdict.Valid,
                "WARNING" => ImageVerdict.Warning,
                _         => ImageVerdict.Invalid,
            };
            img.AnalyzedAt = DateTime.UtcNow;

            await images.UpdateAsync(img);
        }
        catch (Exception ex)
        {
            img.Verdict         = ImageVerdict.Invalid;
            img.RejectionReason = $"Analysis error: {ex.Message}";
            img.AnalyzedAt      = DateTime.UtcNow;
            await images.UpdateAsync(img);
        }
    }

    private static string GenerateCode() =>
        "SES-" + Guid.NewGuid().ToString("N")[..8].ToUpper();
}
