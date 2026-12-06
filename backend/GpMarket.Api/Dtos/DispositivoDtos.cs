namespace GpMarket.Api.Dtos;

/// <summary>O app manda o token da Expo do celular e "android" ou "ios".</summary>
public record RegistrarDispositivoRequest(string TokenPush, string Plataforma);
