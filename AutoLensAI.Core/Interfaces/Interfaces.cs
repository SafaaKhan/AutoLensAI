using AutoLensAI.Core.Entities;

namespace AutoLensAI.Core.Interfaces;

// ── Repository interfaces ──────────────────────────────────────────────────

public interface ISessionRepository
{
    Task<InspectionSession?> GetByCodeAsync(string code);
    Task<InspectionSession?> GetByIdAsync(int id);
    Task<List<InspectionSession>> GetRecentAsync(int take = 50);
    Task<InspectionSession> CreateAsync(InspectionSession session);
    Task UpdateAsync(InspectionSession session);
    Task<AdminStatsDto> GetStatsAsync();
}

public interface IImageRepository
{
    Task<InspectedImage> CreateAsync(InspectedImage image);
    Task UpdateAsync(InspectedImage image);
    Task<List<InspectedImage>> GetBySessionAsync(int sessionId);
}

public interface IApiKeyRepository
{
    Task<ApiKey?> ValidateAsync(string key);
    Task IncrementUsageAsync(int id);
}

// ── Service interfaces ─────────────────────────────────────────────────────

public interface IStorageService
{
    /// <summary>Save uploaded file to disk, return relative path.</summary>
    Task<string> SaveImageAsync(Stream stream, string fileName, string sessionCode);
    string GetPublicUrl(string relativePath);
    void DeleteImage(string relativePath);
}

public interface IExifService
{
    ExifResult ReadExif(Stream imageStream, string mimeType);
}

public interface IVisionService
{
    Task<ImageAnalysisResult> AnalyzeAsync(string imagePath, ImageSlot slot, ExifResult exif);
}

public interface IInspectionService
{
    Task<InspectionSession> CreateSessionAsync(string? vehicleRef, string? clientRef, string? clientIp, string? webhookUrl);
    Task<InspectedImage>    AddImageAsync(int sessionId, Stream stream, string fileName, string mime, ImageSlot slot);
    Task                    AnalyzeAllAsync(int sessionId);
    Task<InspectionSession?> GetSessionAsync(string code);
}

// ── DTOs ──────────────────────────────────────────────────────────────────

public record ExifResult(
    bool   HasExif,
    bool   HasGps,
    string? CameraModel,
    DateTime? CapturedAt,
    string Reason
);

public record ImageAnalysisResult(
    bool          IsLivePhoto,
    string        LivenessReason,
    bool          IsVehicle,
    bool          IsValid,
    int           QualityScore,
    bool          IsScreenshot,
    bool          IsPhotoOfScreen,
    bool          IsBlurry,
    bool          HasCorrectAngle,
    string        DetectedView,
    bool          MatchesExpected,
    int           ViewConfidence,
    bool          IsSkewed,
    string?       VinNumber,
    int           VinConfidence,
    bool          VinVisible,
    string?       LicensePlate,
    int           PlateConfidence,
    bool          PlateVisible,
    string?       PlateCountry,
    string?       VehicleMake,
    string?       VehicleModel,
    int?          VehicleYear,
    string?       VehicleColor,
    bool          DamageDetected,
    string        DamageSeverity,
    string[]      DamagedAreas,
    string        OverallVerdict,   // VALID | INVALID | WARNING
    string?       RejectionReason,
    string        AnalysisNotes
);

public record AdminStatsDto(
    int TotalSessions,
    int Passed,
    int Failed,
    int Partial,
    int Pending,
    int TotalImages,
    int AcceptedImages,
    int RejectedImages,
    List<DailyStatDto> Last7Days
);

public record DailyStatDto(DateTime Date, int Accepted, int Rejected);

// ── API request/response models ────────────────────────────────────────────

public record CreateInspectionRequest(
    string? VehicleRef,
    string? ClientRef,
    string? WebhookUrl
);

public record SubmitImageRequest(
    string   SlotName,   // front | rear | left | right | chassis
    string   Base64Data,
    string   FileName,
    string   MimeType
);

public record InspectionSummaryDto(
    string   SessionCode,
    string   Status,
    int      TotalImages,
    int      AcceptedImages,
    int      RejectedImages,
    string?  VinExtracted,
    string?  PlateExtracted,
    double   LivenessScore,
    bool     DamageDetected,
    DateTime CreatedAt,
    DateTime? CompletedAt
);
