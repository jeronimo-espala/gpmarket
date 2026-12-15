# Login, usuários e acesso às barracas — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Login com usuário e senha (admin, dono, ajudante), cada pessoa vendo e operando só as barracas a que está vinculada, e uma página web de administração.

**Architecture:** Sessão guardada no banco (hash SHA-256 do token Bearer) validada por um `AuthenticationHandler` próprio. O acesso à barraca é checado por um filtro de ação (`[AcessoBarraca]`) que resolve a barraca a partir do id da rota (barraca, item, preço ou aluguel) e responde 404 (sem vínculo) ou 403 (ajudante em ação de dono). Admin em `/api/admin` + página estática em `wwwroot/admin`. App guarda o token no `expo-secure-store`.

**Tech Stack:** .NET 10 Web API, EF Core + Npgsql, Flyway (SQL), xUnit; Expo 58 + Expo Router + TypeScript; HTML/CSS/JS puro.

**Spec:** `docs/superpowers/specs/2026-12-06-login-usuarios-design.md`

## Global Constraints

- Backend: Controller → Service → Repository → Banco. Regra de negócio no Service, devolvendo `Resultado<T>`; o controller converte com `this.Responder(...)`.
- Esquema só por Flyway (`database/migrations`), SQL puro. Nunca `dotnet ef migrations`. Nunca editar V1–V6.
- Nomes de tabela/coluna em snake_case português; classes e propriedades em português, como o resto do projeto.
- Token de sessão: 32 bytes de `RandomNumberGenerator`, base64url; no banco só o SHA-256 em hex minúsculo (64 chars).
- Sessão: 90 dias, renovada no uso; `expira_em`/`ultimo_uso_em` gravados no máximo 1× por hora por sessão.
- Senha: 12 a 128 caracteres, com pelo menos 1 maiúscula, 1 minúscula, 1 número e 1 caractere especial (não letra, não número, não espaço), e sem conter o login (sem diferenciar maiúsculas). Vale para criar, redefinir, trocar e `criar-admin`; uma só função decide (`Senhas.Problema`). Hash com `Microsoft.AspNetCore.Identity.PasswordHasher<Usuario>` (vem no shared framework do ASP.NET Core, sem pacote novo).
- Login errado, usuário inexistente e usuário inativo: mesma resposta, 401 `"Usuário ou senha inválidos."`.
- Sem vínculo com a barraca → 404; ajudante em ação só de dono → 403.
- `usuario`: 3–60 caracteres, só `[a-z0-9._-]`, gravado em minúsculas.
- CPF, telefone e e-mail obrigatórios para `dono` e `ajudante`; opcionais para `admin`. CPF gravado com 11 dígitos, dígitos verificadores validados.
- Página pública do cliente (`/a/{codigo}`, `/cliente`, `/api/publico`) não muda de comportamento.
- App: `npx expo install` para dependências; `npx tsc --noEmit` e `npx expo lint` limpos antes de dar uma tarefa mobile por concluída.

## Review Focus

1. **Rota de dono sem `[AcessoBarraca]`** (endpoint novo ou esquecido): qualquer logado mexeria em barraca alheia. Pinado pelo teste de reflexão da Task 5 (`Toda_acao_de_dono_tem_AcessoBarraca`).
2. **Usuário com maiúsculas/espaços no login** (`" Joao "`): deve entrar como `joao`. Teste na Task 3 (`Login_ignora_maiusculas_e_espacos`).
3. **Sessão de usuário desativado depois do login**: a próxima requisição tem que dar 401, mesmo dentro dos 90 dias. Teste na Task 3 (`Validar_sessao_de_usuario_inativo_retorna_null`).
4. **App aberto sem internet na praia**: não pode jogar o usuário para o login só porque `/api/auth/eu` falhou por rede. Checagem manual na Task 9 (passo de verificação com o servidor desligado).
5. **Trocar o dono ou tirar ajudante de uma barraca**: o celular da pessoa removida para de receber push dela. Teste na Task 7 (`Remover_ajudante_apaga_dispositivos_dele_na_barraca`).

---

## Estrutura de arquivos

Backend (`backend/GpMarket.Api`):

| Arquivo | Responsabilidade |
|---|---|
| `database/migrations/V7__cria_usuarios_e_sessoes.sql` | Zera barracas, cria `usuarios`, `sessoes`, `barraca_ajudantes`, colunas novas |
| `Models/Usuario.cs`, `Models/Sessao.cs`, `Models/BarracaAjudante.cs` | Entidades |
| `Services/Cpf.cs` | Validar/normalizar CPF (extraído de `ChavePix.cs`) |
| `Services/Senhas.cs` | Gerar token, hash do token, hash/verificação de senha |
| `Repositories/IUsuarioRepository.cs` + impl | Usuários e sessões |
| `Services/IAuthService.cs` + `AuthService.cs` | Login, logout, eu, trocar senha, validar sessão |
| `Seguranca/SessaoAuthenticationHandler.cs` | Esquema "Sessao": Bearer → ClaimsPrincipal |
| `Seguranca/AcessoBarracaAttribute.cs` + `IAcessoBarracaRepository` + impl | Filtro de vínculo com a barraca |
| `Seguranca/UsuarioLogado.cs` | Extensões `ClaimsPrincipal.UsuarioId()`, `HttpContext.PapelNaBarraca()` |
| `Controllers/AuthController.cs` | `/api/auth/*` |
| `Controllers/Admin/UsuariosAdminController.cs`, `BarracasAdminController.cs` | `/api/admin/*` |
| `Services/Admin/UsuarioAdminService.cs`, `BarracaAdminService.cs` (+ interfaces) | Regras do admin |
| `Dtos/AuthDtos.cs`, `Dtos/AdminDtos.cs` | DTOs |
| `Comandos/CriarAdmin.cs` | `dotnet run -- criar-admin <usuario>` |
| `wwwroot/admin/index.html`, `admin.css`, `admin.js` | Página do admin |

