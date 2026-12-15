namespace FinTrack.Web.Models;

public class CategoryBudgetViewModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#0d6efd";
    public decimal SpentAmount { get; set; }
    public decimal MonthlyLimit { get; set; }

    public decimal RemainingAmount => MonthlyLimit - SpentAmount;

    public decimal UsagePercentage =>
        MonthlyLimit > 0 ? Math.Round((SpentAmount / MonthlyLimit) * 100m, 1) : 0m;

    public int ProgressBarWidth =>
        (int)Math.Clamp(Math.Round(UsagePercentage), 0, 100);

    public bool IsOverLimit => MonthlyLimit > 0 && SpentAmount > MonthlyLimit;
}

public class DashboardViewModel
{
    public decimal TotalBalance { get; set; }
    public decimal MonthlyIncome { get; set; }
    public decimal MonthlyExpense { get; set; }
    public decimal NetMonthlyCashFlow => MonthlyIncome - MonthlyExpense;
    public int CurrentMonth { get; set; }
    public int CurrentYear { get; set; }
    public string CurrentMonthLabel { get; set; } = string.Empty;
    public List<Account> Accounts { get; set; } = new();
    public List<CategoryBudgetViewModel> CategoryBudgets { get; set; } = new();
    public List<Transaction> RecentTransactions { get; set; } = new();
}

public class TransactionFilterViewModel
{
    public int? AccountId { get; set; }
    public int? CategoryId { get; set; }
    public TransactionType? Type { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? SearchQuery { get; set; }

    public List<Transaction> Transactions { get; set; } = new();
    public decimal TotalIncome { get; set; }
    public decimal TotalExpense { get; set; }
}
