using FinTrack.Web.Models;
using FinTrack.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Web.Controllers;

public class TransactionsController : Controller
{
    private readonly ITransactionService _transactionService;
    private readonly IAccountService _accountService;
    private readonly ICategoryService _categoryService;

    public TransactionsController(
        ITransactionService transactionService,
        IAccountService accountService,
        ICategoryService categoryService)
    {
        _transactionService = transactionService;
        _accountService = accountService;
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] TransactionFilterViewModel? filter)
    {
        filter ??= new TransactionFilterViewModel();
        var transactions = await _transactionService.GetFilteredAsync(filter);
        filter.Transactions = transactions;
        filter.TotalIncome = transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount);
        filter.TotalExpense = transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount);

        await PopulateDropdownsAsync();
        return View(filter);
    }

    [HttpGet]
    public async Task<IActionResult> Create(TransactionType? type = null)
    {
        var accounts = await _accountService.GetAllAsync() ?? new List<Account>();
        var categories = await _categoryService.GetAllAsync() ?? new List<Category>();

        var selectedType = type ?? TransactionType.Expense;
        var defaultCategory = categories.FirstOrDefault(c => c.Type == selectedType) ?? categories.FirstOrDefault();

        ViewBag.Accounts = accounts;
        ViewBag.Categories = categories;

        return View(new Transaction
        {
            Type = selectedType,
            AccountId = accounts.FirstOrDefault()?.Id ?? 0,
            CategoryId = defaultCategory?.Id ?? 0,
            Date = DateTime.Today,
            Amount = 0m
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Transaction transaction)
    {
        if (!ModelState.IsValid)
        {
            var bindingError = ModelState.Values
                .SelectMany(v => v.Errors)
                .FirstOrDefault()?.ErrorMessage ?? "Перевірте коректність введених даних.";
            ViewBag.ErrorMessage = bindingError;
            await PopulateDropdownsAsync();
            return View(transaction);
        }

        var result = await _transactionService.CreateAsync(transaction);
        if (!result.IsSuccess)
        {
            var error = result.ErrorMessage ?? "Не вдалося зберегти транзакцію.";
            ModelState.AddModelError(string.Empty, error);
            ViewBag.ErrorMessage = error;
            await PopulateDropdownsAsync();
            return View(transaction);
        }

        if (TempData != null)
        {
            TempData["SuccessMessage"] = "Транзакцію успішно додано.";
            if (!string.IsNullOrWhiteSpace(result.BudgetWarning))
            {
                TempData["WarningMessage"] = result.BudgetWarning;
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var transaction = await _transactionService.GetByIdAsync(id);
        if (transaction == null)
        {
            return NotFound();
        }

        await PopulateDropdownsAsync();
        return View(transaction);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Transaction transaction)
    {
        transaction.Id = id;

        if (!ModelState.IsValid)
        {
            var bindingError = ModelState.Values
                .SelectMany(v => v.Errors)
                .FirstOrDefault()?.ErrorMessage ?? "Перевірте коректність введених даних.";
            ViewBag.ErrorMessage = bindingError;
            await PopulateDropdownsAsync();
            return View(transaction);
        }

        var result = await _transactionService.UpdateAsync(transaction);
        if (!result.IsSuccess)
        {
            var error = result.ErrorMessage ?? "Не вдалося оновити транзакцію.";
            ModelState.AddModelError(string.Empty, error);
            ViewBag.ErrorMessage = error;
            await PopulateDropdownsAsync();
            return View(transaction);
        }

        if (TempData != null)
        {
            TempData["SuccessMessage"] = "Транзакцію успішно оновлено.";
            if (!string.IsNullOrWhiteSpace(result.BudgetWarning))
            {
                TempData["WarningMessage"] = result.BudgetWarning;
            }
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _transactionService.DeleteAsync(id);
        if (TempData != null)
        {
            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = "Транзакцію успішно видалено.";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Не вдалося видалити транзакцію.";
            }
        }

        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Accounts = await _accountService.GetAllAsync() ?? new List<Account>();
        ViewBag.Categories = await _categoryService.GetAllAsync() ?? new List<Category>();
    }
}
