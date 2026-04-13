// ══════════════════════════════════════════════════════════════════
// ARQUIVO 1: Argon2idPasswordHasher.cs
// MindPath.Infrastructure/Identity/Argon2idPasswordHasher.cs
// Por que Argon2id? Vencedor da Password Hashing Competition (PHC).
// Resistente a ataques de GPU/ASIC. Recomendado pela OWASP 2024.
// Lib: Konscious.Security.Cryptography.Argon2 (NuGet)
// ══════════════════════════════════════════════════════════════════

using System.Security.Cryptography;
using Konscious.Security.Cryptography;
using Microsoft.AspNetCore.Identity;

namespace MindPath.Infrastructure.Identity;

/// <summary>
/// Substitui o BCrypt padrão do Identity por Argon2id.
/// Parâmetros OWASP 2024: memória 19MB, 2 iterações, paralelismo 1.
/// </summary>
public class Argon2idPasswordHasher : IPasswordHasher<ApplicationUser>
{
    // Parâmetros OWASP — ajuste conforme a capacidade do servidor
    private const int DegreeOfParallelism = 1;
    private const int MemorySize          = 19456; // 19 MB em KB
    private const int Iterations          = 2;
    private const int HashLength          = 32;
    private const int SaltLength          = 16;

    public string HashPassword(ApplicationUser user, string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);

        // Salt criptograficamente seguro via RandomNumberGenerator
        var salt = RandomNumberGenerator.GetBytes(SaltLength);

        using var argon2 = new Argon2id(System.Text.Encoding.UTF8.GetBytes(password))
        {
            Salt                = salt,
            DegreeOfParallelism = DegreeOfParallelism,
            MemorySize          = MemorySize,
            Iterations          = Iterations
        };

        var hash = argon2.GetBytes(HashLength);

        // Formato: $argon2id$v=19$m={mem},t={iter},p={par}${salt_b64}${hash_b64}
        // Compatível com verificadores externos e futuras migrações
        return $"$argon2id$v=19$m={MemorySize},t={Iterations},p={DegreeOfParallelism}" +
               $"${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public PasswordVerificationResult VerifyHashedPassword(
        ApplicationUser user, string hashedPassword, string providedPassword)
    {
        if (string.IsNullOrWhiteSpace(providedPassword))
            return PasswordVerificationResult.Failed;

        try
        {
            var parts = hashedPassword.Split('$', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 5 || parts[0] != "argon2id")
                return PasswordVerificationResult.Failed;

            // Extrair parâmetros do hash armazenado
            var paramParts = parts[2].Split(',');
            var mem  = int.Parse(paramParts[0].Split('=')[1]);
            var iter = int.Parse(paramParts[1].Split('=')[1]);
            var par  = int.Parse(paramParts[2].Split('=')[1]);

            var salt = Convert.FromBase64String(parts[3]);
            var expectedHash = Convert.FromBase64String(parts[4]);

            using var argon2 = new Argon2id(System.Text.Encoding.UTF8.GetBytes(providedPassword))
            {
                Salt                = salt,
                DegreeOfParallelism = par,
                MemorySize          = mem,
                Iterations          = iter
            };

            var computedHash = argon2.GetBytes(HashLength);

            // Comparação em tempo constante — previne timing attacks
            return CryptographicOperations.FixedTimeEquals(computedHash, expectedHash)
                ? PasswordVerificationResult.Success
                : PasswordVerificationResult.Failed;
        }
        catch
        {
            // Nunca vazar detalhes de parsing para o chamador
            return PasswordVerificationResult.Failed;
        }
    }
}


// ══════════════════════════════════════════════════════════════════
// ARQUIVO 2: SecurityHeadersMiddleware.cs
// MindPath.API/Middleware/SecurityHeadersMiddleware.cs
// Implementa headers OWASP: CSP, HSTS, X-Frame-Options, etc.
// ══════════════════════════════════════════════════════════════════

using Microsoft.AspNetCore.Http;

namespace MindPath.API.Middleware;

