namespace Agilium.Mobile.Core.Services;

/// <summary>Armazenamento seguro do token por aplicacao (MANAGER/PDV) e metadados minimos da sessao.</summary>
public interface ISecureTokenStore
{
    Task<string?> GetTokenAsync(string application, CancellationToken cancellationToken = default);

    Task SaveTokenAsync(string application, string token, CancellationToken cancellationToken = default);

    Task ClearTokenAsync(string application, CancellationToken cancellationToken = default);

    Task<string?> GetSessionMetadataAsync(CancellationToken cancellationToken = default);

    Task SaveSessionMetadataAsync(string metadataJson, CancellationToken cancellationToken = default);

    Task ClearAllAsync(CancellationToken cancellationToken = default);
}
