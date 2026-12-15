using FinTrack.Web.Models;
using FinTrack.Web.Repositories;

namespace FinTrack.Web.Services;

public class AccountService : IAccountService
{
    private readonly IAccountRepository _accountRepository;

    public AccountService(IAccountRepository accountRepository)
    {
        _accountRepository = accountRepository;
    }

    public async Task<List<Account>> GetAllAsync()
    {
        return await _accountRepository.GetAllAsync() ?? new List<Account>();
    }

    public async Task<Account?> GetByIdAsync(int id)
    {
        return await _accountRepository.GetByIdAsync(id);
    }

    public async Task<OperationResult<Account>> CreateAsync(Account account)
    {
        if (account == null || string.IsNullOrWhiteSpace(account.Name))
        {
            return OperationResult<Account>.Fail("Назва рахунку не може бути порожньою.");
        }

        if (account.Balance < 0)
        {
            return OperationResult<Account>.Fail("Початковий баланс рахунку не може бути від'ємним.");
        }

        account.Name = account.Name.Trim();
        if (account.CreatedAt == default)
        {
            account.CreatedAt = DateTime.UtcNow;
        }

        await _accountRepository.AddAsync(account);
        return OperationResult<Account>.Ok(account);
    }

    public async Task<OperationResult<Account>> UpdateAsync(Account account)
    {
        if (account == null || string.IsNullOrWhiteSpace(account.Name))
        {
            return OperationResult<Account>.Fail("Назва рахунку не може бути порожньою.");
        }

        if (account.Balance < 0)
        {
            return OperationResult<Account>.Fail("Баланс рахунку не може бути від'ємним.");
        }

        var existing = await _accountRepository.GetByIdAsync(account.Id);
        if (existing == null)
        {
            return OperationResult<Account>.Fail("Рахунок не знайдено.");
        }

        existing.Name = account.Name.Trim();
        existing.Type = account.Type;
        existing.Currency = account.Currency;
        existing.Balance = account.Balance;

        await _accountRepository.UpdateAsync(existing);
        return OperationResult<Account>.Ok(existing);
    }

    public async Task<OperationResult<bool>> DeleteAsync(int id)
    {
        var existing = await _accountRepository.GetByIdAsync(id);
        if (existing == null)
        {
            return OperationResult<bool>.Fail("Рахунок не знайдено.");
        }

        var hasTransactions = (existing.Transactions != null && existing.Transactions.Count > 0)
            || await _accountRepository.HasTransactionsAsync(id);

        if (hasTransactions)
        {
            return OperationResult<bool>.Fail("Неможливо видалити рахунок, до якого прив'язані транзакції.");
        }

        await _accountRepository.DeleteAsync(id);
        return OperationResult<bool>.Ok(true);
    }

    public async Task<decimal> GetTotalBalanceAsync()
    {
        var accounts = await _accountRepository.GetAllAsync() ?? new List<Account>();
        return accounts.Sum(a => a.Balance);
    }
}
