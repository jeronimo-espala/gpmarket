using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

public class DispositivoService(IDispositivoRepository repository) : IDispositivoService
{
    private const int TamanhoMaximoToken = 255;

    public async Task<Resultado<bool>> RegistrarAsync(Guid barracaId, RegistrarDispositivoRequest request)
    {
        var token = request.TokenPush?.Trim() ?? "";
        if (!TokenValido(token))
            return Resultado<bool>.Erro(TipoFalha.Invalido, "Token de notificação inválido.");

        var plataforma = EnumTextos.Plataforma
            .Where(p => string.Equals(p.Value, request.Plataforma?.Trim(), StringComparison.OrdinalIgnoreCase))
            .Select(p => (PlataformaDispositivo?)p.Key)
            .FirstOrDefault();
        if (plataforma is null)
            return Resultado<bool>.Erro(TipoFalha.Invalido, "Plataforma deve ser android ou ios.");

        if (!await repository.BarracaExisteAsync(barracaId))
            return Resultado<bool>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var agora = DateTime.UtcNow;
        var existente = await repository.ObterPorTokenAsync(token);
        if (existente is null)
        {
            await repository.AdicionarAsync(new BarracaDispositivo
            {
                Id = Guid.NewGuid(),
                BarracaId = barracaId,
                TokenPush = token,
                Plataforma = plataforma.Value,
                CriadoEm = agora,
                AtualizadoEm = agora,
            });
        }
        else
        {
            // Mesmo celular: passa a valer só para esta barraca.
            existente.BarracaId = barracaId;
            existente.Plataforma = plataforma.Value;
            existente.AtualizadoEm = agora;
            await repository.AtualizarAsync(existente);
        }
        return Resultado<bool>.Ok(true);
    }

    /// <summary>Formato do token da Expo: ExponentPushToken[...] (ou o antigo ExpoPushToken[...]).</summary>
    private static bool TokenValido(string token) =>
        token.Length <= TamanhoMaximoToken
        && (token.StartsWith("ExponentPushToken[", StringComparison.Ordinal)
            || token.StartsWith("ExpoPushToken[", StringComparison.Ordinal))
        && token.EndsWith(']')
        && token.IndexOf('[') + 1 < token.Length - 1; // algo entre os colchetes
}