Mobile (`mobile/src`):

| Arquivo | Responsabilidade |
|---|---|
| `api/auth.ts` | Chamadas `/api/auth/*` e tipo `UsuarioLogado` |
| `lib/sessao.ts` | Guardar/ler/apagar token (`expo-secure-store`; web: `localStorage`) |
| `features/sessao/SessaoContext.tsx` | Estado da sessão, `entrar`, `sair`, redirecionamento |
| `app/login.tsx`, `app/senha.tsx` | Telas de login e troca de senha |

---

### Task 1: Banco e entidades

**Files:**
- Create: `database/migrations/V7__cria_usuarios_e_sessoes.sql`
- Create: `backend/GpMarket.Api/Models/Usuario.cs`, `Models/Sessao.cs`, `Models/BarracaAjudante.cs`
- Modify: `backend/GpMarket.Api/Models/Barraca.cs`, `Models/BarracaDispositivo.cs`, `Data/AppDbContext.cs`, `Data/EnumTextoConverter.cs`

**Interfaces:**
- Produces:
  - `enum PapelUsuario { Admin, Dono, Ajudante }` (texto no banco: `admin`/`dono`/`ajudante`, via `EnumTextos.PapelUsuario`)
  - `Usuario { Guid Id; string Nome; string Login; string SenhaHash; PapelUsuario Papel; string? Cpf; string? Telefone; string? Email; bool Ativo; DateTime CriadoEm; DateTime AtualizadoEm }` — `Login` mapeia a coluna `usuario` (evita `Usuario.Usuario`).
  - `Sessao { Guid Id; Guid UsuarioId; Usuario? Usuario; string TokenHash; DateTime CriadoEm; DateTime ExpiraEm; DateTime UltimoUsoEm }`
  - `BarracaAjudante { Guid BarracaId; Guid UsuarioId; Usuario? Usuario; DateTime CriadoEm }`
  - `Barraca.DonoId: Guid`, `Barraca.Dono: Usuario?`, `Barraca.Ajudantes: List<BarracaAjudante>`
  - `BarracaDispositivo.UsuarioId: Guid`
  - `AppDbContext.Usuarios`, `.Sessoes`, `.BarracaAjudantes`

- [ ] **Step 1: Escrever a V7**

Em ordem: `TRUNCATE barracas CASCADE;` (leva itens, preços, aluguéis, dispositivos). Depois as tabelas exatamente como na seção "Banco" do spec, com estes nomes de restrição:
`uq_usuarios_usuario` (índice único em `lower(usuario)`), `uq_usuarios_cpf` (único em `cpf`, parcial `WHERE cpf IS NOT NULL`), `ck_usuarios_papel`, `uq_sessoes_token_hash`, `ix_sessoes_usuario_id`, `pk_barraca_ajudantes (barraca_id, usuario_id)`, `ix_barraca_ajudantes_usuario_id`, `ix_barracas_dono_id`.
Em `barraca_dispositivos`: `ADD COLUMN usuario_id uuid NOT NULL REFERENCES usuarios(id) ON DELETE CASCADE`, `DROP CONSTRAINT uq_barraca_dispositivos_token_push`, `ADD CONSTRAINT uq_barraca_dispositivos_token_barraca UNIQUE (token_push, barraca_id)`, índice `ix_barraca_dispositivos_usuario_id`.
Comentário no topo no estilo de V6 explicando cada tabela.

- [ ] **Step 2: Aplicar**

Run: `docker compose run --rm flyway migrate && docker compose run --rm flyway info`
Expected: V7 com estado `Success`.

- [ ] **Step 3: Entidades e mapeamento**

Mapear tudo em `AppDbContext` seguindo o estilo existente (`HasColumnName`, `HasMaxLength`, `EnumTextoConverter`). `Barraca.Dono` com `DeleteBehavior.Restrict`; `BarracaAjudante` com chave composta; índice único de dispositivo passa a `new { d.TokenPush, d.BarracaId }`. Atualizar o comentário de `BarracaDispositivo` (não é mais "um celular vale para uma barraca só").

- [ ] **Step 4: Compilar e rodar os testes existentes**

Run: `dotnet build backend/GpMarket.Api && dotnet test backend/GpMarket.Api.Tests`
Expected: build ok. Os testes de `DispositivoServiceTests` ainda passam (a regra de "mover" muda só na Task 7); se não compilarem por causa de `UsuarioId`, nada mais muda aqui.

- [ ] **Step 5: Commit**

```bash
git add database/migrations/V7__cria_usuarios_e_sessoes.sql backend/GpMarket.Api/Models backend/GpMarket.Api/Data
git commit -m "Cria usuários, sessões e ajudantes da barraca (V7)"
```

---

### Task 2: CPF e senhas

**Files:**
- Create: `backend/GpMarket.Api/Services/Cpf.cs`, `Services/Senhas.cs`
- Modify: `backend/GpMarket.Api/Services/ChavePix.cs` (usar `Cpf`)
- Test: `backend/GpMarket.Api.Tests/CpfTests.cs`, `SenhasTests.cs`

