using FinTrack.Web.Controllers;
using FinTrack.Web.Models;
using FinTrack.Web.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;

namespace FinTrack.UnitTests;

public class ControllersTests
{
    private static TempDataDictionary CreateTempData()
    {
        var httpContext = new DefaultHttpContext();
        var tempDataProvider = new Mock<ITempDataProvider>();
        return new TempDataDictionary(httpContext, tempDataProvider.Object);
    }

    [Fact]
    public async Task AccountsController_Index_ReturnsViewWithAccountsAndTotalBalance()
    {
        // Arrange
        var accountServiceMock = new Mock<IAccountService>();
        var accounts = new List<Account>
        {
            new() { Id = 1, Name = "Монобанк", Balance = 12000m },
            new() { Id = 2, Name = "Готівка", Balance = 3000m }
        };
        accountServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(accounts);
        accountServiceMock.Setup(s => s.GetTotalBalanceAsync()).ReturnsAsync(15000m);

        var controller = new AccountsController(accountServiceMock.Object);

        // Act
        var result = await controller.Index();

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsAssignableFrom<List<Account>>(viewResult.Model);
        Assert.Equal(2, model.Count);
        Assert.Equal(15000m, controller.ViewBag.TotalBalance);
    }

    [Fact]
    public async Task AccountsController_CreatePost_ValidModel_RedirectsToIndexAndSetsTempData()
    {
        // Arrange
        var accountServiceMock = new Mock<IAccountService>();
        var account = new Account { Name = "Новий рахунок", Balance = 1000m };
        accountServiceMock.Setup(s => s.CreateAsync(account))
            .ReturnsAsync(OperationResult<Account>.Ok(account));

        var controller = new AccountsController(accountServiceMock.Object)
        {
            TempData = CreateTempData()
        };

        // Act
        var result = await controller.Create(account);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(AccountsController.Index), redirect.ActionName);
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"));
    }

    [Fact]
    public async Task AccountsController_CreatePost_ServiceFailure_ReturnsViewWithError()
    {
        // Arrange
        var accountServiceMock = new Mock<IAccountService>();
        var account = new Account { Name = "Картка", Balance = -100m };
        accountServiceMock.Setup(s => s.CreateAsync(account))
            .ReturnsAsync(OperationResult<Account>.Fail("Початковий баланс рахунку не може бути від'ємним."));

        var controller = new AccountsController(accountServiceMock.Object);

        // Act
        var result = await controller.Create(account);

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        Assert.Same(account, viewResult.Model);
        Assert.False(controller.ModelState.IsValid);
        Assert.Equal("Початковий баланс рахунку не може бути від'ємним.", controller.ViewBag.ErrorMessage);
    }

    [Fact]
    public async Task AccountsController_EditGet_NonExistentId_ReturnsNotFound()
    {
        // Arrange
        var accountServiceMock = new Mock<IAccountService>();
        accountServiceMock.Setup(s => s.GetByIdAsync(404)).ReturnsAsync((Account?)null);

        var controller = new AccountsController(accountServiceMock.Object);

        // Act
        var result = await controller.Edit(404);

        // Assert
        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task TransactionsController_Index_ComputesFilterTotalsAndPopulatesDropdowns()
    {
        // Arrange
        var txServiceMock = new Mock<ITransactionService>();
        var accServiceMock = new Mock<IAccountService>();
        var catServiceMock = new Mock<ICategoryService>();

        var transactions = new List<Transaction>
        {
            new() { Id = 1, Type = TransactionType.Income, Amount = 20000m },
            new() { Id = 2, Type = TransactionType.Expense, Amount = 4500m },
            new() { Id = 3, Type = TransactionType.Expense, Amount = 1500m }
        };
        txServiceMock.Setup(s => s.GetFilteredAsync(It.IsAny<TransactionFilterViewModel>()))
            .ReturnsAsync(transactions);
        accServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<Account> { new() { Id = 1, Name = "Картка" } });
        catServiceMock.Setup(s => s.GetAllAsync()).ReturnsAsync(new List<Category> { new() { Id = 1, Name = "Продукти" } });

        var controller = new TransactionsController(txServiceMock.Object, accServiceMock.Object, catServiceMock.Object);

        // Act
        var result = await controller.Index(new TransactionFilterViewModel());

        // Assert
        var viewResult = Assert.IsType<ViewResult>(result);
        var model = Assert.IsType<TransactionFilterViewModel>(viewResult.Model);
        Assert.Equal(3, model.Transactions.Count);
        Assert.Equal(20000m, model.TotalIncome);
        Assert.Equal(6000m, model.TotalExpense);
        Assert.NotNull(controller.ViewBag.Accounts);
        Assert.NotNull(controller.ViewBag.Categories);
    }

    [Fact]
    public async Task TransactionsController_CreatePost_WithBudgetWarning_SetsWarningTempDataAndRedirects()
    {
        // Arrange
        var txServiceMock = new Mock<ITransactionService>();
        var accServiceMock = new Mock<IAccountService>();
        var catServiceMock = new Mock<ICategoryService>();

        var transaction = new Transaction
        {
            AccountId = 1,
            CategoryId = 2,
            Amount = 5000m,
            Type = TransactionType.Expense,
            Date = DateTime.Today
        };
        const string warning = "Увага! Перевищено місячний ліміт категорії «Продукти».";
        txServiceMock.Setup(s => s.CreateAsync(transaction))
            .ReturnsAsync(OperationResult<Transaction>.Ok(transaction, warning));

        var controller = new TransactionsController(txServiceMock.Object, accServiceMock.Object, catServiceMock.Object)
        {
            TempData = CreateTempData()
        };

        // Act
        var result = await controller.Create(transaction);

        // Assert
        var redirect = Assert.IsType<RedirectToActionResult>(result);
        Assert.Equal(nameof(TransactionsController.Index), redirect.ActionName);
        Assert.Equal(warning, controller.TempData["WarningMessage"]);
        Assert.True(controller.TempData.ContainsKey("SuccessMessage"));
    }
}
