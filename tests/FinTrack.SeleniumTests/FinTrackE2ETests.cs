using FinTrack.SeleniumTests.Fixtures;
using FinTrack.SeleniumTests.Pages;

namespace FinTrack.SeleniumTests;

[Collection("Selenium")]
public sealed class FinTrackE2ETests
{
    private readonly DashboardPage _dashboard;
    private readonly AccountsPage _accounts;
    private readonly CategoriesPage _categories;
    private readonly TransactionsPage _transactions;

    public FinTrackE2ETests(WebServerFixture fixture)
    {
        _dashboard = new DashboardPage(fixture.Driver, fixture.BaseUrl, fixture.ScreenshotsDirectory);
        _accounts = new AccountsPage(fixture.Driver, fixture.BaseUrl, fixture.ScreenshotsDirectory);
        _categories = new CategoriesPage(fixture.Driver, fixture.BaseUrl, fixture.ScreenshotsDirectory);
        _transactions = new TransactionsPage(fixture.Driver, fixture.BaseUrl, fixture.ScreenshotsDirectory);
    }

    // ==================== ПОЗИТИВНІ СЦЕНАРІЇ (7) ====================

    [Fact]
    public void Positive_01_Dashboard_DisplaysKpiCardsAndBudgetProgressBars()
    {
        // Arrange & Act
        _dashboard.Open();

        // Assert
        Assert.Equal("Фінансовий огляд", _dashboard.GetTitle());
        Assert.Contains("₴", _dashboard.GetTotalBalanceText());
        Assert.Contains("₴", _dashboard.GetMonthlyIncomeText());
        Assert.Contains("₴", _dashboard.GetMonthlyExpenseText());
        Assert.Contains("₴", _dashboard.GetNetCashFlowText());

        Assert.True(_dashboard.GetBudgetItemsCount() >= 4, "Очікується щонайменше 4 категорії з місячними лімітами.");
        Assert.True(_dashboard.GetBudgetProgressBarsCount() >= 4, "Очікуються прогрес-бари бюджетів.");
        Assert.True(_dashboard.GetAccountsCount() >= 3, "Очікується щонайменше 3 стартові рахунки.");
        Assert.True(_dashboard.GetRecentTransactionsCount() >= 1, "Очікуються останні транзакції.");

        var screenshotPath = _dashboard.SaveScreenshot("ui_dashboard.png");
        Assert.True(File.Exists(screenshotPath));
    }

    [Fact]
    public void Positive_02_Accounts_CreateAccount_AddsToListAndShowsSuccess()
    {
        // Arrange
        const string accountName = "Картка ПриватБанк";

        // Act
        _accounts.CreateAccount(accountName, "Card", "UAH", "12500");

        // Assert
        Assert.True(_accounts.HasSuccessAlert(), "Очікується повідомлення про успішне створення рахунку.");
        Assert.True(_accounts.HasAccount(accountName), "Новий рахунок має відображатися у таблиці.");
        Assert.Equal(12500m, _accounts.GetAccountBalance(accountName));

        var screenshotPath = _accounts.SaveScreenshot("ui_accounts.png");
        Assert.True(File.Exists(screenshotPath));
    }

    [Fact]
    public void Positive_03_Accounts_EditAccount_UpdatesNameAndBalance()
    {
        // Arrange
        const string originalName = "Тимчасовий гаманець";
        const string updatedName = "Оновлений гаманець";
        _accounts.CreateAccount(originalName, "Cash", "UAH", "1000");
        Assert.True(_accounts.HasAccount(originalName));

        // Act
        _accounts.OpenEditByName(originalName);
        _accounts.SubmitEditForm(updatedName, "2750.50");

        // Assert
        Assert.True(_accounts.HasSuccessAlert(), "Очікується повідомлення про успішне оновлення рахунку.");
        Assert.False(_accounts.HasAccount(originalName));
        Assert.True(_accounts.HasAccount(updatedName));
        Assert.Equal(2750.50m, _accounts.GetAccountBalance(updatedName));
    }

