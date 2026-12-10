
using EWallet.Models;
using EWallet.ViewModels;
using Microsoft.Data.SqlClient;

namespace EWallet.Data.Repositories;

public class TransactionRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public TransactionRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }


    // Liste base dyal wa7ed compte
    public async Task<List<Transaction>> GetAllByAccountIdAsync(int accountId)
    {
        const string query = @"
            SELECT id_transaction, reference_transaction, id_compte_emetteur,
                   id_compte_destinataire, id_categorie, montant,
                   date_transaction, date_validation, type_transaction,
                   description, statut
            FROM dbo.Transactions
            WHERE id_compte_emetteur = @AccountId
               OR id_compte_destinataire = @AccountId
            ORDER BY date_transaction DESC";

        var list = new List<Transaction>();
        await using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(query, conn);
        cmd.Parameters.AddWithValue("@AccountId", accountId);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new Transaction
            {
                IdTransaction = reader.GetInt32(0),
                ReferenceTransaction = reader.GetString(1),
                IdCompteEmetteur = reader.GetInt32(2),
                IdCompteDestinataire = reader.GetInt32(3),
                IdCategorie = reader.GetInt32(4),
                Montant = reader.GetDecimal(5),
                DateTransaction = reader.GetDateTime(6),
                DateValidation = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                TypeTransaction = reader.GetString(8),
                Description = reader.IsDBNull(9) ? null : reader.GetString(9),
                Statut = reader.GetString(10)
            });
        }
        return list;
    }

    // Ajouter base - Transfer
    public async Task AddAsync(Transaction t)
    {
        const string query = @"
            INSERT INTO dbo.Transactions
            (reference_transaction, id_compte_emetteur, id_compte_destinataire,
             id_categorie, montant, date_transaction, type_transaction, description, statut)
            VALUES (@ref, @emetteur, @dest, @cat, @montant, @date, @type, @desc, @statut)";

        // Reference unique - obligatoire f base dyalek
        if (string.IsNullOrWhiteSpace(t.ReferenceTransaction))
            t.ReferenceTransaction = "TRX-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "-" + new Random().Next(1000, 9999);

        await using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();
        await using var cmd = new SqlCommand(query, conn);
        cmd.Parameters.AddWithValue("@ref", t.ReferenceTransaction);
        cmd.Parameters.AddWithValue("@emetteur", t.IdCompteEmetteur);
        cmd.Parameters.AddWithValue("@dest", t.IdCompteDestinataire);
        cmd.Parameters.AddWithValue("@cat", t.IdCategorie);
        cmd.Parameters.AddWithValue("@montant", t.Montant);
        cmd.Parameters.AddWithValue("@date", t.DateTransaction == default ? DateTime.UtcNow : t.DateTransaction);
        cmd.Parameters.AddWithValue("@type", t.TypeTransaction);
        cmd.Parameters.AddWithValue("@desc", (object?)t.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@statut", t.Statut);
        await cmd.ExecuteNonQueryAsync();
    }

    // Last 5 transactions for one wallet
    public async Task<List<WalletTransactionViewModel>> GetRecentByAccountIdAsync(
        int accountId)
    {
        const string query = @"
            SELECT TOP (5)
                reference_transaction,
                montant,
                date_transaction,
                type_transaction,
                statut,
                id_compte_destinataire
            FROM dbo.Transactions
            WHERE id_compte_emetteur = @AccountId
               OR id_compte_destinataire = @AccountId
            ORDER BY date_transaction DESC, id_transaction DESC";

        var transactions = new List<WalletTransactionViewModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@AccountId", accountId);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            transactions.Add(new WalletTransactionViewModel
            {
                Reference = reader.GetString(0),
                Amount = reader.GetDecimal(1),
                Date = reader.GetDateTime(2),
                Type = reader.GetString(3),
                Status = reader.GetString(4),
                IsIncoming = reader.GetInt32(5) == accountId
            });
        }

        return transactions;
    }

    // Monthly income and expenses - completed transactions only
    public async Task<List<MonthlyTransactionSummaryViewModel>>
        GetMonthlySummaryAsync(int accountId)
    {
        const string query = @"
            SELECT
                YEAR(date_transaction) AS [Year],
                MONTH(date_transaction) AS [Month],
                SUM(CASE
                    WHEN id_compte_destinataire = @AccountId
                    THEN montant ELSE 0 END) AS Income,
                SUM(CASE
                    WHEN id_compte_emetteur = @AccountId
                    THEN montant ELSE 0 END) AS Expenses
            FROM dbo.Transactions
            WHERE statut = 'Completed'
              AND (id_compte_emetteur = @AccountId
                   OR id_compte_destinataire = @AccountId)
              AND date_transaction >= @StartDate
              AND date_transaction < @EndDate
            GROUP BY YEAR(date_transaction), MONTH(date_transaction)
            ORDER BY [Year], [Month]";

        var summaries = new List<MonthlyTransactionSummaryViewModel>();

        var today = DateTime.UtcNow;
        var currentMonth = new DateTime(today.Year, today.Month, 1);
        var startDate = currentMonth.AddMonths(-5);
        var endDate = currentMonth.AddMonths(1);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@AccountId", accountId);
        command.Parameters.AddWithValue("@StartDate", startDate);
        command.Parameters.AddWithValue("@EndDate", endDate);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            summaries.Add(new MonthlyTransactionSummaryViewModel
            {
                Year = reader.GetInt32(0),
                Month = reader.GetInt32(1),
                Income = reader.GetDecimal(2),
                Expenses = reader.GetDecimal(3)
            });
        }

        return summaries;
    }

    // VIREMENT : retourne null si OK, sinon le message d'erreur
    public async Task<string?> CreateTransferAsync(
        int senderId, string receiverNumber, int categoryId,
        decimal amount, string? description)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        // Si on sort sans Commit(), tout est annulé automatiquement
        await using var transaction = connection.BeginTransaction();

        // 1. Débiter l'émetteur (seulement si le solde est suffisant)
        var debit = new SqlCommand(@"
            UPDATE dbo.Accounts SET solde = solde - @Amount
            WHERE id_account = @SenderId AND statut = 'Active' AND solde >= @Amount",
            connection, transaction);
        debit.Parameters.AddWithValue("@Amount", amount);
        debit.Parameters.AddWithValue("@SenderId", senderId);

        if (await debit.ExecuteNonQueryAsync() == 0)
            return "Solde insuffisant ou compte non actif.";

        // 2. Créditer le destinataire (on récupère son id)
        var credit = new SqlCommand(@"
            UPDATE dbo.Accounts SET solde = solde + @Amount
            OUTPUT INSERTED.id_account
            WHERE numero_compte = @Number AND id_account <> @SenderId
              AND statut = 'Active' AND is_deleted = 0",
            connection, transaction);
        credit.Parameters.AddWithValue("@Amount", amount);
        credit.Parameters.AddWithValue("@Number", receiverNumber.Trim());
        credit.Parameters.AddWithValue("@SenderId", senderId);

        if (await credit.ExecuteScalarAsync() is not int receiverId)
            return "Compte destinataire invalide.";

        // 3. Enregistrer la transaction
        var insert = new SqlCommand(@"
            INSERT INTO dbo.Transactions
                (reference_transaction, id_compte_emetteur, id_compte_destinataire,
                 id_categorie, montant, date_validation, description, statut)
            VALUES
                (@Ref, @SenderId, @ReceiverId, @CategoryId, @Amount,
                 SYSUTCDATETIME(), @Description, 'Completed')",
            connection, transaction);
        insert.Parameters.AddWithValue("@Ref", "TX" + Guid.NewGuid().ToString("N")[..16].ToUpper());
        insert.Parameters.AddWithValue("@SenderId", senderId);
        insert.Parameters.AddWithValue("@ReceiverId", receiverId);
        insert.Parameters.AddWithValue("@CategoryId", categoryId);
        insert.Parameters.AddWithValue("@Amount", amount);
        insert.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
        await insert.ExecuteNonQueryAsync();

        transaction.Commit();
        return null;
    }
}
