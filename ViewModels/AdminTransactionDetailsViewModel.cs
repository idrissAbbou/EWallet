using System.Text.Json.Serialization;
using EWallet.Models;

namespace EWallet.ViewModels;

public class AdminTransactionDetailsViewModel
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

    public decimal? OldBalanceOrg { get; set; }

    public decimal? NewBalanceOrig { get; set; }

    public decimal? OldBalanceDest { get; set; }

    public decimal? NewBalanceDest { get; set; }

    public FraudReport? LatestReport { get; set; }

    public FraudShapExplanationViewModel? FeatureExplanation { get; set; }

    public bool FeatureExplanationInvalid { get; set; }

    public bool HasBalanceSnapshots =>
        OldBalanceOrg.HasValue &&
        NewBalanceOrig.HasValue &&
        OldBalanceDest.HasValue &&
        NewBalanceDest.HasValue;
}

public class PythonAnalysisRequest
{
    [JsonPropertyName("transaction_id")]
    public int TransactionId { get; set; }

    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("amount")]
    public decimal Amount { get; set; }

    [JsonPropertyName("oldbalanceOrg")]
    public decimal? OldBalanceOrg { get; set; }

    [JsonPropertyName("newbalanceOrig")]
    public decimal? NewBalanceOrig { get; set; }

    [JsonPropertyName("oldbalanceDest")]
    public decimal? OldBalanceDest { get; set; }

    [JsonPropertyName("newbalanceDest")]
    public decimal? NewBalanceDest { get; set; }

    [JsonIgnore]
    public bool HasBalanceSnapshots =>
        OldBalanceOrg.HasValue &&
        NewBalanceOrig.HasValue &&
        OldBalanceDest.HasValue &&
        NewBalanceDest.HasValue;
}

public class PythonAnalysisResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("transaction_id")]
    public int TransactionId { get; set; }

    [JsonPropertyName("report")]
    public string Report { get; set; } = string.Empty;
}

public class FraudShapExplanationViewModel
{
    [JsonPropertyName("model")]
    public string Model { get; set; } = string.Empty;

    [JsonPropertyName("explanation_method")]
    public string ExplanationMethod { get; set; } = string.Empty;

    [JsonPropertyName("prediction")]
    public int Prediction { get; set; }

    [JsonPropertyName("label")]
    public string Label { get; set; } = string.Empty;

    [JsonPropertyName("fraud_score")]
    public decimal FraudScore { get; set; }

    [JsonPropertyName("legitimate_score")]
    public decimal LegitimateScore { get; set; }

    [JsonPropertyName("output_scale")]
    public string OutputScale { get; set; } = string.Empty;

    [JsonPropertyName("baseline")]
    public decimal Baseline { get; set; }

    [JsonPropertyName("raw_model_output")]
    public decimal RawModelOutput { get; set; }

    [JsonPropertyName("additivity_error")]
    public decimal AdditivityError { get; set; }

    [JsonPropertyName("feature_contributions")]
    public List<FraudFeatureContributionViewModel> FeatureContributions { get; set; } = [];

    [JsonPropertyName("interpretation_note")]
    public string InterpretationNote { get; set; } = string.Empty;
}

public class FraudFeatureContributionViewModel
{
    [JsonPropertyName("feature")]
    public string Feature { get; set; } = string.Empty;

    [JsonPropertyName("feature_value")]
    public decimal FeatureValue { get; set; }

    [JsonPropertyName("shap_value")]
    public decimal ShapValue { get; set; }

    [JsonPropertyName("direction")]
    public string Direction { get; set; } = string.Empty;
}
