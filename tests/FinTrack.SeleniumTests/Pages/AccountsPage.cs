using OpenQA.Selenium;

namespace FinTrack.SeleniumTests.Pages;

public sealed class AccountsPage : BasePage
{
    public AccountsPage(IWebDriver driver, string baseUrl, string screenshotsDirectory)
        : base(driver, baseUrl, screenshotsDirectory)
    {
    }

    public AccountsPage Open()
    {
        NavigateTo("/Accounts");
        WaitForTestId("accounts-title");
        return this;
    }

    public AccountsPage OpenCreate()
    {
        NavigateTo("/Accounts/Create");
        WaitForTestId("account-form");
        return this;
    }

    public void ClickCreateButton()
    {
        WaitForTestId("account-create-btn").Click();
        WaitForTestId("account-form");
    }

    public void FillAndSubmitAccountForm(string name, string typeValue, string currencyValue, string balance)
    {
        ClearAndType("account-name-input", name);
        SelectByValue("account-type-select", typeValue);
        SelectByValue("account-currency-select", currencyValue);
        ClearAndType("account-balance-input", balance);
        WaitForTestId("account-submit-btn").Click();
        WaitForDocumentReady();
    }

    public void CreateAccount(string name, string typeValue, string currencyValue, string balance)
    {
        OpenCreate();
        FillAndSubmitAccountForm(name, typeValue, currencyValue, balance);
    }

    public void OpenEditByName(string accountName)
    {
        var row = FindAccountRow(accountName);
        row.FindElement(ByTestId("account-edit-btn")).Click();
        WaitForTestId("account-form");
    }

    public void SubmitEditForm(string newName, string newBalance)
    {
        ClearAndType("account-name-input", newName);
        ClearAndType("account-balance-input", newBalance);
        WaitForTestId("account-submit-btn").Click();
        WaitForDocumentReady();
    }

    public void DeleteByName(string accountName)
    {
        var row = FindAccountRow(accountName);
        row.FindElement(ByTestId("account-delete-btn")).Click();
        WaitForDocumentReady();
    }

    public bool HasAccount(string accountName)
    {
        return Driver.FindElements(ByTestId("account-row"))
            .Any(r => string.Equals(r.GetAttribute("data-account-name"), accountName, StringComparison.Ordinal));
    }

    public decimal GetAccountBalance(string accountName)
    {
        var row = FindAccountRow(accountName);
        var text = row.FindElement(ByTestId("account-balance")).Text.Trim();
        return ParseMoney(text);
    }

    private IWebElement FindAccountRow(string accountName)
    {
        WaitForTestId("accounts-table");
        var row = Driver.FindElements(ByTestId("account-row"))
            .FirstOrDefault(r => string.Equals(r.GetAttribute("data-account-name"), accountName, StringComparison.Ordinal));

        return row ?? throw new NoSuchElementException($"Рядок рахунку '{accountName}' не знайдено у таблиці.");
    }
}
