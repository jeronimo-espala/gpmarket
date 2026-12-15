using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services.Painel;

public interface IPainelService
{
    Task<List<PainelBarracaResponse>> BarracasAsync(Guid donoId);
    Task<HojeResponse> HojeAsync(Guid barracaId);
    Task<Resultado<FinanceiroResponse>> FinanceiroAsync(Guid barracaId, DateOnly? de, DateOnly? ate);
    Task<Resultado<(byte[] Conteudo, string NomeArquivo)>> FinanceiroCsvAsync(Guid barracaId, DateOnly? de, DateOnly? ate);
}
