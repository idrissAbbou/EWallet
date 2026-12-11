namespace EWallet.Models;

public class FraudReport
{
    public long Id { get; set; }

    public int TransactionId { get; set; }

    public string ModelName { get; set; } = "XGBoost";

    public byte Prediction { get; set; }

    public decimal FraudScore { get; set; }

    public decimal? RawModelOutput { get; set; }

    public decimal? Baseline { get; set; }

    public string? ExplanationMethod { get; set; }

    public string? ShapExplanationJson { get; set; }

    public string? AIReport { get; set; }

    public DateTime CreatedAt { get; set; }
}
