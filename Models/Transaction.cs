public class Transaction
{
    public int id_transaction { get; set; }
    public string reference_transaction { get; set; }
    public int id_compte_emetteur { get; set; }
    public int id_compte_destinataire { get; set; }
    public int id_categorie { get; set; }
    public decimal montant { get; set; }
    public DateTime date_transaction { get; set; }
    public string type_transaction { get; set; }
    public string description { get; set; }
    public string statut { get; set; }
}