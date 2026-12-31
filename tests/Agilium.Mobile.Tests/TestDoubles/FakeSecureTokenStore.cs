using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Tests.TestDoubles;

public sealed class FakeSecureTokenStore : ISecureTokenStore
{
    public Dictionary<string, string> Tokens { get; } = new(StringComparer.OrdinalIgnoreCase);

    public string? Metadata { get; set; }

    public int ClearAllCalls { get; private set; }

    public Task<string?> GetTokenAsync(string application, CancellationToken cancellationToken = default) =>
        Task.FromResult(Tokens.TryGetValue(application, out var token) ? token : null);

    public Task SaveTokenAsync(string application, string token, CancellationToken cancellationToken = default)
    {
        Tokens[application] = token;
        return Task.CompletedTask;
    }

    public Task ClearTokenAsync(string application, CancellationToken cancellationToken = default)
    {
        Tokens.Remove(application);
        return Task.CompletedTask;
    }

    public Task<string?> GetSessionMetadataAsync(CancellationToken cancellationToken = default) => Task.FromResult(Metadata);

    public Task SaveSessionMetadataAsync(string metadataJson, CancellationToken cancellationToken = default)
    {
        Metadata = metadataJson;
        return Task.CompletedTask;
    }

    public Task ClearAllAsync(CancellationToken cancellationToken = default)
    {
        ClearAllCalls++;
        Tokens.Clear();
        Metadata = null;
        return Task.CompletedTask;
    }
}
