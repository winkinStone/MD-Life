using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using MoldLifeSys.Shared.Common;

namespace MoldLifeSys.Web.Common;

/// <summary>
/// 全局异常处理中间件：统一返回 ApiResult JSON，按异常类型映射 HTTP 状态码。
/// 异常日志自动落盘（ILogger）。
/// </summary>
public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IHostEnvironment _env;

    private static readonly JsonSerializerOptions JsonOpt = new()
    {
        PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (AppException ex)
        {
            // 业务异常：不记 ERROR，记 INFO
            _logger.LogInformation(ex, "业务异常：{Message}", ex.Message);
            await WriteApiResult(ctx, ex.Code == 0 ? 200 : MapStatus(ex.Code), ex.Code, ex.Message, ex.Data);
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException ex)
        {
            _logger.LogError(ex, "数据库更新异常");
            var msg = ex.InnerException?.Message ?? ex.Message;
            await WriteApiResult(ctx, 400, 1, "数据保存失败：" + msg, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "未处理异常");
            var detail = _env.IsDevelopment() ? ex.ToString() : "服务端发生异常，请联系管理员";
            await WriteApiResult(ctx, 500, 500, detail, null);
        }
    }

    private static int MapStatus(int code)
        => code switch
        {
            400 => 400,
            401 => 401,
            403 => 403,
            404 => 404,
            _   => 200,  // 业务异常默认 200 返回，由 Code 区分
        };

    private static async Task WriteApiResult(HttpContext ctx, int httpStatus, int code, string message, object? data)
    {
        if (ctx.Response.HasStarted) return;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        ctx.Response.StatusCode = httpStatus;
        var result = new ApiResult { Code = code, Message = message, Data = data };
        var json = JsonSerializer.Serialize(result, JsonOpt);
        await ctx.Response.WriteAsync(json);
    }
}
