namespace EWallet.ViewModels;

public class AdminTransactionListItemViewModel
{
    public int IdTransaction { get; set; }

    public string Reference { get; set; } = string.Empty;

    public string SenderName { get; set; } = string.Empty;

    public string SenderAccountNumber { get; set; } = string.Empty;

    public string RecipientName { get; set; } = string.Empty;

    public string RecipientAccountNumber { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string Currency { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Type { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTime Date { get; set; }

    public DateTime? ValidatedAt { get; set; }

    public string? Description { get; set; }

    public byte? Prediction { get; set; }

    public decimal? FraudScore { get; set; }
}
