using FinTrack.Web.Models;
using FinTrack.Web.Repositories;
using FinTrack.Web.Services;
using Moq;

namespace FinTrack.UnitTests;

public class CategoryServiceTests
{
    private readonly Mock<ICategoryRepository> _categoryRepoMock;
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _categoryRepoMock = new Mock<ICategoryRepository>();
        _service = new CategoryService(_categoryRepoMock.Object);
    }

    [Fact]
    public async Task CreateAsync_ValidCategory_ReturnsSuccessAndSaves()
    {
        // Arrange
        var category = new Category
        {
            Name = "  Спорт  ",
            Type = TransactionType.Expense,
            MonthlyLimit = 2000m,
            ColorHex = "#198754"
        };
        _categoryRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Category>());

        // Act
        var result = await _service.CreateAsync(category);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Data);
        Assert.Equal("Спорт", result.Data!.Name);
        Assert.Equal(2000m, result.Data.MonthlyLimit);
        _categoryRepoMock.Verify(r => r.AddAsync(It.Is<Category>(c => c.Name == "Спорт")), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameCaseInsensitive_ReturnsFail()
    {
        // Arrange
        var existing = new List<Category>
        {
            new() { Id = 1, Name = "Продукти", Type = TransactionType.Expense, MonthlyLimit = 8000m }
        };
        var duplicate = new Category
        {
            Name = "  продукти ",
            Type = TransactionType.Expense,
            MonthlyLimit = 5000m
        };
        _categoryRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(existing);

        // Act
        var result = await _service.CreateAsync(duplicate);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("вже існує", result.ErrorMessage);
        _categoryRepoMock.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-2500.50)]
    public async Task CreateAsync_InvalidMonthlyLimit_ReturnsFail(decimal invalidLimit)
    {
        // Arrange
        var category = new Category
        {
            Name = "Розваги",
            Type = TransactionType.Expense,
            MonthlyLimit = invalidLimit
        };

        // Act
        var result = await _service.CreateAsync(category);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("більшим за 0", result.ErrorMessage);
        _categoryRepoMock.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_EmptyName_ReturnsFail()
    {
        // Arrange
        var category = new Category
        {
            Name = "   ",
            Type = TransactionType.Income
        };

        // Act
        var result = await _service.CreateAsync(category);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("порожньою", result.ErrorMessage);
        _categoryRepoMock.Verify(r => r.AddAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_ChangeTypeWhenCategoryHasTransactions_ReturnsFail()
    {
        // Arrange
        var existing = new Category { Id = 3, Name = "Транспорт", Type = TransactionType.Expense };
        var updated = new Category { Id = 3, Name = "Транспорт", Type = TransactionType.Income };
        _categoryRepoMock.Setup(r => r.GetByIdAsync(3)).ReturnsAsync(existing);
        _categoryRepoMock.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Category> { existing });
        _categoryRepoMock.Setup(r => r.HasTransactionsAsync(3)).ReturnsAsync(true);

        // Act
        var result = await _service.UpdateAsync(updated);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("змінити тип категорії", result.ErrorMessage);
        _categoryRepoMock.Verify(r => r.UpdateAsync(It.IsAny<Category>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_UnusedCategory_DeletesAndReturnsSuccess()
    {
        // Arrange
        var existing = new Category { Id = 10, Name = "Хобі", Type = TransactionType.Expense };
        _categoryRepoMock.Setup(r => r.GetByIdAsync(10)).ReturnsAsync(existing);
        _categoryRepoMock.Setup(r => r.HasTransactionsAsync(10)).ReturnsAsync(false);

        // Act
        var result = await _service.DeleteAsync(10);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.True(result.Data);
        _categoryRepoMock.Verify(r => r.DeleteAsync(10), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_CategoryWithTransactions_ReturnsFail()
    {
        // Arrange
        var existing = new Category { Id = 4, Name = "Продукти", Type = TransactionType.Expense };
        _categoryRepoMock.Setup(r => r.GetByIdAsync(4)).ReturnsAsync(existing);
        _categoryRepoMock.Setup(r => r.HasTransactionsAsync(4)).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteAsync(4);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains("транзакції", result.ErrorMessage);
        _categoryRepoMock.Verify(r => r.DeleteAsync(It.IsAny<int>()), Times.Never);
    }
}
