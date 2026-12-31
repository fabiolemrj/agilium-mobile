using System.Net;
using System.Net.Http.Headers;
using Agilium.Mobile.Core.Models;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile.Core.Services;

/// <summary>
/// Injeta o Bearer token da aplicacao (MANAGER ou PDV) e, em 401, encerra a sessao para forcar re-login.
/// Nunca registra o token em log.
/// </summary>
public sealed class AuthenticatedHttpHandler : DelegatingHandler
{
    private readonly string _application;
    private readonly ISecureTokenStore _tokenStore;
    private readonly ISessionService _sessionService;
    private readonly ILogger<AuthenticatedHttpHandler> _logger;

    public AuthenticatedHttpHandler(
        string application,
        ISecureTokenStore tokenStore,
        ISessionService sessionService,
        ILogger<AuthenticatedHttpHandler> logger)
    {
        _application = application;
        _tokenStore = tokenStore;
        _sessionService = sessionService;
        _logger = logger;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var token = await _tokenStore.GetTokenAsync(_application, cancellationToken).ConfigureAwait(false);
        if (!string.IsNullOrWhiteSpace(token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        var response = await base.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _logger.LogInformation("Requisição não autorizada para {Application}; encerrando sessão.", _application);
            try
            {
                await _sessionService.HandleUnauthorizedAsync(_application, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _logger.LogWarning("Falha ao tratar 401 ({ErrorType}).", exception.GetType().Name);
            }
        }

        return response;
    }
}
