using GpMarket.Api.Models;
using GpMarket.Api.Services;

namespace GpMarket.Api.Tests;

public class CalculoAluguelTests
{
    [Fact]
    public void ValorPrimeiroBloco_soma_valor_unitario_vezes_quantidade()
    {
        var itens = new[]
        {
            new AluguelItem { Modalidade = ModalidadeCobranca.Hora, ValorUnitario = 20m, Quantidade = 1 },
            new AluguelItem { Modalidade = ModalidadeCobranca.Periodo, DuracaoHoras = 4, ValorUnitario = 30m, Quantidade = 2 },
        };

        Assert.Equal(80m, CalculoAluguel.ValorPrimeiroBloco(itens));
    }
}
