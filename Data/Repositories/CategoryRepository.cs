
using EWallet.Models;
using Microsoft.Data.SqlClient;

namespace EWallet.Data.Repositories;

public class CategoryRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public CategoryRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<Category>> GetAllAsync()
    {
        var categories = new List<Category>();

        using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT * FROM Categories";

        using var reader = await cmd.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            categories.Add(new Category()
            {
                IdCategorie = reader.GetInt32(0),
                NomCategorie = reader.GetString(1),
                TypeCategorie = reader.GetString(2),
                Description = reader.IsDBNull(3)
                    ? null
                    : reader.GetString(3)
            });
        }

        return categories;
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = conn.CreateCommand();

        cmd.CommandText = @"
            SELECT id_categorie, nom_categorie,
                   type_categorie, description
            FROM dbo.Categories
            WHERE id_categorie = @Id";

        cmd.Parameters.AddWithValue("@Id", id);

        using var reader = await cmd.ExecuteReaderAsync();

        if (!await reader.ReadAsync())
            return null;

        return new Category
        {
            IdCategorie = reader.GetInt32(0),
            NomCategorie = reader.GetString(1),
            TypeCategorie = reader.GetString(2),
            Description = reader.IsDBNull(3)
                ? null
                : reader.GetString(3)
        };
    }

    public async Task<bool> CreateAsync(Category category)
    {
        using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = conn.CreateCommand();

        cmd.CommandText = @"
            INSERT INTO dbo.Categories
                (nom_categorie, type_categorie, description)
            VALUES
                (@Name, @Type, @Description)";

        cmd.Parameters.AddWithValue("@Name", category.NomCategorie);
        cmd.Parameters.AddWithValue("@Type", category.TypeCategorie);
        cmd.Parameters.AddWithValue(
            "@Description", (object?)category.Description ?? DBNull.Value);

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> UpdateAsync(Category category)
    {
        using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = conn.CreateCommand();

        cmd.CommandText = @"
            UPDATE dbo.Categories
            SET nom_categorie = @Name,
                type_categorie = @Type,
                description = @Description
            WHERE id_categorie = @Id";

        cmd.Parameters.AddWithValue("@Id", category.IdCategorie);
        cmd.Parameters.AddWithValue("@Name", category.NomCategorie);
        cmd.Parameters.AddWithValue("@Type", category.TypeCategorie);
        cmd.Parameters.AddWithValue(
            "@Description", (object?)category.Description ?? DBNull.Value);

        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        using var conn = _connectionFactory.CreateConnection();
        await conn.OpenAsync();

        using var cmd = conn.CreateCommand();

        cmd.CommandText = @"
            DELETE FROM dbo.Categories
            WHERE id_categorie = @Id
            AND NOT EXISTS (
                SELECT 1
                FROM dbo.Transactions
                WHERE id_categorie = @Id
            )";

        cmd.Parameters.AddWithValue("@Id", id);

        try
        {
            return await cmd.ExecuteNonQueryAsync() > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return false;
        }
    }
}