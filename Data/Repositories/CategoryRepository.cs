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

    var conn = _connectionFactory.CreateConnection();
    await conn.OpenAsync();

    var cmd = conn.CreateCommand();
    cmd.CommandText = "SELECT * FROM Categories";

    var reader = await cmd.ExecuteReaderAsync();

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
    const string query = @"
        SELECT id_categorie, nom_categorie,
               type_categorie, description
        FROM Categories
        WHERE id_categorie = @Id";

    await using var conn = _connectionFactory.CreateConnection();
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(query, conn);
    cmd.Parameters.AddWithValue("@Id", id);

    await using var reader = await cmd.ExecuteReaderAsync();

    if (await reader.ReadAsync())
    {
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

    return null;
  }

  public async Task<int> CreateAsync(Category category)
  {
    const string query = @"
        INSERT INTO Categories
            (nom_categorie, type_categorie, description)
        OUTPUT INSERTED.id_categorie
        VALUES
            (@Nom, @Type, @Description)";

    await using var conn = _connectionFactory.CreateConnection();
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(query, conn);

    cmd.Parameters.AddWithValue("@Nom", category.NomCategorie);
    cmd.Parameters.AddWithValue("@Type", category.TypeCategorie);
    cmd.Parameters.AddWithValue(
        "@Description",
        (object?)category.Description ?? DBNull.Value);

    var result = await cmd.ExecuteScalarAsync();

    return Convert.ToInt32(result);
  }

  public async Task<bool> UpdateAsync(Category category)
  {
    const string query = @"
        UPDATE Categories
        SET nom_categorie = @Nom,
            type_categorie = @Type,
            description = @Description
        WHERE id_categorie = @Id";

    await using var conn = _connectionFactory.CreateConnection();
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(query, conn);

    cmd.Parameters.AddWithValue("@Id", category.IdCategorie);
    cmd.Parameters.AddWithValue("@Nom", category.NomCategorie);
    cmd.Parameters.AddWithValue("@Type", category.TypeCategorie);
    cmd.Parameters.AddWithValue(
        "@Description",
        (object?)category.Description ?? DBNull.Value);

    int rowsAffected = await cmd.ExecuteNonQueryAsync();

    return rowsAffected > 0;
  }

public async Task<bool> DeleteAsync(int id)
{
    const string query = @"
        DELETE FROM Categories
        WHERE id_categorie = @Id";

    await using var conn = _connectionFactory.CreateConnection();
    await conn.OpenAsync();

    await using var cmd = new SqlCommand(query, conn);

    cmd.Parameters.AddWithValue("@Id", id);

    int rowsAffected = await cmd.ExecuteNonQueryAsync();

    return rowsAffected > 0;
}

  }