**Interfaces:**
- Produces:
  - `static class Cpf { static string? Normalizar(string? texto) }` — devolve 11 dígitos se válido (aceita `.`, `-`, espaço), senão `null`.
  - `static class Senhas { const int TamanhoMinimo = 12; const int TamanhoMaximo = 128; const string Regra = "Use 12 caracteres ou mais, com letra maiúscula, letra minúscula, número e caractere especial."; static string? Problema(string senha, string login); static string NovoToken(); static string HashToken(string token); static string HashSenha(Usuario u, string senha); static bool Confere(Usuario u, string senha) }`

- [ ] **Step 1: Testes que falham**

```csharp
[Theory]
[InlineData("529.982.247-25", "52998224725")]
[InlineData("52998224725", "52998224725")]
public void Normalizar_cpf_valido(string entrada, string esperado) => Assert.Equal(esperado, Cpf.Normalizar(entrada));

[Theory]
[InlineData("529.982.247-24")] [InlineData("111.111.111-11")] [InlineData("123")] [InlineData("")] [InlineData(null)]
public void Normalizar_cpf_invalido_retorna_null(string? entrada) => Assert.Null(Cpf.Normalizar(entrada));

[Fact]
public void HashToken_e_sha256_hex_de_64_chars_e_estavel()
{
    var t = Senhas.NovoToken();
    Assert.Equal(64, Senhas.HashToken(t).Length);
    Assert.Equal(Senhas.HashToken(t), Senhas.HashToken(t));
    Assert.NotEqual(t, Senhas.NovoToken());
}

[Theory]
[InlineData("Curto#1a")]                       // menos de 12
[InlineData("semmaiuscula#123")]
[InlineData("SEMMINUSCULA#123")]
[InlineData("SemNumero#abcdef")]
[InlineData("SemEspecial12345")]
[InlineData("Joao#Praia2026x")]                // contém o login "joao"
public void Problema_aponta_senha_fraca(string senha) => Assert.NotNull(Senhas.Problema(senha, "joao"));

[Fact]
public void Problema_aceita_senha_forte() => Assert.Null(Senhas.Problema("Guarda-Sol#2026", "joao"));

[Fact]
public void Problema_recusa_mais_de_128() =>
    Assert.NotNull(Senhas.Problema("Aa1#" + new string('x', 125), "joao"));

[Fact]
public void Senha_confere_so_com_a_senha_certa()
{
    var u = new Usuario();
    u.SenhaHash = Senhas.HashSenha(u, "Guarda-Sol#2026");
    Assert.True(Senhas.Confere(u, "Guarda-Sol#2026"));
    Assert.False(Senhas.Confere(u, "Guarda-Sol#2027"));
}
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter "CpfTests|SenhasTests"`
Expected: FAIL (tipos não existem).

- [ ] **Step 3: Implementar**

Mover a checagem de dígitos de CPF de `ChavePix` para `Cpf.Normalizar` e fazer `ChavePix` chamá-la (os testes/comportamento da chave Pix não mudam). `Senhas.Problema` devolve `null` se a senha serve, senão uma frase curta dizendo o que falta (ex.: "A senha precisa de pelo menos um caractere especial."). `Senhas` usa `PasswordHasher<Usuario>`, `RandomNumberGenerator.GetBytes(32)` + `Base64Url.EncodeToString`, `SHA256.HashData` + `Convert.ToHexStringLower`.

