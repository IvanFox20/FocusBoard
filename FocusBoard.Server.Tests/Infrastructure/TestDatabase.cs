using FocusBoard.Server.Data;
using FocusBoard.Server.Domain;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Infrastructure;

public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext Db { get; }

    public TestDatabase()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();
    }

    /// <summary>
    /// Создаёт пользователя с дефолтными настройками и возвращает его Id.
    /// Используется почти во всех тестах как "владелец данных".
    /// </summary>
    public async Task<int> CreateUserAsync(
        string email = "test@test.com",
        string password = "password123")
    {
        var user = new User
        {
            Email = email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password)
        };
        Db.Users.Add(user);
        await Db.SaveChangesAsync();

        Db.UserSettings.Add(new UserSettings { UserId = user.Id });
        await Db.SaveChangesAsync();

        return user.Id;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}