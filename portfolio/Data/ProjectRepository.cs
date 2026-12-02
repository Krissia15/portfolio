
using Npgsql;
using portfolio.Models;

namespace portfolio.Data;

public class ProjectRepository
{
    private readonly NpgsqlDataSource _dataSource;

    public ProjectRepository(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    // GET ALL PROJECTS
    public async Task<List<Project>> GetAllAsync()
    {
        var projects = new List<Project>();

        const string sql = """
            SELECT project_id, course_id, title,
                   description, video_url
            FROM portfolio.project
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
            projects.Add(new Project
            {
                ProjectId = reader.GetInt64(0),
                CourseId = reader.GetInt64(1),
                Title = reader.GetString(2),
                Description = reader.IsDBNull(3)
                    ? null : reader.GetString(3),
                VideoUrl = reader.IsDBNull(4)
                    ? null : reader.GetString(4)
            });
        }

        return projects;
    }

    // GET PROJECT BY ID
    public async Task<Project?> GetByIdAsync(long id)
    {
        const string sql = """
            SELECT project_id, course_id, title,
                   description, video_url
            FROM portfolio.project
            WHERE project_id = @id;
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        await using var reader =
            await command.ExecuteReaderAsync();

        if (await reader.ReadAsync())
        {
            return new Project
            {
                ProjectId = reader.GetInt64(0),
                CourseId = reader.GetInt64(1),
                Title = reader.GetString(2),
                Description = reader.IsDBNull(3)
                    ? null : reader.GetString(3),
                VideoUrl = reader.IsDBNull(4)
                    ? null : reader.GetString(4)
            };
        }

        return null;
    }

    // CREATE PROJECT
    public async Task CreateAsync(Project project)
    {
        const string sql = """
            INSERT INTO portfolio.project
                (course_id, title, description, video_url)
            VALUES
                (@course_id, @title, @description, @video_url);
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("course_id", project.CourseId);
        command.Parameters.AddWithValue("title", project.Title);
        command.Parameters.AddWithValue(
            "description", (object?)project.Description ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "video_url", (object?)project.VideoUrl ?? DBNull.Value);

        await command.ExecuteNonQueryAsync();
    }

    // CREATE PROJECT AND IMAGES IN ONE TRANSACTION
    public async Task CreateWithImagesAsync(
        Project project,
        List<string> imageUrls)
    {
        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var transaction =
            await connection.BeginTransactionAsync();

        try
        {
            const string projectSql = """
                INSERT INTO portfolio.project
                    (course_id, title, description, video_url)
                VALUES
                    (@course_id, @title, @description, @video_url)
                RETURNING project_id;
                """;

            long newProjectId;

            await using (var command =
                new NpgsqlCommand(projectSql, connection, transaction))
            {
                command.Parameters.AddWithValue(
                    "course_id", project.CourseId);

                command.Parameters.AddWithValue(
                    "title", project.Title);

                command.Parameters.AddWithValue(
                    "description",
                    (object?)project.Description ?? DBNull.Value);

                command.Parameters.AddWithValue(
                    "video_url",
                    (object?)project.VideoUrl ?? DBNull.Value);

                newProjectId = Convert.ToInt64(
                    await command.ExecuteScalarAsync());
            }

            const string imageSql = """
                INSERT INTO portfolio.project_image
                    (project_id, image_url)
                VALUES
                    (@project_id, @image_url);
                """;

            foreach (var imageUrl in imageUrls)
            {
                await using var imageCommand =
                    new NpgsqlCommand(
                        imageSql, connection, transaction);

                imageCommand.Parameters.AddWithValue(
                    "project_id", newProjectId);

                imageCommand.Parameters.AddWithValue(
                    "image_url", imageUrl);

                await imageCommand.ExecuteNonQueryAsync();
            }

            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    // UPDATE PROJECT
    public async Task UpdateAsync(Project project)
    {
        const string sql = """
            UPDATE portfolio.project
            SET course_id = @course_id,
                title = @title,
                description = @description,
                video_url = @video_url
            WHERE project_id = @id;
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", project.ProjectId);
        command.Parameters.AddWithValue("course_id", project.CourseId);
        command.Parameters.AddWithValue("title", project.Title);
        command.Parameters.AddWithValue(
            "description", (object?)project.Description ?? DBNull.Value);
        command.Parameters.AddWithValue(
            "video_url", (object?)project.VideoUrl ?? DBNull.Value);

        await command.ExecuteNonQueryAsync();
    }

    // DELETE PROJECT
    public async Task DeleteAsync(long id)
    {
        const string sql = """
            DELETE FROM portfolio.project
            WHERE project_id = @id;
            """;

        await using var connection =
            await _dataSource.OpenConnectionAsync();

        await using var command =
            new NpgsqlCommand(sql, connection);

        command.Parameters.AddWithValue("id", id);

        await command.ExecuteNonQueryAsync();
    }
}