- [ ] **Step 4: Rodar todos os testes**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api/Services backend/GpMarket.Api.Tests
git commit -m "Extrai validação de CPF e cria utilitários de senha e token"
```

---

### Task 3: Serviço de autenticação

**Files:**
- Create: `backend/GpMarket.Api/Repositories/IUsuarioRepository.cs`, `UsuarioRepository.cs`
- Create: `backend/GpMarket.Api/Services/IAuthService.cs`, `AuthService.cs`, `backend/GpMarket.Api/Dtos/AuthDtos.cs`
- Test: `backend/GpMarket.Api.Tests/AuthServiceTests.cs`, `Fakes/FakeUsuarioRepository.cs`

**Interfaces:**
- Consumes: `Senhas`, `Usuario`, `Sessao` (Tasks 1–2)
- Produces:
  - `IUsuarioRepository`: `Task<Usuario?> ObterPorLoginAsync(string login)`, `Task<Usuario?> ObterPorIdAsync(Guid id)`, `Task<Sessao?> ObterSessaoPorHashAsync(string tokenHash)` (com `Usuario` carregado), `Task AdicionarSessaoAsync(Sessao s)`, `Task RemoverSessaoAsync(string tokenHash)`, `Task RemoverSessoesAsync(Guid usuarioId, string? excetoTokenHash = null)`, `Task SalvarAsync()`. (A Task 8 acrescenta os métodos do admin.)
  - DTOs: `LoginRequest(string Usuario, string Senha)`, `UsuarioLogadoResponse(Guid Id, string Nome, string Usuario, string Papel)`, `LoginResponse(string Token, UsuarioLogadoResponse Usuario)`, `TrocarSenhaRequest(string SenhaAtual, string NovaSenha)`, `LogoutRequest(string? TokenPush)`.
  - `IAuthService`:
    - `Task<Resultado<LoginResponse>> EntrarAsync(LoginRequest r)` — falha `TipoFalha.NaoAutorizado` (novo valor do enum → 401 em `ResultadoExtensions`).
    - `Task<Usuario?> ValidarSessaoAsync(string token)` — null se não existe, vencida ou usuário inativo; renova se `ultimo_uso_em` tiver mais de 1h.
    - `Task SairAsync(string token)`
    - `Task<Resultado<bool>> TrocarSenhaAsync(Guid usuarioId, string tokenAtual, TrocarSenhaRequest r)`
  - `AuthService(IUsuarioRepository repo, TimeProvider relogio)`; registrar `TimeProvider.System` no DI.

- [ ] **Step 1: Testes que falham** (fake em memória como `FakeDispositivoRepository`; `FakeTimeProvider` simples na pasta Fakes, com `Avancar(TimeSpan)`)

- `Login_certo_devolve_token_e_grava_so_o_hash` — `r.Valor.Token` não está em nenhuma `Sessao.TokenHash`; `Senhas.HashToken(token)` está; `ExpiraEm == agora + 90 dias`.
- `Login_ignora_maiusculas_e_espacos` — usuário `joao`, login `" Joao "` → sucesso.
- `Login_senha_errada_usuario_inexistente_e_inativo_dao_a_mesma_falha` — os três: `Falha == NaoAutorizado`, `Mensagem == "Usuário ou senha inválidos."`.
- `Validar_sessao_vencida_retorna_null` — avança 91 dias sem uso.
- `Validar_sessao_de_usuario_inativo_retorna_null` — loga, depois `Ativo = false`.
- `Validar_renova_validade_so_depois_de_uma_hora` — avança 30 min → `ExpiraEm` igual; avança mais 31 min → `ExpiraEm == agora + 90 dias`.
- `Sair_apaga_a_sessao` — depois, `ValidarSessaoAsync(token)` é null.
- `Trocar_senha_exige_senha_atual_e_senha_forte` — senha atual errada → `Invalido`; nova `"semespecial1234A"` → `Invalido` com a mensagem de `Senhas.Problema`.
- `Trocar_senha_derruba_as_outras_sessoes_e_mantem_a_atual` — dois logins; troca pelo primeiro; o segundo token valida null, o primeiro não.

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter AuthServiceTests`
Expected: FAIL (tipos não existem).

- [ ] **Step 3: Implementar** `UsuarioRepository` (EF; busca por `lower(usuario)`), `AuthService`, `TipoFalha.NaoAutorizado` → 401.

- [ ] **Step 4: Rodar todos os testes**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "Serviço de login com sessão guardada no banco"
```

---

### Task 4: Autenticação na API, rotas de auth e primeiro admin

**Files:**
- Create: `backend/GpMarket.Api/Seguranca/SessaoAuthenticationHandler.cs`, `Seguranca/UsuarioLogado.cs`, `Controllers/AuthController.cs`, `Comandos/CriarAdmin.cs`
- Modify: `backend/GpMarket.Api/Program.cs`, `Seguranca/SegurancaPublica.cs`, `Controllers/AlugueisPublicoController.cs`, `Controllers/PaginaClienteController.cs`
- Test: `backend/GpMarket.Api.Tests/SegurancaPublicaTests.cs`

**Interfaces:**
- Consumes: `IAuthService` (Task 3)
- Produces:
  - Esquema de autenticação `"Sessao"` (default). Claims: `ClaimTypes.NameIdentifier` = id, `ClaimTypes.Role` = `admin`/`dono`/`ajudante`, `"token"` = token cru (para logout/trocar senha).
  - `static Guid UsuarioId(this ClaimsPrincipal u)`, `static string Token(this ClaimsPrincipal u)`
  - Política de rate limit `SegurancaPublica.PoliticaLogin` = 10/min por IP.
  - `SegurancaPublica.EhRotaInternet(PathString)` — `/a`, `/api/publico`, `/cliente`, `/admin`, `/api/auth`, `/api/admin`, `/api/barracas`, `/api/itens`, `/api/precos`, `/api/alugueis`. Na prática: tudo, menos `/swagger`.
  - Rotas: `POST /api/auth/login` (`[AllowAnonymous]`, `[EnableRateLimiting(PoliticaLogin)]`), `POST /api/auth/logout` (corpo `LogoutRequest`, 204), `GET /api/auth/eu`, `PUT /api/auth/senha` (204).

- [ ] **Step 1: Teste que falha**

`SegurancaPublicaTests`:
- `Swagger_vindo_de_proxy_continua_bloqueado` e `Api_do_dono_vinda_de_proxy_passa` — testar a função pura que decide o bloqueio: extrair de `UseSegurancaPublica` um `static bool BloqueiaVindoDeFora(PathString caminho)` e afirmar `true` para `/swagger/index.html`, `false` para `/api/barracas`, `/api/auth/login`, `/admin`.

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter SegurancaPublicaTests`
Expected: FAIL.

- [ ] **Step 3: Implementar**

- Handler: sem `Authorization: Bearer` → `NoResult`; token inválido → `Fail` (vira 401). Usar `IAuthService.ValidarSessaoAsync`.
- `Program.cs`: `AddAuthentication("Sessao").AddScheme<...>`, `AddAuthorization` com `FallbackPolicy = RequireAuthenticatedUser()` (rota nova nasce protegida); `app.UseAuthentication(); app.UseAuthorization();` depois de `UseCors`. `[AllowAnonymous]` em `AlugueisPublicoController`, `PaginaClienteController` e no login. Arquivos estáticos ficam antes da autenticação (não passam por ela).
- `SegurancaPublica`: a trava de proxy passa a valer só para `/swagger`; cabeçalhos de segurança da página (`CspPagina`) também para `/admin`; atualizar o comentário do topo da classe (não existe mais "o app do dono ainda não tem login").
- `CriarAdmin`: no início de `Program.cs`, se `args[0] == "criar-admin"`, monta o host, lê a senha do console sem eco (`Console.ReadKey(intercept: true)`), pede confirmação, cria ou redefine o usuário `admin` com esse login, imprime "Admin <login> pronto." e sai sem subir o servidor. Senha recusada por `Senhas.Problema` → mostra a mensagem e sai com código 1.

