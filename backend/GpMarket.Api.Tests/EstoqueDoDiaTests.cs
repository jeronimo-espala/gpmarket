using GpMarket.Api.Services;

namespace GpMarket.Api.Tests;

/// <summary>O reforço de estoque vale só no dia de Brasília em que foi lançado.</summary>
public class EstoqueDoDiaTests
{
    [Fact]
    public void Inicio_de_hoje_e_meia_noite_de_Brasilia() =>
        Assert.Equal(new DateTime(2026, 12, 15, 3, 0, 0, DateTimeKind.Utc),
            EstoqueDoDia.InicioDeHojeUtc(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));

    [Fact]
    public void Inicio_de_hoje_antes_das_tres_utc_ainda_e_ontem() =>
        Assert.Equal(new DateTime(2026, 12, 14, 3, 0, 0, DateTimeKind.Utc),
            EstoqueDoDia.InicioDeHojeUtc(new DateTime(2026, 12, 15, 2, 59, 0, DateTimeKind.Utc)));

    [Theory]
    [InlineData(30, 10, 35, 5)]
    [InlineData(30, 0, 30, 0)]
    [InlineData(30, -5, 30, 0)]
    [InlineData(30, 10, 0, 40)]
    public void Disponivel_soma_reposicao_e_nunca_negativo(int total, int rep, int alugadas, int esperado) =>
        Assert.Equal(esperado, EstoqueDoDia.Disponivel(total, rep, alugadas));
}
