namespace FinTrack.Web.Models;

public static class UiFormatHelper
{
    public static string AccountTypeLabel(AccountType type) => type switch
    {
        AccountType.Card => "Банківська картка",
        AccountType.Cash => "Готівка",
        AccountType.Savings => "Заощадження",
        _ => type.ToString()
    };

    public static string TransactionTypeLabel(TransactionType type) => type switch
    {
        TransactionType.Income => "Дохід",
        TransactionType.Expense => "Витрата",
        _ => type.ToString()
    };

    public static string CurrencySymbol(Currency currency) => currency switch
    {
        Currency.UAH => "₴",
        Currency.USD => "$",
        Currency.EUR => "€",
        _ => currency.ToString()
    };

    public static string FormatMoney(decimal amount, Currency currency = Currency.UAH)
    {
        return $"{amount:N2} {CurrencySymbol(currency)}";
    }
}