/// <summary>
/// Adiciona headers de segurança HTTP em todas as respostas.
/// Protege contra: Clickjacking, XSS reflected, MIME sniffing, info disclosure.
/// </summary>
public class SecurityHeadersMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Content Security Policy — permite apenas recursos do próprio domínio
        // Ajuste 'connect-src' para incluir sua API em produção
        headers.Append("Content-Security-Policy",
            "default-src 'self'; " +
            "script-src 'self'; " +
            "style-src 'self'; " +
            "img-src 'self' data:; " +
            "connect-src 'self' https://api.mindpath.app; " +
            "frame-ancestors 'none'; " +
            "form-action 'self'; " +
            "base-uri 'self';");

        // Evita que o browser renderize a página em iframes (anti-Clickjacking)
        headers.Append("X-Frame-Options", "DENY");

        // Evita MIME sniffing
        headers.Append("X-Content-Type-Options", "nosniff");

        // Remove informações do servidor
        headers.Remove("Server");
        headers.Remove("X-Powered-By");
        headers.Remove("X-AspNet-Version");

        // Referrer Policy — não vazar URL em requisições cross-origin
        headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        // Permissions Policy — desabilitar features de browser não utilizadas
        headers.Append("Permissions-Policy",
            "camera=(), microphone=(), geolocation=(), payment=()");

        // Cross-Origin Embedder/Opener/Resource Policies
        headers.Append("Cross-Origin-Embedder-Policy", "require-corp");
        headers.Append("Cross-Origin-Opener-Policy",   "same-origin");
        headers.Append("Cross-Origin-Resource-Policy", "same-origin");

        await next(context);
    }
}


// ══════════════════════════════════════════════════════════════════
// ARQUIVO 3: InputSanitizationMiddleware.cs
// MindPath.API/Middleware/InputSanitizationMiddleware.cs
// Sanitiza e valida o corpo das requisições antes de chegar nos controllers
// ══════════════════════════════════════════════════════════════════

using System.Text;
using System.Text.RegularExpressions;

namespace MindPath.API.Middleware;

/// <summary>
/// Middleware de sanitização de entrada — defesa em profundidade contra injeção.
/// NOTA: FluentValidation nos handlers é a linha principal de validação.
/// Este middleware é uma camada adicional de defesa (defense in depth).
/// </summary>
public partial class InputSanitizationMiddleware(RequestDelegate next, ILogger<InputSanitizationMiddleware> logger)
{
    // Padrões de ataque mais comuns — lista não exaustiva
    [GeneratedRegex(@"<script[\s\S]*?>[\s\S]*?<\/script>", RegexOptions.IgnoreCase)]
    private static partial Regex ScriptTagPattern();

    [GeneratedRegex(@"(--|;|\/\*|\*\/|xp_|EXEC\s|EXECUTE\s|INSERT\s|DROP\s|DELETE\s|UPDATE\s|UNION\s|SELECT\s)",
        RegexOptions.IgnoreCase)]
    private static partial Regex SqlInjectionPattern();

    // Tamanho máximo de payload: 1MB (protege contra large payload DoS)
    private const int MaxBodySizeBytes = 1_048_576;

