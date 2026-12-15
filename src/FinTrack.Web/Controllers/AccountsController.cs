using FinTrack.Web.Models;
using FinTrack.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Web.Controllers;

public class AccountsController : Controller
{
    private readonly IAccountService _accountService;

    public AccountsController(IAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var accounts = await _accountService.GetAllAsync();
        ViewBag.TotalBalance = await _accountService.GetTotalBalanceAsync();
        return View(accounts);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Account
        {
            Type = AccountType.Card,
            Currency = Currency.UAH,
            Balance = 0m
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Account account)
    {
        if (!ModelState.IsValid)
        {
            var bindingError = ModelState.Values
                .SelectMany(v => v.Errors)
                .FirstOrDefault()?.ErrorMessage ?? "Перевірте коректність введених даних.";
            ViewBag.ErrorMessage = bindingError;
            return View(account);
        }

        var result = await _accountService.CreateAsync(account);
        if (!result.IsSuccess)
        {
            var error = result.ErrorMessage ?? "Не вдалося створити рахунок.";
            ModelState.AddModelError(string.Empty, error);
            ViewBag.ErrorMessage = error;
            return View(account);
        }

        if (TempData != null)
        {
            TempData["SuccessMessage"] = $"Рахунок «{account.Name}» успішно створено.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var account = await _accountService.GetByIdAsync(id);
        if (account == null)
        {
            return NotFound();
        }

        return View(account);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Account account)
    {
        account.Id = id;

        if (!ModelState.IsValid)
        {
            var bindingError = ModelState.Values
                .SelectMany(v => v.Errors)
                .FirstOrDefault()?.ErrorMessage ?? "Перевірте коректність введених даних.";
            ViewBag.ErrorMessage = bindingError;
            return View(account);
        }

        var result = await _accountService.UpdateAsync(account);
        if (!result.IsSuccess)
        {
            var error = result.ErrorMessage ?? "Не вдалося оновити рахунок.";
            ModelState.AddModelError(string.Empty, error);
            ViewBag.ErrorMessage = error;
            return View(account);
        }

        if (TempData != null)
        {
            TempData["SuccessMessage"] = $"Рахунок «{account.Name}» успішно оновлено.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _accountService.DeleteAsync(id);
        if (TempData != null)
        {
            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = "Рахунок успішно видалено.";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Не вдалося видалити рахунок.";
            }
        }

        return RedirectToAction(nameof(Index));
    }
}
