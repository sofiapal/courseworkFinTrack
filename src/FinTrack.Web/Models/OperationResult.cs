namespace FinTrack.Web.Models;

public class OperationResult<T>
{
    public bool IsSuccess { get; set; }
    public T? Data { get; set; }
    public string? ErrorMessage { get; set; }
    public string? BudgetWarning { get; set; }

    public static OperationResult<T> Ok(T data, string? budgetWarning = null) => new()
    {
        IsSuccess = true,
        Data = data,
        BudgetWarning = budgetWarning
    };

    public static OperationResult<T> Fail(string errorMessage) => new()
    {
        IsSuccess = false,
        ErrorMessage = errorMessage
    };
}
