using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using AutoLensAI.Core.Entities;
using AutoLensAI.Core.Interfaces;
using Microsoft.Extensions.Configuration;

namespace AutoLensAI.Infrastructure.Services;

public class VisionService(HttpClient http, IConfiguration config) : IVisionService
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<ImageAnalysisResult> AnalyzeAsync(string imagePath, ImageSlot slot, ExifResult exif)
    {
        // Read image from disk and convert to base64
        byte[] bytes   = await File.ReadAllBytesAsync(imagePath);
        string base64  = Convert.ToBase64String(bytes);
        string mime    = imagePath.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg";

        string slotLabel = slot switch
        {
            ImageSlot.Front   => "Front View",
            ImageSlot.Rear    => "Rear View",
            ImageSlot.Left    => "Left Side",
            ImageSlot.Right   => "Right Side",
            ImageSlot.Chassis => "Chassis/VIN",
            _                 => slot.ToString()
        };

        string exifNote = exif.HasExif
            ? $"EXIF present — real camera photo signal. GPS: {(exif.HasGps ? "yes" : "no")}. Camera: {exif.CameraModel ?? "unknown"}."
            : "NO EXIF metadata — possible screenshot or downloaded image. Weight this heavily.";

        string prompt = $$"""
            You are a forensic vehicle image AI. Analyze this "{{slotLabel}}" image.

            EXIF CHECK: {{exifNote}}

            Mark isLivePhoto=false if ANY of:
            1. Screenshot (browser/phone/desktop)
            2. Photo of a screen/monitor/tablet
            3. AI-generated or CGI rendered
            4. Downloaded from internet (watermarks, browser UI)
            5. No EXIF AND looks too perfect/clean

            Expected slot: {{slot}}

            Return ONLY valid JSON, no markdown:
            {
              "isLivePhoto": true,
              "livenessReason": "...",
              "isVehicle": true,
              "imageValidation": {
                "isValid": true,
                "qualityScore": 85,
                "isScreenshot": false,
                "isPhotoOfScreen": false,
                "isBlurry": false,
                "isLowResolution": false,
                "hasCorrectAngle": true,
                "issues": []
              },
              "viewClassification": {
                "detectedView": "front",
                "matchesExpected": true,
                "confidence": 92,
                "isSkewed": false
              },
              "vehicleInfo": {
                "make": null, "model": null, "estimatedYear": null, "color": null
              },
              "ocrExtraction": {
                "vinNumber":     { "value": null, "confidence": 0, "isVisible": false },
                "licensePlate":  { "value": null, "confidence": 0, "isVisible": false, "country": null }
              },
              "damageAssessment": {
                "damageDetected": false, "severity": "none", "damagedAreas": []
              },
              "overallVerdict": "VALID",
              "rejectionReason": null,
              "analysisNotes": "..."
            }

            If isLivePhoto=false → overallVerdict="INVALID", set rejectionReason.
            """;

        var requestBody = new
        {
            model      = "claude-sonnet-4-20250514",
            max_tokens = 1000,
            messages   = new[]
            {
                new
                {
                    role    = "user",
                    content = new object[]
                    {
                        new { type = "image", source = new { type = "base64", media_type = mime, data = base64 } },
                        new { type = "text",  text   = prompt }
                    }
                }
            }
        };

        var apiKey = config["Anthropic:ApiKey"]
            ?? throw new InvalidOperationException("Anthropic:ApiKey not configured");

        using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
        req.Headers.Add("x-api-key", apiKey);
        req.Headers.Add("anthropic-version", "2023-06-01");
        req.Content = new StringContent(
            JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        var resp = await http.SendAsync(req);
        resp.EnsureSuccessStatusCode();

        using var doc    = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
        string rawText   = doc.RootElement
            .GetProperty("content")[0]
            .GetProperty("text").GetString() ?? "{}";

        // Strip markdown fences if present
        rawText = rawText.Replace("```json", "").Replace("```", "").Trim();

        return ParseResult(rawText);
    }

    private static ImageAnalysisResult ParseResult(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var r = doc.RootElement;

            bool live    = r.GetBoolOrDefault("isLivePhoto", false);
            var  val     = r.GetPropertyOrNull("imageValidation");
            var  vc      = r.GetPropertyOrNull("viewClassification");
            var  ocr     = r.GetPropertyOrNull("ocrExtraction");
            var  veh     = r.GetPropertyOrNull("vehicleInfo");
            var  dmg     = r.GetPropertyOrNull("damageAssessment");
            var  vin     = ocr?.GetPropertyOrNull("vinNumber");
            var  plate   = ocr?.GetPropertyOrNull("licensePlate");

            string[] damagedAreas = dmg?.GetPropertyOrNull("damagedAreas") is {} da
                ? da.EnumerateArray().Select(x => x.GetString() ?? "").ToArray()
                : [];

            return new ImageAnalysisResult(
                IsLivePhoto      : live,
                LivenessReason   : r.GetStringOrDefault("livenessReason", ""),
                IsVehicle        : r.GetBoolOrDefault("isVehicle", false),
                IsValid          : val?.GetBoolOrDefault("isValid", false) ?? false,
                QualityScore     : val?.GetIntOrDefault("qualityScore", 0) ?? 0,
                IsScreenshot     : val?.GetBoolOrDefault("isScreenshot", false) ?? false,
                IsPhotoOfScreen  : val?.GetBoolOrDefault("isPhotoOfScreen", false) ?? false,
                IsBlurry         : val?.GetBoolOrDefault("isBlurry", false) ?? false,
                HasCorrectAngle  : val?.GetBoolOrDefault("hasCorrectAngle", true) ?? true,
                DetectedView     : vc?.GetStringOrDefault("detectedView", "unknown") ?? "unknown",
                MatchesExpected  : vc?.GetBoolOrDefault("matchesExpected", false) ?? false,
                ViewConfidence   : vc?.GetIntOrDefault("confidence", 0) ?? 0,
                IsSkewed         : vc?.GetBoolOrDefault("isSkewed", false) ?? false,
                VinNumber        : vin?.GetStringOrNull("value"),
                VinConfidence    : vin?.GetIntOrDefault("confidence", 0) ?? 0,
                VinVisible       : vin?.GetBoolOrDefault("isVisible", false) ?? false,
                LicensePlate     : plate?.GetStringOrNull("value"),
                PlateConfidence  : plate?.GetIntOrDefault("confidence", 0) ?? 0,
                PlateVisible     : plate?.GetBoolOrDefault("isVisible", false) ?? false,
                PlateCountry     : plate?.GetStringOrNull("country"),
                VehicleMake      : veh?.GetStringOrNull("make"),
                VehicleModel     : veh?.GetStringOrNull("model"),
                VehicleYear      : veh?.GetIntOrNull("estimatedYear"),
                VehicleColor     : veh?.GetStringOrNull("color"),
                DamageDetected   : dmg?.GetBoolOrDefault("damageDetected", false) ?? false,
                DamageSeverity   : dmg?.GetStringOrDefault("severity", "none") ?? "none",
                DamagedAreas     : damagedAreas,
                OverallVerdict   : r.GetStringOrDefault("overallVerdict", "INVALID"),
                RejectionReason  : r.GetStringOrNull("rejectionReason"),
                AnalysisNotes    : r.GetStringOrDefault("analysisNotes", "")
            );
        }
        catch (Exception ex)
        {
            return new ImageAnalysisResult(
                false, "Parse error", false, false, 0, false, false, false, false,
                "unknown", false, 0, false, null, 0, false, null, 0, false, null,
                null, null, null, null, false, "none", [],
                "INVALID", $"Analysis error: {ex.Message}", "");
        }
    }
}

