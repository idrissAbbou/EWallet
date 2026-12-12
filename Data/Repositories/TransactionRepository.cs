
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

    public async Task<List<AdminTransactionListItemViewModel>> GetAllForAdminAsync(
        int page = 1,
        int pageSize = 20)
    {
        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);

        const string query = @"
            SELECT
                t.id_transaction,
                t.reference_transaction,
                CONCAT(COALESCE(sender_user.Prenom, ''), ' ',
                       COALESCE(sender_user.Nom, '')),
                sender.numero_compte,
                CONCAT(COALESCE(receiver_user.Prenom, ''), ' ',
                       COALESCE(receiver_user.Nom, '')),
                receiver.numero_compte,
                t.montant,
                sender.devise,
                c.nom_categorie,
                t.type_transaction,
                t.statut,
                t.date_transaction,
                t.date_validation,
                t.description,
                report.Prediction,
                report.FraudScore
            FROM dbo.Transactions t
            INNER JOIN dbo.Accounts sender
                ON sender.id_account = t.id_compte_emetteur
            LEFT JOIN dbo.AspNetUsers sender_user
                ON sender_user.Id = sender.id_user
            INNER JOIN dbo.Accounts receiver
                ON receiver.id_account = t.id_compte_destinataire
            LEFT JOIN dbo.AspNetUsers receiver_user
                ON receiver_user.Id = receiver.id_user
            INNER JOIN dbo.Categories c
                ON c.id_categorie = t.id_categorie
            OUTER APPLY (
                SELECT TOP (1) Prediction, FraudScore
                FROM dbo.FraudReports
                WHERE TransactionId = t.id_transaction
                ORDER BY CreatedAt DESC, Id DESC
            ) report
            ORDER BY t.date_transaction DESC, t.id_transaction DESC
            OFFSET @Offset ROWS
            FETCH NEXT @PageSize ROWS ONLY";

        var transactions = new List<AdminTransactionListItemViewModel>();
        int offset = (page - 1) * pageSize;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@Offset", offset);
        command.Parameters.AddWithValue("@PageSize", pageSize);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            transactions.Add(new AdminTransactionListItemViewModel
            {
                IdTransaction = reader.GetInt32(0),
                Reference = reader.GetString(1),
                SenderName = reader.GetString(2).Trim(),
                SenderAccountNumber = reader.GetString(3),
                RecipientName = reader.GetString(4).Trim(),
                RecipientAccountNumber = reader.GetString(5),
                Amount = reader.GetDecimal(6),
                Currency = reader.GetString(7),
                Category = reader.GetString(8),
                Type = reader.GetString(9),
                Status = reader.GetString(10),
                Date = reader.GetDateTime(11),
                ValidatedAt = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                Description = reader.IsDBNull(13) ? null : reader.GetString(13),
                Prediction = reader.IsDBNull(14) ? null : reader.GetByte(14),
                FraudScore = reader.IsDBNull(15) ? null : reader.GetDecimal(15)
            });
        }

        return transactions;
    }

    public async Task<int> GetTotalTransactionCountAsync()
    {
        const string query = "SELECT COUNT(*) FROM dbo.Transactions";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    // Monthly transaction counts for the admin dashboard
    public async Task<List<MonthlyTransactionCountViewModel>>
        GetMonthlyTransactionCountsAsync()
    {
        const string query = @"
            SELECT
                YEAR(date_transaction) AS [Year],
                MONTH(date_transaction) AS [Month],
                COUNT(*) AS [Count]
            FROM dbo.Transactions
            WHERE date_transaction >= @StartDate
              AND date_transaction < @EndDate
            GROUP BY YEAR(date_transaction), MONTH(date_transaction)
            ORDER BY [Year], [Month]";

        var summaries = new List<MonthlyTransactionCountViewModel>();

        var today = DateTime.UtcNow;
        var currentMonth = new DateTime(today.Year, today.Month, 1);
        var startDate = currentMonth.AddMonths(-5);
        var endDate = currentMonth.AddMonths(1);

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@StartDate", startDate);
        command.Parameters.AddWithValue("@EndDate", endDate);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            summaries.Add(new MonthlyTransactionCountViewModel
            {
                Year = reader.GetInt32(0),
                Month = reader.GetInt32(1),
                Count = reader.GetInt32(2)
            });
        }

        return summaries;
    }

    // Transaction counts by category for the admin dashboard
    public async Task<List<CategoryTransactionCountViewModel>>
        GetCategoryTransactionCountsAsync()
    {
        const string query = @"
            SELECT
                c.nom_categorie,
                COUNT(t.id_transaction) AS [Count]
            FROM dbo.Categories c
            LEFT JOIN dbo.Transactions t
                ON t.id_categorie = c.id_categorie
            GROUP BY c.id_categorie, c.nom_categorie
            ORDER BY [Count] DESC, c.nom_categorie";

        var categories = new List<CategoryTransactionCountViewModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            categories.Add(new CategoryTransactionCountViewModel
            {
                CategoryName = reader.GetString(0),
                Count = reader.GetInt32(1)
            });
        }

        return categories;
    }

    public async Task<AdminTransactionDetailsViewModel?> GetDetailsForAdminAsync(
        int transactionId)
    {
        const string query = @"
            SELECT
                t.id_transaction,
                t.reference_transaction,
                CONCAT(COALESCE(sender_user.Prenom, ''), ' ',
                       COALESCE(sender_user.Nom, '')),
                sender.numero_compte,
                CONCAT(COALESCE(receiver_user.Prenom, ''), ' ',
                       COALESCE(receiver_user.Nom, '')),
                receiver.numero_compte,
                t.montant,
                sender.devise,
                c.nom_categorie,
                t.type_transaction,
                t.statut,
                t.date_transaction,
                t.date_validation,
                t.description,
                t.oldbalance_org,
                t.newbalance_orig,
                t.oldbalance_dest,
                t.newbalance_dest,
                report.Id,
                report.ModelName,
                report.Prediction,
                report.FraudScore,
                report.RawModelOutput,
                report.Baseline,
                report.ExplanationMethod,
                report.ShapExplanationJson,
                report.AIReport,
                report.CreatedAt
            FROM dbo.Transactions t
            INNER JOIN dbo.Accounts sender
                ON sender.id_account = t.id_compte_emetteur
            LEFT JOIN dbo.AspNetUsers sender_user
                ON sender_user.Id = sender.id_user
            INNER JOIN dbo.Accounts receiver
                ON receiver.id_account = t.id_compte_destinataire
            LEFT JOIN dbo.AspNetUsers receiver_user
                ON receiver_user.Id = receiver.id_user
            INNER JOIN dbo.Categories c
                ON c.id_categorie = t.id_categorie
            OUTER APPLY (
                SELECT TOP (1)
                    Id,
                    ModelName,
                    Prediction,
                    FraudScore,
                    RawModelOutput,
                    Baseline,
                    ExplanationMethod,
                    ShapExplanationJson,
                    AIReport,
                    CreatedAt
                FROM dbo.FraudReports
                WHERE TransactionId = t.id_transaction
                ORDER BY CreatedAt DESC, Id DESC
            ) report
            WHERE t.id_transaction = @TransactionId";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@TransactionId", transactionId);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        var details = new AdminTransactionDetailsViewModel
        {
            IdTransaction = reader.GetInt32(0),
            Reference = reader.GetString(1),
            SenderName = reader.GetString(2).Trim(),
            SenderAccountNumber = reader.GetString(3),
            RecipientName = reader.GetString(4).Trim(),
            RecipientAccountNumber = reader.GetString(5),
            Amount = reader.GetDecimal(6),
            Currency = reader.GetString(7),
            Category = reader.GetString(8),
            Type = reader.GetString(9),
            Status = reader.GetString(10),
            Date = reader.GetDateTime(11),
            ValidatedAt = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
            Description = reader.IsDBNull(13) ? null : reader.GetString(13),
            OldBalanceOrg = reader.IsDBNull(14) ? null : reader.GetDecimal(14),
            NewBalanceOrig = reader.IsDBNull(15) ? null : reader.GetDecimal(15),
            OldBalanceDest = reader.IsDBNull(16) ? null : reader.GetDecimal(16),
            NewBalanceDest = reader.IsDBNull(17) ? null : reader.GetDecimal(17)
        };

        if (!reader.IsDBNull(18))
        {
            details.LatestReport = new FraudReport
            {
                Id = reader.GetInt64(18),
                TransactionId = details.IdTransaction,
                ModelName = reader.GetString(19),
                Prediction = reader.GetByte(20),
                FraudScore = reader.GetDecimal(21),
                RawModelOutput = reader.IsDBNull(22) ? null : reader.GetDecimal(22),
                Baseline = reader.IsDBNull(23) ? null : reader.GetDecimal(23),
                ExplanationMethod = reader.IsDBNull(24) ? null : reader.GetString(24),
                ShapExplanationJson = reader.IsDBNull(25) ? null : reader.GetString(25),
                AIReport = reader.IsDBNull(26) ? null : reader.GetString(26),
                CreatedAt = reader.GetDateTime(27)
            };
        }

        return details;
    }

    public async Task<PythonAnalysisRequest?> GetForAnalysisAsync(
        int transactionId)
    {
        const string query = @"
            SELECT id_transaction, UPPER(type_transaction), montant,
                   oldbalance_org, newbalance_orig,
                   oldbalance_dest, newbalance_dest
            FROM dbo.Transactions
            WHERE id_transaction = @TransactionId";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@TransactionId", transactionId);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;

        return new PythonAnalysisRequest
        {
            TransactionId = reader.GetInt32(0),
            Type = reader.GetString(1),
            Amount = reader.GetDecimal(2),
            OldBalanceOrg = reader.IsDBNull(3) ? null : reader.GetDecimal(3),
            NewBalanceOrig = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
            OldBalanceDest = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            NewBalanceDest = reader.IsDBNull(6) ? null : reader.GetDecimal(6)
        };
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

    // Expenses by category for the client dashboard
    public async Task<List<CategoryExpenseViewModel>>
        GetCategoryExpensesAsync(int accountId)
    {
        const string query = @"
            SELECT
                c.nom_categorie,
                SUM(t.montant) AS Amount
            FROM dbo.Transactions t
            INNER JOIN dbo.Categories c
                ON c.id_categorie = t.id_categorie
            WHERE t.id_compte_emetteur = @AccountId
              AND t.statut = 'Completed'
              AND t.date_transaction >= @StartDate
              AND t.date_transaction < @EndDate
            GROUP BY c.id_categorie, c.nom_categorie
            ORDER BY Amount DESC, c.nom_categorie";

        var expenses = new List<CategoryExpenseViewModel>();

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
            expenses.Add(new CategoryExpenseViewModel
            {
                CategoryName = reader.GetString(0),
                Amount = reader.GetDecimal(1)
            });
        }

        return expenses;
    }

    // VIREMENT : retourne null si OK, sinon le message d'erreur
    public async Task<string?> CreateTransferAsync(
        int senderId, string receiverNumber, int categoryId,
        decimal amount, string? description, string? reference = null)
    {
        if (amount <= 0 || decimal.Round(amount, 2) != amount)
            return "Invalid transfer amount.";

        reference ??= "TX" + Guid.NewGuid().ToString("N")[..16].ToUpper();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        // Si on sort sans Commit(), tout est annulé automatiquement
        await using var transaction = connection.BeginTransaction();

        // Capture the balances from the same atomic updates used for the transfer.
        var debit = new SqlCommand(@"
            UPDATE dbo.Accounts
            SET solde = solde - @Amount
            OUTPUT DELETED.solde, INSERTED.solde
            WHERE id_account = @SenderId
              AND statut = 'Active'
              AND is_deleted = 0
              AND solde >= @Amount",
            connection, transaction);
        debit.Parameters.AddWithValue("@Amount", amount);
        debit.Parameters.AddWithValue("@SenderId", senderId);

        decimal oldSenderBalance;
        decimal newSenderBalance;

        await using (var debitReader = await debit.ExecuteReaderAsync())
        {
            if (!await debitReader.ReadAsync())
                return "Solde insuffisant ou compte non actif.";

            oldSenderBalance = debitReader.GetDecimal(0);
            newSenderBalance = debitReader.GetDecimal(1);
        }

        var credit = new SqlCommand(@"
            UPDATE dbo.Accounts
            SET solde = solde + @Amount
            OUTPUT INSERTED.id_account, DELETED.solde, INSERTED.solde
            WHERE numero_compte = @Number AND id_account <> @SenderId
              AND statut = 'Active' AND is_deleted = 0",
            connection, transaction);
        credit.Parameters.AddWithValue("@Amount", amount);
        credit.Parameters.AddWithValue("@Number", receiverNumber.Trim());
        credit.Parameters.AddWithValue("@SenderId", senderId);

        int receiverId;
        decimal oldReceiverBalance;
        decimal newReceiverBalance;

        await using (var creditReader = await credit.ExecuteReaderAsync())
        {
            if (!await creditReader.ReadAsync())
                return "Compte destinataire invalide.";

            receiverId = creditReader.GetInt32(0);
            oldReceiverBalance = creditReader.GetDecimal(1);
            newReceiverBalance = creditReader.GetDecimal(2);
        }

        var insert = new SqlCommand(@"
            INSERT INTO dbo.Transactions
                (reference_transaction, id_compte_emetteur, id_compte_destinataire,
                 id_categorie, montant, date_validation, description, statut,
                 oldbalance_org, newbalance_orig, oldbalance_dest, newbalance_dest)
            VALUES
                (@Ref, @SenderId, @ReceiverId, @CategoryId, @Amount,
                 SYSUTCDATETIME(), @Description, 'Completed',
                 @OldSenderBalance, @NewSenderBalance,
                 @OldReceiverBalance, @NewReceiverBalance)",
            connection, transaction);

        insert.Parameters.AddWithValue("@Ref", reference);
        insert.Parameters.AddWithValue("@SenderId", senderId);
        insert.Parameters.AddWithValue("@ReceiverId", receiverId);
        insert.Parameters.AddWithValue("@CategoryId", categoryId);
        insert.Parameters.AddWithValue("@Amount", amount);
        insert.Parameters.AddWithValue("@Description", (object?)description ?? DBNull.Value);
        insert.Parameters.AddWithValue("@OldSenderBalance", oldSenderBalance);
        insert.Parameters.AddWithValue("@NewSenderBalance", newSenderBalance);
        insert.Parameters.AddWithValue("@OldReceiverBalance", oldReceiverBalance);
        insert.Parameters.AddWithValue("@NewReceiverBalance", newReceiverBalance);

        // Prevent duplicate transfers using the unique reference.
        try
        {
            await insert.ExecuteNonQueryAsync();
        }
        catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
        {
            return "This transfer reference has already been used.";
        }

        transaction.Commit();
        return null;
    }
}
