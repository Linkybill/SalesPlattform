using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using IdentityPlatform.Shared.Database;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using SalesPlattform.Backend.Data;

namespace SalesPlattform.Backend.Strategy;

internal sealed class SalesChatDraftStore(PlatformTenantDbContextFactory<SalesPlattformDbContext> factory,
    IHttpContextAccessor accessor, IDataProtectionProvider protection)
{
    internal string Question { get; set; } = "";
    private string Subject => accessor.HttpContext is { } http && SalesStrategyEndpoints.HasVerifiedTenant(http)
        ? http.User.FindFirstValue("sub") ?? http.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException()
        : throw new UnauthorizedAccessException();

    internal async Task<SalesPreparedChange> SaveAsync(SalesPreparedChange change, CancellationToken ct)
    {
        var subject = Subject;
        if (change.Approval is null) return change;
        await using var session = await factory.OpenAsync(ct);
        var row = new SalesChatDraft { Id = Guid.NewGuid(), TenantId = session.Context.CurrentTenantId,
            Subject = subject, Question = Question, Title = change.Title, DetailsJson = JsonSerializer.Serialize(change.Details),
            ProtectedApproval = change.Approval, ApprovalHash = Hash(change.Approval), CreatedAt = DateTimeOffset.UtcNow };
        session.Context.SalesChatDrafts.Add(row);
        await session.Context.SaveChangesAsync(ct);
        return change with { DraftId = row.Id };
    }

    internal async Task<object[]> ListAsync(CancellationToken ct)
    {
        var subject = Subject;
        await using var session = await factory.OpenAsync(ct);
        var cutoff = DateTimeOffset.UtcNow.AddDays(-1);
        await session.Context.SalesChatDrafts.Where(x => x.Subject == subject && x.CreatedAt < cutoff).ExecuteDeleteAsync(ct);
        var rows = await session.Context.SalesChatDrafts.AsNoTracking().Where(x => x.Subject == subject)
            .OrderByDescending(x => x.CreatedAt).Take(30).ToArrayAsync(ct);
        var protector = protection.CreateProtector("sales-chat-approval-v1").ToTimeLimitedDataProtector();
        return rows.Select(row =>
        {
            var expired = false;
            try { _ = protector.Unprotect(row.ProtectedApproval); }
            catch (Exception error) when (error is CryptographicException or FormatException) { expired = true; }
            return (object)new { row.Question, row.CreatedAt, expired,
                change = new SalesPreparedChange(row.Title, JsonSerializer.Deserialize<string[]>(row.DetailsJson) ?? [],
                    expired ? null : row.ProtectedApproval) { DraftId = row.Id } };
        }).ToArray();
    }

    internal async Task RemoveAsync(Guid? id, string? approval, CancellationToken ct)
    {
        var subject = Subject;
        await using var session = await factory.OpenAsync(ct);
        var hash = approval is null ? null : Hash(approval);
        await session.Context.SalesChatDrafts.Where(x => x.Subject == subject
            && ((id != null && x.Id == id) || (hash != null && x.ApprovalHash == hash))).ExecuteDeleteAsync(ct);
    }

    private static string Hash(string approval) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(approval)));
}
