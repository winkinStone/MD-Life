namespace MoldLifeSys.Shared.Common;

/// <summary>
/// 统一 API 响应格式（标准 JSON 结构：状态码、提示信息、业务数据）。
/// </summary>
public class ApiResult
{
    /// <summary>状态码：0 表示成功，非 0 表示失败/业务错误。</summary>
    public int Code { get; set; }

    /// <summary>提示信息。</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>业务数据。</summary>
    public object? Data { get; set; }

    /// <summary>服务器时间戳（UTC ISO 8601）。</summary>
    public DateTime ServerTime { get; set; } = DateTime.UtcNow;

    public static ApiResult Ok(object? data = null, string msg = "操作成功")
        => new() { Code = 0, Message = msg, Data = data };

    public static ApiResult Fail(string msg, int code = 1, object? data = null)
        => new() { Code = code, Message = msg, Data = data };
}

/// <summary>泛型版本，便于强类型返回。</summary>
public class ApiResult<T>
{
    public int Code { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
    public DateTime ServerTime { get; set; } = DateTime.UtcNow;

    public static ApiResult<T> Ok(T? data, string msg = "操作成功")
        => new() { Code = 0, Message = msg, Data = data };

    public static ApiResult<T> Fail(string msg, int code = 1)
        => new() { Code = code, Message = msg, Data = default };
}
