using Agilium.Mobile.Core.Models;
using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Tests.TestDoubles;

public sealed class FakeAuthService : IAuthService
{
    public CompanyListResult CompaniesResult { get; set; } = CompanyListResult.Success([]);

    public Exception? GetCompaniesException { get; set; }

    public int GetCompaniesCalls { get; private set; }

    public LoginOutcome LoginResult { get; set; } = LoginOutcome.Failure(new AppError("INVALID_CREDENTIALS", "Não foi possível entrar", "Usuário ou senha inválidos."));

    public Exception? LoginException { get; set; }

    public int LoginCalls { get; private set; }

    public LoginCredentials? LastCredentials { get; private set; }

    public Task<CompanyListResult> GetCompaniesAsync(CancellationToken cancellationToken = default)
    {
        GetCompaniesCalls++;
        if (GetCompaniesException is not null)
        {
            throw GetCompaniesException;
        }

        return Task.FromResult(CompaniesResult);
    }

    public Task<LoginOutcome> LoginAsync(LoginCredentials credentials, CancellationToken cancellationToken = default)
    {
        LoginCalls++;
        LastCredentials = credentials;
        if (LoginException is not null)
        {
            throw LoginException;
        }

        return Task.FromResult(LoginResult);
    }
}
