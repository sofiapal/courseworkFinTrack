using FinTrack.Web.Models;

namespace FinTrack.Web.Services;

public interface IAccountService
{
    Task<List<Account>> GetAllAsync();
    Task<Account?> GetByIdAsync(int id);
    Task<OperationResult<Account>> CreateAsync(Account account);
    Task<OperationResult<Account>> UpdateAsync(Account account);
    Task<OperationResult<bool>> DeleteAsync(int id);
    Task<decimal> GetTotalBalanceAsync();
}
