using FinTrack.Web.Models;
using FinTrack.Web.Repositories;
using FinTrack.Web.Services;
using Moq;

namespace FinTrack.UnitTests;

public class TransactionServiceTests
{
    private readonly Mock<ITransactionRepository> _transactionRepoMock;
    private readonly Mock<IAccountRepository> _accountRepoMock;
    private readonly Mock<ICategoryRepository> _categoryRepoMock;
    private readonly TransactionService _service;

    public TransactionServiceTests()
    {
        _transactionRepoMock = new Mock<ITransactionRepository>();
        _accountRepoMock = new Mock<IAccountRepository>();
        _categoryRepoMock = new Mock<ICategoryRepository>();
        _service = new TransactionService(
            _transactionRepoMock.Object,
            _accountRepoMock.Object,
            _categoryRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidIncome_IncreasesAccountBalanceAndSaves()
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Картка", Balance = 10000m };
        var category = new Category { Id = 1, Name = "Зарплата", Type = TransactionType.Income };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 1,
            Amount = 25000m,
            Type = TransactionType.Income,
            Date = DateTime.Today,
            Description = "  Аванс  "
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(category);

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.BudgetWarning);
        Assert.Equal(35000m, account.Balance);
        Assert.Equal("Аванс", transaction.Description);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.AddAsync(transaction), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ValidExpenseWithinBalanceAndLimit_DecreasesBalanceWithoutWarning()
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Картка", Balance = 5000m };
        var category = new Category { Id = 2, Name = "Продукти", Type = TransactionType.Expense, MonthlyLimit = 4000m };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 2,
            Amount = 1200m,
            Type = TransactionType.Expense,
            Date = DateTime.Today,
            Description = "Сільпо"
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(category);
        _transactionRepoMock.Setup(r => r.GetByMonthAsync(transaction.Date.Year, transaction.Date.Month))
            .ReturnsAsync(new List<Transaction>
            {
                new() { Id = 10, CategoryId = 2, Type = TransactionType.Expense, Amount = 1500m }
            });

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.BudgetWarning);
        Assert.Equal(3800m, account.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.AddAsync(transaction), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ExpenseExceedingBalance_ReturnsOverdraftFail()
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Готівка", Balance = 500m };
        var category = new Category { Id = 2, Name = "Продукти", Type = TransactionType.Expense };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 2,
            Amount = 1200m,
            Type = TransactionType.Expense,
            Date = DateTime.Today
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(category);

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Equal("Недостатньо коштів на рахунку.", result.ErrorMessage);
        Assert.Equal(500m, account.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Account>()), Times.Never);
        _transactionRepoMock.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-250.75)]
    public async Task CreateAsync_NonPositiveAmount_ReturnsFail(decimal invalidAmount)
    {
        // Arrange
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 1,
            Amount = invalidAmount,
            Type = TransactionType.Expense,
            Date = DateTime.Today
        };

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("більшою за 0", result.ErrorMessage);
        _transactionRepoMock.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_FutureDate_ReturnsFail()
    {
        // Arrange
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 1,
            Amount = 100m,
            Type = TransactionType.Expense,
            Date = DateTime.Today.AddDays(2)
        };

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("майбутньому", result.ErrorMessage);
        _transactionRepoMock.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Theory]
    [InlineData(TransactionType.Expense, TransactionType.Income)]
    [InlineData(TransactionType.Income, TransactionType.Expense)]
    public async Task CreateAsync_CategoryTypeMismatch_ReturnsFail(
        TransactionType transactionType,
        TransactionType categoryType)
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Картка", Balance = 10000m };
        var category = new Category { Id = 3, Name = "Тест", Type = categoryType };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 3,
            Amount = 300m,
            Type = transactionType,
            Date = DateTime.Today
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(category);

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("не співпадає", result.ErrorMessage);
        _transactionRepoMock.Verify(r => r.AddAsync(It.IsAny<Transaction>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ExpenseExceedingMonthlyLimit_ReturnsSuccessWithBudgetWarning()
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Картка", Balance = 20000m };
        var category = new Category { Id = 4, Name = "Кафе", Type = TransactionType.Expense, MonthlyLimit = 3000m };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 4,
            Amount = 1500m,
            Type = TransactionType.Expense,
            Date = DateTime.Today,
            Description = "Вечеря"
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(category);
        _transactionRepoMock.Setup(r => r.GetByMonthAsync(transaction.Date.Year, transaction.Date.Month))
            .ReturnsAsync(new List<Transaction>
            {
                new() { Id = 20, CategoryId = 4, Type = TransactionType.Expense, Amount = 2000m }
            });

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.BudgetWarning);
        Assert.Contains("Кафе", result.BudgetWarning);
        Assert.Contains("3500", result.BudgetWarning);
        Assert.Equal(18500m, account.Balance);
        _transactionRepoMock.Verify(r => r.AddAsync(transaction), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_ExpenseTransaction_RestoresAccountBalance()
    {
        // Arrange
        var existing = new Transaction
        {
            Id = 50,
            AccountId = 1,
            CategoryId = 2,
            Amount = 850m,
            Type = TransactionType.Expense
        };
        var account = new Account { Id = 1, Name = "Картка", Balance = 4150m };

        _transactionRepoMock.Setup(r => r.GetByIdAsync(50)).ReturnsAsync(existing);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

        // Act
        var result = await _service.DeleteAsync(50);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5000m, account.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.DeleteAsync(50), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_IncomeTransaction_DecreasesAccountBalance()
    {
        // Arrange
        var existing = new Transaction
        {
            Id = 51,
            AccountId = 1,
            CategoryId = 1,
            Amount = 3000m,
            Type = TransactionType.Income
        };
        var account = new Account { Id = 1, Name = "Картка", Balance = 8000m };

        _transactionRepoMock.Setup(r => r.GetByIdAsync(51)).ReturnsAsync(existing);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

        // Act
        var result = await _service.DeleteAsync(51);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(5000m, account.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.DeleteAsync(51), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_IncomeCausingNegativeBalance_ReturnsFail()
    {
        // Arrange
        var existing = new Transaction
        {
            Id = 52,
            AccountId = 1,
            CategoryId = 1,
            Amount = 10000m,
            Type = TransactionType.Income
        };
        var account = new Account { Id = 1, Name = "Картка", Balance = 2000m };

        _transactionRepoMock.Setup(r => r.GetByIdAsync(52)).ReturnsAsync(existing);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);

        // Act
        var result = await _service.DeleteAsync(52);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("від'ємним", result.ErrorMessage);
        Assert.Equal(2000m, account.Balance);
        _transactionRepoMock.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_SameAccountAmountChanged_RecalculatesBalanceAndChecksBudget()
    {
        // Arrange
        var existing = new Transaction
        {
            Id = 60,
            AccountId = 1,
            CategoryId = 2,
            Amount = 1000m,
            Type = TransactionType.Expense,
            Date = DateTime.Today,
            Description = "Стара покупка"
        };
        var updated = new Transaction
        {
            Id = 60,
            AccountId = 1,
            CategoryId = 2,
            Amount = 2500m,
            Type = TransactionType.Expense,
            Date = DateTime.Today,
            Description = "Оновлена покупка"
        };
        var account = new Account { Id = 1, Name = "Картка", Balance = 5000m };
        var category = new Category { Id = 2, Name = "Продукти", Type = TransactionType.Expense, MonthlyLimit = 2000m };

        _transactionRepoMock.Setup(r => r.GetByIdAsync(60)).ReturnsAsync(existing);
        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(category);
        _transactionRepoMock.Setup(r => r.GetByMonthAsync(updated.Date.Year, updated.Date.Month))
            .ReturnsAsync(new List<Transaction> { existing });

        // Act
        var result = await _service.UpdateAsync(updated);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(3500m, account.Balance);
        Assert.Equal(2500m, existing.Amount);
        Assert.NotNull(result.BudgetWarning);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task GetFilteredAsync_WithMultipleCriteria_ReturnsMatchingSortedTransactions()
    {
        // Arrange
        var today = DateTime.Today;
        var transactions = new List<Transaction>
        {
            new()
            {
                Id = 1, AccountId = 1, CategoryId = 2, Type = TransactionType.Expense,
                Amount = 400m, Date = today.AddDays(-2), Description = "Кава в центрі",
                Account = new Account { Id = 1, Name = "Монобанк" },
                Category = new Category { Id = 2, Name = "Кафе" }
            },
            new()
            {
                Id = 2, AccountId = 1, CategoryId = 2, Type = TransactionType.Expense,
                Amount = 600m, Date = today, Description = "Кава з круасаном",
                Account = new Account { Id = 1, Name = "Монобанк" },
                Category = new Category { Id = 2, Name = "Кафе" }
            },
            new()
            {
                Id = 3, AccountId = 2, CategoryId = 1, Type = TransactionType.Income,
                Amount = 15000m, Date = today, Description = "Зарплата",
                Account = new Account { Id = 2, Name = "Готівка" },
                Category = new Category { Id = 1, Name = "Зарплата" }
            },
            new()
            {
                Id = 4, AccountId = 1, CategoryId = 2, Type = TransactionType.Expense,
                Amount = 300m, Date = today.AddDays(-20), Description = "Стара кава",
                Account = new Account { Id = 1, Name = "Монобанк" },
                Category = new Category { Id = 2, Name = "Кафе" }
            }
        };
        _transactionRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(transactions);

        var filter = new TransactionFilterViewModel
        {
            AccountId = 1,
            Type = TransactionType.Expense,
            DateFrom = today.AddDays(-5),
            DateTo = today,
            SearchQuery = "кава"
        };

        // Act
        var result = await _service.GetFilteredAsync(filter);

        // Assert
        Assert.NotEmpty(result);
        Assert.Equal(2, result.Count);
        Assert.Equal(2, result[0].Id);
        Assert.Equal(1, result[1].Id);
        Assert.All(result, t =>
        {
            Assert.Equal(1, t.AccountId);
            Assert.Equal(TransactionType.Expense, t.Type);
        });
    }

    [Fact]
    public async Task GetFilteredAsync_NoMatchingTransactions_ReturnsEmptyCollection()
    {
        // Arrange
        var transactions = new List<Transaction>
        {
            new()
            {
                Id = 1, AccountId = 1, CategoryId = 2, Type = TransactionType.Expense,
                Amount = 400m, Date = DateTime.Today, Description = "Кава"
            }
        };
        _transactionRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(transactions);

        var filter = new TransactionFilterViewModel
        {
            SearchQuery = "НеіснуючийЗапис123"
        };

        // Act
        var result = await _service.GetFilteredAsync(filter);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task CreateAsync_ExpenseExactlyEqualToBalance_SucceedsWithZeroRemainingBalance()
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Картка", Balance = 1500m };
        var category = new Category { Id = 2, Name = "Продукти", Type = TransactionType.Expense };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 2,
            Amount = 1500m,
            Type = TransactionType.Expense,
            Date = DateTime.Today,
            Description = "Покупка на весь залишок"
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(category);

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.BudgetWarning);
        Assert.Equal(0m, account.Balance);
        Assert.NotEqual(1500m, account.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.AddAsync(transaction), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ExpenseExactlyAtMonthlyLimit_SucceedsWithoutBudgetWarning()
    {
        // Arrange
        var account = new Account { Id = 1, Name = "Картка", Balance = 10000m };
        var category = new Category { Id = 2, Name = "Продукти", Type = TransactionType.Expense, MonthlyLimit = 4000m };
        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 2,
            Amount = 1500m,
            Type = TransactionType.Expense,
            Date = DateTime.Today,
            Description = "Рівно на межі ліміту"
        };

        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(account);
        _categoryRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(category);
        _transactionRepoMock.Setup(r => r.GetByMonthAsync(transaction.Date.Year, transaction.Date.Month))
            .ReturnsAsync(new List<Transaction>
            {
                new() { Id = 10, CategoryId = 2, Type = TransactionType.Expense, Amount = 2500m }
            });

        // Act
        var result = await _service.CreateAsync(transaction);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Null(result.BudgetWarning);
        Assert.Equal(8500m, account.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(account), Times.Once);
        _transactionRepoMock.Verify(r => r.AddAsync(transaction), Times.Once);
    }
}
