namespace GpMarket.Api.Dtos;

public record LoginRequest(string Usuario, string Senha);

public record UsuarioLogadoResponse(Guid Id, string Nome, string Usuario, string Papel);

public record LoginResponse(string Token, UsuarioLogadoResponse Usuario);

public record TrocarSenhaRequest(string SenhaAtual, string NovaSenha);

public record LogoutRequest(string? TokenPush);
