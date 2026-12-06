using Microsoft.Extensions.Logging;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Guarda as mensagens de log para o teste conferir.</summary>
public class ListaLogger<T> : ILogger<T>
{
    public List<(LogLevel Nivel, string Mensagem)> Entradas { get; } = [];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
        Func<TState, Exception?, string> formatter) => Entradas.Add((logLevel, formatter(state, exception)));
}
