using GpMarket.Api.Data;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;
using GpMarket.Api.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GpMarket.Api.Comandos;

/// <summary>dotnet run -- criar-admin {login}: cria o admin, ou redefine a senha se o login já existe.</summary>
public static class CriarAdmin
{
    public static async Task<int> ExecutarAsync(IServiceProvider services, string[] args)
    {
        var login = (args.Length > 1 ? args[1] : "").Trim().ToLowerInvariant();
        if (login.Length == 0)
        {
            Console.Error.WriteLine("Uso: dotnet run -- criar-admin <login>");
            return 1;
        }
        var recusaLogin = ProblemaDoLogin(login, null);
        if (recusaLogin is not null)
        {
            Console.Error.WriteLine(recusaLogin);
            return 1;
        }

        string senha, confirmacao;
        if (Console.IsInputRedirected)
        {
            senha = Console.In.ReadLine() ?? "";
            confirmacao = Console.In.ReadLine() ?? "";
        }
        else
        {
            senha = LerSenha("Senha: ");
            confirmacao = LerSenha("Repita a senha: ");
        }

        if (senha != confirmacao)
        {
            Console.Error.WriteLine("As senhas não conferem.");
            return 1;
        }
        var problema = Senhas.Problema(senha, login);
        if (problema is not null)
        {
            Console.Error.WriteLine(problema);
            return 1;
        }

        using var escopo = services.CreateScope();
        var repo = escopo.ServiceProvider.GetRequiredService<IUsuarioRepository>();
        var agora = escopo.ServiceProvider.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime;

        var usuario = await repo.ObterPorLoginAsync(login);
        var recusa = ProblemaDoLogin(login, usuario);
        if (recusa is not null)
        {
            Console.Error.WriteLine(recusa);
            return 1;
        }
        if (usuario is null)
        {
            var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();
            usuario = new Usuario { Id = Guid.NewGuid(), Nome = "Administrador", Login = login, CriadoEm = agora };
            db.Usuarios.Add(usuario);
        }
        usuario.Papel = PapelUsuario.Admin;
        usuario.Ativo = true;
        usuario.SenhaHash = Senhas.HashSenha(usuario, senha);
        usuario.AtualizadoEm = agora;
        await repo.SalvarAsync();
        await repo.RemoverSessoesAsync(usuario.Id);

        Console.WriteLine($"Admin {login} pronto.");
        return 0;
    }

    /// <summary>Por que o comando deve recusar este login (null = pode seguir). Admin existente passa: é a recuperação de senha.</summary>
    public static string? ProblemaDoLogin(string login, Usuario? existente)
    {
        if (!UsuarioAdminService.LoginAceito(login)) return UsuarioAdminService.MensagemLoginInvalido;
        if (existente is not null && existente.Papel != PapelUsuario.Admin)
            return $"O usuário {login} já existe como {existente.Papel.ToString().ToLowerInvariant()}. Escolha outro login para o admin.";
        return null;
    }

    private static string LerSenha(string pergunta)
    {
        Console.Write(pergunta);
        var s = new System.Text.StringBuilder();
        while (true)
        {
            var k = Console.ReadKey(intercept: true);
            if (k.Key == ConsoleKey.Enter) break;
            if (k.Key == ConsoleKey.Backspace) { if (s.Length > 0) s.Length--; }
            else if (!char.IsControl(k.KeyChar)) s.Append(k.KeyChar);
        }
        Console.WriteLine();
        return s.ToString();
    }
}
