namespace EWallet.Models;

public class Transaction
{
    public int IdTransaction { get; set; }

    public string ReferenceTransaction { get; set; } = string.Empty;

    public int IdAccount { get; set; }
    public Account? Account { get; set; }

    public int IdCompteEmetteur { get; set; }
    public int IdCompteDestinataire { get; set; }

    public int IdCategorie { get; set; }
    public Category? Category { get; set; }

    public string TypeTransaction { get; set; } = "Transfer";

    public decimal Montant { get; set; }

    public DateTime DateTransaction { get; set; } = DateTime.UtcNow;

    public DateTime? DateValidation { get; set; }

    public string? Description { get; set; }

    public string Statut { get; set; } = "Pending";
}