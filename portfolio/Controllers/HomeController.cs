
using Microsoft.AspNetCore.Mvc;
using portfolio.Data;
using Npgsql;

namespace portfolio.Controllers;

public class HomeController : Controller
{
    private readonly CourseRepository _courses;
    private readonly NpgsqlDataSource _dataSource;

    public HomeController(
        CourseRepository courses,
        NpgsqlDataSource dataSource)
    {
        _courses = courses;
        _dataSource = dataSource;
    }

    public IActionResult Index()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // TEST DATABASE CONNECTION
    public async Task<IActionResult> DatabaseTest()
    {
        try
        {
            var courses = await _courses.GetAllAsync();

            return Content(
                $"Database connection successful! Courses found: {courses.Count}");
        }
        catch (Exception ex)
        {
            return Content($"Database test failed: {ex.Message}");
        }
    }

    // TEST BASIC CONNECTION
    public async Task<IActionResult> ConnectionPing()
    {
        try
        {
            await using var connection =
                await _dataSource.OpenConnectionAsync();

            await using var command =
                new NpgsqlCommand("SELECT 1;", connection);

            var result = await command.ExecuteScalarAsync();

            return Content(
                $"Connection test successful! Result: {result}");
        }
        catch (Exception ex)
        {
            return Content($"Connection test failed: {ex.Message}");
        }
    }

    // TEST UPDATE CONNECTION
    public async Task<IActionResult> UpdatePing()
    {
        try
        {
            await using var connection =
                await _dataSource.OpenConnectionAsync();

            return Content("Update connection test successful!");
        }
        catch (Exception ex)
        {
            return Content($"Update connection test failed: {ex.Message}");
        }
    }

    // TEST PROJECT TABLE
    public async Task<IActionResult> ProjectPing()
    {
        try
        {
            await using var connection =
                await _dataSource.OpenConnectionAsync();

            await using var command = new NpgsqlCommand(
                "SELECT COUNT(*) FROM portfolio.project;",
                connection);

            var result = await command.ExecuteScalarAsync();

            return Content(
                $"Project table test successful! Records found: {result}");
        }
        catch (Exception ex)
        {
            return Content($"Project table test failed: {ex.Message}");
        }
    }

    // TEST PROJECT IMAGE TABLE
    public async Task<IActionResult> ImagePing()
    {
        try
        {
            await using var connection =
                await _dataSource.OpenConnectionAsync();

            await using var command = new NpgsqlCommand(
                "SELECT COUNT(*) FROM portfolio.project_image;",
                connection);

            var result = await command.ExecuteScalarAsync();

            return Content(
                $"Image table test successful! Records found: {result}");
        }
        catch (Exception ex)
        {
            return Content($"Image table test failed: {ex.Message}");
        }
    }

    // TEST READING ACTUAL IMAGE RECORDS
    public async Task<IActionResult> ImageReadTest()
    {
        try
        {
            var results = new List<string>();

            await using var connection =
                await _dataSource.OpenConnectionAsync();

            await using var command = new NpgsqlCommand(
                """
                SELECT project_id, image_url
                FROM portfolio.project_image;
                """,
                connection);

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                long projectId = reader.GetInt64(0);
                string imageUrl = reader.GetString(1);

                results.Add($"{projectId}: {imageUrl}");
            }

            return Content(string.Join("\n", results));
        }
        catch (Exception ex)
        {
            return Content($"Image read test failed: {ex}");
        }
    }

    // ERROR PAGE
    public IActionResult Error()
    {
        return View();
    }
}
