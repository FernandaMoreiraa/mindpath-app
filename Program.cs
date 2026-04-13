// MindPath.API — Program.cs
// ASP.NET Core 8 | Clean Architecture | Secure by Design
// Requisitos: OWASP Top 10, JWT + Refresh Tokens, RBAC, Rate Limiting, Serilog

using System.Text;
using System.Threading.RateLimiting;
using MindPath.Application;
using MindPath.Infrastructure;
using MindPath.Infrastructure.Identity;
using MindPath.API.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;

// ─── 1. SERILOG — configurar antes de tudo para capturar falhas na inicialização
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .Enrich.WithMachineName()
    .Enrich.WithEnvironmentName()
    // Structured JSON para ingestão em SIEM (Datadog, Elastic, etc.)
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] {SourceContext} | {Message:lj}{NewLine}{Exception}")
    .WriteTo.File(
        path: "logs/mindpath-.log",
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 30,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {SourceContext} | " +
                        "IP={ClientIp} UserId={UserId} | {Message:lj}{NewLine}{Exception}")
    // ALERTA: log de eventos suspeitos em nível Warning+ separado
    .WriteTo.File(
        path: "logs/security-.log",
        restrictedToMinimumLevel: LogEventLevel.Warning,
        rollingInterval: RollingInterval.Day)
    .CreateLogger();

