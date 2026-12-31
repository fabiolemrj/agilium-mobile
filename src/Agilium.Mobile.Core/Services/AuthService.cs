using System.Globalization;
using System.Text;
using System.Text.Json;
using Agilium.Mobile.Core.Models;
using Microsoft.Extensions.Logging;

namespace Agilium.Mobile.Core.Services;

public sealed class AuthService : IAuthService
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly IApiEndpointProvider _endpoints;
    private readonly ILogger<AuthService> _logger;

    public AuthService(HttpClient httpClient, IApiEndpointProvider endpoints, ILogger<AuthService> logger)
    {
        _httpClient = httpClient;
        _endpoints = endpoints;
        _logger = logger;
    }

    public async Task<CompanyListResult> GetCompaniesAsync(CancellationToken cancellationToken = default)
    {
        Uri uri;
        try
        {
            uri = new Uri(_endpoints.ManagerBaseUri, "auth/companies");
        }
        catch (InvalidOperationException)
        {
            return CompanyListResult.Failure(ApiErrorMapper.Configuration());
        }

        try
        {
            using var response = await _httpClient.GetAsync(uri, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                LogHttpFailure("listar empresas", response.StatusCode, body);
                return CompanyListResult.Failure(ApiErrorMapper.FromLogin(response.StatusCode, body));
            }

            var companies = JsonSerializer.Deserialize<List<CompanyOption>>(body, JsonOptions) ?? [];
            return CompanyListResult.Success(companies.Where(company => !string.IsNullOrWhiteSpace(company.CompanyId)).ToList());
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning("Falha de rede ao listar empresas: {ErrorType}.", exception.GetType().Name);
            return CompanyListResult.Failure(ApiErrorMapper.Network());
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Tempo esgotado ao listar empresas.");
            return CompanyListResult.Failure(ApiErrorMapper.Timeout());
        }
    }

    public async Task<LoginOutcome> LoginAsync(LoginCredentials credentials, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(credentials.UserName))
        {
            return LoginOutcome.Failure(ApiErrorMapper.Validation("Informe o usuário."));
        }

        if (string.IsNullOrEmpty(credentials.Password))
        {
            return LoginOutcome.Failure(ApiErrorMapper.Validation("Informe a senha."));
        }

        if (!long.TryParse(credentials.CompanyId, NumberStyles.None, CultureInfo.InvariantCulture, out var companyId) || companyId <= 0)
        {
            return LoginOutcome.Failure(ApiErrorMapper.Validation("Selecione uma empresa válida."));
        }

        Uri uri;
        try
        {
            uri = new Uri(_endpoints.ManagerBaseUri, "auth/login");
        }
        catch (InvalidOperationException)
        {
            return LoginOutcome.Failure(ApiErrorMapper.Configuration());
        }

        var request = new LoginRequestDto
        {
            Application = ApiApplications.Manager,
            UserName = credentials.UserName.Trim(),
            Password = credentials.Password,
            CompanyId = companyId
        };

        try
        {
            var payload = JsonSerializer.Serialize(request, JsonOptions);
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(uri, content, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                LogHttpFailure("autenticar usuário", response.StatusCode, body);
                var error = ApiErrorMapper.FromLogin(response.StatusCode, body);
                return LoginOutcome.Failure(error, error.Code == "PASSWORD_CHANGE_REQUIRED");
            }

            var result = TryDeserialize<LoginResultDto>(body);
            if (result is null)
            {
                return LoginOutcome.Failure(new AppError("INVALID_RESPONSE", "Resposta inválida", "O servidor retornou uma resposta de login inválida."));
            }

            if (result.RequiresPasswordChange)
            {
                return LoginOutcome.Failure(ApiErrorMapper.PasswordChangeRequired(), requiresPasswordChange: true);
            }

            if (!result.Succeeded || result.User is null || string.IsNullOrWhiteSpace(result.AccessToken))
            {
                return LoginOutcome.Failure(new AppError(
                    result.ErrorCode ?? "LOGIN_FAILED",
                    "Não foi possível entrar",
                    "O servidor recusou o login sem detalhes. Verifique usuário, senha e empresa."));
            }

            if (JwtTokenReader.TryRead(result.AccessToken) is null)
            {
                return LoginOutcome.Failure(new AppError(
                    "INVALID_TOKEN",
                    "Resposta inválida",
                    "O token recebido do servidor não pôde ser interpretado."));
            }

            return LoginOutcome.Success(result.User, result.AccessToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning("Falha de rede no login: {ErrorType}.", exception.GetType().Name);
            return LoginOutcome.Failure(ApiErrorMapper.Network());
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("Tempo esgotado no login.");
            return LoginOutcome.Failure(ApiErrorMapper.Timeout());
        }
    }

    private void LogHttpFailure(string operation, System.Net.HttpStatusCode statusCode, string body)
    {
        // Nunca registrar corpo de login (pode conter dados do usuario); apenas codigo de erro.
        var errorCode = ApiErrorBody.Parse(body).ErrorCode;
        _logger.LogWarning(
            "Falha ao {Operation}: HTTP {StatusCode} {ErrorCode}.",
            operation,
            (int)statusCode,
            errorCode ?? "-");
    }

    private static T? TryDeserialize<T>(string body) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
