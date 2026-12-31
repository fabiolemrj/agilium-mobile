using Agilium.Mobile.Core.Models;

namespace Agilium.Mobile.Core.Services;

public interface IAuthService
{
    Task<CompanyListResult> GetCompaniesAsync(CancellationToken cancellationToken = default);

    Task<LoginOutcome> LoginAsync(LoginCredentials credentials, CancellationToken cancellationToken = default);
}
