using System;
using System.Collections.Generic;
using System.Data.SqlClient;

public class TransactionRepository
{
    string cnStr = "Server=.\\SQLEXPRESS;Database=EWallet;Trusted_Connection=True;";

    public List<Transaction> GetAll()
    {
        List<Transaction> list = new List<Transaction>();
        SqlConnection cn = new SqlConnection(cnStr);
        cn.Open();
        SqlCommand cmd = new SqlCommand("SELECT * FROM Transactions", cn);
        SqlDataReader dr = cmd.ExecuteReader();
        while (dr.Read())
        {
            list.Add(new Transaction
            {
                id_transaction = (int)dr["id_transaction"],
                reference_transaction = dr["reference_transaction"].ToString(),
                id_compte_emetteur = (int)dr["id_compte_emetteur"],
                id_compte_destinataire = (int)dr["id_compte_destinataire"],
                id_categorie = (int)dr["id_categorie"],
                montant = (decimal)dr["montant"],
                date_transaction = (DateTime)dr["date_transaction"],
                type_transaction = dr["type_transaction"].ToString(),
                description = dr["description"].ToString(),
                statut = dr["statut"].ToString()
            });
        }
        cn.Close();
        return list;
    }

    public void Add(Transaction t)
    {
        SqlConnection cn = new SqlConnection(cnStr);
        cn.Open();
        SqlCommand cmd = new SqlCommand("INSERT INTO Transactions (reference_transaction, id_compte_emetteur, id_compte_destinataire, id_categorie, montant, type_transaction, description, statut) VALUES (@ref, @em, @dest, @cat, @mont, @type, @desc, @stat)", cn);
        cmd.Parameters.AddWithValue("@ref", t.reference_transaction);
        cmd.Parameters.AddWithValue("@em", t.id_compte_emetteur);
        cmd.Parameters.AddWithValue("@dest", t.id_compte_destinataire);
        cmd.Parameters.AddWithValue("@cat", t.id_categorie);
        cmd.Parameters.AddWithValue("@mont", t.montant);
        cmd.Parameters.AddWithValue("@type", t.type_transaction);
        cmd.Parameters.AddWithValue("@desc", t.description);
        cmd.Parameters.AddWithValue("@stat", t.statut);
        cmd.ExecuteNonQuery();
        cn.Close();
    }
}