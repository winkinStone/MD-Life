using MoldLifeSys.Shared.Dtos;

namespace MoldLifeSys.Web.Services;

/// <summary>
/// 机台在位查询服务（委托 MoldService 实现）。
/// 单独抽出接口便于按需注入与扩展。
/// </summary>
public interface IMachineService
{
    Task<List<MachineInUseDto>> ListInUseAsync(string? machineNo);
    Task<List<MachineInUseDto>> FindByMoldAsync(string projectCode);
}

public class MachineService : IMachineService
{
    private readonly IMoldService _mold;
    public MachineService(IMoldService mold) => _mold = mold;

    public Task<List<MachineInUseDto>> ListInUseAsync(string? machineNo)
        => _mold.ListInUseByMachineAsync(machineNo);

    public Task<List<MachineInUseDto>> FindByMoldAsync(string projectCode)
        => _mold.FindMachineByMoldAsync(projectCode);
}
