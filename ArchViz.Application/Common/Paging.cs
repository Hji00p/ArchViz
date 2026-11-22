namespace ArchViz.Application.Common;

/// <summary>Page number starts at 1. Page size is limited so one request cannot load everything.</summary>
public sealed record PageRequest
{
    public const int DefaultSize = 20;
    public const int MaxSize = 100;

    public int Page { get; }
    public int Size { get; }

    public PageRequest(int? page, int? size)
    {
        Page = Math.Max(page ?? 1, 1);
        Size = Math.Clamp(size ?? DefaultSize, 1, MaxSize);
    }

    public int Skip => (Page - 1) * Size;
}

public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
