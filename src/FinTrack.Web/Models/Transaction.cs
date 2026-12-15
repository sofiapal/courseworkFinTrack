using System.ComponentModel.DataAnnotations;

namespace FinTrack.Web.Models;

public class Transaction
{
    public int Id { get; set; }

    public int AccountId { get; set; }

    public int CategoryId { get; set; }

    public decimal Amount { get; set; }

    public TransactionType Type { get; set; } = TransactionType.Expense;

    [DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [StringLength(250, ErrorMessage = "Опис не може перевищувати 250 символів.")]
    public string Description { get; set; } = string.Empty;

    public Account? Account { get; set; }

    public Category? Category { get; set; }
}
