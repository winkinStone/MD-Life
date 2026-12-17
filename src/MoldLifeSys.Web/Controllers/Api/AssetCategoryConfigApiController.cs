using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/asset-category-config")]
[Authorize]
public class AssetCategoryConfigApiController : ControllerBase
{
    private readonly IAssetCategoryConfigService _svc;

    public AssetCategoryConfigApiController(IAssetCategoryConfigService svc) => _svc = svc;

    [HttpGet]
    public async Task<ApiResult<List<AssetCategoryConfigDto>>> List()
    {
        var list = await _svc.ListAllAsync();
        return ApiResult<List<AssetCategoryConfigDto>>.Ok(list);
    }

    [HttpGet("{id:int}")]
    public async Task<ApiResult<AssetCategoryConfigDto?>> GetById([FromRoute] int id)
    {
        var dto = await _svc.GetByIdAsync(id);
        return ApiResult<AssetCategoryConfigDto?>.Ok(dto, msg: dto is null ? "未找到配置" : "操作成功");
    }

    [HttpPost("save")]
    public async Task<ApiResult<int>> Save([FromBody] AssetCategoryConfigSaveRequest req)
    {
        var id = await _svc.SaveAsync(req);
        return ApiResult<int>.Ok(id);
    }

    [HttpPost("{id:int}/delete")]
    public async Task<ApiResult<bool>> Delete([FromRoute] int id)
    {
        await _svc.DeleteAsync(id);
        return ApiResult<bool>.Ok(true);
    }
}
