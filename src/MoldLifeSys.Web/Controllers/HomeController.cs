using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Web.Models;

namespace MoldLifeSys.Web.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly MoldLifeDbContext _db;

    public HomeController(ILogger<HomeController> logger, MoldLifeDbContext db)
    {
        _logger = logger; _db = db;
    }

    [Authorize]
    public async Task<IActionResult> Index()
    {
        var statusGroups = await _db.Molds.AsNoTracking()
            .GroupBy(x => x.CurrentStatus)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
        var stats = new Dictionary<int, int>();
        foreach (var s in statusGroups) stats[s.Status] = s.Count;
        var total = stats.Values.Sum();

        var recentLogs = await _db.OperationLogs.AsNoTracking()
            .OrderByDescending(x => x.OperatedAt)
            .Take(10)
            .Select(x => new { x.OperatedAt, x.ProjectCode, x.OperationType, x.OperatorName, x.Remark })
            .ToListAsync();

        ViewBag.Stats = stats;
        ViewBag.Total = total;
        ViewBag.RecentLogs = recentLogs;
        return View();
    }

    [Authorize]
    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
