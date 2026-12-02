
using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

public class ProjectImageRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectImageRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // READ: Get all project images
    public async Task<List<ProjectImage>> GetAllAsync()
    {
        var images = new List<ProjectImage>();

        const string sql = """
            SELECT project_id, image_url
            FROM portfolio.project_image
            ORDER BY project_id;
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        await using var reader =
            await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            images.Add(new ProjectImage
            {
                ProjectId = reader.GetInt64(0),
                ImageUrl = reader.GetString(1)
            });
        }

        return images;
    }

    // CREATE: Add a project image
    public async Task CreateAsync(ProjectImage image)
    {
        const string sql = """
            INSERT INTO portfolio.project_image
                (project_id, image_url)
            VALUES
                (@project_id, @image_url);
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue(
            "project_id", image.ProjectId);

        command.Parameters.AddWithValue(
            "image_url", image.ImageUrl);

        await command.ExecuteNonQueryAsync();
    }

    // UPDATE: Change an image URL using a transaction
    public async Task UpdateAsync(
        long projectId,
        string oldImageUrl,
        string newImageUrl)
    {
        const string sql = """
            UPDATE portfolio.project_image
            SET image_url = @new_image_url
            WHERE project_id = @project_id
              AND image_url = @old_image_url;
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var transaction =
            await connection.BeginTransactionAsync();

        try
        {
            await using var command =
                new NpgsqlCommand(sql, connection, transaction);

            command.Parameters.AddWithValue(
                "project_id", projectId);

            command.Parameters.AddWithValue(
                "old_image_url", oldImageUrl);

            command.Parameters.AddWithValue(
                "new_image_url", newImageUrl);

            await command.ExecuteNonQueryAsync();

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // DELETE: Remove a project image
    public async Task DeleteAsync(
        long projectId,
        string imageUrl)
    {
        const string sql = """
            DELETE FROM portfolio.project_image
            WHERE project_id = @project_id
              AND image_url = @image_url;
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue(
            "project_id", projectId);

        command.Parameters.AddWithValue(
            "image_url", imageUrl);

        await command.ExecuteNonQueryAsync();
    }
}
