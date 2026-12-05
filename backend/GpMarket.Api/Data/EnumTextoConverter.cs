using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace GpMarket.Api.Data;

/// <summary>
/// Grava um enum como o texto usado no banco (ex: TipoItem.GuardaSol ↔ 'guarda_sol').
/// Os textos precisam bater com os CHECKs das migrations em database/migrations.
/// </summary>
public class EnumTextoConverter<T>(IReadOnlyDictionary<T, string> textos)
    : ValueConverter<T, string>(
        v => textos[v],
        v => textos.First(p => p.Value == v).Key)
    where T : struct, Enum;

public static class EnumTextos
{
    public static readonly IReadOnlyDictionary<TipoItem, string> TipoItem = new Dictionary<TipoItem, string>
    {
        [Models.TipoItem.GuardaSol] = "guarda_sol",
        [Models.TipoItem.CadeiraPraia] = "cadeira_praia",
    };

    public static readonly IReadOnlyDictionary<ModalidadeCobranca, string> Modalidade = new Dictionary<ModalidadeCobranca, string>
    {
        [ModalidadeCobranca.Hora] = "hora",
        [ModalidadeCobranca.Diaria] = "diaria",
        [ModalidadeCobranca.Periodo] = "periodo",
    };

    public static readonly IReadOnlyDictionary<StatusAluguel, string> StatusAluguel = new Dictionary<StatusAluguel, string>
    {
        [Models.StatusAluguel.Ativo] = "ativo",
        [Models.StatusAluguel.Finalizado] = "finalizado",
        [Models.StatusAluguel.Cancelado] = "cancelado",
    };

    public static readonly IReadOnlyDictionary<OrigemLocalizacao, string> OrigemLocalizacao = new Dictionary<OrigemLocalizacao, string>
    {
        [Models.OrigemLocalizacao.Cliente] = "cliente",
        [Models.OrigemLocalizacao.Manual] = "manual",
    };
}
