using FinTrack.Web.Models;
using FinTrack.Web.Repositories;

namespace FinTrack.Web.Services;

public class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _categoryRepository.GetAllAsync() ?? new List<Category>();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _categoryRepository.GetByIdAsync(id);
    }

    public async Task<OperationResult<Category>> CreateAsync(Category category)
    {
        if (category == null || string.IsNullOrWhiteSpace(category.Name))
        {
            return OperationResult<Category>.Fail("Назва категорії не може бути порожньою.");
        }

        if (category.MonthlyLimit.HasValue && category.MonthlyLimit.Value <= 0)
        {
            return OperationResult<Category>.Fail("Місячний ліміт має бути більшим за 0.");
        }

        var trimmedName = category.Name.Trim();
        var allCategories = await _categoryRepository.GetAllAsync() ?? new List<Category>();
        if (allCategories.Any(c => string.Equals(c.Name?.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<Category>.Fail("Категорія з такою назвою вже існує.");
        }

        category.Name = trimmedName;
        if (string.IsNullOrWhiteSpace(category.ColorHex))
        {
            category.ColorHex = "#0d6efd";
        }

        await _categoryRepository.AddAsync(category);
        return OperationResult<Category>.Ok(category);
    }

    public async Task<OperationResult<Category>> UpdateAsync(Category category)
    {
        if (category == null || string.IsNullOrWhiteSpace(category.Name))
        {
            return OperationResult<Category>.Fail("Назва категорії не може бути порожньою.");
        }

        if (category.MonthlyLimit.HasValue && category.MonthlyLimit.Value <= 0)
        {
            return OperationResult<Category>.Fail("Місячний ліміт має бути більшим за 0.");
        }

        var existing = await _categoryRepository.GetByIdAsync(category.Id);
        if (existing == null)
        {
            return OperationResult<Category>.Fail("Категорію не знайдено.");
        }

        var trimmedName = category.Name.Trim();
        var allCategories = await _categoryRepository.GetAllAsync() ?? new List<Category>();
        if (allCategories.Any(c => c.Id != category.Id && string.Equals(c.Name?.Trim(), trimmedName, StringComparison.OrdinalIgnoreCase)))
        {
            return OperationResult<Category>.Fail("Категорія з такою назвою вже існує.");
        }

        if (existing.Type != category.Type)
        {
            var hasTransactions = (existing.Transactions != null && existing.Transactions.Count > 0)
                || await _categoryRepository.HasTransactionsAsync(category.Id);
            if (hasTransactions)
            {
                return OperationResult<Category>.Fail("Неможливо змінити тип категорії, до якої прив'язані транзакції.");
            }
        }

        existing.Name = trimmedName;
        existing.Type = category.Type;
        existing.MonthlyLimit = category.MonthlyLimit;
        existing.ColorHex = string.IsNullOrWhiteSpace(category.ColorHex) ? "#0d6efd" : category.ColorHex;

        await _categoryRepository.UpdateAsync(existing);
        return OperationResult<Category>.Ok(existing);
    }

    public async Task<OperationResult<bool>> DeleteAsync(int id)
    {
        var existing = await _categoryRepository.GetByIdAsync(id);
        if (existing == null)
        {
            return OperationResult<bool>.Fail("Категорію не знайдено.");
        }

        var hasTransactions = (existing.Transactions != null && existing.Transactions.Count > 0)
            || await _categoryRepository.HasTransactionsAsync(id);

        if (hasTransactions)
        {
            return OperationResult<bool>.Fail("Неможливо видалити категорію, до якої прив'язані транзакції.");
        }

        await _categoryRepository.DeleteAsync(id);
        return OperationResult<bool>.Ok(true);
    }
}
