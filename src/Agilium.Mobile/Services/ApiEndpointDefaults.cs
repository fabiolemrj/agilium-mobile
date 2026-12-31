using Agilium.Mobile.Core.Services;

namespace Agilium.Mobile.Services;

public static class ApiEndpointDefaults
{
    private const string AndroidEmulatorHost = "10.0.2.2";
    private const string ManagerPort = "5179";
    private const string PdvPort = "5154";

    /// <summary>
    /// Emulador Android: 10.0.2.2 aponta para o localhost da maquina host.
    /// Em aparelho fisico, configurar o endereco em "Mais > Servidor".
    /// </summary>
    public static string ManagerBaseUrl => $"http://{AndroidEmulatorHost}:{ManagerPort}/api/v1/";

    public static string PdvBaseUrl => $"http://{AndroidEmulatorHost}:{PdvPort}/api/v1/";

    public static ApiEndpointOptions ToOptions() => new()
    {
        DefaultManagerBaseUrl = ManagerBaseUrl,
        DefaultPdvBaseUrl = PdvBaseUrl
    };
}
