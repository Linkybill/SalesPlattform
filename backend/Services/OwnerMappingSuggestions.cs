using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SalesPlattform.Backend.Services;

public sealed record OwnerMappingCandidate(Guid MembershipId, string Name, string Email, string Reason);
public sealed record OwnerMappingSuggestion(Guid CrmOwnerId, string Name, string? Email,
    OwnerMappingCandidate[] Candidates, bool Ambiguous);

public static class OwnerMappingSuggestions
{
    private static string Email(string? value) => (value ?? "").Trim().ToUpperInvariant();
    private static string Name(string? value)
    {
        var normalized = new string((value ?? "").Normalize(NormalizationForm.FormD)
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).ToArray())
            .ToUpperInvariant().Replace("ß", "SS").Replace("ẞ", "SS");
        return string.Join(" ", Regex.Matches(normalized, @"[\p{L}\p{N}]+")
            .Select(m => m.Value).Order(StringComparer.Ordinal));
    }

    public static OwnerMappingSuggestion[] Build(OwnerMappingResponse current, IEnumerable<SalesTeamUser> users)
    {
        var mappedPairs = current.Mappings.Select(m => (Email(m.PlatformUserEmail), m.CrmOwnerId)).ToHashSet();
        var available = users.Where(u => !string.IsNullOrWhiteSpace(u.Email))
            .DistinctBy(u => u.Id).ToArray();
        var suggestions = current.CrmOwners.Where(o => o.IsActive && !current.Mappings.Any(m => m.CrmOwnerId == o.Id)).Select(owner =>
        {
            var candidates = available.Where(u => !mappedPairs.Contains((Email(u.Email), owner.Id))).Select(user =>
            {
                var sameEmail = Email(owner.Email).Length > 0 && Email(owner.Email) == Email(user.Email);
                var sameName = !string.IsNullOrWhiteSpace(user.FirstName) && !string.IsNullOrWhiteSpace(user.LastName)
                    && Name(owner.DisplayName) == Name(user.FirstName + " " + user.LastName);
                return sameEmail || sameName ? new OwnerMappingCandidate(user.Id,
                    string.Join(" ", new[] { user.FirstName, user.LastName }.Where(s => !string.IsNullOrWhiteSpace(s))), user.Email,
                    sameEmail && sameName ? "E-Mail und vollständiger Name stimmen überein"
                        : sameEmail ? "E-Mail stimmt überein" : "Vor- und Nachname stimmen nach Normalisierung überein") : null;
            }).OfType<OwnerMappingCandidate>().OrderByDescending(c => c.Reason.StartsWith("E-Mail"))
                .ThenBy(c => c.Email).ToArray();
            return new OwnerMappingSuggestion(owner.Id, owner.DisplayName, owner.Email, candidates, candidates.Length > 1);
        }).ToArray();
        var shared = suggestions.SelectMany(s => s.Candidates).GroupBy(c => Email(c.Email)).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet();
        return suggestions.Select(s => s with { Ambiguous = s.Ambiguous || s.Candidates.Any(c => shared.Contains(Email(c.Email))) }).ToArray();
    }
}