    [Fact]
    public void Positive_04_Categories_CreateWithMonthlyLimit_AppearsInList()
    {
        // Arrange
        const string categoryName = "Медицина";

        // Act
        _categories.CreateCategory(categoryName, "Expense", "3500", "#e83e8c");

        // Assert
        Assert.True(_categories.HasSuccessAlert(), "Очікується повідомлення про створення категорії.");
        Assert.True(_categories.HasCategory(categoryName));
        Assert.Contains("3", _categories.GetCategoryLimitText(categoryName));
        Assert.Contains("500", _categories.GetCategoryLimitText(categoryName));

        var screenshotPath = _categories.SaveScreenshot("ui_categories.png");
        Assert.True(File.Exists(screenshotPath));
    }

    [Fact]
    public void Positive_05_Transactions_AddIncome_IncreasesAccountBalance()
    {
        // Arrange
        const string accountName = "Рахунок доходу E2E";
        _accounts.CreateAccount(accountName, "Card", "UAH", "5000");
        Assert.Equal(5000m, _accounts.GetAccountBalance(accountName));

        // Act
        _transactions.CreateTransaction(
            typeValue: "Income",
            accountName: accountName,
            categoryName: "Зарплата",
            amount: "2500",
            description: "Премія за успішний реліз");

        // Assert
        Assert.True(_transactions.HasSuccessAlert(), "Очікується повідомлення про додавання доходу.");
        _accounts.Open();
        Assert.Equal(7500m, _accounts.GetAccountBalance(accountName));
    }

    [Fact]
    public void Positive_06_Transactions_AddExpenseOverLimit_ShowsBudgetWarning()
    {
        // Arrange
        const string categoryName = "Освіта та курси";
        const string accountName = "Рахунок бюджету E2E";
        _categories.CreateCategory(categoryName, "Expense", "1000", "#0d6efd");
        _accounts.CreateAccount(accountName, "Card", "UAH", "10000");

        // Act
        _transactions.CreateTransaction(
            typeValue: "Expense",
            accountName: accountName,
            categoryName: categoryName,
            amount: "1500",
            description: "Онлайн-курс тестування Selenium");

        // Assert
        Assert.True(_transactions.HasSuccessAlert(), "Транзакція понад ліміт все одно має зберегтися.");
        Assert.True(_transactions.HasWarningAlert(), "Має відобразитися банер бюджетного попередження (BudgetWarning).");
        var warningText = _transactions.GetWarningAlertText();
        Assert.Contains(categoryName, warningText);

        var warningShot = _transactions.SaveScreenshot("selenium_budget_warning.png");
        Assert.True(File.Exists(warningShot));

        // Перевіряємо індикатор перевищення ліміту на дашборді
        _dashboard.Open();
        Assert.True(_dashboard.HasOverLimitBadgeForCategory(categoryName),
            "На дашборді має з'явитися бейдж перевищення ліміту для категорії.");
    }

    [Fact]
    public void Positive_07_Transactions_FilterAndDelete_RevertsAccountBalance()
    {
        // Arrange
        const string accountName = "Рахунок фільтрації E2E";
        const string uniqueDescription = "Квиток Укрзалізниця #FILTER77";
        _accounts.CreateAccount(accountName, "Card", "UAH", "4000");

        _transactions.CreateTransaction(
            typeValue: "Expense",
            accountName: accountName,
            categoryName: "Транспорт",
            amount: "850",
            description: uniqueDescription);

        // Зберігаємо скріншот повного журналу транзакцій
        _transactions.Open();
        var fullListShot = _transactions.SaveScreenshot("ui_transactions.png");
        Assert.True(File.Exists(fullListShot));

        // Переконуємося, що баланс списався до 3150
        _accounts.Open();
        Assert.Equal(3150m, _accounts.GetAccountBalance(accountName));

        // Act: фільтрація
        _transactions.Open();
        _transactions.ApplyFilter(accountName: accountName, typeValue: "Expense", searchQuery: "#FILTER77");

        // Assert: знайдено рівно 1 запис
        Assert.Equal(1, _transactions.GetRowsCount());
        Assert.True(_transactions.HasTransactionWithDescription(uniqueDescription));

        var filteredShot = _transactions.SaveScreenshot("selenium_transactions_filtered.png");
        Assert.True(File.Exists(filteredShot));

        // Act: видалення транзакції
        _transactions.DeleteTransactionByDescription(uniqueDescription);

        // Assert: успішне видалення і відкат балансу до 4000
        Assert.True(_transactions.HasSuccessAlert());
        _accounts.Open();
        Assert.Equal(4000m, _accounts.GetAccountBalance(accountName));
    }

    // ==================== НЕГАТИВНІ СЦЕНАРІЇ (5) ====================

