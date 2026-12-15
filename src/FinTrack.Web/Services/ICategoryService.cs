using FinTrack.Web.Models;

namespace FinTrack.Web.Services;

public interface ICategoryService
{
    Task<List<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);
    Task<OperationResult<Category>> CreateAsync(Category category);
    Task<OperationResult<Category>> UpdateAsync(Category category);
    Task<OperationResult<bool>> DeleteAsync(int id);
}
