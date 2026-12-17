namespace MoldLifeSys.Shared.Common;

/// <summary>分页查询结果。</summary>
public class PagedResult<T>
{
    /// <summary>当前页码（从 1 开始）。</summary>
    public int PageIndex { get; set; }

    /// <summary>每页大小。</summary>
    public int PageSize { get; set; }

    /// <summary>总记录数。</summary>
    public long Total { get; set; }

    /// <summary>总页数。</summary>
    public long TotalPages => PageSize <= 0 ? 0 : (Total + PageSize - 1) / PageSize;

    /// <summary>当前页数据。</summary>
    public List<T> Items { get; set; } = new();
}
