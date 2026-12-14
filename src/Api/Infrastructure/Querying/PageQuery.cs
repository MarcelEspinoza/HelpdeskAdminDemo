using System.ComponentModel.DataAnnotations;

namespace HelpdeskAdmin.Api.Infrastructure.Querying;

public record PageQuery
{
    public const int MaxPageSize = 100;

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = 20;

    [StringLength(100)]
    public string? Search { get; init; }

    [StringLength(30)]
    public string? SortBy { get; init; }

    public SortDirection? SortDirection { get; init; }

    public string? NormalizedSearch => string.IsNullOrWhiteSpace(Search) ? null : Search.Trim();

    public string? NormalizedSortBy => string.IsNullOrWhiteSpace(SortBy) ? null : SortBy.Trim().ToLowerInvariant();

    public bool IsDescendingOr(bool defaultDescending) =>
        SortDirection is null ? defaultDescending : SortDirection == Querying.SortDirection.Desc;
}
