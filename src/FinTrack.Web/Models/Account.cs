using System.ComponentModel.DataAnnotations;

namespace FinTrack.Web.Models;

public class Account
{
    public int Id { get; set; }

    [StringLength(100, ErrorMessage = "Назва рахунку не може перевищувати 100 символів.")]
    public string Name { get; set; } = string.Empty;

    public AccountType Type { get; set; } = AccountType.Card;

    public decimal Balance { get; set; }

    public Currency Currency { get; set; } = Currency.UAH;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
}
