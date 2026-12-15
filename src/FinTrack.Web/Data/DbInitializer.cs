using FinTrack.Web.Models;

namespace FinTrack.Web.Data;

public static class DbInitializer
{
    public static void Initialize(AppDbContext context)
    {
        context.Database.EnsureCreated();

        if (context.Accounts.Any() || context.Categories.Any())
        {
            return;
        }

        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);

        DateTime ClampInMonth(int daysAgo)
        {
            var candidate = today.AddDays(-daysAgo);
            return candidate < monthStart ? monthStart : candidate;
        }

        var monoCard = new Account
        {
            Name = "Основна картка Монобанк",
            Type = AccountType.Card,
            Currency = Currency.UAH,
            Balance = 35450.00m,
            CreatedAt = monthStart
        };

        var cashWallet = new Account
        {
            Name = "Готівковий гаманець",
            Type = AccountType.Cash,
            Currency = Currency.UAH,
            Balance = 4550.00m,
            CreatedAt = monthStart
        };

        var savingsUsd = new Account
        {
            Name = "Валютна скарбничка",
            Type = AccountType.Savings,
            Currency = Currency.USD,
            Balance = 1500.00m,
            CreatedAt = monthStart
        };

        context.Accounts.AddRange(monoCard, cashWallet, savingsUsd);
        context.SaveChanges();

        var catSalary = new Category
        {
            Name = "Зарплата",
            Type = TransactionType.Income,
            MonthlyLimit = null,
            ColorHex = "#198754"
        };

        var catFreelance = new Category
        {
            Name = "Фріланс",
            Type = TransactionType.Income,
            MonthlyLimit = null,
            ColorHex = "#20c997"
        };

        var catGroceries = new Category
        {
            Name = "Продукти",
            Type = TransactionType.Expense,
            MonthlyLimit = 8000.00m,
            ColorHex = "#fd7e14"
        };

        var catTransport = new Category
        {
            Name = "Транспорт",
            Type = TransactionType.Expense,
            MonthlyLimit = 2500.00m,
            ColorHex = "#0dcaf0"
        };

        var catUtilities = new Category
        {
            Name = "Комунальні послуги",
            Type = TransactionType.Expense,
            MonthlyLimit = 4500.00m,
            ColorHex = "#6f42c1"
        };

        var catLeisure = new Category
        {
            Name = "Кафе та дозвілля",
            Type = TransactionType.Expense,
            MonthlyLimit = 3000.00m,
            ColorHex = "#dc3545"
        };

        context.Categories.AddRange(
            catSalary,
            catFreelance,
            catGroceries,
            catTransport,
            catUtilities,
            catLeisure);
        context.SaveChanges();

        var transactions = new List<Transaction>
        {
            new()
            {
                AccountId = monoCard.Id,
                CategoryId = catSalary.Id,
                Amount = 32000.00m,
                Type = TransactionType.Income,
                Date = ClampInMonth(6),
                Description = "Основна заробітна плата за місяць"
            },
            new()
            {
                AccountId = monoCard.Id,
                CategoryId = catFreelance.Id,
                Amount = 6500.00m,
                Type = TransactionType.Income,
                Date = ClampInMonth(5),
                Description = "Оплата за розробку веб-модуля"
            },
            new()
            {
                AccountId = savingsUsd.Id,
                CategoryId = catFreelance.Id,
                Amount = 500.00m,
                Type = TransactionType.Income,
                Date = ClampInMonth(5),
                Description = "Консультація іноземного замовника"
            },
            new()
            {
                AccountId = monoCard.Id,
                CategoryId = catGroceries.Id,
                Amount = 2150.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(4),
                Description = "Закупівля продуктів у Сільпо"
            },
            new()
            {
                AccountId = cashWallet.Id,
                CategoryId = catGroceries.Id,
                Amount = 680.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(3),
                Description = "Фермерський ринок: свіжі овочі та фрукти"
            },
            new()
            {
                AccountId = monoCard.Id,
                CategoryId = catTransport.Id,
                Amount = 1200.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(3),
                Description = "Заправка пального на АЗС ОККО"
            },
            new()
            {
                AccountId = cashWallet.Id,
                CategoryId = catTransport.Id,
                Amount = 350.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(2),
                Description = "Поповнення міської транспортної картки"
            },
            new()
            {
                AccountId = monoCard.Id,
                CategoryId = catUtilities.Id,
                Amount = 3420.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(2),
                Description = "Оплата електроенергії, води та інтернету"
            },
            new()
            {
                AccountId = monoCard.Id,
                CategoryId = catLeisure.Id,
                Amount = 1450.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(1),
                Description = "Вечеря з друзями у піцерії"
            },
            new()
            {
                AccountId = cashWallet.Id,
                CategoryId = catLeisure.Id,
                Amount = 420.00m,
                Type = TransactionType.Expense,
                Date = ClampInMonth(0),
                Description = "Ранкова кава та десерти"
            }
        };

        context.Transactions.AddRange(transactions);
        context.SaveChanges();
    }
}
