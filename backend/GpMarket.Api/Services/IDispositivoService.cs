using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IDispositivoService
{
    /// <summary>Grava o celular na barraca (ou o move para ela, se já era de outra).</summary>
    Task<Resultado<bool>> RegistrarAsync(Guid barracaId, RegistrarDispositivoRequest request);
}