    private static readonly HashSet<string> RestrictedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "application/json", "application/x-www-form-urlencoded", "multipart/form-data"
    };

    public async Task InvokeAsync(HttpContext context)
    {
        // Apenas inspecionar requisições com corpo
        if (context.Request.ContentLength is > 0 || context.Request.HasFormContentType)
        {
            // Verificar Content-Type válido
            var contentType = context.Request.ContentType ?? "";
            var isValidContentType = RestrictedContentTypes.Any(ct =>
                contentType.Contains(ct, StringComparison.OrdinalIgnoreCase));

            if (!isValidContentType && context.Request.ContentLength > 0)
            {
                logger.LogWarning(
                    "Content-Type suspeito bloqueado: {ContentType} de IP={IP}",
                    contentType,
                    context.Connection.RemoteIpAddress);

                context.Response.StatusCode = StatusCodes.Status415UnsupportedMediaType;
                await context.Response.WriteAsync("Content-Type não suportado.");
                return;
            }

            // Verificar tamanho máximo
            if (context.Request.ContentLength > MaxBodySizeBytes)
            {
                logger.LogWarning(
                    "Payload muito grande bloqueado: {Size} bytes de IP={IP}",
                    context.Request.ContentLength,
                    context.Connection.RemoteIpAddress);

                context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
                return;
            }

            // Habilitar buffering para ler e reiniciar o stream
            context.Request.EnableBuffering();

            if (context.Request.ContentType?.Contains("application/json") == true)
            {
                using var reader = new StreamReader(
                    context.Request.Body,
                    Encoding.UTF8,
                    detectEncodingFromByteOrderMarks: false,
                    leaveOpen: true);

                var body = await reader.ReadToEndAsync();
                context.Request.Body.Position = 0;

                // Detectar padrões de XSS óbvios
                if (ScriptTagPattern().IsMatch(body))
                {
                    logger.LogWarning(
                        "XSS detectado no payload. IP={IP} Path={Path}",
                        context.Connection.RemoteIpAddress,
                        context.Request.Path);

                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Payload inválido.");
                    return;
                }

                // Detectar padrões básicos de SQL Injection
                // (EF Core parametriza queries — esta é uma camada extra)
                if (SqlInjectionPattern().IsMatch(body))
                {
                    logger.LogWarning(
                        "SQL Injection suspeito detectado. IP={IP} Path={Path} Body={Body}",
                        context.Connection.RemoteIpAddress,
                        context.Request.Path,
                        body[..Math.Min(200, body.Length)]); // Logar apenas os primeiros 200 chars

                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    await context.Response.WriteAsync("Payload inválido.");
                    return;
                }
            }
        }

        await next(context);
    }
}


// ══════════════════════════════════════════════════════════════════
// ARQUIVO 4: AuthService.cs (Mobile)
// MindPath.Mobile/Services/AuthService.cs
// Gerencia tokens JWT usando SecureStorage (Keystore/Keychain)
// NUNCA armazenar tokens em Preferences ou arquivos!
// ══════════════════════════════════════════════════════════════════

namespace MindPath.Mobile.Services;

/// <summary>
/// Gerencia autenticação no cliente mobile.
/// Tokens armazenados no Keystore (Android) e Keychain (iOS) via SecureStorage.
/// </summary>
public class AuthService(IHttpClientFactory httpClientFactory) : IAuthService
{
    private const string AccessTokenKey  = "mindpath_access_token";
    private const string RefreshTokenKey = "mindpath_refresh_token";

    private readonly HttpClient _httpClient = httpClientFactory.CreateClient("MindPathApi");

    /// <summary>
    /// Retorna o access token, realizando refresh automático se necessário.
    /// </summary>
    public async Task<string?> GetValidAccessTokenAsync()
    {
        var accessToken = await SecureStorage.Default.GetAsync(AccessTokenKey);

        if (string.IsNullOrEmpty(accessToken) || IsTokenExpired(accessToken))
        {
            // Tentar renovar via refresh token
            var refreshed = await RefreshTokenAsync();
            if (!refreshed) return null;

            accessToken = await SecureStorage.Default.GetAsync(AccessTokenKey);
        }

        return accessToken;
    }

    public async Task SaveTokensAsync(string accessToken, string refreshToken)
    {
        // SecureStorage usa o Keystore (Android) e Keychain (iOS)
        // Não há necessidade de criptografar manualmente
        await SecureStorage.Default.SetAsync(AccessTokenKey,  accessToken);
        await SecureStorage.Default.SetAsync(RefreshTokenKey, refreshToken);
    }

    public void ClearTokens()
    {
        SecureStorage.Default.Remove(AccessTokenKey);
        SecureStorage.Default.Remove(RefreshTokenKey);
    }

    private async Task<bool> RefreshTokenAsync()
    {
        var refreshToken = await SecureStorage.Default.GetAsync(RefreshTokenKey);
        if (string.IsNullOrEmpty(refreshToken)) return false;

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                "/api/auth/refresh",
                new { refreshToken });

            if (!response.IsSuccessStatusCode)
            {
                // Refresh token inválido ou expirado — usuário deve logar novamente
                ClearTokens();
                return false;
            }

            var tokens = await response.Content
                .ReadFromJsonAsync<TokenResponse>();

            if (tokens == null) return false;

