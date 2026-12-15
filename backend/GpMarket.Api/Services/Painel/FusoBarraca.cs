namespace GpMarket.Api.Services.Painel;

/// <summary>
/// O "dia" do dono é o de Brasília. O banco guarda UTC; aqui se converte nos dois sentidos.
/// </summary>
public static class FusoBarraca
{
    public static readonly TimeZoneInfo Fuso = Carregar();

    private static TimeZoneInfo Carregar()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo"); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // Sem a base de fusos na máquina: Brasília não tem horário de verão desde 2019.
            return TimeZoneInfo.CreateCustomTimeZone("America/Sao_Paulo", TimeSpan.FromHours(-3), "Brasília", "Brasília");
        }
    }

    public static DateTime ParaLocal(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Fuso);

    public static DateOnly DiaLocal(DateTime utc) => DateOnly.FromDateTime(ParaLocal(utc));

    /// <summary>
    /// Primeiro instante do dia local, em UTC. Nos anos com horário de verão, o dia em que ele
    /// começava não tinha meia-noite (pulava para 01:00): vale o primeiro horário que existiu.
    /// </summary>
    public static DateTime InicioDoDiaUtc(DateOnly dia)
    {
        var local = dia.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        while (Fuso.IsInvalidTime(local)) local = local.AddMinutes(30);
        return TimeZoneInfo.ConvertTimeToUtc(local, Fuso);
    }
}
