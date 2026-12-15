using GpMarket.Api.Services;

namespace GpMarket.Api.Tests;

public class ChavePixTests
{
    [Fact]
    public void Cpf_com_barra_como_separador_continua_valido() =>
        Assert.Null(ChavePix.Validar("cpf", "529.982.247/25"));
}
