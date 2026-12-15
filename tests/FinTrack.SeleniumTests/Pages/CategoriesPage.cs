using OpenQA.Selenium;

namespace FinTrack.SeleniumTests.Pages;

public sealed class CategoriesPage : BasePage
{
    public CategoriesPage(IWebDriver driver, string baseUrl, string screenshotsDirectory)
        : base(driver, baseUrl, screenshotsDirectory)
    {
    }

    public CategoriesPage Open()
    {
        NavigateTo("/Categories");
        WaitForTestId("categories-title");
        return this;
    }

    public CategoriesPage OpenCreate()
    {
        NavigateTo("/Categories/Create");
        WaitForTestId("category-form");
        return this;
    }

    public void ClickCreateButton()
    {
        WaitForTestId("category-create-btn").Click();
        WaitForTestId("category-form");
    }

    public void CreateCategory(string name, string typeValue, string? monthlyLimit, string? colorHex = null)
    {
        OpenCreate();
        ClearAndType("category-name-input", name);
        SelectByValue("category-type-select", typeValue);
        if (!string.IsNullOrWhiteSpace(colorHex))
        {
            SetInputValueViaJs("category-color-input", colorHex);
        }

        ClearAndType("category-limit-input", monthlyLimit ?? string.Empty);
        WaitForTestId("category-submit-btn").Click();
        WaitForDocumentReady();
    }

    public void DeleteByName(string categoryName)
    {
        var row = FindCategoryRow(categoryName);
        row.FindElement(ByTestId("category-delete-btn")).Click();
        WaitForDocumentReady();
    }

    public bool HasCategory(string categoryName)
    {
        return Driver.FindElements(ByTestId("category-row"))
            .Any(r => string.Equals(r.GetAttribute("data-category-name"), categoryName, StringComparison.Ordinal));
    }

    public string GetCategoryLimitText(string categoryName)
    {
        var row = FindCategoryRow(categoryName);
        return row.FindElement(ByTestId("category-limit")).Text.Trim();
    }

    private IWebElement FindCategoryRow(string categoryName)
    {
        WaitForTestId("categories-table");
        var row = Driver.FindElements(ByTestId("category-row"))
            .FirstOrDefault(r => string.Equals(r.GetAttribute("data-category-name"), categoryName, StringComparison.Ordinal));

        return row ?? throw new NoSuchElementException($"Рядок категорії '{categoryName}' не знайдено у таблиці.");
    }
}
