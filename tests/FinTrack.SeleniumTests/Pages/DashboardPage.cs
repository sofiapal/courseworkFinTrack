using OpenQA.Selenium;

namespace FinTrack.SeleniumTests.Pages;

public sealed class DashboardPage : BasePage
{
    public DashboardPage(IWebDriver driver, string baseUrl, string screenshotsDirectory)
        : base(driver, baseUrl, screenshotsDirectory)
    {
    }

    public DashboardPage Open()
    {
        NavigateTo("/");
        WaitForTestId("dashboard-title");
        return this;
    }

    public string GetTitle() => WaitForTestId("dashboard-title").Text.Trim();
    public string GetTotalBalanceText() => WaitForTestId("kpi-total-balance-value").Text.Trim();
    public string GetMonthlyIncomeText() => WaitForTestId("kpi-monthly-income-value").Text.Trim();
    public string GetMonthlyExpenseText() => WaitForTestId("kpi-monthly-expense-value").Text.Trim();
    public string GetNetCashFlowText() => WaitForTestId("kpi-net-cashflow-value").Text.Trim();

    public int GetBudgetItemsCount() => Driver.FindElements(ByTestId("budget-item")).Count;
    public int GetBudgetProgressBarsCount() => Driver.FindElements(ByTestId("budget-progress-bar")).Count;
    public int GetAccountsCount() => Driver.FindElements(ByTestId("dashboard-account-item")).Count;
    public int GetRecentTransactionsCount() => Driver.FindElements(ByTestId("dashboard-transaction-row")).Count;

    public bool HasOverLimitBadgeForCategory(string categoryName)
    {
        var items = Driver.FindElements(ByTestId("budget-item"));
        var target = items.FirstOrDefault(item =>
            string.Equals(item.GetAttribute("data-category-name"), categoryName, StringComparison.Ordinal));

        if (target == null)
        {
            return false;
        }

        return target.FindElements(ByTestId("budget-overlimit-badge")).Any(b => b.Displayed);
    }
}
