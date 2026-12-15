namespace GpMarket.Api.Tests.Fakes;

/// <summary>Relógio controlável para os testes.</summary>
public class FakeTimeProvider(DateTimeOffset inicio) : TimeProvider
{
    private DateTimeOffset agora = inicio;

    public override DateTimeOffset GetUtcNow() => agora;

    public void Avancar(TimeSpan tempo) => agora += tempo;
}
