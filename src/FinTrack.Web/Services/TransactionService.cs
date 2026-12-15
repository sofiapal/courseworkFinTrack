using FinTrack.Web.Models;
using FinTrack.Web.Repositories;

namespace FinTrack.Web.Services;

public class TransactionService : ITransactionService
{
    private readonly ITransactionRepository _transactionRepository;
    private readonly IAccountRepository _accountRepository;
    private readonly ICategoryRepository _categoryRepository;

    public TransactionService(
        ITransactionRepository transactionRepository,
        IAccountRepository accountRepository,
        ICategoryRepository categoryRepository)
    {
        _transactionRepository = transactionRepository;
        _accountRepository = accountRepository;
        _categoryRepository = categoryRepository;
    }

    public async Task<List<Transaction>> GetAllAsync()
    {
        return await _transactionRepository.GetAllAsync() ?? new List<Transaction>();
    }

    public async Task<List<Transaction>> GetFilteredAsync(TransactionFilterViewModel? filter)
    {
        var all = await _transactionRepository.GetAllAsync() ?? new List<Transaction>();
        if (filter == null)
        {
            return all.OrderByDescending(t => t.Date).ThenByDescending(t => t.Id).ToList();
        }

        IEnumerable<Transaction> query = all;

        if (filter.AccountId.HasValue)
        {
            query = query.Where(t => t.AccountId == filter.AccountId.Value);
        }

        if (filter.CategoryId.HasValue)
        {
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        }

        if (filter.Type.HasValue)
        {
            query = query.Where(t => t.Type == filter.Type.Value);
        }

        if (filter.DateFrom.HasValue)
        {
            var from = filter.DateFrom.Value.Date;
            query = query.Where(t => t.Date.Date >= from);
        }

        if (filter.DateTo.HasValue)
        {
            var to = filter.DateTo.Value.Date;
            query = query.Where(t => t.Date.Date <= to);
        }

        if (!string.IsNullOrWhiteSpace(filter.SearchQuery))
        {
            var q = filter.SearchQuery.Trim();
            query = query.Where(t =>
                (!string.IsNullOrEmpty(t.Description) && t.Description.Contains(q, StringComparison.OrdinalIgnoreCase)) ||
                (t.Category?.Name != null && t.Category.Name.Contains(q, StringComparison.OrdinalIgnoreCase)) ||
                (t.Account?.Name != null && t.Account.Name.Contains(q, StringComparison.OrdinalIgnoreCase)));
        }

        return query
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .ToList();
    }

    public async Task<Transaction?> GetByIdAsync(int id)
    {
        return await _transactionRepository.GetByIdAsync(id);
    }

    public async Task<OperationResult<Transaction>> CreateAsync(Transaction transaction)
    {
        if (transaction == null)
        {
            return OperationResult<Transaction>.Fail("Дані транзакції відсутні.");
        }

        if (transaction.Amount <= 0)
        {
            return OperationResult<Transaction>.Fail("Сума транзакції має бути більшою за 0.");
        }

        if (transaction.Date.Date > DateTime.Today)
        {
            return OperationResult<Transaction>.Fail("Дата транзакції не може бути в майбутньому.");
        }

        var account = await _accountRepository.GetByIdAsync(transaction.AccountId);
        if (account == null)
        {
            return OperationResult<Transaction>.Fail("Рахунок не знайдено.");
        }

        var category = await _categoryRepository.GetByIdAsync(transaction.CategoryId);
        if (category == null)
        {
            return OperationResult<Transaction>.Fail("Категорію не знайдено.");
        }

        if (transaction.Type != category.Type)
        {
            return OperationResult<Transaction>.Fail("Тип транзакції не співпадає з типом обраної категорії.");
        }

        if (transaction.Type == TransactionType.Expense)
        {
            if (account.Balance < transaction.Amount)
            {
                return OperationResult<Transaction>.Fail("Недостатньо коштів на рахунку.");
            }

            account.Balance -= transaction.Amount;
        }
        else
        {
            account.Balance += transaction.Amount;
        }

        string? budgetWarning = null;
        if (transaction.Type == TransactionType.Expense &&
            category.MonthlyLimit.HasValue &&
            category.MonthlyLimit.Value > 0)
        {
            var monthTransactions = await _transactionRepository.GetByMonthAsync(transaction.Date.Year, transaction.Date.Month)
                ?? new List<Transaction>();

            var alreadySpent = monthTransactions
                .Where(t => t.CategoryId == category.Id && t.Type == TransactionType.Expense)
                .Sum(t => t.Amount);

            var totalSpent = alreadySpent + transaction.Amount;
            if (totalSpent > category.MonthlyLimit.Value)
            {
                budgetWarning = $"Увага! Перевищено місячний ліміт категорії «{category.Name}»: витрачено {totalSpent:F2} з {category.MonthlyLimit.Value:F2}.";
            }
        }

        transaction.Description = transaction.Description?.Trim() ?? string.Empty;
        await _accountRepository.UpdateAsync(account);
        await _transactionRepository.AddAsync(transaction);

        return OperationResult<Transaction>.Ok(transaction, budgetWarning);
    }

