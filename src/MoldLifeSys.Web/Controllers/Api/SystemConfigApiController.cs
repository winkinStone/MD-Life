using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/config")]
[Authorize]
public class SystemConfigApiController : ControllerBase
{
    private readonly ISystemConfigService _cfg;
    private readonly ICurrentUserAccessor _user;
    public SystemConfigApiController(ISystemConfigService cfg, ICurrentUserAccessor user) { _cfg = cfg; _user = user; }

    [HttpGet("all")]
    public async Task<ApiResult<Dictionary<string, string>>> All()
    {
        _user.RequireAdmin();
        return ApiResult<Dictionary<string, string>>.Ok(await _cfg.GetAllAsync());
    }

    [HttpGet("get/{key}")]
    public async Task<ApiResult<string?>> Get([FromRoute] string key)
    {
        _user.RequireAdmin();
        return ApiResult<string?>.Ok(await _cfg.GetAsync(key));
    }

    [HttpPost("set")]
    public async Task<ApiResult> Set([FromBody] SystemConfigSaveRequest req)
    {
        _user.RequireAdmin();
        await _cfg.SetAsync(req.ConfigKey, req.ConfigValue, req.Remark);
        return ApiResult.Ok(msg: "配置已保存");
    }

    [HttpGet("business-rules")]
    public async Task<ApiResult<object>> GetBusinessRules()
        => ApiResult<object>.Ok(await _cfg.GetBusinessRulesAsync());

    [HttpGet("qrcode")]
    public async Task<ApiResult<object>> GetQrCodeConfig()
        => ApiResult<object>.Ok(await _cfg.GetQrCodeConfigAsync());
}
