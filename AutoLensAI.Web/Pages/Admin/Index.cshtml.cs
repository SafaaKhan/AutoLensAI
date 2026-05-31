using AutoLensAI.Core.Entities;
using AutoLensAI.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Text;

namespace AutoLensAI.Web.Pages.Admin;

public class IndexModel(ISessionRepository sessions) : PageModel
{
    public AdminStatsDto          Stats        { get; private set; } = null!;
    public List<InspectionSession> Sessions    { get; private set; } = [];
    public string? Search       { get; private set; }
    public string? StatusFilter { get; private set; }

    public async Task OnGetAsync(string? search, string? status)
    {
        Search       = search;
        StatusFilter = status;
        Stats        = await sessions.GetStatsAsync();

        var all = await sessions.GetRecentAsync(100);

        if (!string.IsNullOrWhiteSpace(search))
            all = all.Where(s => s.SessionCode.Contains(search, StringComparison.OrdinalIgnoreCase)
                              || (s.VinExtracted?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<InspectionStatus>(status, out var st))
            all = all.Where(s => s.Status == st).ToList();

        Sessions = all;
    }

    public async Task<IActionResult> OnPostApproveAsync(string code)
    {
        var session = await sessions.GetByCodeAsync(code);
        if (session is not null)
        {
            session.Status = InspectionStatus.Passed;
            await sessions.UpdateAsync(session);
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRejectAsync(string code)
    {
        var session = await sessions.GetByCodeAsync(code);
        if (session is not null)
        {
            session.Status = InspectionStatus.Failed;
            await sessions.UpdateAsync(session);
        }
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportAsync()
    {
        var all = await sessions.GetRecentAsync(10000);
        var sb  = new StringBuilder();
        sb.AppendLine("SessionCode,Status,CreatedAt,TotalImages,Accepted,Rejected,VIN,Plate,LivnessScore,Damage");
        foreach (var s in all)
            sb.AppendLine($"{s.SessionCode},{s.Status},{s.CreatedAt:u},{s.TotalImages},{s.AcceptedImages},{s.RejectedImages},{s.VinExtracted},{s.PlateExtracted},{s.LivenessScore:F2},{s.DamageDetected}");

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", "autolens-export.csv");
    }
}
