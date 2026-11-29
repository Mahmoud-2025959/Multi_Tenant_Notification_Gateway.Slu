using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace NotificationGateway.Application.Common;

/// <summary>
/// Common query-string contract for every list endpoint:
/// <c>?search=...&amp;page=1&amp;pageSize=20&amp;sortBy=createdAt&amp;sortDir=desc</c> plus endpoint-specific filters.
/// </summary>
public class PageQuery
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 200;

    /// <summary>1-based page number. Values below 1 are treated as 1.</summary>
    public int Page { get; set; } = 1;

    /// <summary>Items per page, 1..200 (default 20).</summary>
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Free-text search; each endpoint documents which fields it looks in. Case-insensitive "contains".</summary>
    public string? Search { get; set; }

    /// <summary>Sort field name (endpoint specific, unknown names fall back to the default sort).</summary>
    public string? SortBy { get; set; }

    public const string Ascending = "asc";
    public const string Descending = "desc";

    /// <summary>"asc" or "desc" (default depends on the endpoint).</summary>
    public string? SortDir { get; set; }

    public int NormalizedPage => Math.Max(1, Page);
    public int NormalizedPageSize => PageSize <= 0 ? DefaultPageSize : Math.Min(PageSize, MaxPageSize);
    public string? Term => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    /// <summary>True for "desc", false for "asc", <paramref name="defaultDescending"/> when not given.</summary>
    public bool IsDescending(bool defaultDescending) =>
        SortDir?.Trim().ToLowerInvariant() switch { Descending => true, Ascending => false, _ => defaultDescending };
}
