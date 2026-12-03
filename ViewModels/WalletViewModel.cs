namespace EWallet.ViewModels;

public class WalletViewModel
{
    public bool HasAccount { get; set; }

    public string? NumeroCompte { get; set; }

    public decimal Solde { get; set; }

    public string Devise { get; set; } = "MAD";

    public string? Statut { get; set; }

    public DateTime DateCreation { get; set; }

    public string Nom { get; set; } = string.Empty;

    public string Prenom { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public string? PhoneNumber { get; set; }

    public DateTime UserDateCreation { get; set; }

    // Transaction dashboard data
    public List<WalletTransactionViewModel> RecentTransactions { get; set; } = new();

    public List<MonthlyTransactionSummaryViewModel> MonthlySummary { get; set; } = new();
}

public class WalletTransactionViewModel
{
    public string Reference { get; set; } = "";

    public decimal Amount { get; set; }

    public DateTime Date { get; set; }

    public string Type { get; set; } = "";

    public string Status { get; set; } = "";

    public bool IsIncoming { get; set; }
}

public class MonthlyTransactionSummaryViewModel
{
    public int Year { get; set; }

    public int Month { get; set; }

    public decimal Income { get; set; }

    public decimal Expenses { get; set; }
}