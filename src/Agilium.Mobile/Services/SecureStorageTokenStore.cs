using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

/// <summary>Token e metadados minimos da sessao no SecureStorage do sistema (nunca senha).</summary>
public sealed class SecureStorageTokenStore : ISecureTokenStore
{
    private const string TokenPrefix = "agilium.token.";
    private const string SessionMetadataKey = "agilium.session.metadata";

    public async Task<string?> GetTokenAsync(string application, CancellationToken cancellationToken = default)
    {
        try
        {
            return await SecureStorage.Default.GetAsync(TokenPrefix + application);
        }
        catch (Exception)
        {
            // Armazenamento corrompido ou indisponivel: trata como ausencia de token.
            return null;
        }
    }

    public async Task SaveTokenAsync(string application, string token, CancellationToken cancellationToken = default)
    {
        await SecureStorage.Default.SetAsync(TokenPrefix + application, token);
    }

    public Task ClearTokenAsync(string application, CancellationToken cancellationToken = default)
    {
        SecureStorage.Default.Remove(TokenPrefix + application);
        return Task.CompletedTask;
    }

    public async Task<string?> GetSessionMetadataAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await SecureStorage.Default.GetAsync(SessionMetadataKey);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public async Task SaveSessionMetadataAsync(string metadataJson, CancellationToken cancellationToken = default)
    {
        await SecureStorage.Default.SetAsync(SessionMetadataKey, metadataJson);
    }

    public Task ClearAllAsync(CancellationToken cancellationToken = default)
    {
        SecureStorage.Default.Remove(TokenPrefix + ApiApplications.Manager);
        SecureStorage.Default.Remove(TokenPrefix + ApiApplications.Pdv);
        SecureStorage.Default.Remove(SessionMetadataKey);
        return Task.CompletedTask;
    }
}
