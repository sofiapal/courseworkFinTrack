using System.Globalization;
using FinTrack.Web.Models;
using FinTrack.Web.Repositories;

namespace FinTrack.Web.Services;

public class DashboardService : IDashboardService
{
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ITransactionRepository _transactionRepository;

    public DashboardService(
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository,
        ITransactionRepository transactionRepository)
    {
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
        _transactionRepository = transactionRepository;
    }

    public async Task<DashboardViewModel> GetDashboardDataAsync(int? year = null, int? month = null)
    {
        var targetYear = year ?? DateTime.Today.Year;
        var targetMonth = month ?? DateTime.Today.Month;

        var accounts = await _accountRepository.GetAllAsync() ?? new List<Account>();
        var categories = await _categoryRepository.GetAllAsync() ?? new List<Category>();
        var monthTransactions = await _transactionRepository.GetByMonthAsync(targetYear, targetMonth) ?? new List<Transaction>();
        var allTransactions = await _transactionRepository.GetAllAsync() ?? new List<Transaction>();

        var ukCulture = new CultureInfo("uk-UA");
        var monthDate = new DateTime(targetYear, targetMonth, 1);
        var monthLabel = ukCulture.TextInfo.ToTitleCase(monthDate.ToString("MMMM yyyy", ukCulture));

        var budgets = categories
            .Where(c => c.Type == TransactionType.Expense && c.MonthlyLimit.HasValue && c.MonthlyLimit.Value > 0)
            .Select(c =>
            {
                var spent = monthTransactions
                    .Where(t => t.CategoryId == c.Id && t.Type == TransactionType.Expense)
                    .Sum(t => t.Amount);

                return new CategoryBudgetViewModel
                {
                    CategoryId = c.Id,
                    CategoryName = c.Name,
                    ColorHex = c.ColorHex,
                    MonthlyLimit = c.MonthlyLimit!.Value,
                    SpentAmount = spent
                };
            })
            .OrderByDescending(b => b.UsagePercentage)
            .ToList();

        return new DashboardViewModel
        {
            TotalBalance = accounts.Sum(a => a.Balance),
            MonthlyIncome = monthTransactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount),
            MonthlyExpense = monthTransactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount),
            CurrentYear = targetYear,
            CurrentMonth = targetMonth,
            CurrentMonthLabel = monthLabel,
            Accounts = accounts,
            CategoryBudgets = budgets,
            RecentTransactions = allTransactions
                .OrderByDescending(t => t.Date)
                .ThenByDescending(t => t.Id)
                .Take(8)
                .ToList()
        };
    }
}
