using ClosedXML.Excel;
using MoldLifeSys.Shared.Dtos;
using MoldLifeSys.Shared.Constants;

namespace MoldLifeSys.Web.Services;

public interface IExcelExporter
{
    Task<byte[]> ExportMoldsAsync(List<MoldDetailDto> list);
    Task<byte[]> ExportOperationLogsAsync(List<OperationLogDto> list);
    Task<byte[]> ExportLoginLogsAsync(List<LoginLogDto> list);
    Task<byte[]> ExportMachineInUseAsync(List<MachineInUseDto> list);
    Task<byte[]> ExportUsersAsync(List<UserListItemDto> list);
}

public class ExcelExporter : IExcelExporter
{
    public Task<byte[]> ExportMoldsAsync(List<MoldDetailDto> list)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("模具列表");
        var headers = new[]
        {
            "工程编号", "模具名称", "出厂日期", "制造公司", "正负极", "模具分类",
            "当前状态", "总使用次数(万次)", "前次使用次数(万次)", "当前机台号",
            "累计上机次数", "累计下机次数", "累计返修次数", "备注", "建档时间"
        };
        WriteHeader(ws, headers);
        for (int i = 0; i < list.Count; i++)
        {
            var r = ws.Row(i + 2);
            var m = list[i];
            r.Cell(1).Value = m.ProjectCode;
            r.Cell(2).Value = m.MoldName;
            r.Cell(3).Value = m.FactoryDate.ToString("yyyy-MM-dd");
            r.Cell(4).Value = m.ManufacturerName ?? "";
            r.Cell(5).Value = m.PolarityName ?? "";
            r.Cell(6).Value = m.CategoryName ?? "";
            r.Cell(7).Value = m.CurrentStatusName;
            r.Cell(8).Value = m.TotalUsageCount;
            r.Cell(9).Value = m.LastUsageCount;
            r.Cell(10).Value = m.CurrentMachineNo ?? "";
            r.Cell(11).Value = m.TotalOnMachineCount;
            r.Cell(12).Value = m.TotalOffMachineCount;
            r.Cell(13).Value = m.TotalRepairCount;
            r.Cell(14).Value = m.Remark ?? "";
            r.Cell(15).Value = m.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
        }
        ws.Columns().AdjustToContents(1, headers.Length);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    public Task<byte[]> ExportOperationLogsAsync(List<OperationLogDto> list)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("操作履历");
        var headers = new[]
        {
            "操作时间", "工程编号", "操作类型", "状态变更前", "状态变更后",
            "本次使用次数(万次)", "机台号", "操作人账号", "操作人姓名", "IP地址", "备注"
        };
        WriteHeader(ws, headers);
        for (int i = 0; i < list.Count; i++)
        {
            var r = ws.Row(i + 2);
            var x = list[i];
            r.Cell(1).Value = x.OperatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            r.Cell(2).Value = x.ProjectCode ?? "";
            r.Cell(3).Value = x.OperationType;
            r.Cell(4).Value = x.StatusFromName ?? "";
            r.Cell(5).Value = x.StatusToName ?? "";
            r.Cell(6).Value = x.UsageCount.HasValue ? x.UsageCount.Value.ToString() : "";
            r.Cell(7).Value = x.MachineNo ?? "";
            r.Cell(8).Value = x.OperatorAccount ?? "";
            r.Cell(9).Value = x.OperatorName ?? "";
            r.Cell(10).Value = x.IPAddress ?? "";
            r.Cell(11).Value = x.Remark ?? "";
        }
        ws.Columns().AdjustToContents(1, headers.Length);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    public Task<byte[]> ExportLoginLogsAsync(List<LoginLogDto> list)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("登录审计");
        var headers = new[] { "时间", "账号", "类型", "是否成功", "IP地址", "备注" };
        WriteHeader(ws, headers);
        for (int i = 0; i < list.Count; i++)
        {
            var r = ws.Row(i + 2);
            var x = list[i];
            r.Cell(1).Value = x.OperatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            r.Cell(2).Value = x.Account;
            r.Cell(3).Value = x.LoginType;
            r.Cell(4).Value = x.IsSuccess ? "成功" : "失败";
            r.Cell(5).Value = x.IPAddress ?? "";
            r.Cell(6).Value = x.Remark ?? "";
        }
        ws.Columns().AdjustToContents(1, headers.Length);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    public Task<byte[]> ExportMachineInUseAsync(List<MachineInUseDto> list)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("机台在位");
        var headers = new[] { "机台号", "模具唯一码", "模具名称", "上机时间", "累计使用次数(万次)" };
        WriteHeader(ws, headers);
        for (int i = 0; i < list.Count; i++)
        {
            var r = ws.Row(i + 2);
            var x = list[i];
            r.Cell(1).Value = x.MachineNo;
            r.Cell(2).Value = x.ProjectCode;
            r.Cell(3).Value = x.MoldName;
            r.Cell(4).Value = x.OnMachineTime.HasValue ? x.OnMachineTime.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "";
            r.Cell(5).Value = x.TotalUsageCount;
        }
        ws.Columns().AdjustToContents(1, headers.Length);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    public Task<byte[]> ExportUsersAsync(List<UserListItemDto> list)
    {
        using var wb = new XLWorkbook();
        var ws = wb.AddWorksheet("用户列表");
        var headers = new[] { "账号", "用户名", "角色", "是否启用", "备注", "建档时间", "最近登录" };
        WriteHeader(ws, headers);
        for (int i = 0; i < list.Count; i++)
        {
            var r = ws.Row(i + 2);
            var x = list[i];
            r.Cell(1).Value = x.Account;
            r.Cell(2).Value = x.UserName;
            r.Cell(3).Value = x.RoleName;
            r.Cell(4).Value = x.IsEnabled ? "启用" : "禁用";
            r.Cell(5).Value = x.Remark ?? "";
            r.Cell(6).Value = x.CreatedAt.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
            r.Cell(7).Value = x.LastLoginAt.HasValue ? x.LastLoginAt.Value.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : "";
        }
        ws.Columns().AdjustToContents(1, headers.Length);
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return Task.FromResult(ms.ToArray());
    }

    private static void WriteHeader(IXLWorksheet ws, params string[] headers)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            var c = ws.Cell(1, i + 1);
            c.Value = headers[i];
            c.Style.Font.Bold = true;
            c.Style.Fill.BackgroundColor = XLColor.LightGray;
        }
        ws.Row(1).Height = 20;
    }
}
