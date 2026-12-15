using FinTrack.Web.Models;
using FinTrack.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace FinTrack.Web.Controllers;

public class CategoriesController : Controller
{
    private readonly ICategoryService _categoryService;

    public CategoriesController(ICategoryService categoryService)
    {
        _categoryService = categoryService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var categories = await _categoryService.GetAllAsync();
        return View(categories);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new Category
        {
            Type = TransactionType.Expense,
            ColorHex = "#0d6efd"
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Category category)
    {
        if (!ModelState.IsValid)
        {
            var bindingError = ModelState.Values
                .SelectMany(v => v.Errors)
                .FirstOrDefault()?.ErrorMessage ?? "Перевірте коректність введених даних.";
            ViewBag.ErrorMessage = bindingError;
            return View(category);
        }

        var result = await _categoryService.CreateAsync(category);
        if (!result.IsSuccess)
        {
            var error = result.ErrorMessage ?? "Не вдалося створити категорію.";
            ModelState.AddModelError(string.Empty, error);
            ViewBag.ErrorMessage = error;
            return View(category);
        }

        if (TempData != null)
        {
            TempData["SuccessMessage"] = $"Категорію «{category.Name}» успішно створено.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category == null)
        {
            return NotFound();
        }

        return View(category);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Category category)
    {
        category.Id = id;

        if (!ModelState.IsValid)
        {
            var bindingError = ModelState.Values
                .SelectMany(v => v.Errors)
                .FirstOrDefault()?.ErrorMessage ?? "Перевірте коректність введених даних.";
            ViewBag.ErrorMessage = bindingError;
            return View(category);
        }

        var result = await _categoryService.UpdateAsync(category);
        if (!result.IsSuccess)
        {
            var error = result.ErrorMessage ?? "Не вдалося оновити категорію.";
            ModelState.AddModelError(string.Empty, error);
            ViewBag.ErrorMessage = error;
            return View(category);
        }

        if (TempData != null)
        {
            TempData["SuccessMessage"] = $"Категорію «{category.Name}» успішно оновлено.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _categoryService.DeleteAsync(id);
        if (TempData != null)
        {
            if (result.IsSuccess)
            {
                TempData["SuccessMessage"] = "Категорію успішно видалено.";
            }
            else
            {
                TempData["ErrorMessage"] = result.ErrorMessage ?? "Не вдалося видалити категорію.";
            }
        }

        return RedirectToAction(nameof(Index));
    }
}
