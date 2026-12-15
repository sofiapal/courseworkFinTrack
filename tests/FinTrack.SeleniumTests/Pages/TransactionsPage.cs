using OpenQA.Selenium;

namespace FinTrack.SeleniumTests.Pages;

public sealed class TransactionsPage : BasePage
{
    public TransactionsPage(IWebDriver driver, string baseUrl, string screenshotsDirectory)
        : base(driver, baseUrl, screenshotsDirectory)
    {
    }

    public TransactionsPage Open()
    {
        NavigateTo("/Transactions");
        WaitForTestId("transactions-title");
        return this;
    }

    public TransactionsPage OpenCreate()
    {
        NavigateTo("/Transactions/Create");
        WaitForTestId("transaction-form");
        return this;
    }

    public void CreateTransaction(
        string typeValue,
        string accountName,
        string categoryName,
        string amount,
        string description,
        string? dateIso = null)
    {
        OpenCreate();
        SelectByValue("transaction-type-select", typeValue);
        if (!string.IsNullOrWhiteSpace(dateIso))
        {
            SetInputValueViaJs("transaction-date-input", dateIso);
        }

        SelectByText("transaction-account-select", accountName);
        SelectByText("transaction-category-select", categoryName);
        ClearAndType("transaction-amount-input", amount);
        ClearAndType("transaction-description-input", description);
        WaitForTestId("transaction-submit-btn").Click();
        WaitForDocumentReady();
    }

    public void ApplyFilter(
        string? accountName = null,
        string? categoryName = null,
        string? typeValue = null,
        string? searchQuery = null)
    {
        WaitForTestId("transaction-filter-form");

        if (!string.IsNullOrWhiteSpace(accountName))
        {
            SelectByText("filter-account-select", accountName);
        }

        if (!string.IsNullOrWhiteSpace(categoryName))
        {
            SelectByText("filter-category-select", categoryName);
        }

        if (typeValue != null)
        {
            SelectByValue("filter-type-select", typeValue);
        }

        if (searchQuery != null)
        {
            ClearAndType("filter-search-input", searchQuery);
        }

        WaitForTestId("filter-submit-btn").Click();
        WaitForDocumentReady();
    }

    public int GetRowsCount() => Driver.FindElements(ByTestId("transaction-row")).Count;

    public bool HasTransactionWithDescription(string description)
    {
        return Driver.FindElements(ByTestId("transaction-row"))
            .Any(r => r.FindElement(ByTestId("transaction-description")).Text.Contains(description, StringComparison.Ordinal));
    }

    public void DeleteTransactionByDescription(string description)
    {
        WaitForTestId("transactions-table");
        var row = Driver.FindElements(ByTestId("transaction-row"))
            .FirstOrDefault(r => r.FindElement(ByTestId("transaction-description")).Text.Contains(description, StringComparison.Ordinal));

        if (row == null)
        {
            throw new NoSuchElementException($"Транзакцію з описом '{description}' не знайдено.");
        }

        row.FindElement(ByTestId("transaction-delete-btn")).Click();
        WaitForDocumentReady();
    }
}
