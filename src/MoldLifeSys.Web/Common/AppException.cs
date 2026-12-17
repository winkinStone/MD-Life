namespace MoldLifeSys.Web.Common;

/// <summary>业务异常（HTTP 200 但 Code != 0）。</summary>
public class AppException : Exception
{
    public int Code { get; }
    public new object? Data { get; }

    public AppException(string message, int code = 1, object? data = null) : base(message)
    {
        Code = code;
        Data = data;
    }
}

/// <summary>未授权异常（HTTP 401）。</summary>
public class UnauthorizedException : AppException
{
    public UnauthorizedException(string message = "未登录或登录已过期") : base(message, 401) { }
}

/// <summary>权限不足异常（HTTP 403）。</summary>
public class ForbiddenException : AppException
{
    public ForbiddenException(string message = "权限不足") : base(message, 403) { }
}

/// <summary>资源不存在异常（HTTP 404）。</summary>
public class NotFoundException : AppException
{
    public NotFoundException(string message = "资源不存在") : base(message, 404) { }
}

/// <summary>参数校验失败异常（HTTP 400）。</summary>
public class BadRequestException : AppException
{
    public BadRequestException(string message = "请求参数无效") : base(message, 400) { }
}
