using FinTrack.Web.Models;

namespace FinTrack.Web.Repositories;

public interface IAccountRepository
{
    Task<List<Account>> GetAllAsync();
    Task<Account?> GetByIdAsync(int id);
    Task AddAsync(Account account);
    Task UpdateAsync(Account account);
    Task DeleteAsync(int id);
    Task<bool> HasTransactionsAsync(int accountId);
}
