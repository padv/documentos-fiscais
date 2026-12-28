using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Fiscal.Api.Seguranca;

public class OpcoesApiKey : AuthenticationSchemeOptions
{
    public string Chave { get; set; } = "";
}

public class AutenticacaoApiKey(IOptionsMonitor<OpcoesApiKey> opcoes, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<OpcoesApiKey>(opcoes, logger, encoder)
{
    public const string Esquema = "ApiKey";
    public const string Cabecalho = "X-Api-Key";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Cabecalho, out var recebida))
            return Task.FromResult(AuthenticateResult.NoResult());

        // Comparação em tempo constante: o tempo de resposta não revela quantos caracteres estão certos.
        var valida = CryptographicOperations.FixedTimeEquals(
            SHA256.HashData(Encoding.UTF8.GetBytes(recebida.ToString())),
            SHA256.HashData(Encoding.UTF8.GetBytes(Options.Chave)));

        if (!valida)
            return Task.FromResult(AuthenticateResult.Fail("API key inválida."));

        var identidade = new ClaimsIdentity([new Claim(ClaimTypes.Name, "integracao")], Esquema);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identidade), Esquema);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
