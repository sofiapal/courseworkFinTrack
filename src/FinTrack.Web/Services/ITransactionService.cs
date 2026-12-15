using FinTrack.Web.Models;

namespace FinTrack.Web.Services;

public interface ITransactionService
{
    Task<List<Transaction>> GetAllAsync();
    Task<List<Transaction>> GetFilteredAsync(TransactionFilterViewModel? filter);
    Task<Transaction?> GetByIdAsync(int id);
    Task<OperationResult<Transaction>> CreateAsync(Transaction transaction);
    Task<OperationResult<Transaction>> UpdateAsync(Transaction transaction);
    Task<OperationResult<bool>> DeleteAsync(int id);
}
