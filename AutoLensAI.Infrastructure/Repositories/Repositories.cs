using AutoLensAI.Core.Entities;
using AutoLensAI.Core.Interfaces;
using AutoLensAI.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace AutoLensAI.Infrastructure.Repositories;

// ── SessionRepository ──────────────────────────────────────────────────────

public class SessionRepository(AutoLensDbContext db) : ISessionRepository
{
    public Task<InspectionSession?> GetByCodeAsync(string code) =>
        db.Sessions.Include(s => s.Images)
          .FirstOrDefaultAsync(s => s.SessionCode == code);

    public Task<InspectionSession?> GetByIdAsync(int id) =>
        db.Sessions.Include(s => s.Images)
          .FirstOrDefaultAsync(s => s.Id == id);

    public Task<List<InspectionSession>> GetRecentAsync(int take = 50) =>
        db.Sessions.Include(s => s.Images)
          .OrderByDescending(s => s.CreatedAt)
          .Take(take)
          .ToListAsync();

    public async Task<InspectionSession> CreateAsync(InspectionSession session)
    {
        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        return session;
    }

    public async Task UpdateAsync(InspectionSession session)
    {
        db.Sessions.Update(session);
        await db.SaveChangesAsync();
    }

    public async Task<AdminStatsDto> GetStatsAsync()
    {
        var sessions = await db.Sessions.ToListAsync();
        var images   = await db.Images.ToListAsync();

        var last7 = Enumerable.Range(0, 7)
            .Select(i => DateTime.UtcNow.Date.AddDays(-i))
            .Select(d => new DailyStatDto(
                d,
                images.Count(img => img.UploadedAt.Date == d && img.Verdict == ImageVerdict.Valid),
                images.Count(img => img.UploadedAt.Date == d && img.Verdict == ImageVerdict.Invalid)
            ))
            .OrderBy(x => x.Date)
            .ToList();

        return new AdminStatsDto(
            TotalSessions  : sessions.Count,
            Passed         : sessions.Count(s => s.Status == InspectionStatus.Passed),
            Failed         : sessions.Count(s => s.Status == InspectionStatus.Failed),
            Partial        : sessions.Count(s => s.Status == InspectionStatus.Partial),
            Pending        : sessions.Count(s => s.Status is InspectionStatus.Pending or InspectionStatus.Analyzing),
            TotalImages    : images.Count,
            AcceptedImages : images.Count(i => i.Verdict == ImageVerdict.Valid),
            RejectedImages : images.Count(i => i.Verdict == ImageVerdict.Invalid),
            Last7Days      : last7
        );
    }
}

// ── ImageRepository ────────────────────────────────────────────────────────

public class ImageRepository(AutoLensDbContext db) : IImageRepository
{
    public async Task<InspectedImage> CreateAsync(InspectedImage image)
    {
        db.Images.Add(image);
        await db.SaveChangesAsync();
        return image;
    }

    public async Task UpdateAsync(InspectedImage image)
    {
        db.Images.Update(image);
        await db.SaveChangesAsync();
    }

    public Task<List<InspectedImage>> GetBySessionAsync(int sessionId) =>
        db.Images.Where(i => i.SessionId == sessionId).ToListAsync();
}

// ── ApiKeyRepository ───────────────────────────────────────────────────────

public class ApiKeyRepository(AutoLensDbContext db) : IApiKeyRepository
{
    public Task<ApiKey?> ValidateAsync(string key) =>
        db.ApiKeys.FirstOrDefaultAsync(k => k.Key == key && k.IsActive);

    public async Task IncrementUsageAsync(int id)
    {
        await db.ApiKeys
            .Where(k => k.Id == id)
            .ExecuteUpdateAsync(s => s
                .SetProperty(k => k.UsedThisMonth, k => k.UsedThisMonth + 1)
                .SetProperty(k => k.LastUsedAt, DateTime.UtcNow));
    }
}