    [Fact]
    public void Negative_01_Accounts_EmptyNameOrNegativeBalance_ShowsValidationError()
    {
        // Act 1: порожня назва рахунку
        _accounts.CreateAccount("", "Card", "UAH", "100");

        // Assert 1
        Assert.True(_accounts.HasErrorAlert(), "Очікується помилка валідації для порожньої назви рахунку.");

        // Act 2: від'ємний початковий баланс
        _accounts.CreateAccount("Невалідний рахунок", "Card", "UAH", "-500");

        // Assert 2
        Assert.True(_accounts.HasErrorAlert(), "Очікується помилка валідації для від'ємного балансу.");
        var validationShot = _accounts.SaveScreenshot("selenium_validation_error.png");
        Assert.True(File.Exists(validationShot));
    }

    [Fact]
    public void Negative_02_Categories_DuplicateNameCaseInsensitive_ShowsError()
    {
        // Act: спроба створити дублікат стартової категорії "Продукти" у нижньому регістрі
        _categories.CreateCategory("продукти", "Expense", "5000");

        // Assert
        Assert.True(_categories.HasErrorAlert(), "Очікується помилка дублювання назви категорії (case-insensitive).");
        var errorText = _categories.GetErrorAlertText();
        Assert.False(string.IsNullOrWhiteSpace(errorText));
    }

    [Fact]
    public void Negative_03_Transactions_ExpenseExceedingBalance_ShowsOverdraftError()
    {
        // Arrange
        const string accountName = "Малий гаманець E2E";
        _accounts.CreateAccount(accountName, "Cash", "UAH", "300");

        // Act: витрата 1500 при балансі 300
        _transactions.CreateTransaction(
            typeValue: "Expense",
            accountName: accountName,
            categoryName: "Продукти",
            amount: "1500",
            description: "Спроба овердрафту");

        // Assert
        Assert.True(_transactions.HasErrorAlert(), "Очікується помилка захисту від овердрафту.");
        Assert.Contains("Недостатньо коштів", _transactions.GetErrorAlertText());

        var overdraftShot = _transactions.SaveScreenshot("selenium_overdraft_error.png");
        Assert.True(File.Exists(overdraftShot));

        // Баланс рахунку не повинен змінитися
        _accounts.Open();
        Assert.Equal(300m, _accounts.GetAccountBalance(accountName));
    }

    [Fact]
    public void Negative_04_Transactions_ZeroOrNegativeAmount_ShowsValidationError()
    {
        // Act 1: сума 0
        _transactions.CreateTransaction(
            typeValue: "Expense",
            accountName: "Основна картка Монобанк",
            categoryName: "Продукти",
            amount: "0",
            description: "Нульова сума");

        // Assert 1
        Assert.True(_transactions.HasErrorAlert(), "Очікується помилка валідації при сумі 0.");

        // Act 2: від'ємна сума -100
        _transactions.CreateTransaction(
            typeValue: "Expense",
            accountName: "Основна картка Монобанк",
            categoryName: "Продукти",
            amount: "-100",
            description: "Від'ємна сума");

        // Assert 2
        Assert.True(_transactions.HasErrorAlert(), "Очікується помилка валідації при від'ємній сумі.");
    }

    [Fact]
    public void Negative_05_Delete_AccountOrCategoryWithTransactions_IsBlocked()
    {
        // Act 1: спроба видалити рахунок із прив'язаними транзакціями
        _accounts.Open();
        _accounts.DeleteByName("Основна картка Монобанк");

        // Assert 1
        Assert.True(_accounts.HasErrorAlert(), "Видалення рахунку з транзакціями має бути заблоковане.");
        Assert.True(_accounts.HasAccount("Основна картка Монобанк"), "Рахунок не повинен зникнути зі списку.");

        var deleteBlockedShot = _accounts.SaveScreenshot("selenium_delete_blocked.png");
        Assert.True(File.Exists(deleteBlockedShot));

        // Act 2: спроба видалити категорію з прив'язаними транзакціями
        _categories.Open();
        _categories.DeleteByName("Продукти");

        // Assert 2
        Assert.True(_categories.HasErrorAlert(), "Видалення категорії з транзакціями має бути заблоковане.");
        Assert.True(_categories.HasCategory("Продукти"), "Категорія не повинна зникнути зі списку.");
    }
}
