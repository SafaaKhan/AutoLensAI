using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AutoLensAI.Web.Pages;

public class IndexModel : PageModel
{
    public record FeatureItem(string Icon, string IconClass, string Title, string Description, string? Tag);

    public List<FeatureItem> Features { get; } =
    [
        new("📸","al-icon-y","EXIF + Liveness Verification",
            "Goes beyond AI vision — reads EXIF metadata to confirm GPS, camera make, timestamp. Screenshots and downloads have no EXIF. We check both layers.",
            "Unique Differentiator"),
        new("🔢","al-icon-b","VIN / Chassis OCR",
            "Extracts the 17-character VIN from dashboard shots or door frames. Cross-references against ISO 3779 standard for validity.",
            "High Accuracy"),
        new("✅","al-icon-g","Per-Image Accept / Reject + Reupload",
            "Users see exactly which image failed and why. Reupload just that angle without redoing the whole session.",
            "New Feature"),
        new("🗄️","al-icon-o","Server Storage + SQL Server Database",
            "All images and inspection data persisted to disk and SQL Server. Full audit trail. Admin can retrieve, re-run AI, or export CSV.",
            "Backend Powered"),
        new("🕵️","al-icon-p","Tamper & Deepfake Detection",
            "Checks image noise patterns and compression artifacts to flag digitally altered or AI-generated vehicle photos.",
            "Unique Differentiator"),
        new("📊","al-icon-y","Admin Monitoring Dashboard",
            "Real-time view of all inspections. Accept/reject override, quality metrics, per-client stats, export tools.",
            "Admin Panel"),
    ];

    public void OnGet() { }
}