- [ ] **Step 4: Testes e verificação manual**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: PASS.

Run (servidor em outro terminal com `dotnet run`):
```bash
cd backend/GpMarket.Api && dotnet run -- criar-admin admin   # digitar a senha duas vezes
curl -s -o /dev/null -w "%{http_code}\n" localhost:5080/api/barracas                    # 401
curl -s -X POST localhost:5080/api/auth/login -H 'Content-Type: application/json' -d '{"usuario":"ADMIN","senha":"<senha>"}'   # 200 com token
curl -s localhost:5080/api/auth/eu -H "Authorization: Bearer <token>"                     # papel "admin"
curl -s -o /dev/null -w "%{http_code}\n" localhost:5080/a/xyz                              # 404/410, nunca 401
```

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "Exige login nas rotas do dono e cria o comando criar-admin"
```

---

### Task 5: Acesso às barracas

**Files:**
- Create: `backend/GpMarket.Api/Seguranca/AcessoBarracaAttribute.cs`, `Repositories/IAcessoBarracaRepository.cs`, `AcessoBarracaRepository.cs`
- Modify: `Controllers/BarracasController.cs`, `BarracaItensController.cs`, `AlugueisController.cs`, `DispositivosController.cs`
- Modify: `Services/IBarracaService.cs`, `BarracaService.cs`, `Repositories/IBarracaRepository.cs`, `BarracaRepository.cs`, `Dtos/BarracaDtos.cs`
- Test: `backend/GpMarket.Api.Tests/AcessoBarracaTests.cs`, `Fakes/FakeBarracaRepository.cs`

**Interfaces:**
- Consumes: `UsuarioId()` (Task 4)
- Produces:
  - `enum PapelNaBarraca { Dono, Ajudante }`
  - `enum OrigemBarraca { Barraca, Item, Preco, Aluguel }`
  - `[AcessoBarraca(OrigemBarraca origem, string parametro, bool soDono = false)]` — `IAsyncActionFilter` (via `TypeFilterAttribute` para usar DI). Lê o id do `RouteData[parametro]`, resolve a barraca, checa o papel: sem vínculo/inexistente → 404 `ProblemDetails` "Barraca não encontrada."; `soDono` e papel ajudante → 403 "Só o dono pode fazer isso."; senão grava em `HttpContext.Items` e segue.
  - `static PapelNaBarraca PapelNaBarraca(this HttpContext ctx)`
  - `IAcessoBarracaRepository`: `Task<Guid?> BarracaDoItemAsync(Guid itemId)`, `BarracaDoPrecoAsync(Guid precoId)`, `BarracaDoAluguelAsync(Guid aluguelId)`, `Task<PapelNaBarraca?> PapelAsync(Guid usuarioId, Guid barracaId)`.
  - Decisão pura, para teste: `static (int? status, string? mensagem) AcessoBarracaAttribute.Decidir(PapelNaBarraca? papel, bool soDono)`.
  - `BarracaResponse` ganha `string MeuPapel` no fim. `IBarracaService.ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas)`, `ObterAsync(Guid id, PapelNaBarraca papel)`.

Aplicação nos controllers:

| Ação | Atributo |
|---|---|
| `GET api/barracas` | nenhum (lista filtra por usuário) |
| `GET/PUT api/barracas/{id}` | `Barraca, "id"`; PUT com `soDono` |
| `POST api/barracas`, `DELETE api/barracas/{id}` | **removidas** (passam ao admin, Task 7) |
| `GET/POST api/barracas/{barracaId}/itens` | `Barraca, "barracaId"`; POST `soDono` |
| `GET/PUT/DELETE api/itens/{id}` | `Item, "id"`; PUT/DELETE `soDono` |
| `POST api/itens/{itemId}/precos` | `Item, "itemId", soDono` |
| `PUT/DELETE api/precos/{id}` | `Preco, "id", soDono` |
| disponibilidade, alugueis (GET/POST) | `Barraca, "barracaId"` |
| `api/alugueis/{id}` e ações | `Aluguel, "id"` |
| `PUT api/barracas/{barracaId}/dispositivos` | `Barraca, "barracaId"` |

- [ ] **Step 1: Testes que falham**

```csharp
[Theory]
[InlineData(null, false, 404)] [InlineData(null, true, 404)]
[InlineData(PapelNaBarraca.Ajudante, true, 403)]
public void Decidir_bloqueia(PapelNaBarraca? papel, bool soDono, int status) =>
    Assert.Equal(status, AcessoBarracaAttribute.Decidir(papel, soDono).status);

[Theory]
[InlineData(PapelNaBarraca.Ajudante, false)] [InlineData(PapelNaBarraca.Dono, true)] [InlineData(PapelNaBarraca.Dono, false)]
public void Decidir_libera(PapelNaBarraca papel, bool soDono) =>
    Assert.Null(AcessoBarracaAttribute.Decidir(papel, soDono).status);
