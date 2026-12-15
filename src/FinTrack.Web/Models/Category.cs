using System.ComponentModel.DataAnnotations;

namespace FinTrack.Web.Models;

public class Category
{
    public int Id { get; set; }

    [StringLength(100, ErrorMessage = "Назва категорії не може перевищувати 100 символів.")]
    public string Name { get; set; } = string.Empty;

    public TransactionType Type { get; set; } = TransactionType.Expense;

    public decimal? MonthlyLimit { get; set; }

    [StringLength(20)]
    public string ColorHex { get; set; } = "#0d6efd";

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
