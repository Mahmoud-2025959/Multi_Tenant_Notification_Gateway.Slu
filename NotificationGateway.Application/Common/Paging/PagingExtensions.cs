using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace NotificationGateway.Application.Common;

public static class PagingExtensions
{
    /// <summary>Counts and fetches one page in SQL.</summary>
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, PageQuery q, CancellationToken ct)
    {
        var page = q.NormalizedPage;
        var size = q.NormalizedPageSize;
        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * size).Take(size).ToListAsync(ct);
        return new PagedResult<T>(items, page, size, total);
    }

    /// <summary>Pages an in-memory sequence (small lists such as channels or the provider catalog).</summary>
    public static PagedResult<T> ToPaged<T>(this IEnumerable<T> source, PageQuery q)
    {
        var page = q.NormalizedPage;
        var size = q.NormalizedPageSize;
        var list = source as IReadOnlyCollection<T> ?? source.ToList();
        return new PagedResult<T>(list.Skip((page - 1) * size).Take(size).ToList(), page, size, list.Count);
    }

    public static PagedResult<TOut> Map<TIn, TOut>(this PagedResult<TIn> page, Func<TIn, TOut> map) =>
        new(page.Items.Select(map).ToList(), page.Page, page.PageSize, page.Total);

    /// <summary>
    /// Applies <c>sortBy</c>/<c>sortDir</c> from a whitelist of sortable fields (never builds expressions from user input).
    /// No <c>sortBy</c>: the default field, in <c>sortDir</c> if given. An unknown <c>sortBy</c> falls back to the default
    /// field AND its default direction, because the direction was asked for a field we do not sort by.
    /// </summary>
    public static IQueryable<T> SortBy<T>(this IQueryable<T> query, PageQuery q,
        IReadOnlyDictionary<string, Func<IQueryable<T>, bool, IQueryable<T>>> fields, string defaultField, bool defaultDescending)
    {
        var (field, descending) = Resolve(q, fields, defaultField, defaultDescending);
        return fields[field](query, descending);
    }

    public static IEnumerable<T> SortBy<T>(this IEnumerable<T> source, PageQuery q,
        IReadOnlyDictionary<string, Func<T, object?>> fields, string defaultField, bool defaultDescending)
    {
        var (field, descending) = Resolve(q, fields, defaultField, defaultDescending);
        return descending ? source.OrderByDescending(fields[field]) : source.OrderBy(fields[field]);
    }

    private static (string Field, bool Descending) Resolve<TValue>(PageQuery q, IReadOnlyDictionary<string, TValue> fields,
        string defaultField, bool defaultDescending)
    {
        var requested = q.SortBy?.Trim();
        if (string.IsNullOrEmpty(requested)) return (defaultField, q.IsDescending(defaultDescending));   // ?sortDir= alone flips the default order
        return fields.ContainsKey(requested) ? (requested, q.IsDescending(false)) : (defaultField, defaultDescending);
    }

    /// <summary>One typed sort field for <see cref="SortBy{T}(IQueryable{T}, PageQuery, IReadOnlyDictionary{string, Func{IQueryable{T}, bool, IQueryable{T}}}, string, bool)"/>.</summary>
    public static Func<IQueryable<T>, bool, IQueryable<T>> By<T, TKey>(Expression<Func<T, TKey>> key) =>
        (source, descending) => descending ? source.OrderByDescending(key) : source.OrderBy(key);

    /// <summary>Case-insensitive dictionary for sort-field whitelists.</summary>
    public static Dictionary<string, TValue> Fields<TValue>(params (string Name, TValue Selector)[] fields) =>
        fields.ToDictionary(f => f.Name, f => f.Selector, StringComparer.OrdinalIgnoreCase);

    public static bool Has(this string? value, string term) =>
        value is not null && value.Contains(term, StringComparison.OrdinalIgnoreCase);
}
