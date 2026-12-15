namespace GpMarket.Api.Services;

public enum TipoFalha
{
    NaoEncontrado, // 404
    Invalido,      // 400: dados que não fazem sentido (ex: preço de outra barraca)
    Conflito,      // 409: ação não permitida no estado atual (ex: finalizar aluguel já finalizado)
    Expirado,      // 410: link do cliente de um aluguel que não está mais ativo
    NaoAutorizado  // 401: login inválido ou sessão ausente
}

/// <summary>
/// Retorno do Service quando a operação pode falhar por regra de negócio.
/// O controller converte <see cref="Falha"/> no status HTTP correspondente.
/// </summary>
public record Resultado<T>(T? Valor, TipoFalha? Falha, string? Mensagem)
{
    public bool Sucesso => Falha is null;

    public static Resultado<T> Ok(T valor) => new(valor, null, null);
    public static Resultado<T> Erro(TipoFalha falha, string mensagem) => new(default, falha, mensagem);
}
