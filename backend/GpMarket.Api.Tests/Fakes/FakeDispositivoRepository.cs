using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Repositório de celulares em memória.</summary>
public class FakeDispositivoRepository : IDispositivoRepository
{
    public HashSet<Guid> Barracas { get; } = [];
    public List<BarracaDispositivo> Dispositivos { get; } = [];

    public Task<bool> BarracaExisteAsync(Guid barracaId) => Task.FromResult(Barracas.Contains(barracaId));

    public Task<BarracaDispositivo?> ObterAsync(string token, Guid barracaId) =>
        Task.FromResult(Dispositivos.FirstOrDefault(d => d.TokenPush == token && d.BarracaId == barracaId));

    public Task<List<string>> ListarTokensAsync(Guid barracaId) =>
        Task.FromResult(Dispositivos.Where(d => d.BarracaId == barracaId).Select(d => d.TokenPush).ToList());

    public Task AdicionarAsync(BarracaDispositivo d)
    {
        Dispositivos.Add(d);
        return Task.CompletedTask;
    }

    public Task AtualizarAsync(BarracaDispositivo d) => Task.CompletedTask; // mesma instância da lista

    public Task RemoverPorTokensAsync(IEnumerable<string> tokens)
    {
        var remover = tokens.ToHashSet();
        Dispositivos.RemoveAll(d => remover.Contains(d.TokenPush));
        return Task.CompletedTask;
    }

    public Task RemoverDoUsuarioAsync(Guid usuarioId, Guid? barracaId = null)
    {
        Dispositivos.RemoveAll(d => d.UsuarioId == usuarioId && (barracaId is null || d.BarracaId == barracaId));
        return Task.CompletedTask;
    }

    /// <summary>Atalho para preparar o cenário: barraca existente com estes tokens.</summary>
    public Guid NovaBarraca(params string[] tokens)
    {
        var id = Guid.NewGuid();
        Barracas.Add(id);
        foreach (var t in tokens)
            Dispositivos.Add(new BarracaDispositivo
            {
                Id = Guid.NewGuid(), BarracaId = id, TokenPush = t, Plataforma = PlataformaDispositivo.Android,
            });
        return id;
    }
}
