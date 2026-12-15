using GpMarket.Api.Comandos;
using GpMarket.Api.Data;
using GpMarket.Api.Notificacoes;
using GpMarket.Api.Repositories;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using GpMarket.Api.Services.Painel;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false; // não anuncia o servidor
    k.Limits.MaxRequestBodySize = 64 * 1024; // nenhuma rota precisa de corpo grande
});

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("Postgres")));

// Repositories e Services
builder.Services.AddScoped<IBarracaRepository, BarracaRepository>();
builder.Services.AddScoped<IAcessoBarracaRepository, AcessoBarracaRepository>();
builder.Services.AddScoped<IBarracaService, BarracaService>();
builder.Services.AddScoped<IBarracaItemRepository, BarracaItemRepository>();
builder.Services.AddScoped<IBarracaItemService, BarracaItemService>();
builder.Services.AddScoped<IAluguelRepository, AluguelRepository>();
builder.Services.AddScoped<IAluguelService, AluguelService>();
builder.Services.AddScoped<IDispositivoRepository, DispositivoRepository>();
builder.Services.AddScoped<IDispositivoService, DispositivoService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUsuarioAdminService, UsuarioAdminService>();
builder.Services.AddScoped<IBarracaAdminService, BarracaAdminService>();
builder.Services.AddScoped<IPainelRepository, PainelRepository>();
builder.Services.AddScoped<IPainelService, PainelService>();

// Notificações push (Expo): a requisição só enfileira; o worker envia em segundo plano.
builder.Services.AddSingleton<IFilaNotificacoes, FilaNotificacoes>();
builder.Services.AddHttpClient<ExpoPushClient>(c =>
{
    c.BaseAddress = new Uri(ExpoPushClient.Endereco);
    c.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddScoped<NotificadorPedidoEncerramento>();
builder.Services.AddHostedService<NotificacoesWorker>();

builder.Services.AddAuthentication(SessaoAuthenticationHandler.Esquema)
    .AddScheme<AuthenticationSchemeOptions, SessaoAuthenticationHandler>(SessaoAuthenticationHandler.Esquema, null);
// Rota nova nasce protegida; as públicas levam [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddSegurancaPublica(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Libera o app mobile (Expo) em desenvolvimento
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Comando de manutenção: não sobe o servidor.
if (args.Length > 0 && args[0] == "criar-admin")
    return await CriarAdmin.ExecutarAsync(app.Services, args);

// Primeiro de tudo: bloqueia o Swagger quando vem de fora, põe os cabeçalhos
// de segurança e descobre o IP real do cliente quando a requisição vem pelo túnel.
app.UseSegurancaPublica();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// O esquema do banco é versionado com Flyway (database/migrations).
// O EF Core é usado apenas como ORM: não gera nem aplica migrations.

app.UseCors();
// Arquivos da página do cliente (wwwroot/cliente); a página em si é servida em /a/{codigo}.
// no-cache: o celular confere a versão a cada visita (ETag) e não roda JS antigo.
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = c => c.Context.Response.Headers.CacheControl = "no-cache"
});
app.UseAuthentication();
app.UseAuthorization();
// Depois da autenticação de propósito: a política de troca de senha particiona pelo usuário logado.
app.UseRateLimiter();
app.MapControllers();

app.Run();
return 0;
