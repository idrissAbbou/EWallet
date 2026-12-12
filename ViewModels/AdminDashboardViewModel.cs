
namespace EWallet.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalAccounts { get; set; }
    public int TotalTransactions { get; set; }
    public int TotalCategories { get; set; }

    public List<MonthlyTransactionCountViewModel> MonthlyTransactions { get; set; } = new();

    public List<CategoryTransactionCountViewModel> CategoryTransactions { get; set; } = new();
}

public class MonthlyTransactionCountViewModel
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int Count { get; set; }
}

public class CategoryTransactionCountViewModel
{
    public string CategoryName { get; set; } = string.Empty;
    public int Count { get; set; }
}