```

`Toda_acao_de_dono_tem_AcessoBarraca` — por reflexão, toda action pública dos controllers `BarracaItensController`, `AlugueisController`, `DispositivosController` e `BarracasController` tem `AcessoBarracaAttribute`, exceto `BarracasController.Listar`. E toda action de item/preço que não é GET tem `soDono == true`.

`Listar_traz_so_barracas_do_usuario_com_meu_papel` — `BarracaService` com `FakeBarracaRepository` contendo 3 barracas: uma em que o usuário é dono, uma em que é ajudante e uma alheia → 2 resultados, `MeuPapel` `"dono"` e `"ajudante"`.

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter AcessoBarracaTests`
Expected: FAIL.

- [ ] **Step 3: Implementar** filtro, repositório, mudanças nos controllers e no `BarracaService`/`BarracaRepository` (`ListarAsync(usuarioId, ...)` com `b.DonoId == u || b.Ajudantes.Any(a => a.UsuarioId == u)`). `BarracaService.AtualizarAsync` não troca `DonoId`.

- [ ] **Step 4: Testes e verificação manual**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: PASS. A verificação com dois usuários reais fica para o fim da Task 7 (só o admin cria usuários e barracas).

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "Cada usuário só acessa as barracas a que está vinculado"
```

---

### Task 6: Dispositivos por usuário e por barraca

**Files:**
- Modify: `Repositories/IDispositivoRepository.cs`, `DispositivoRepository.cs`, `Services/IDispositivoService.cs`, `DispositivoService.cs`, `Controllers/DispositivosController.cs`, `Controllers/AuthController.cs` (logout)
- Test: `backend/GpMarket.Api.Tests/DispositivoServiceTests.cs`, `Fakes/FakeDispositivoRepository.cs`

**Interfaces:**
- Produces:
  - `IDispositivoService.RegistrarAsync(Guid barracaId, Guid usuarioId, RegistrarDispositivoRequest request)`
  - `IDispositivoRepository`: troca `ObterPorTokenAsync(string)` por `ObterAsync(string token, Guid barracaId)`; acrescenta `RemoverDoUsuarioAsync(Guid usuarioId, Guid? barracaId = null)` e mantém `RemoverPorTokensAsync`.
  - Logout: `AuthController.Logout` chama `RemoverPorTokensAsync([tokenPush])` quando `LogoutRequest.TokenPush` vem preenchido.

- [ ] **Step 1: Ajustar testes**

- Remover `Registrar_token_existente_em_outra_barraca_muda_a_barraca`.
- `Registrar_mesmo_token_em_duas_barracas_recebe_das_duas` — `ListarTokensAsync` de cada barraca contém o token; 2 linhas.
- `Registrar_mesmo_token_na_mesma_barraca_atualiza_usuario` — registrado por A, depois por B → 1 linha com `UsuarioId == B`.
- `Registrar_grava_usuario` no teste de token novo.
- Os demais ganham o `usuarioId`.

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter DispositivoServiceTests`
Expected: FAIL (assinatura nova).

- [ ] **Step 3: Implementar.** O controller passa `User.UsuarioId()`.

- [ ] **Step 4: Rodar todos os testes**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: PASS.

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "Celular recebe push de todas as barracas da pessoa e para ao sair"
```

---

### Task 7: API do admin

**Files:**
- Create: `backend/GpMarket.Api/Dtos/AdminDtos.cs`, `Services/Admin/IUsuarioAdminService.cs`, `UsuarioAdminService.cs`, `IBarracaAdminService.cs`, `BarracaAdminService.cs`, `Controllers/Admin/UsuariosAdminController.cs`, `BarracasAdminController.cs`
- Modify: `Repositories/IUsuarioRepository.cs` + impl, `IBarracaRepository.cs` + impl, `Program.cs`
- Test: `backend/GpMarket.Api.Tests/UsuarioAdminServiceTests.cs`, `BarracaAdminServiceTests.cs`, `Fakes/FakeBarracaRepository.cs` (estender o da Task 5), `Fakes/FakeUsuarioRepository.cs` (estender o da Task 3)

**Interfaces:**
- Consumes: `Cpf`, `Senhas`, `IUsuarioRepository`, `IDispositivoRepository.RemoverDoUsuarioAsync` (Tasks 2, 3, 6)
- Produces:
  - `UsuarioAdminRequest(string Nome, string Usuario, string Papel, string? Cpf, string? Telefone, string? Email, bool Ativo, string? Senha)` — `Senha` obrigatória só ao criar.
  - `UsuarioAdminResponse(Guid Id, string Nome, string Usuario, string Papel, string? Cpf, string? Telefone, string? Email, bool Ativo, DateTime CriadoEm)`
  - `RedefinirSenhaRequest(string NovaSenha)`
  - `BarracaAdminRequest` = campos de `BarracaRequest` + `Guid DonoId` + `List<Guid> AjudanteIds`; `BarracaAdminResponse` = `BarracaResponse` sem `MeuPapel` + `UsuarioResumo Dono` + `List<UsuarioResumo> Ajudantes`; `UsuarioResumo(Guid Id, string Nome, string Usuario)`.
  - Rotas, todas com `[Authorize(Roles = "admin")]`:
    `GET/POST /api/admin/usuarios` (`?papel=&busca=`), `GET/PUT /api/admin/usuarios/{id}`, `PUT /api/admin/usuarios/{id}/senha`,
    `GET/POST /api/admin/barracas`, `GET/PUT/DELETE /api/admin/barracas/{id}`.

- [ ] **Step 1: Testes que falham**

`UsuarioAdminServiceTests`:
- `Criar_dono_sem_cpf_telefone_ou_email_e_Invalido` (um caso por campo) e `Criar_admin_sem_cpf_e_valido`.
- `Criar_com_cpf_invalido_e_Invalido`; `Criar_com_usuario_ou_cpf_repetido_e_Conflito` (usuário repetido com outra caixa: `"Joao"` vs `"joao"`).
- `Criar_com_usuario_com_caractere_proibido_e_Invalido` (`"joão silva"`).
- `Criar_grava_usuario_minusculo_cpf_so_digitos_e_senha_com_hash`.
- `Criar_e_redefinir_com_senha_fraca_e_Invalido` — `"senha12345678"` nos dois casos.
- `Desativar_derruba_sessoes_e_dispositivos`; `Redefinir_senha_derruba_sessoes_e_dispositivos`.
- `Desativar_dono_com_barracas_e_Conflito` — mensagem `"Troque o dono das barracas dele antes de desativar."`.
- `Mudar_papel_de_quem_esta_vinculado_a_barraca_e_Conflito`.

`BarracaAdminServiceTests`:
- `Criar_com_dono_que_nao_e_dono_ou_esta_inativo_e_Invalido`.
- `Criar_com_ajudante_que_nao_e_ajudante_ou_esta_inativo_e_Invalido`.
- `Editar_troca_ajudantes` — de `[A, B]` para `[B, C]`.
- `Remover_ajudante_apaga_dispositivos_dele_na_barraca` — dispositivo de A na barraca some; dispositivo de A em outra barraca fica.
- `Trocar_dono_apaga_dispositivos_do_dono_antigo_na_barraca`.

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter "UsuarioAdminServiceTests|BarracaAdminServiceTests"`
Expected: FAIL.

