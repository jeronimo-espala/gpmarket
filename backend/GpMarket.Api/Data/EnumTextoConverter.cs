using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GpMarket.Api.Data;

/// <summary>
/// Grava um enum como o texto usado no banco (ex: ModalidadeCobranca.Diaria ↔ 'diaria').
/// Os textos precisam bater com os CHECKs das migrations em database/migrations.
/// </summary>
public class EnumTextoConverter<T>(IReadOnlyDictionary<T, string> textos)
    : ValueConverter<T, string>(
        v => textos[v],
        v => textos.First(p => p.Value == v).Key)
    where T : struct, Enum;

public static class EnumTextos
{
    public static readonly IReadOnlyDictionary<ModalidadeCobranca, string> Modalidade = new Dictionary<ModalidadeCobranca, string>
    {
        [ModalidadeCobranca.Hora] = "hora",
        [ModalidadeCobranca.Diaria] = "diaria",
        [ModalidadeCobranca.Periodo] = "periodo",
    };

    public static readonly IReadOnlyDictionary<TipoChavePix, string> TipoChavePix = new Dictionary<TipoChavePix, string>
    {
        [Models.TipoChavePix.Cpf] = "cpf",
        [Models.TipoChavePix.Cnpj] = "cnpj",
        [Models.TipoChavePix.Email] = "email",
        [Models.TipoChavePix.Telefone] = "telefone",
        [Models.TipoChavePix.Aleatoria] = "aleatoria",
    };

    public static readonly IReadOnlyDictionary<StatusAluguel, string> StatusAluguel = new Dictionary<StatusAluguel, string>
    {
        [Models.StatusAluguel.Ativo] = "ativo",
        [Models.StatusAluguel.Finalizado] = "finalizado",
        [Models.StatusAluguel.Cancelado] = "cancelado",
    };

    public static readonly IReadOnlyDictionary<FormaPagamento, string> FormaPagamento = new Dictionary<FormaPagamento, string>
    {
        [Models.FormaPagamento.Pix] = "pix",
        [Models.FormaPagamento.Dinheiro] = "dinheiro",
        [Models.FormaPagamento.Cartao] = "cartao",
    };

    public static readonly IReadOnlyDictionary<OrigemLocalizacao, string> OrigemLocalizacao = new Dictionary<OrigemLocalizacao, string>
    {
        [Models.OrigemLocalizacao.Cliente] = "cliente",
        [Models.OrigemLocalizacao.Manual] = "manual",
    };

    public static readonly IReadOnlyDictionary<PlataformaDispositivo, string> Plataforma = new Dictionary<PlataformaDispositivo, string>
    {
        [PlataformaDispositivo.Android] = "android",
        [PlataformaDispositivo.Ios] = "ios",
    };

    public static readonly IReadOnlyDictionary<ModoPraia, string> ModoPraia = new Dictionary<ModoPraia, string>
    {
        [Models.ModoPraia.Lotada] = "lotada",
        [Models.ModoPraia.Tranquila] = "tranquila",
    };

    public static readonly IReadOnlyDictionary<PapelUsuario, string> PapelUsuario = new Dictionary<PapelUsuario, string>
    {
        [Models.PapelUsuario.Admin] = "admin",
        [Models.PapelUsuario.Dono] = "dono",
        [Models.PapelUsuario.Ajudante] = "ajudante",
    };
}
