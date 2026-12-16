using GpMarket.Api.Services;

namespace GpMarket.Api.Tests;

/// <summary>Os exemplos saíram do pixCopiaECola do app (mobile/src/lib/pix.ts): os dois têm de gerar o mesmo texto.</summary>
public class PixCopiaEColaTests
{
    [Fact]
    public void Gera_igual_ao_app_com_telefone() => Assert.Equal(
        "00020126360014br.gov.bcb.pix0114+5521999990000520400005303986540530.005802BR5913BARRACA DO ZE6014RIO DE JANEIRO62140510ABCDEFGHJK63046AE5",
        PixCopiaECola.Gerar("+5521999990000", 30m, "Barraca do Zé", "Rio de Janeiro", "ABCDEFGHJK"));

    [Fact]
    public void Corta_nome_e_cidade_e_usa_txid_padrao() => Assert.Equal(
        "00020126330014br.gov.bcb.pix011152998224725520400005303986540512.505802BR5925BARRACA ACAO PRAIA GRANDE6015SAO JOAO DE MER62070503***63042BF9",
        PixCopiaECola.Gerar("52998224725", 12.5m, "Barraca Ação Praia Grande Muito Longa", "São João de Meriti", ""));
}