- [ ] **Step 3: Implementar** os serviços, os repositórios e os controllers. A validação de campos da barraca reaproveita a de `BarracaRequest` (Pix incluso). Excluir barraca segue a regra atual do `BarracaService`.

- [ ] **Step 4: Testes e verificação manual com dois donos**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: PASS.

Com o token do admin: criar o dono `ana` e a barraca X dela, o dono `beto` e a barraca Y dele, e o ajudante `caio` na X. Depois, logado como `beto`: `GET /api/barracas/{X}` → 404; como `caio`: `GET /api/barracas` → só X com `meuPapel: "ajudante"`; `POST /api/barracas/{X}/itens` → 403; `GET /api/admin/usuarios` → 403.

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "API do admin para usuários e barracas"
```

---

### Task 8: Página do admin

**Files:**
- Create: `backend/GpMarket.Api/wwwroot/admin/index.html`, `admin.css`, `admin.js`
- Modify: `backend/GpMarket.Api/Program.cs` (servir `/admin` → `wwwroot/admin/index.html`)

**Interfaces:**
- Consumes: `/api/auth/login`, `/api/auth/logout`, `/api/admin/*` (Tasks 4 e 7)

- [ ] **Step 1: Implementar**

Uma página só, sem framework, no estilo de `wwwroot/cliente` (fontes de `../cliente/fontes`). Sem JS/CSS inline (a CSP bloqueia). Token em `sessionStorage`; qualquer 401 volta para o login; login de quem não é `admin` é recusado com "Esta página é só para o administrador." Telas: login; abas Usuários e Barracas com as listas e os botões do esboço do spec; formulário de usuário (com filtro por papel na lista); "redefinir senha" e "novo usuário" mostram a regra da senha junto do campo; formulário de barraca com dono num `<select>` de donos ativos e ajudantes em checkboxes de ajudantes ativos. Erros da API (`detail` do ProblemDetails) aparecem acima do formulário. Textos de tela via `textContent`, nunca `innerHTML` (a CSP usa `require-trusted-types-for 'script'`).

- [ ] **Step 2: Verificar no navegador**

Run: `cd backend/GpMarket.Api && dotnet run` e abrir `http://localhost:5080/admin`.
Expected: entrar como admin; criar um dono, um ajudante e uma barraca vinculando os dois; desativar um dono que tem barraca mostra o erro 409; o console do navegador sem erros de CSP; entrar como dono na página mostra a recusa.

- [ ] **Step 3: Commit**

```bash
git add backend/GpMarket.Api/wwwroot/admin backend/GpMarket.Api/Program.cs
git commit -m "Página web do administrador"
```

---

### Task 9: App — sessão, login, sair e trocar senha

**Files:**
- Create: `mobile/src/api/auth.ts`, `mobile/src/lib/sessao.ts`, `mobile/src/features/sessao/SessaoContext.tsx`, `mobile/src/app/login.tsx`, `mobile/src/app/senha.tsx`
- Modify: `mobile/src/api/http.ts`, `mobile/src/app/_layout.tsx`, `mobile/src/lib/notificacoes.ts`, `mobile/package.json` (via `npx expo install expo-secure-store`)

**Interfaces:**
- Consumes: `/api/auth/*` (Task 4)
- Produces:
  - `type UsuarioLogado = { id: string; nome: string; usuario: string; papel: 'admin' | 'dono' | 'ajudante' }`
  - `authApi.entrar(usuario, senha): Promise<{ token: string; usuario: UsuarioLogado }>`, `.eu()`, `.sair(tokenPush?: string)`, `.trocarSenha(senhaAtual, novaSenha)`
  - `lib/sessao.ts`: `lerToken(): Promise<string | null>`, `salvarToken(t: string)`, `apagarToken()`; guarda também o `UsuarioLogado` (JSON) para abrir sem rede.
  - `http.ts`: `definirToken(t: string | null)` (cache em memória lido por `request`) e `aoNaoAutorizado(fn: () => void)`; toda 401 chama o callback.
  - `useSessao(): { usuario: UsuarioLogado | null; carregando: boolean; entrar(u, s): Promise<void>; sair(): Promise<void> }`
  - `notificacoes.ts`: `tokenPushAtual(): Promise<string | null>` (mesma lógica do `registrarCelular`, sem pedir permissão), usado no `sair`.

- [ ] **Step 1: Implementar**

- Antes de usar o SecureStore, ler a doc da versão do SDK em `https://docs.expo.dev/versions/v58.0.0/sdk/securestore/` (regra do `mobile/AGENTS.md`).
- `_layout.tsx`: `SessaoProvider` envolve o `Stack`. Ao abrir: token salvo → `definirToken` + `authApi.eu()` em segundo plano; erro de rede (status 0) mantém o usuário salvo; 401 limpa. Sem usuário → `<Redirect href="/login" />` (`Stack.Protected` se disponível no SDK 58; conferir na doc do Expo Router).
- `login.tsx`: campos `Usuário` (sem autocapitalizar, sem autocorreção) e `Senha` (`secureTextEntry`), botão "Entrar", `Aviso` com a mensagem da API. Usa `Tela`, `Campo`, `Botao`, `Toldo` como as outras telas.
- `senha.tsx`: senha atual, nova, repetir nova; mostra `Regra` embaixo do campo; validação local (as mesmas regras de `Senhas.Problema`, em `lib/senha.ts` com `problemaSenha(senha, login): string | null`, e as duas iguais) antes de chamar a API; a API continua sendo quem decide; sucesso → `router.back()`.
- `sair()`: `authApi.sair(await tokenPushAtual())` (ignora erro de rede), `apagarToken`, `definirToken(null)`, vai para `/login`.

- [ ] **Step 2: Tipos e lint**

Run: `cd mobile && npx tsc --noEmit && npx expo lint`
Expected: sem erros.

- [ ] **Step 3: Verificar no Expo Go**

Run: `cd mobile && npx expo start` (celular pelo IP do Windows, conforme a configuração de WSL do projeto).
Expected: abre no login; senha errada mostra "Usuário ou senha inválidos."; entra; fechar e abrir o app continua logado; com o backend desligado, o app abre logado e mostra o erro de conexão nas telas (não volta ao login); "Sair" volta ao login.

- [ ] **Step 4: Commit**

```bash
git add mobile
git commit -m "Login, sair e trocar senha no app"
```

---

### Task 10: App — barracas do usuário e limites do ajudante

**Files:**
- Modify: `mobile/src/api/barracas.ts`, `mobile/src/app/index.tsx`, `mobile/src/app/barraca/[id]/_layout.tsx`, `mobile/src/app/barraca/[id]/tabela.tsx`, `mobile/src/app/barraca/editar.tsx`

**Interfaces:**
- Consumes: `useSessao()` (Task 9), `meuPapel` (Task 5)
- Produces: `Barraca.meuPapel: 'dono' | 'ajudante'`; `barracasApi` sem `criar` e `excluir`.

- [ ] **Step 1: Implementar**

- `index.tsx`: sem o rodapé "Cadastrar barraca"; texto vazio `"Você ainda não está em nenhuma barraca. Fale com o administrador."`; com exatamente 1 barraca no primeiro carregamento → `router.replace` para ela; no topo, `IconeAcao` "Trocar senha" (`/senha`) e "Sair" (`useSessao().sair`).
- `[id]/_layout.tsx`: o lápis "Editar barraca" só aparece com `meuPapel === 'dono'`.
- `tabela.tsx`: com `meuPapel === 'ajudante'`, sem "Adicionar item", sem a dica "Toque num item...", e as linhas não abrem as folhas de edição.
- `editar.tsx`: só edita (sem o ramo de criar e sem o botão "Excluir barraca"); acessar sem `id` volta.

- [ ] **Step 2: Tipos e lint**

Run: `cd mobile && npx tsc --noEmit && npx expo lint`
Expected: sem erros.

- [ ] **Step 3: Verificar no Expo Go** com os usuários criados na Task 8

Expected: `ana` (dono de 1 barraca) cai direto na barraca, vê o lápis e edita a tabela; `caio` (ajudante) vê Na rua, Histórico e Tabela sem nada editável e sem o lápis; um dono com 2 barracas vê a lista; `beto` não vê a barraca de `ana`.

- [ ] **Step 4: Commit**

```bash
git add mobile
git commit -m "App mostra só as barracas do usuário e limita o ajudante"
```

---

### Task 11: README

**Files:**
- Modify: `README.md`

- [ ] **Step 1: Atualizar** — seção de login (endpoints `/api/auth`), `dotnet run -- criar-admin <usuario>`, página `/admin` e endpoints `/api/admin`, tabela de permissões dono × ajudante, remoção de `POST/DELETE /api/barracas` do app, e o fim da trava de rede local (só o Swagger continua bloqueado de fora).

- [ ] **Step 2: Rodar tudo uma última vez**

Run: `dotnet test backend/GpMarket.Api.Tests && cd mobile && npx tsc --noEmit && npx expo lint`
Expected: tudo verde.

- [ ] **Step 3: Commit**

```bash
git add README.md
git commit -m "Documenta login, admin e permissões"
```
