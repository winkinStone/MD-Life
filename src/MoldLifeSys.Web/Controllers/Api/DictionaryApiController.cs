using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MoldLifeSys.Shared.Common;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Services;

namespace MoldLifeSys.Web.Controllers.Api;

[ApiController]
[Route("api/dict")]
[Authorize]
public class DictionaryApiController : ControllerBase
{
    private readonly IDictionaryService _dict;
    private readonly ICurrentUserAccessor _user;

    public DictionaryApiController(IDictionaryService dict, ICurrentUserAccessor user)
    {
        _dict = dict; _user = user;
    }

    [HttpGet("{dictType}")]
    public async Task<ApiResult<List<DictionaryDto>>> ListByType([FromRoute] string dictType)
        => ApiResult<List<DictionaryDto>>.Ok(await _dict.ListByTypeAsync(dictType));

    [HttpGet("all-grouped")]
    public async Task<ApiResult<Dictionary<string, List<DictionaryDto>>>> ListAll()
        => ApiResult<Dictionary<string, List<DictionaryDto>>>.Ok(await _dict.ListAllGroupedAsync());

    [HttpGet("detail/{id:int}")]
    public async Task<ApiResult<DictionaryDto?>> GetById([FromRoute] int id)
        => ApiResult<DictionaryDto?>.Ok(await _dict.GetByIdAsync(id));

    [HttpPost("save")]
    public async Task<ApiResult<int>> Save([FromBody] DictionarySaveRequest req)
    {
        _user.RequireAdmin();
        var id = await _dict.SaveAsync(req);
        return ApiResult<int>.Ok(id);
    }

    [HttpPost("{id:int}/delete")]
    public async Task<ApiResult> Delete([FromRoute] int id)
    {
        _user.RequireAdmin();
        await _dict.DeleteAsync(id);
        return ApiResult.Ok(msg: "字典项已删除");
    }
}
