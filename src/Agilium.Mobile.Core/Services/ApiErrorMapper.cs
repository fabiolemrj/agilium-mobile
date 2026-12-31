using System.Net;
using System.Text.Json;
using Agilium.Mobile.Core.Models;

namespace Agilium.Mobile.Core.Services;

public sealed record ApiErrorInfo(string? ErrorCode, string? Message, bool RequiresPasswordChange);

public static class ApiErrorBody
{
    public static ApiErrorInfo Parse(string? body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return new ApiErrorInfo(null, null, false);
        }

        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return new ApiErrorInfo(null, null, false);
            }

            var code = ReadString(root, "error") ?? ReadString(root, "errorCode");
            var message = ReadString(root, "message") ?? ReadString(root, "detail") ?? ReadString(root, "title");
            var requiresPasswordChange = root.TryGetProperty("requiresPasswordChange", out var requires)
                && requires.ValueKind == JsonValueKind.True;

            return new ApiErrorInfo(code, message, requiresPasswordChange);
        }
        catch (JsonException)
        {
            return new ApiErrorInfo(null, null, false);
        }
    }

    private static string? ReadString(JsonElement root, string propertyName)
    {
        return root.TryGetProperty(propertyName, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
    }
}

/// <summary>Traduz respostas HTTP da API em mensagens acionaveis em pt-BR (I-38).</summary>
public static class ApiErrorMapper
{
    public static AppError Network() => new(
        "NETWORK_ERROR",
        "Sem conexão",
        "Não foi possível conectar ao servidor. Verifique a conexão e tente novamente.");

    public static AppError Timeout() => new(
        "TIMEOUT",
        "Tempo esgotado",
        "O servidor demorou para responder. Tente novamente.");

    public static AppError Validation(string message) => new("VALIDATION", "Dados inválidos", message);

    public static AppError Unexpected() => new(
        "UNEXPECTED",
        "Erro inesperado",
        "Ocorreu um erro inesperado. Tente novamente.");

    public static AppError Configuration() => new(
        "CONFIGURATION_ERROR",
        "Configuração inválida",
        "O endereço do servidor não está configurado corretamente.");

    public static AppError PasswordChangeRequired() => new(
        "PASSWORD_CHANGE_REQUIRED",
        "Troca de senha obrigatória",
        "Altere sua senha no Agilium Manager web antes de usar o aplicativo.");

    public static AppError FromLogin(HttpStatusCode status, string? body)
    {
        var info = ApiErrorBody.Parse(body);

        if (status == HttpStatusCode.Unauthorized)
        {
            var code = info.ErrorCode ?? "INVALID_CREDENTIALS";
            var message = code switch
            {
                "USER_INACTIVE" => "Usuário inativo. Procure o administrador.",
                "USER_NOT_AUTHORIZED_FOR_COMPANY" => "Usuário não autorizado para a empresa selecionada.",
                "LICENSE_NOT_FOUND" or "LICENSE_INVALID" or "LICENSE_VALIDATION_PENDING" or "LICENSE_ONLINE_VALIDATION_REQUIRED"
                    => "Licença da empresa ausente ou inválida. Procure o administrador.",
                _ => "Usuário, senha ou empresa inválidos. Verifique os dados e tente novamente."
            };
            return new AppError(code, "Não foi possível entrar", message);
        }

        if (status == HttpStatusCode.Forbidden)
        {
            if (info.RequiresPasswordChange || string.Equals(info.ErrorCode, "PASSWORD_CHANGE_REQUIRED", StringComparison.OrdinalIgnoreCase))
            {
                return PasswordChangeRequired();
            }

            return new AppError(
                info.ErrorCode ?? "FORBIDDEN",
                "Acesso não autorizado",
                "O acesso ao aplicativo não foi autorizado para este usuário. Procure o administrador.");
        }

        if (status == HttpStatusCode.ServiceUnavailable)
        {
            return FromUnavailable(info.ErrorCode);
        }

        if (status == HttpStatusCode.BadRequest)
        {
            return new AppError(
                info.ErrorCode ?? "BAD_REQUEST",
                "Dados inválidos",
                info.Message ?? "Os dados informados são inválidos. Verifique e tente novamente.");
        }

        return new AppError(
            info.ErrorCode ?? $"HTTP_{(int)status}",
            "Falha na autenticação",
            $"O servidor retornou um erro inesperado (HTTP {(int)status}).");
    }

    public static AppError FromApi(HttpStatusCode status, string? body, string? permissionTag = null)
    {
        var info = ApiErrorBody.Parse(body);

        if (status == HttpStatusCode.Unauthorized)
        {
            return new AppError("UNAUTHORIZED", "Sessão expirada", "Sua sessão expirou. Entre novamente para continuar.", RequiresRelogin: true);
        }

        if (status == HttpStatusCode.Forbidden)
        {
            var message = string.IsNullOrWhiteSpace(permissionTag)
                ? "Sem permissão para acessar esta funcionalidade. Procure o administrador para liberar a área no seu perfil."
                : $"Sem permissão para acessar esta funcionalidade (requer {permissionTag}).";
            return new AppError(info.ErrorCode ?? "FORBIDDEN", "Sem permissão", message);
        }

        if (status == HttpStatusCode.NotFound)
        {
            return new AppError(info.ErrorCode ?? "NOT_FOUND", "Registro não encontrado", "O registro solicitado não foi encontrado.");
        }

        if (status == HttpStatusCode.Conflict)
        {
            return new AppError(
                info.ErrorCode ?? "CONFLICT",
                "Conflito de negócio",
                string.IsNullOrWhiteSpace(info.Message)
                    ? "A operação não pôde ser concluída porque há um conflito com o estado atual do registro."
                    : info.Message);
        }

        if (status == HttpStatusCode.BadRequest)
        {
            return new AppError(
                info.ErrorCode ?? "BAD_REQUEST",
                "Dados inválidos",
                info.Message ?? "Os dados informados são inválidos. Verifique e tente novamente.");
        }

        if (status == HttpStatusCode.ServiceUnavailable)
        {
            return FromUnavailable(info.ErrorCode);
        }

        return new AppError(
            info.ErrorCode ?? $"HTTP_{(int)status}",
            "Erro no servidor",
            $"O servidor retornou um erro inesperado (HTTP {(int)status}).");
    }

    private static AppError FromUnavailable(string? errorCode)
    {
        var code = errorCode ?? "SERVICE_UNAVAILABLE";
        var message = code switch
        {
            "COMPANY_LIST_UNAVAILABLE" => "Não foi possível carregar a lista de empresas. O banco de dados legado pode estar indisponível.",
            "AUTHENTICATION_DATABASE_UNAVAILABLE" => "O serviço de autenticação está indisponível. O banco de dados legado pode estar fora do ar.",
            "JWT_SIGNING_KEY_NOT_CONFIGURED" => "A autenticação não está configurada no servidor (chave de assinatura ausente).",
            "AUTHENTICATION_NOT_CONFIGURED" or "DATABASE_CONNECTION_STRING_INVALID" => "A autenticação não está configurada no servidor.",
            _ => "O serviço está indisponível. O banco de dados legado pode estar fora do ar. Tente novamente em instantes."
        };
        return new AppError(code, "Serviço indisponível", message);
    }
}
