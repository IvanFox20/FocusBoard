using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Tests.Infrastructure;

/// <summary>
/// Spy-замена HybridCache для тестов.
///
/// GetOrCreateAsync ВСЕГДА вызывает фабрику — то есть тест всегда идёт в БД.
/// Это правильно: мы тестируем логику хендлера, а не работу кэша.
///
/// RemoveAsync ЗАПИСЫВАЕТ ключ в RemovedKeys — чтобы в тестах можно было
/// проверить, что хендлер инвалидировал именно нужные ключи.
/// </summary>
public sealed class HybridCacheSpy : HybridCache
{
    public List<string> RemovedKeys { get; } = new();

    public override ValueTask<T> GetOrCreateAsync<TState, T>(
        string key,
        TState state,
        Func<TState, CancellationToken, ValueTask<T>> factory,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        // Всегда "промах" — вызываем фабрику, идём в БД
        return factory(state, cancellationToken);
    }

    public override ValueTask RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        RemovedKeys.Add(key);
        return ValueTask.CompletedTask;
    }

    // Остальные абстрактные методы HybridCache — не используются в наших слайсах,
    // поэтому бросаем NotImplementedException. Если появятся — реализуем.
    public override ValueTask SetAsync<T>(
        string key,
        T value,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();

    public override ValueTask RemoveByTagAsync(string tag, CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}