// ── JsonElement helpers ────────────────────────────────────────────────────

internal static class JsonEx
{
    public static bool GetBoolOrDefault(this JsonElement e, string prop, bool def) =>
        e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.True ? true
        : e.TryGetProperty(prop, out v)  && v.ValueKind == JsonValueKind.False ? false
        : def;

    public static bool? GetBoolOrDefault(this JsonElement? e, string prop, bool def) =>
        e?.GetBoolOrDefault(prop, def);

    public static int GetIntOrDefault(this JsonElement e, string prop, int def) =>
        e.TryGetProperty(prop, out var v) && v.TryGetInt32(out var i) ? i : def;

    public static int? GetIntOrDefault(this JsonElement? e, string prop, int def) =>
        e?.GetIntOrDefault(prop, def);

    public static int? GetIntOrNull(this JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var v) && v.TryGetInt32(out var i) ? i : null;

    public static int? GetIntOrNull(this JsonElement? e, string prop) =>
        e?.GetIntOrNull(prop);

    public static string GetStringOrDefault(this JsonElement e, string prop, string def) =>
        e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? def : def;

    public static string? GetStringOrDefault(this JsonElement? e, string prop, string def) =>
        e?.GetStringOrDefault(prop, def);

    public static string? GetStringOrNull(this JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() : null;

    public static string? GetStringOrNull(this JsonElement? e, string prop) =>
        e?.GetStringOrNull(prop);

    public static JsonElement? GetPropertyOrNull(this JsonElement e, string prop) =>
        e.TryGetProperty(prop, out var v) ? v : null;

    public static JsonElement? GetPropertyOrNull(this JsonElement? e, string prop) =>
        e?.GetPropertyOrNull(prop);
}