    public async Task<OperationResult<Transaction>> UpdateAsync(Transaction transaction)
    {
        if (transaction == null)
        {
            return OperationResult<Transaction>.Fail("Дані транзакції відсутні.");
        }

        if (transaction.Amount <= 0)
        {
            return OperationResult<Transaction>.Fail("Сума транзакції має бути більшою за 0.");
        }

        if (transaction.Date.Date > DateTime.Today)
        {
            return OperationResult<Transaction>.Fail("Дата транзакції не може бути в майбутньому.");
        }

        var existing = await _transactionRepository.GetByIdAsync(transaction.Id);
        if (existing == null)
        {
            return OperationResult<Transaction>.Fail("Транзакцію не знайдено.");
        }

        var category = await _categoryRepository.GetByIdAsync(transaction.CategoryId);
        if (category == null)
        {
            return OperationResult<Transaction>.Fail("Категорію не знайдено.");
        }

        if (transaction.Type != category.Type)
        {
            return OperationResult<Transaction>.Fail("Тип транзакції не співпадає з типом обраної категорії.");
        }

        var oldAccount = await _accountRepository.GetByIdAsync(existing.AccountId);
        if (oldAccount == null)
        {
            return OperationResult<Transaction>.Fail("Рахунок не знайдено.");
        }

        if (existing.AccountId == transaction.AccountId)
        {
            var revertedBalance = existing.Type == TransactionType.Income
                ? oldAccount.Balance - existing.Amount
                : oldAccount.Balance + existing.Amount;

            var newBalance = transaction.Type == TransactionType.Income
                ? revertedBalance + transaction.Amount
                : revertedBalance - transaction.Amount;

            if (newBalance < 0)
            {
                return OperationResult<Transaction>.Fail("Недостатньо коштів на рахунку.");
            }

            oldAccount.Balance = newBalance;
            await _accountRepository.UpdateAsync(oldAccount);
        }
        else
        {
            var newAccount = await _accountRepository.GetByIdAsync(transaction.AccountId);
            if (newAccount == null)
            {
                return OperationResult<Transaction>.Fail("Новий рахунок не знайдено.");
            }

            var revertedOldBalance = existing.Type == TransactionType.Income
                ? oldAccount.Balance - existing.Amount
                : oldAccount.Balance + existing.Amount;

            if (revertedOldBalance < 0)
            {
                return OperationResult<Transaction>.Fail("Неможливо змінити рахунок: баланс попереднього рахунку стане від'ємним.");
            }

            var newAccountBalance = transaction.Type == TransactionType.Income
                ? newAccount.Balance + transaction.Amount
                : newAccount.Balance - transaction.Amount;

            if (newAccountBalance < 0)
            {
                return OperationResult<Transaction>.Fail("Недостатньо коштів на рахунку.");
            }

            oldAccount.Balance = revertedOldBalance;
            newAccount.Balance = newAccountBalance;
            await _accountRepository.UpdateAsync(oldAccount);
            await _accountRepository.UpdateAsync(newAccount);
        }

        string? budgetWarning = null;
        if (transaction.Type == TransactionType.Expense &&
            category.MonthlyLimit.HasValue &&
            category.MonthlyLimit.Value > 0)
        {
            var monthTransactions = await _transactionRepository.GetByMonthAsync(transaction.Date.Year, transaction.Date.Month)
                ?? new List<Transaction>();

            var otherSpent = monthTransactions
                .Where(t => t.Id != existing.Id && t.CategoryId == category.Id && t.Type == TransactionType.Expense)
                .Sum(t => t.Amount);

            var totalSpent = otherSpent + transaction.Amount;
            if (totalSpent > category.MonthlyLimit.Value)
            {
                budgetWarning = $"Увага! Перевищено місячний ліміт категорії «{category.Name}»: витрачено {totalSpent:F2} з {category.MonthlyLimit.Value:F2}.";
            }
        }

        existing.AccountId = transaction.AccountId;
        existing.CategoryId = transaction.CategoryId;
        existing.Amount = transaction.Amount;
        existing.Type = transaction.Type;
        existing.Date = transaction.Date;
        existing.Description = transaction.Description?.Trim() ?? string.Empty;

        await _transactionRepository.UpdateAsync(existing);
        return OperationResult<Transaction>.Ok(existing, budgetWarning);
    }

    public async Task<OperationResult<bool>> DeleteAsync(int id)
    {
        var existing = await _transactionRepository.GetByIdAsync(id);
        if (existing == null)
        {
            return OperationResult<bool>.Fail("Транзакцію не знайдено.");
        }

        var account = await _accountRepository.GetByIdAsync(existing.AccountId);
        if (account == null)
        {
            return OperationResult<bool>.Fail("Рахунок не знайдено.");
        }

        if (existing.Type == TransactionType.Income)
        {
            if (account.Balance - existing.Amount < 0)
            {
                return OperationResult<bool>.Fail("Неможливо видалити дохід, оскільки баланс рахунку стане від'ємним.");
            }

            account.Balance -= existing.Amount;
        }
        else
        {
            account.Balance += existing.Amount;
        }

        await _accountRepository.UpdateAsync(account);
        await _transactionRepository.DeleteAsync(id);
        return OperationResult<bool>.Ok(true);
    }
}
