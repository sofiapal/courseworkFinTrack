using FinTrack.Web.Models;
using FinTrack.Web.Repositories;
using FinTrack.Web.Services;
using Moq;

namespace FinTrack.UnitTests;

public class AccountServiceTests
{
    private readonly Mock<IAccountRepository> _accountRepoMock;
    private readonly AccountService _service;

    public AccountServiceTests()
    {
        _accountRepoMock = new Mock<IAccountRepository>();
        _service = new AccountService(_accountRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidAccount_ReturnsSuccessAndTrimsName()
    {
        // Arrange
        var account = new Account
        {
            Name = "  Картка ПриватБанк  ",
            Type = AccountType.Card,
            Currency = Currency.UAH,
            Balance = 15000m
        };

        // Act
        var result = await _service.CreateAsync(account);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal("Картка ПриватБанк", result.Data!.Name);
        Assert.Equal(15000m, result.Data.Balance);
        _accountRepoMock.Verify(r => r.AddAsync(It.Is<Account>(a => a.Name == "Картка ПриватБанк")), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_ZeroInitialBalance_ReturnsSuccess()
    {
        // Arrange
        var account = new Account
        {
            Name = "Новий гаманець",
            Type = AccountType.Cash,
            Currency = Currency.UAH,
            Balance = 0m
        };

        // Act
        var result = await _service.CreateAsync(account);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal(0m, result.Data!.Balance);
        Assert.NotEqual(-1m, result.Data.Balance);
        _accountRepoMock.Verify(r => r.AddAsync(It.IsAny<Account>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_NegativeBalance_ReturnsFailAndDoesNotSave()
    {
        // Arrange
        var account = new Account
        {
            Name = "Кредитка",
            Type = AccountType.Card,
            Currency = Currency.UAH,
            Balance = -500m
        };

        // Act
        var result = await _service.CreateAsync(account);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("від'ємним", result.ErrorMessage);
        _accountRepoMock.Verify(r => r.AddAsync(It.IsAny<Account>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task CreateAsync_EmptyOrWhitespaceName_ReturnsFail(string? invalidName)
    {
        // Arrange
        var account = new Account
        {
            Name = invalidName!,
            Balance = 1000m
        };

        // Act
        var result = await _service.CreateAsync(account);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("порожньою", result.ErrorMessage);
        _accountRepoMock.Verify(r => r.AddAsync(It.IsAny<Account>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ExistingValidAccount_UpdatesFieldsAndReturnsSuccess()
    {
        // Arrange
        var existing = new Account
        {
            Id = 1,
            Name = "Стара назва",
            Type = AccountType.Cash,
            Currency = Currency.UAH,
            Balance = 2000m
        };
        var updated = new Account
        {
            Id = 1,
            Name = "  Нова назва  ",
            Type = AccountType.Savings,
            Currency = Currency.USD,
            Balance = 3500m
        };
        _accountRepoMock.Setup(r => r.GetByIdAsync(1)).ReturnsAsync(existing);

        // Act
        var result = await _service.UpdateAsync(updated);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal("Нова назва", existing.Name);
        Assert.Equal(AccountType.Savings, existing.Type);
        Assert.Equal(Currency.USD, existing.Currency);
        Assert.Equal(3500m, existing.Balance);
        _accountRepoMock.Verify(r => r.UpdateAsync(existing), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_NonExistentAccount_ReturnsFail()
    {
        // Arrange
        var account = new Account { Id = 999, Name = "Неіснуючий", Balance = 100m };
        _accountRepoMock.Setup(r => r.GetByIdAsync(999)).ReturnsAsync((Account?)null);

        // Act
        var result = await _service.UpdateAsync(account);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("не знайдено", result.ErrorMessage);
        _accountRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Account>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_AccountWithoutTransactions_DeletesAndReturnsSuccess()
    {
        // Arrange
        var existing = new Account { Id = 5, Name = "Порожній рахунок", Balance = 0m };
        _accountRepoMock.Setup(r => r.GetByIdAsync(5)).ReturnsAsync(existing);
        _accountRepoMock.Setup(r => r.HasTransactionsAsync(5)).ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(5);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
        _accountRepoMock.Verify(r => r.DeleteAsync(5), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_AccountWithTransactions_ReturnsFailAndDoesNotDelete()
    {
        // Arrange
        var existing = new Account { Id = 2, Name = "Активна картка", Balance = 5000m };
        _accountRepoMock.Setup(r => r.GetByIdAsync(2)).ReturnsAsync(existing);
        _accountRepoMock.Setup(r => r.HasTransactionsAsync(2)).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(2);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("транзакції", result.ErrorMessage);
        _accountRepoMock.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetTotalBalanceAsync_MultipleAccounts_ReturnsExactSum()
    {
        // Arrange
        var accounts = new List<Account>
        {
            new() { Id = 1, Name = "Картка", Balance = 12500.50m },
            new() { Id = 2, Name = "Готівка", Balance = 3499.50m },
            new() { Id = 3, Name = "Депозит", Balance = 4000m }
        };
        _accountRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(accounts);

        // Act
        var total = await _service.GetTotalBalanceAsync();

        // Assert
        Assert.Equal(20000m, total);
    }
}
