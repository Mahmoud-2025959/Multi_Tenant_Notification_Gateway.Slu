using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace NotificationGateway.Application.Common;

/// <summary>Paging envelope returned by every list endpoint.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int Total)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}
