using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IDispositivoService
{
    /// <summary>Grava o celular na barraca; o mesmo celular pode estar em várias barracas.</summary>
    Task<Resultado<bool>> RegistrarAsync(Guid barracaId, Guid usuarioId, RegistrarDispositivoRequest request);

    /// <summary>Tira o celular de todas as barracas (ao sair da conta).</summary>
    Task RemoverTokenAsync(string token);
}
