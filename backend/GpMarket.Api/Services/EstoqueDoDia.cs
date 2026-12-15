using GpMarket.Api.Services.Painel;

namespace GpMarket.Api.Services;

/// <summary>Estoque do dia = quantidade total do cadastro + reposições lançadas hoje (Brasília).</summary>
public static class EstoqueDoDia
{
    /// <summary>A partir de quando uma reposição conta como "de hoje", em UTC.</summary>
    public static DateTime InicioDeHojeUtc(DateTime agoraUtc) =>
        FusoBarraca.InicioDoDiaUtc(FusoBarraca.DiaLocal(agoraUtc));

    public static int Disponivel(int total, int reposicaoHoje, int alugadas) =>
        Math.Max(0, total + reposicaoHoje - alugadas);
}
