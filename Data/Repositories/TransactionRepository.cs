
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
}
