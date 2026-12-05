using Microsoft.Extensions.Caching.Hybrid;

namespace FocusBoard.Server.Tests.Infrastructure;

/// <summary>
/// Spy-замена HybridCache.
///
/// GetOrCreateAsync ВСЕГДА вызывает фабрику (тест всегда идёт в БД).
/// RemoveAsync записывает ключ в RemovedKeys.
/// RemoveByTagAsync записывает тег в RemovedTags.
/// </summary>
public sealed class HybridCacheSpy : HybridCache
{
    public List<string> RemovedKeys { get; } = new();
    public List<string> RemovedTags { get; } = new();

    public override ValueTask<T> GetOrCreateAsync<TState, T>(
        string key,
        TState state,
        Func<TState, CancellationToken, ValueTask<T>> factory,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
    {
        return factory(state, cancellationToken);
    }

    public override ValueTask RemoveAsync(
        string key, CancellationToken cancellationToken = default)
    {
        RemovedKeys.Add(key);
        return ValueTask.CompletedTask;
    }

    public override ValueTask RemoveByTagAsync(
        string tag, CancellationToken cancellationToken = default)
    {
        RemovedTags.Add(tag);
        return ValueTask.CompletedTask;
    }

    public override ValueTask SetAsync<T>(
        string key,
        T value,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken cancellationToken = default)
        => throw new NotImplementedException();
}