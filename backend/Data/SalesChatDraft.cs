using IdentityPlatform.Shared.Database;

namespace SalesPlattform.Backend.Data;

public sealed class SalesChatDraft : PlatformTenantEntity
{
    public Guid Id { get; set; }
    public string Subject { get; set; } = "";
    public string Question { get; set; } = "";
    public string Title { get; set; } = "";
    public string DetailsJson { get; set; } = "[]";
    public string ProtectedApproval { get; set; } = "";
    public string ApprovalHash { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
