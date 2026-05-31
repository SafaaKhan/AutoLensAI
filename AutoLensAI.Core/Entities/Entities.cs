namespace AutoLensAI.Core.Entities;

// ── Enums ──────────────────────────────────────────────────────────────────

public enum InspectionStatus  { Pending, Analyzing, Passed, Failed, Partial, NeedsReview }
public enum ImageVerdict      { Pending, Valid, Invalid, Warning }
public enum DamageSeverity    { None, Minor, Moderate, Severe }
public enum ImageSlot         { Front, Rear, Left, Right, Chassis }

// ── InspectionSession ──────────────────────────────────────────────────────

public class InspectionSession
{
    public int    Id          { get; set; }
    public string SessionCode { get; set; } = string.Empty;   // e.g. SES-A1B2C3D4
    public string? VehicleRef { get; set; }
    public string? ClientRef  { get; set; }
    public string? ClientIp   { get; set; }

    public InspectionStatus Status       { get; set; } = InspectionStatus.Pending;
    public int              TotalImages  { get; set; }
    public int              AcceptedImages { get; set; }
    public int              RejectedImages { get; set; }

    public string? VinExtracted    { get; set; }
    public string? PlateExtracted  { get; set; }
    public double  LivenessScore   { get; set; }
    public bool    DamageDetected  { get; set; }

    public string?  ReportPath     { get; set; }   // saved PDF path on disk
    public string?  WebhookUrl     { get; set; }

    public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }

    // Navigation
    public ICollection<InspectedImage> Images { get; set; } = [];
}

// ── InspectedImage ─────────────────────────────────────────────────────────

public class InspectedImage
{
    public int    Id              { get; set; }
    public int    SessionId       { get; set; }
    public ImageSlot   Slot       { get; set; }
    public string FileName        { get; set; } = string.Empty;
    public string StoragePath     { get; set; } = string.Empty;  // server file path
    public long   FileSizeBytes   { get; set; }
    public string MimeType        { get; set; } = "image/jpeg";

    // EXIF
    public bool   HasExif         { get; set; }
    public bool   HasGps          { get; set; }
    public string? CameraModel    { get; set; }
    public DateTime? CapturedAt   { get; set; }

    // AI results
    public ImageVerdict  Verdict          { get; set; } = ImageVerdict.Pending;
    public bool          IsLivePhoto      { get; set; }
    public bool          IsVehicle        { get; set; }
    public int           QualityScore     { get; set; }
    public bool          IsScreenshot     { get; set; }
    public bool          IsBlurry         { get; set; }
    public string?       DetectedView     { get; set; }
    public bool          MatchesSlot      { get; set; }
    public int           ViewConfidence   { get; set; }

    // OCR
    public string? VinNumber         { get; set; }
    public int     VinConfidence     { get; set; }
    public string? LicensePlate      { get; set; }
    public int     PlateConfidence   { get; set; }
    public string? PlateCountry      { get; set; }

    // Vehicle info
    public string? VehicleMake  { get; set; }
    public string? VehicleModel { get; set; }
    public int?    VehicleYear  { get; set; }
    public string? VehicleColor { get; set; }

    // Damage
    public bool           DamageDetected { get; set; }
    public DamageSeverity DamageSeverity { get; set; } = DamageSeverity.None;
    public string?        DamagedAreas   { get; set; }  // JSON array stored as string

    public string? RejectionReason { get; set; }
    public string? AnalysisNotes   { get; set; }

    public DateTime UploadedAt  { get; set; } = DateTime.UtcNow;
    public DateTime? AnalyzedAt { get; set; }

    // Navigation
    public InspectionSession? Session { get; set; }
}

// ── ApiKey ─────────────────────────────────────────────────────────────────

public class ApiKey
{
    public int      Id          { get; set; }
    public string   Key         { get; set; } = string.Empty;   // al_live_xxxxx
    public string   ClientName  { get; set; } = string.Empty;
    public string?  ClientEmail { get; set; }
    public bool     IsActive    { get; set; } = true;
    public int      MonthlyLimit { get; set; } = 500;
    public int      UsedThisMonth { get; set; }
    public DateTime CreatedAt   { get; set; } = DateTime.UtcNow;
    public DateTime? LastUsedAt { get; set; }
}
