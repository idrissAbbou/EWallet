
namespace EWallet.ViewModels;

public class AccountListItemViewModel
{
    public int IdAccount { get; set; }
    public int IdUser { get; set; }

    public string NumeroCompte { get; set; } = "";
    public string TypeAccount { get; set; } = "Wallet";
    public string Nom { get; set; } = "";
    public string Prenom { get; set; } = "";

    public decimal Solde { get; set; }
    public string Devise { get; set; } = "MAD";
    public string Statut { get; set; } = "";
    public DateTime DateCreation { get; set; }
}