            await SaveTokensAsync(tokens.AccessToken, tokens.RefreshToken);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsTokenExpired(string token)
    {
        try
        {
            // Decodificar payload JWT (sem verificar assinatura — o servidor faz isso)
            var parts   = token.Split('.');
            if (parts.Length != 3) return true;

            var payload = parts[1];
            // Padding Base64
            var padded  = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');
            var decoded = Convert.FromBase64String(padded);
            var json    = System.Text.Encoding.UTF8.GetString(decoded);

            using var doc = System.Text.Json.JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("exp", out var expElement)) return true;

            var exp       = expElement.GetInt64();
            var expiry    = DateTimeOffset.FromUnixTimeSeconds(exp);

            // Considerar expirado 1 minuto antes — margem de segurança
            return expiry <= DateTimeOffset.UtcNow.AddMinutes(1);
        }
        catch
        {
            return true; // Em caso de dúvida, considerar expirado
        }
    }

    private record TokenResponse(string AccessToken, string RefreshToken);
}


// ══════════════════════════════════════════════════════════════════
// ARQUIVO 5: nuget-security-strategy.md
// Estratégia de Atualização de Dependências e Auditoria de Vulnerabilidades
// ══════════════════════════════════════════════════════════════════

/*
# MindPath — Estratégia de Segurança de Dependências

## 1. NuGet Audit (nativo no .NET 8+)
Execute regularmente:

  dotnet list package --vulnerable --include-transitive

Adicione ao CI/CD (GitHub Actions / Azure DevOps):

  - name: Verificar vulnerabilidades NuGet
    run: dotnet list package --vulnerable --include-transitive --format json > nuget-audit.json
         if grep -q '"severity"' nuget-audit.json; then exit 1; fi

## 2. Directory.Packages.props (Central Package Management)
Gerencie versões em um único lugar para toda a solução:

<Project>
  <PropertyGroup>
    <ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>
    <NuGetAudit>true</NuGetAudit>
    <NuGetAuditMode>all</NuGetAuditMode>
    <NuGetAuditLevel>low</NuGetAuditLevel>  <!-- Falhar em qualquer severidade -->
  </PropertyGroup>
  <ItemGroup>
    <!-- Backend -->
    <PackageVersion Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="8.0.*" />
    <PackageVersion Include="Microsoft.EntityFrameworkCore.SqlServer"        Version="8.0.*" />
    <PackageVersion Include="Konscious.Security.Cryptography.Argon2"         Version="1.3.*" />
    <PackageVersion Include="Serilog.AspNetCore"                             Version="8.*"   />
    <PackageVersion Include="FluentValidation.AspNetCore"                    Version="11.*"  />
    <PackageVersion Include="MediatR"                                        Version="12.*"  />
    <!-- Mobile -->
    <PackageVersion Include="CommunityToolkit.Mvvm"                          Version="8.*"   />
  </ItemGroup>
</Project>

## 3. Dependabot (GitHub)
Arquivo: .github/dependabot.yml

version: 2
updates:
  - package-ecosystem: "nuget"
    directory: "/"
    schedule:
      interval: "weekly"
      day: "monday"
    open-pull-requests-limit: 10
    groups:
      microsoft-packages:
        patterns: ["Microsoft.*"]
      security-updates:
        dependency-type: "direct"
        update-types: ["version-update:semver-patch"]

## 4. SBOM (Software Bill of Materials)
Gere um inventário de dependências para conformidade:

  dotnet tool install --global Microsoft.Sbom.DotNetTool
  sbom-tool generate -b . -bc . -pn MindPath -pv 1.0.0 -nsb https://mindpath.app

## 5. Checklist de Release
Antes de cada deploy em produção:

□ dotnet list package --vulnerable --include-transitive
□ dotnet outdated (ferramenta: dotnet-outdated-tool)
□ Revisar CHANGELOG de pacotes críticos (JWT, Identity, EF Core)
□ Rodar testes de integração com as novas versões
□ Verificar Breaking Changes em versões minor/major
□ Regenerar SBOM e arquivar

## 6. Pacotes críticos a monitorar (CVEs frequentes)
- System.Text.Json              → deserialização
- Microsoft.Data.SqlClient      → SQL
- StackExchange.Redis           → sessão/cache
- Swashbuckle (Swagger)         → info disclosure

## 7. Scanner adicional recomendado
- OWASP Dependency-Check: https://owasp.org/www-project-dependency-check/
  Integra com CI/CD e gera relatório HTML.
*/
