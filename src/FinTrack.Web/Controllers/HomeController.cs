using System.Diagnostics;
using FinTrack.Web.Models;
using FinTrack.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Web.Controllers;

public class HomeController : Controller
{
    private readonly IDashboardService _dashboardService;

    public HomeController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? year = null, int? month = null)
    {
        var viewModel = await _dashboardService.GetDashboardDataAsync(year, month);
        return View(viewModel);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext?.TraceIdentifier ?? "unknown" });
    }
}
