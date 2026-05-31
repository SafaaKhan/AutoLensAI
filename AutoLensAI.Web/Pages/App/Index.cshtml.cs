using AutoLensAI.Core.Entities;
using AutoLensAI.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AutoLensAI.Web.Pages.App;

public class IndexModel(IInspectionService inspection) : PageModel
{
    [BindProperty] public string? VehicleRef { get; set; }
    public string? Error { get; set; }

    public void OnGet() { }

    // Called via AJAX: POST /App?handler=CreateSession
    public async Task<IActionResult> OnPostCreateSessionAsync([FromBody] CreateSessionRequest req)
    {
        var session = await inspection.CreateSessionAsync(
            req.VehicleRef, null,
            HttpContext.Connection.RemoteIpAddress?.ToString(), null);

        return new JsonResult(new { sessionCode = session.SessionCode, sessionId = session.Id });
    }

    // Called via AJAX: POST /App?handler=UploadImage
    public async Task<IActionResult> OnPostUploadImageAsync(
        [FromForm] int sessionId,
        [FromForm] string slotName,
        [FromForm] IFormFile file)
    {
        if (!Enum.TryParse<ImageSlot>(slotName, true, out var slot))
            return new JsonResult(new { error = "Invalid slot" }) { StatusCode = 400 };

        await using var stream = file.OpenReadStream();
        var img = await inspection.AddImageAsync(sessionId, stream, file.FileName, file.ContentType, slot);

        return new JsonResult(new
        {
            imageId      = img.Id,
            hasExif      = img.HasExif,
            hasGps       = img.HasGps,
            cameraModel  = img.CameraModel,
        });
    }

    // Called via AJAX: POST /App?handler=Analyze
    public async Task<IActionResult> OnPostAnalyzeAsync([FromBody] AnalyzeRequest req)
    {
        var session = await inspection.GetSessionAsync(req.SessionCode);
        if (session is null)
            return new JsonResult(new { error = "Session not found" }) { StatusCode = 404 };

        await inspection.AnalyzeAllAsync(session.Id);

        // Return full session result
        session = await inspection.GetSessionAsync(req.SessionCode);
        return new JsonResult(MapSession(session!));
    }

    private static object MapSession(Core.Entities.InspectionSession s) => new
    {
        status         = s.Status.ToString(),
        totalImages    = s.TotalImages,
        acceptedImages = s.AcceptedImages,
        rejectedImages = s.RejectedImages,
        vinExtracted   = s.VinExtracted,
        plateExtracted = s.PlateExtracted,
        livenessScore  = s.LivenessScore,
        damageDetected = s.DamageDetected,
        images         = s.Images.Select(i => new
        {
            slot            = i.Slot.ToString().ToLower(),
            verdict         = i.Verdict.ToString(),
            isLivePhoto     = i.IsLivePhoto,
            qualityScore    = i.QualityScore,
            hasExif         = i.HasExif,
            detectedView    = i.DetectedView,
            matchesSlot     = i.MatchesSlot,
            vinNumber       = i.VinNumber,
            vinConfidence   = i.VinConfidence,
            licensePlate    = i.LicensePlate,
            plateConfidence = i.PlateConfidence,
            plateCountry    = i.PlateCountry,
            vehicleMake     = i.VehicleMake,
            vehicleModel    = i.VehicleModel,
            vehicleYear     = i.VehicleYear,
            vehicleColor    = i.VehicleColor,
            damageDetected  = i.DamageDetected,
            damageSeverity  = i.DamageSeverity.ToString(),
            damagedAreas    = i.DamagedAreas,
            rejectionReason = i.RejectionReason,
            analysisNotes   = i.AnalysisNotes,
            imageUrl        = "/uploads/" + i.StoragePath.Replace('\\','/')
                                            .Replace("uploads/",""),
        })
    };

    public record CreateSessionRequest(string? VehicleRef);
    public record AnalyzeRequest(string SessionCode);
}
