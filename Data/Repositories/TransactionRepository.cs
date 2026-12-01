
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

    // Last 5 transactions for one wallet
    public async Task<List<WalletTransactionViewModel>> GetRecentByAccountIdAsync(
        int accountId)
    {
        const string query = @"
            SELECT TOP (5)
                ReferenceTransaction,
                Montant,
                DateTransaction,
                TypeTransaction,
                Statut,
                IdAccountDestinataire
            FROM dbo.Transactions
            WHERE IdAccountEmetteur = @AccountId
               OR IdAccountDestinataire = @AccountId
            ORDER BY DateTransaction DESC, IdTransaction DESC";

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
                YEAR(DateTransaction) AS [Year],
                MONTH(DateTransaction) AS [Month],
                SUM(CASE
                    WHEN IdAccountDestinataire = @AccountId
                    THEN Montant ELSE 0 END) AS Income,
                SUM(CASE
                    WHEN IdAccountEmetteur = @AccountId
                    THEN Montant ELSE 0 END) AS Expenses
            FROM dbo.Transactions
            WHERE Statut = 'Completed'
              AND (IdAccountEmetteur = @AccountId
                   OR IdAccountDestinataire = @AccountId)
              AND DateTransaction >= @StartDate
              AND DateTransaction < @EndDate
            GROUP BY YEAR(DateTransaction), MONTH(DateTransaction)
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



    // Create a transfer + update balances in one transaction
public async Task<(bool Success, string Message)> CreateTransferAsync(
    int senderAccountId, int receiverAccountId, int categoryId,
    decimal amount, string Description)
{
    await using var connection = _connectionFactory.CreateConnection();
    await connection.OpenAsync();
    await using var tx = await connection.BeginTransactionAsync();

    try
    {
        // 1. Check sender balance
        const string checkSql = "SELECT Solde FROM dbo.Accounts WHERE IdAccount = @Id";
        await using var checkCmd = new SqlCommand(checkSql, connection, (SqlTransaction)tx);
        checkCmd.Parameters.AddWithValue("@Id", senderAccountId);
        var soldeObj = await checkCmd.ExecuteScalarAsync();
        if (soldeObj == null) return (false, "Compte émetteur introuvable.");
        if ((decimal)soldeObj < amount) return (false, "Solde insuffisant.");

        // 2. Check receiver exists
        await using var check2 = new SqlCommand(checkSql, connection, (SqlTransaction)tx);
        check2.Parameters.AddWithValue("@Id", receiverAccountId);
        if (await check2.ExecuteScalarAsync() == null) return (false, "Compte destinataire introuvable.");

        // 3. Update balances
        const string updateSql = "UPDATE dbo.Accounts SET Solde = Solde + @M WHERE IdAccount = @Id";
        await using var u1 = new SqlCommand(updateSql, connection, (SqlTransaction)tx);
        u1.Parameters.AddWithValue("@M", -amount);
        u1.Parameters.AddWithValue("@Id", senderAccountId);
        await u1.ExecuteNonQueryAsync();

        await using var u2 = new SqlCommand(updateSql, connection, (SqlTransaction)tx);
        u2.Parameters.AddWithValue("@M", amount);
        u2.Parameters.AddWithValue("@Id", receiverAccountId);
        await u2.ExecuteNonQueryAsync();

        // 4. Insert transaction
        const string insertSql = @"
            INSERT INTO dbo.Transactions
            (ReferenceTransaction, IdAccountEmetteur, IdAccountDestinataire, id_categorie, Montant, TypeTransaction, Description, Statut, date_validation)
            VALUES (@Ref, @Sender, @Receiver, @Cat, @Amount, N'Transfer', @Desc, N'Completed', SYSUTCDATETIME())";
        await using var ins = new SqlCommand(insertSql, connection, (SqlTransaction)tx);
        ins.Parameters.AddWithValue("@Ref", "TXN-" + Guid.NewGuid().ToString("N")[..10].ToUpper());
        ins.Parameters.AddWithValue("@Sender", senderAccountId);
        ins.Parameters.AddWithValue("@Receiver", receiverAccountId);
        ins.Parameters.AddWithValue("@Cat", categoryId);
        ins.Parameters.AddWithValue("@Amount", amount);
        ins.Parameters.AddWithValue("@Desc", Description ?? "");
        await ins.ExecuteNonQueryAsync();

        await tx.CommitAsync();
        return (true, "Transfert réussi !");
    }
    catch (Exception ex)
    {
        await tx.RollbackAsync();
        return (false, ex.Message);
    }
}

// Get account by numero_compte (for transfer by account number)
public async Task<int?> GetAccountIdByNumeroAsync(string numero)
{
    await using var connection = _connectionFactory.CreateConnection();
    await connection.OpenAsync();
    await using var cmd = new SqlCommand("SELECT IdAccount FROM dbo.Accounts WHERE NumeroCompte = @N", connection);
    cmd.Parameters.AddWithValue("@N", numero);
    var r = await cmd.ExecuteScalarAsync();
    return r == null ? null : (int)r;
}

}
