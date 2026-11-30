using FocusBoard.Server.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FocusBoard.Server.Tests.Infrastructure;

/// <summary>
/// Обёртка над SQLite in-memory БД для интеграционных тестов.
/// Создаёт свежую БД на каждый тест (в конструкторе) и удаляет её в Dispose.
/// </summary>
public sealed class TestDatabase : IDisposable
{
    private readonly SqliteConnection _connection;

    /// <summary>
    /// DbContext, подключённый к in-memory SQLite.
    /// Используйте его для seed-данных и проверок после вызова хендлера.
    /// </summary>
    public AppDbContext Db { get; }

    public TestDatabase()
    {
        // "DataSource=:memory:" — специальная строка, означающая "БД в памяти"
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();  // ОБЯЗАТЕЛЬНО: соединение должно быть открыто,
                             // пока живёт БД. Если закрыть — БД исчезнет.

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);

        // EnsureCreated создаёт схему из текущих IEntityTypeConfiguration.
        // Не использует миграции — для тестов это правильно: мы тестируем
        // текущую модель, а не историю её изменений.
        Db.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}