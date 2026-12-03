using EWallet.Models;
using Microsoft.Data.SqlClient;
using EWallet.ViewModels;

namespace EWallet.Data.Repositories;

public class AccountRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public AccountRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // CREATE ACCOUNT
    public async Task<int> CreateAsync(int userId)
    {
        string accountNumber =
            "EW" + Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();

        const string query = @"
            INSERT INTO Accounts (IdUser, NumeroCompte, TypeAccount, Solde, Devise, DateCreation, Statut, is_deleted)
            OUTPUT INSERTED.IdAccount
            VALUES (@UserId, @AccountNumber, 'Courant', 0, 'MAD', GETDATE(), 'Active', 0);
        ";


        await using var connection =
            _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@UserId", userId);
        command.Parameters.AddWithValue("@AccountNumber", accountNumber);

        object? result = await command.ExecuteScalarAsync();

        if (result is not int accountId)
        {
            throw new InvalidOperationException(
                "Failed to create account or retrieve its ID.");
        }

        return accountId;
    }

    // GET ACCOUNT BY USER ID
    public async Task<Account?> GetByUserIdAsync(int userId)
    {
        const string query = @"
            SELECT
                IdAccount,
                IdUser,
                NumeroCompte,
                TypeAccount,
                Solde,
                Devise,
                DateCreation,
                Statut
            FROM Accounts
            WHERE IdUser = @UserId
              AND is_deleted = 0;
        ";

        await using var connection =
            _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@UserId", userId);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new Account
        {
            IdAccount = reader.GetInt32(0),
            IdUser = reader.GetInt32(1),
            NumeroCompte = reader.GetString(2),
            TypeAccount = reader.GetString(3),
            Solde = reader.GetDecimal(4),
            Devise = reader.GetString(5),
            DateCreation = reader.GetDateTime(6),
            Statut = reader.GetString(7)
        };
    }

    // GET ALL ACCOUNTS WITH PAGINATION + SEARCH + SORT
    public async Task<List<AccountListItemViewModel>> GetAllAsync(
        int page = 1,
        int pageSize = 10,
        string search = "",
        string sort = "")
    {
        var accounts = new List<AccountListItemViewModel>();

        page = Math.Max(1, page);
        pageSize = Math.Max(1, pageSize);
        search = search?.Trim() ?? "";

        string orderBy = sort switch
        {
            "az" => "u.Nom ASC, u.Prenom ASC, a.IdAccount DESC",
            "za" => "u.Nom DESC, u.Prenom DESC, a.IdAccount DESC",
            _ => "a.IdAccount DESC"
        };

        string query = $@"
            SELECT a.IdAccount, a.IdUser, a.NumeroCompte,
                   a.TypeAccount, a.Solde, a.Devise,
                   a.DateCreation, a.Statut,
                   u.Nom, u.Prenom
            FROM dbo.Accounts a
            LEFT JOIN dbo.AspNetUsers u ON a.IdUser = u.Id
            WHERE a.is_deleted = 0
              AND (
                  @Search = ''
                  OR CHARINDEX(@Search, CONCAT(
                      COALESCE(u.Nom, ''), ' ',
                      COALESCE(u.Prenom, '')
                  )) > 0
                  OR CHARINDEX(@Search, CONCAT(
                      COALESCE(u.Prenom, ''), ' ',
                      COALESCE(u.Nom, '')
                  )) > 0
              )
            ORDER BY {orderBy}
            OFFSET @Offset ROWS
            FETCH NEXT @PageSize ROWS ONLY";

        int offset = (page - 1) * pageSize;

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@Search", search);
        command.Parameters.AddWithValue("@Offset", offset);
        command.Parameters.AddWithValue("@PageSize", pageSize);

        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            accounts.Add(new AccountListItemViewModel
            {
                IdAccount = reader.GetInt32(0),
                IdUser = reader.GetInt32(1),
                NumeroCompte = reader.GetString(2),
                TypeAccount = reader.GetString(3),
                Solde = reader.GetDecimal(4),
                Devise = reader.GetString(5),
                DateCreation = reader.GetDateTime(6),
                Statut = reader.GetString(7),
                Nom = reader.IsDBNull(8) ? "" : reader.GetString(8),
                Prenom = reader.IsDBNull(9) ? "" : reader.GetString(9)
            });
        }

        return accounts;
    }

    // GET ACCOUNT BY ID
    public async Task<Account?> GetByIdAsync(int accountId)
    {
        const string query = @"
            SELECT
               IdAccount,
                IdUser,
                NumeroCompte,
                TypeAccount,
                Solde,
                Devise,
                DateCreation,
                Statut
            FROM Accounts
            WHERE IdAccount = @AccountId
              AND is_deleted = 0;
        ";

        await using var connection =
            _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@AccountId", accountId);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new Account
        {
            IdAccount = reader.GetInt32(0),
            IdUser = reader.GetInt32(1),
            NumeroCompte = reader.GetString(2),
            TypeAccount = reader.GetString(3),
            Solde = reader.GetDecimal(4),
            Devise = reader.GetString(5),
            DateCreation = reader.GetDateTime(6),
            Statut = reader.GetString(7)
        };
    }

    // GET ACCOUNT DETAILS WITH USER INFORMATION
    public async Task<AccountDetailsViewModel?> GetAccountDetailsAsync(
        int accountId)
    {
        const string query = @"
            SELECT
                a.IdAccount,
                a.IdUser,
                a.NumeroCompte,
                a.TypeAccount,
                a.Solde,
                a.Devise,
                a.DateCreation,
                a.Statut,
                u.Nom,
                u.Prenom,
                u.Email,
                u.PhoneNumber
            FROM dbo.Accounts a
            INNER JOIN dbo.AspNetUsers u
                ON a.IdUser = u.Id
            WHERE a.IdAccount = @AccountId
              AND a.is_deleted = 0;
        ";

        await using var connection =
            _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@AccountId", accountId);

        await using var reader = await command.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new AccountDetailsViewModel
        {
            IdAccount = reader.GetInt32(0),
            IdUser = reader.GetInt32(1),
            NumeroCompte = reader.GetString(2),
            TypeAccount = reader.GetString(3),
            Solde = reader.GetDecimal(4),
            Devise = reader.GetString(5),
            DateCreation = reader.GetDateTime(6),
            Statut = reader.GetString(7),
            Nom = reader.GetString(8),
            Prenom = reader.GetString(9),
            Email = reader.IsDBNull(10)
                ? ""
                : reader.GetString(10),
            PhoneNumber = reader.IsDBNull(11)
                ? null
                : reader.GetString(11)
        };
    }

    // CHANGE ACCOUNT STATUS
    public async Task<bool> UpdateStatusAsync(
        int accountId,
        string newStatus)
    {
        if (newStatus != "Active" && newStatus != "Blocked")
            return false;

        const string query = @"
            UPDATE dbo.Accounts
            SET Statut = @NewStatus
            WHERE IdAccount  = @AccountId
              AND Statut IN ('Active', 'Blocked')
              AND is_deleted = 0;
        ";

        await using var connection =
            _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@NewStatus", newStatus);
        command.Parameters.AddWithValue("@AccountId", accountId);

        int affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }

    // SOFT DELETE ACCOUNT
    public async Task<bool> SoftDeleteAsync(int accountId)
    {
        const string query = @"
            UPDATE dbo.Accounts
            SET is_deleted = 1,
                Statut = 'Closed'
            WHERE IdAccount = @AccountId
              AND is_deleted = 0
              AND Solde = 0
              AND Statut IN ('Active', 'Blocked');
        ";

        await using var connection =
            _connectionFactory.CreateConnection();

        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);

        command.Parameters.AddWithValue("@AccountId", accountId);

        int affectedRows = await command.ExecuteNonQueryAsync();

        return affectedRows > 0;
    }

    // GET TOTAL ACCOUNTS COUNT FOR PAGINATION
    public async Task<int> GetTotalCountAsync(string search = "")
    {
        search = search?.Trim() ?? "";

        const string query = @"
            SELECT COUNT(*)
            FROM dbo.Accounts a
            LEFT JOIN dbo.AspNetUsers u ON a.IdUser = u.Id
            WHERE a.is_deleted = 0
              AND (
                  @Search = ''
                  OR CHARINDEX(@Search, CONCAT(
                      COALESCE(u.Nom, ''), ' ',
                      COALESCE(u.Prenom, '')
                  )) > 0
                  OR CHARINDEX(@Search, CONCAT(
                      COALESCE(u.Prenom, ''), ' ',
                      COALESCE(u.Nom, '')
                  )) > 0
              )";

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        await using var command = new SqlCommand(query, connection);
        command.Parameters.AddWithValue("@Search", search);

        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }
}