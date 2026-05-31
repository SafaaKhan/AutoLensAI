using AutoLensAI.Core.Entities;
using AutoLensAI.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace AutoLensAI.Web.Controllers;

[ApiController]
[Route("api/v1")]
public class InspectionApiController(
    IInspectionService inspection,
    IApiKeyRepository  apiKeys,
    ILogger<InspectionApiController> logger) : ControllerBase
{
    // ── Auth helper ────────────────────────────────────────────────────
    private async Task<ApiKey?> AuthAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var hdr))
            return null;
        string raw = hdr.ToString();
        string key = raw.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            ? raw[7..] : raw;
        var ak = await apiKeys.ValidateAsync(key);
        if (ak is not null) await apiKeys.IncrementUsageAsync(ak.Id);
        return ak;
    }

    // ── POST /api/v1/inspections ───────────────────────────────────────
    [HttpPost("inspections")]
    public async Task<IActionResult> CreateInspection([FromBody] CreateInspectionRequest req)
    {
        if (await AuthAsync() is null) return Unauthorized(Err("Unauthorized"));

        var session = await inspection.CreateSessionAsync(
            req.VehicleRef, req.ClientRef,
            HttpContext.Connection.RemoteIpAddress?.ToString(),
            req.WebhookUrl);

        return Ok(new
        {
            sessionId   = session.SessionCode,
            status      = session.Status.ToString(),
            createdAt   = session.CreatedAt,
            uploadUrl   = $"/api/v1/inspections/{session.SessionCode}/images"
        });
    }

    // ── POST /api/v1/inspections/{code}/images ─────────────────────────
    [HttpPost("inspections/{code}/images")]
    [RequestSizeLimit(25 * 1024 * 1024)]
    public async Task<IActionResult> SubmitImage(string code, [FromBody] SubmitImageRequest req)
    {
        if (await AuthAsync() is null) return Unauthorized(Err("Unauthorized"));

        var session = await inspection.GetSessionAsync(code);
        if (session is null) return NotFound(Err("Session not found"));

        if (!Enum.TryParse<ImageSlot>(req.SlotName, true, out var slot))
            return BadRequest(Err($"Invalid slot: {req.SlotName}. Use: front|rear|left|right|chassis"));

        try
        {
            byte[] bytes  = Convert.FromBase64String(req.Base64Data);
            using var ms  = new MemoryStream(bytes);
            var img       = await inspection.AddImageAsync(session.Id, ms, req.FileName, req.MimeType, slot);

            return Ok(new { imageId = img.Id, slot = img.Slot.ToString(), status = "uploaded" });
        }
        catch (FormatException)
        {
            return BadRequest(Err("Invalid base64 data"));
        }
    }

    // ── POST /api/v1/inspections/{code}/analyze ────────────────────────
    [HttpPost("inspections/{code}/analyze")]
    public async Task<IActionResult> Analyze(string code)
    {
        if (await AuthAsync() is null) return Unauthorized(Err("Unauthorized"));

        var session = await inspection.GetSessionAsync(code);
        if (session is null) return NotFound(Err("Session not found"));

        // Run in background so the request returns immediately
        _ = Task.Run(() => inspection.AnalyzeAllAsync(session.Id));

        return Accepted(new { sessionId = code, message = "Analysis started" });
    }

    // ── GET /api/v1/inspections/{code} ─────────────────────────────────
    [HttpGet("inspections/{code}")]
    public async Task<IActionResult> GetSession(string code)
    {
        if (await AuthAsync() is null) return Unauthorized(Err("Unauthorized"));

        var session = await inspection.GetSessionAsync(code);
        if (session is null) return NotFound(Err("Session not found"));

        return Ok(new
        {
            sessionId      = session.SessionCode,
            status         = session.Status.ToString(),
            totalImages    = session.TotalImages,
            acceptedImages = session.AcceptedImages,
            rejectedImages = session.RejectedImages,
            vinExtracted   = session.VinExtracted,
            plateExtracted = session.PlateExtracted,
            livenessScore  = session.LivenessScore,
            damageDetected = session.DamageDetected,
            createdAt      = session.CreatedAt,
            completedAt    = session.CompletedAt,
            images         = session.Images.Select(i => new
            {
                slot            = i.Slot.ToString(),
                verdict         = i.Verdict.ToString(),
                isLivePhoto     = i.IsLivePhoto,
                qualityScore    = i.QualityScore,
                vinNumber       = i.VinNumber,
                licensePlate    = i.LicensePlate,
                damageDetected  = i.DamageDetected,
                rejectionReason = i.RejectionReason,
            })
        });
    }

    private static object Err(string msg) => new { error = msg };
}