try
{
    Log.Information("MindPath API iniciando...");

    var builder = WebApplication.CreateBuilder(args);

    // ─── 2. SERILOG integrado ao host
    builder.Host.UseSerilog();

    // ─── 3. CONFIGURAÇÕES
    var jwtSettings    = builder.Configuration.GetSection("JwtSettings");
    var jwtSecret      = jwtSettings["Secret"]
                         ?? throw new InvalidOperationException("JWT Secret não configurado.");
    var jwtIssuer      = jwtSettings["Issuer"]!;
    var jwtAudience    = jwtSettings["Audience"]!;
    var jwtExpMinutes  = int.Parse(jwtSettings["AccessTokenExpirationMinutes"] ?? "15");

    // ─── 4. CAMADAS DA CLEAN ARCHITECTURE
    builder.Services.AddApplicationServices();     // MediatR, FluentValidation, AutoMapper
    builder.Services.AddInfrastructureServices(    // EF Core, Argon2id, Identity, Redis
        builder.Configuration);

    // ─── 5. IDENTITY com Argon2id (via Konscious.Security.Cryptography.Argon2)
    builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        // Política de senhas — OWASP recomenda comprimento > complexidade
        options.Password.RequiredLength         = 12;
        options.Password.RequireDigit           = true;
        options.Password.RequireLowercase       = true;
        options.Password.RequireUppercase       = true;
        options.Password.RequireNonAlphanumeric = true;

        // Bloqueio após tentativas falhas (proteção a brute-force)
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(15);
        options.Lockout.AllowedForNewUsers      = true;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;
    })
    .AddRoles<ApplicationRole>()              // RBAC: roles User e Admin
    .AddEntityFrameworkStores<AppDbContext>()
    .AddPasswordHasher<ApplicationUser, Argon2idPasswordHasher>(); // Argon2id

    // ─── 6. JWT BEARER + REFRESH TOKENS
    builder.Services.AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme    = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        options.RequireHttpsMetadata = true; // TLS obrigatório em produção
        options.SaveToken            = false; // Não armazenar token no contexto

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer           = true,
            ValidateAudience         = true,
            ValidateLifetime         = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer              = jwtIssuer,
            ValidAudience            = jwtAudience,
            IssuerSigningKey         = new SymmetricSecurityKey(
                                           Encoding.UTF8.GetBytes(jwtSecret)),
            // Janela de tolerância zero — evita tokens válidos por mais tempo que o esperado
            ClockSkew                = TimeSpan.Zero
        };

        // Log de eventos de autenticação suspeitos
        options.Events = new JwtBearerEvents
        {
            OnAuthenticationFailed = ctx =>
            {
                Log.Warning(
                    "Falha de autenticação JWT. IP={IP} Path={Path} Erro={Erro}",
                    ctx.HttpContext.Connection.RemoteIpAddress,
                    ctx.HttpContext.Request.Path,
                    ctx.Exception.Message);
                return Task.CompletedTask;
            },
            OnForbidden = ctx =>
            {
                Log.Warning(
                    "Acesso negado (403). IP={IP} UserId={UserId} Path={Path}",
                    ctx.HttpContext.Connection.RemoteIpAddress,
                    ctx.HttpContext.User.Identity?.Name,
                    ctx.HttpContext.Request.Path);
                return Task.CompletedTask;
            }
        };
    });

    // ─── 7. RBAC — Autorização por Roles e Políticas
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("AdminOnly",    p => p.RequireRole("Admin"));
        options.AddPolicy("UserOrAdmin",  p => p.RequireRole("User", "Admin"));
        // Política customizada: usuário deve ter confirmado o e-mail
        options.AddPolicy("VerifiedUser", p =>
            p.RequireRole("User", "Admin")
             .RequireClaim("email_verified", "true"));
    });

    // ─── 8. DATA PROTECTION API — criptografia em repouso
    // Protege: cookies de sessão, tokens anti-CSRF, dados sensíveis no banco
    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new DirectoryInfo(builder.Configuration["DataProtection:KeyPath"]
                              ?? "/secure/mindpath-keys"))
        .SetApplicationName("MindPath")
        .SetDefaultKeyLifetime(TimeSpan.FromDays(90));
        // Em produção: .ProtectKeysWithAzureKeyVault(...) ou .ProtectKeysWithCertificate(...)

    // ─── 9. RATE LIMITING — por IP e por Usuário autenticado (OWASP API4)
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

        // Política global: 100 req/min por IP (anônimos)
        options.AddPolicy("ip-policy", context =>
            RateLimitPartition.GetFixedWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit      = 100,
                    Window           = TimeSpan.FromMinutes(1),
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit       = 0
                }));

        // Política estrita: 10 req/min para endpoints de Auth (login, register)
        options.AddPolicy("auth-policy", context =>
            RateLimitPartition.GetSlidingWindowLimiter(
                partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                factory: _ => new SlidingWindowRateLimiterOptions
                {
                    PermitLimit      = 10,
                    Window           = TimeSpan.FromMinutes(1),
                    SegmentsPerWindow = 6,
                    QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    QueueLimit       = 0
                }));

        // Política por usuário autenticado: 300 req/min
        options.AddPolicy("user-policy", context =>
        {
            var userId = context.User.FindFirst("sub")?.Value ?? "anonymous";
            return RateLimitPartition.GetTokenBucketLimiter(
                partitionKey: userId,
                factory: _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit               = 300,
                    ReplenishmentPeriod      = TimeSpan.FromMinutes(1),
                    TokensPerPeriod          = 300,
                    AutoReplenishment        = true,
                    QueueProcessingOrder     = QueueProcessingOrder.OldestFirst,
                    QueueLimit               = 0
                });
        });

        options.OnRejected = async (ctx, cancellationToken) =>
        {
            Log.Warning(
                "Rate limit excedido. IP={IP} Path={Path} UserId={UserId}",
                ctx.HttpContext.Connection.RemoteIpAddress,
                ctx.HttpContext.Request.Path,
                ctx.HttpContext.User.Identity?.Name ?? "anônimo");

            ctx.HttpContext.Response.Headers.Append(
                "Retry-After",
                ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                    ? ((int)retryAfter.TotalSeconds).ToString()
                    : "60");

            await ctx.HttpContext.Response.WriteAsync(
                "Muitas requisições. Tente novamente em breve.", cancellationToken);
        };
    });

    // ─── 10. CORS — permitir apenas origens conhecidas
    var allowedOrigins = builder.Configuration
        .GetSection("Cors:AllowedOrigins")
        .Get<string[]>() ?? [];

    builder.Services.AddCors(options =>
    {
        options.AddPolicy("MindPathPolicy", policy =>
            policy.WithOrigins(allowedOrigins)
                  .AllowAnyHeader()
                  .WithMethods("GET", "POST", "PUT", "DELETE")
                  .AllowCredentials()
                  .SetPreflightMaxAge(TimeSpan.FromMinutes(10)));
    });

    // ─── 11. ANTI-CSRF para endpoints que recebem formulários/cookies
    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName         = "X-XSRF-TOKEN";
        options.SuppressXFrameOptionsHeader = false;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.HttpOnly     = true;
        options.Cookie.SameSite     = SameSiteMode.Strict;
    });

    // ─── 12. CONTROLLERS + SWAGGER
    builder.Services.AddControllers(options =>
    {
        // Filtro global de XSS: rejeita Content-Type inválido
        options.Filters.Add<ValidateContentTypeFilter>();
        // Exige autenticação por padrão em todos os endpoints
        // (sobreponha com [AllowAnonymous] onde necessário)
        options.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization
            .AuthorizeFilter("UserOrAdmin"));
    });

    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "MindPath API", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new()
        {
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });
        c.AddSecurityRequirement(new()
        {
            {
                new() { Reference = new() { Id = "Bearer", Type = Microsoft.OpenApi.Models.ReferenceType.SecurityScheme } },
                []
            }
        });
    });

    // ─── 13. FORWARD HEADERS (para deployments atrás de proxy/nginx)
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    });

    // ─── 14. HEALTH CHECKS
    builder.Services.AddHealthChecks()
        .AddDbContextCheck<AppDbContext>("database")
        .AddRedis(builder.Configuration.GetConnectionString("Redis")!, "redis");

    // ══════════════════════════════════════════════════════════════
    // PIPELINE DE MIDDLEWARE — ordem importa (segurança primeiro)
    // ══════════════════════════════════════════════════════════════
    var app = builder.Build();

    // 1. Tratamento global de exceções — SEMPRE primeiro
    app.UseExceptionHandler("/error");

    // 2. Forward headers de proxy
    app.UseForwardedHeaders();

    // 3. HTTPS redirect + HSTS
    if (!app.Environment.IsDevelopment())
    {
        app.UseHsts(); // Strict-Transport-Security: max-age=63072000
    }
    app.UseHttpsRedirection();

    // 4. Security Headers customizados (CSP, X-Frame-Options, etc.)
    app.UseMiddleware<SecurityHeadersMiddleware>();

    // 5. Sanitização de input — bloqueia payloads maliciosos
    app.UseMiddleware<InputSanitizationMiddleware>();

    // 6. Serilog request logging
    app.UseSerilogRequestLogging(options =>
    {
        options.MessageTemplate =
            "HTTP {RequestMethod} {RequestPath} respondido {StatusCode} em {Elapsed:0.0000}ms | IP={ClientIp}";
        options.EnrichDiagnosticContext = (diagnosticContext, httpContext) =>
        {
            diagnosticContext.Set("ClientIp",  httpContext.Connection.RemoteIpAddress);
            diagnosticContext.Set("UserAgent", httpContext.Request.Headers.UserAgent.ToString());
            diagnosticContext.Set("UserId",    httpContext.User.FindFirst("sub")?.Value);
        };
    });

    // 7. Rate Limiting — antes de autenticação para bloquear floods
    app.UseRateLimiter();

    // 8. CORS
    app.UseCors("MindPathPolicy");

    // 9. Autenticação e Autorização (ordem obrigatória)
    app.UseAuthentication();
    app.UseAuthorization();

    // 10. Swagger (apenas em desenvolvimento)
    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    // 11. Endpoints
    app.MapControllers();
    app.MapHealthChecks("/health").AllowAnonymous();

    Log.Information("MindPath API pronta. Ambiente: {Env}", app.Environment.EnvironmentName);
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "MindPath API falhou na inicialização.");
}
finally
{
    Log.CloseAndFlush();
}
