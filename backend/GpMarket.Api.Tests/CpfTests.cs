using GpMarket.Api.Services;

namespace GpMarket.Api.Tests;

public class CpfTests
{
    [Theory]
    [InlineData("529.982.247-25", "52998224725")]
    [InlineData("52998224725", "52998224725")]
    [InlineData("529.982.247/25", "52998224725")]
    public void Normalizar_cpf_valido(string entrada, string esperado) => Assert.Equal(esperado, Cpf.Normalizar(entrada));

    [Theory]
    [InlineData("529.982.247-24")] [InlineData("111.111.111-11")] [InlineData("123")] [InlineData("")] [InlineData(null)]
    public void Normalizar_cpf_invalido_retorna_null(string? entrada) => Assert.Null(Cpf.Normalizar(entrada));
}
