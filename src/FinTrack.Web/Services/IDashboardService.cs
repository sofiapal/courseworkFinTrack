using FinTrack.Web.Models;

namespace FinTrack.Web.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetDashboardDataAsync(int? year = null, int? month = null);
}
