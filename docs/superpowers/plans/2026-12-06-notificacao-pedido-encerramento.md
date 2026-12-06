# Notificação push do pedido de encerramento — Plano de implementação

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Quando o cliente pede para encerrar pela página do QR, os celulares da barraca recebem uma notificação push, mesmo com o app fechado.

**Architecture:** O app registra o token Expo do celular numa rota do dono (tabela `barraca_dispositivos`). No primeiro pedido de encerramento, `AluguelService` põe um aviso numa fila em memória; um `BackgroundService` lê a fila, busca os tokens da barraca, chama a API de push da Expo e apaga tokens `DeviceNotRegistered`. A resposta ao cliente nunca espera pelo envio.

**Tech Stack:** ASP.NET Core (net10.0), EF Core + Npgsql, Flyway, xUnit (projeto de testes novo); Expo SDK 58, expo-router, expo-notifications.

**Spec:** `docs/superpowers/specs/2026-12-06-notificacao-pedido-encerramento-design.md`

## Global Constraints

- Backend em camadas Controller → Service → Repository; o banco só muda por migration Flyway (`database/migrations`), nunca `dotnet ef migrations`.
- Tabela `barraca_dispositivos`: `id` uuid PK, `barraca_id` uuid FK → `barracas` `ON DELETE CASCADE`, `token_push` varchar(255) único, `plataforma` varchar(10) `android|ios`, `criado_em`/`atualizado_em` timestamptz.
- Push via `POST https://exp.host/--/api/v2/push/send`, no máximo 100 mensagens por requisição.
- Título: `Cliente pediu para encerrar`. Corpo com nome: `{Nome} quer encerrar o aluguel. Vá cobrar.`; sem nome: `Um cliente quer encerrar o aluguel. Vá cobrar.`. `data`: `{ "aluguelId": "<guid>" }`. `channelId`: `pedidos`, `priority`: `high`, `sound`: `default`.
- Push só quando `EncerramentoSolicitadoEm` passa de null para preenchido.
- Falha no envio nunca muda a resposta do pedido de encerramento (só log).
- App: no Expo Go (`Constants.executionEnvironment === ExecutionEnvironment.StoreClient`) não registra token; qualquer falha de registro é silenciosa.
- Android 13+: criar o canal `pedidos` (importância `MAX`) **antes** de pedir permissão/token.
- Pacotes Expo só com `npx expo install`. Antes de fechar tarefa do app: `npx tsc --noEmit` e `npx expo lint` em `mobile/`.
- Textos e nomes em português, como o resto do projeto.

## Review Focus

1. Mesmo celular registrado em duas barracas: deve valer só para a última (teste na Task 1).
2. Cliente aperta "encerrar" duas vezes, ou desfaz e pede de novo: um push por pedido novo, nunca no repetido (teste na Task 3).
3. Expo fora do ar / timeout / HTTP 500: pedido do cliente segue `204` e o worker não morre (teste na Task 2).
4. Barraca sem nenhum celular registrado: nenhuma chamada HTTP (teste na Task 2).
5. Token vindo do app com formato estranho ou plataforma desconhecida: `400`, nada gravado (teste na Task 1).

---

### Task 1: Tabela, registro do celular e projeto de testes

**Files:**
- Create: `database/migrations/V6__cria_tabela_barraca_dispositivos.sql`
- Create: `backend/GpMarket.Api/Models/BarracaDispositivo.cs`
- Modify: `backend/GpMarket.Api/Data/AppDbContext.cs` (DbSet + mapeamento, igual ao padrão de `BarracaItem`)
- Modify: `backend/GpMarket.Api/Data/EnumTextoConverter.cs` (`EnumTextos.Plataforma`)
- Create: `backend/GpMarket.Api/Repositories/IDispositivoRepository.cs`, `DispositivoRepository.cs`
- Create: `backend/GpMarket.Api/Services/IDispositivoService.cs`, `DispositivoService.cs`
- Create: `backend/GpMarket.Api/Dtos/DispositivoDtos.cs`
- Create: `backend/GpMarket.Api/Controllers/DispositivosController.cs`
- Modify: `backend/GpMarket.Api/Program.cs` (DI)
- Create: `backend/GpMarket.Api.Tests/GpMarket.Api.Tests.csproj` (xUnit, referência ao projeto da API), `backend/GpMarket.Api.Tests/DispositivoServiceTests.cs`, `backend/GpMarket.Api.Tests/Fakes/FakeDispositivoRepository.cs`

**Interfaces:**
- Produces:
  - `enum PlataformaDispositivo { Android, Ios }` (texto no banco `android`/`ios`)
  - `class BarracaDispositivo { Guid Id; Guid BarracaId; Barraca? Barraca; string TokenPush; PlataformaDispositivo Plataforma; DateTime CriadoEm; DateTime AtualizadoEm }`
  - `IDispositivoRepository`: `Task<bool> BarracaExisteAsync(Guid barracaId)`, `Task<BarracaDispositivo?> ObterPorTokenAsync(string token)`, `Task<List<string>> ListarTokensAsync(Guid barracaId)`, `Task AdicionarAsync(BarracaDispositivo d)`, `Task AtualizarAsync(BarracaDispositivo d)`, `Task RemoverPorTokensAsync(IEnumerable<string> tokens)`
  - `record RegistrarDispositivoRequest(string TokenPush, string Plataforma)`
  - `IDispositivoService.RegistrarAsync(Guid barracaId, RegistrarDispositivoRequest r) : Task<Resultado<bool>>`
  - Rota `PUT /api/barracas/{barracaId:guid}/dispositivos` → `204` / `400` / `404` (sucesso sem corpo como o `SemConteudo` de `AlugueisPublicoController`; falhas como `ResultadoExtensions.Responder`)

- [ ] **Step 1: Migration V6.** Colunas conforme Global Constraints; `CHECK (plataforma IN ('android','ios'))`; `UNIQUE (token_push)`; índice em `barraca_id`; comentário no topo explicando a tabela, no estilo de V4/V5. Aplicar: `docker compose run --rm flyway migrate` → esperado `Successfully applied 1 migration ... v6`.

- [ ] **Step 2: Criar o projeto de testes** (`dotnet new xunit -o backend/GpMarket.Api.Tests` + `dotnet add reference ../GpMarket.Api/GpMarket.Api.csproj`). Se o build reclamar de `Program` duplicado ou similar, resolver sem mudar o comportamento da API.

- [ ] **Step 3: Testes que falham** em `DispositivoServiceTests` (usando `FakeDispositivoRepository` em memória):
  - `Registrar_token_novo_grava_com_barraca_e_plataforma` → `Sucesso`; repo tem 1 item com `BarracaId`, `Plataforma == Android`.
  - `Registrar_token_existente_em_outra_barraca_muda_a_barraca` → depois, `ListarTokensAsync(barracaAntiga)` vazio e `ListarTokensAsync(barracaNova)` contém o token.
  - `Registrar_mesmo_token_duas_vezes_nao_duplica` → 1 item.
  - `Registrar_em_barraca_inexistente_retorna_NaoEncontrado`.
  - `Registrar_com_plataforma_desconhecida_retorna_Invalido` (`"windows"`), nada gravado.
  - `Registrar_com_token_fora_do_formato_retorna_Invalido` (`""`, `"abc"`, string de 300 chars), nada gravado.

  Run: `dotnet test backend/GpMarket.Api.Tests` → FAIL (tipos não existem).

- [ ] **Step 4: Implementar** modelo, mapeamento, repositório, serviço, DTO e controller. Token válido: começa com `ExponentPushToken[` ou `ExpoPushToken[`, termina com `]`, até 255 chars. Plataforma aceita `android`/`ios` (case-insensitive).

- [ ] **Step 5:** `dotnet test backend/GpMarket.Api.Tests` → PASS. Com a API rodando: `curl -i -X PUT localhost:5080/api/barracas/<id-real>/dispositivos -H 'Content-Type: application/json' -d '{"tokenPush":"ExponentPushToken[teste]","plataforma":"android"}'` → `204`; `psql` mostra a linha em `barraca_dispositivos`.

- [ ] **Step 6: Commit** (`git add` só os arquivos desta task) — "Registra o celular da barraca para receber notificações".

### Task 2: Envio pela Expo (fila + worker)

**Files:**
- Create: `backend/GpMarket.Api/Notificacoes/AvisoPedidoEncerramento.cs`
- Create: `backend/GpMarket.Api/Notificacoes/FilaNotificacoes.cs` (`IFilaNotificacoes` + implementação com `Channel<AvisoPedidoEncerramento>` sem limite)
- Create: `backend/GpMarket.Api/Notificacoes/ExpoPushClient.cs`
- Create: `backend/GpMarket.Api/Notificacoes/NotificadorPedidoEncerramento.cs`
- Create: `backend/GpMarket.Api/Notificacoes/NotificacoesWorker.cs`
- Modify: `backend/GpMarket.Api/Program.cs`
- Test: `backend/GpMarket.Api.Tests/NotificadorPedidoEncerramentoTests.cs`, `backend/GpMarket.Api.Tests/Fakes/FakeHttpHandler.cs`

**Interfaces:**
- Consumes: `IDispositivoRepository.ListarTokensAsync`, `RemoverPorTokensAsync` (Task 1).
- Produces:
  - `record AvisoPedidoEncerramento(Guid BarracaId, Guid AluguelId, string? ClienteNome)`
  - `IFilaNotificacoes`: `void Enfileirar(AvisoPedidoEncerramento aviso)` (singleton; nunca lança) e `ChannelReader<AvisoPedidoEncerramento> Leitor`
  - `ExpoPushClient` (typed `HttpClient`, timeout 10s): `Task<IReadOnlyList<string>> EnviarAsync(IReadOnlyList<ExpoMensagem> mensagens, CancellationToken ct)` → devolve os tokens com ticket `status:"error"` e `details.error == "DeviceNotRegistered"`; lotes de 100; HTTP não-2xx lança `HttpRequestException`.
  - `NotificadorPedidoEncerramento` (scoped): `Task NotificarAsync(AvisoPedidoEncerramento aviso, CancellationToken ct)` → monta título/corpo/data dos Global Constraints, envia, remove tokens inválidos. Sem tokens: não chama HTTP.
  - `NotificacoesWorker : BackgroundService`: lê `Leitor`, cria um escopo por aviso, chama o notificador dentro de `try/catch` que só loga.

- [ ] **Step 1: Testes que falham** (`FakeHttpHandler` grava as requisições e devolve uma resposta configurável):
  - `Notificar_envia_titulo_corpo_e_data_para_todos_os_tokens` → 2 tokens na barraca; corpo JSON enviado tem 2 mensagens, `title == "Cliente pediu para encerrar"`, `body == "João quer encerrar o aluguel. Vá cobrar."`, `data.aluguelId`, `channelId == "pedidos"`, `priority == "high"`.
  - `Notificar_sem_nome_usa_texto_generico` → `body == "Um cliente quer encerrar o aluguel. Vá cobrar."`.
  - `Notificar_barraca_sem_tokens_nao_chama_a_Expo` → 0 requisições.
  - `Notificar_remove_token_DeviceNotRegistered` → resposta `{"data":[{"status":"ok","id":"x"},{"status":"error","message":"m","details":{"error":"DeviceNotRegistered"}}]}`; repo fica só com o 1º token.
  - `Notificar_com_Expo_fora_do_ar_lanca_e_nao_remove_tokens` → HTTP 500; `HttpRequestException`; tokens intactos.
  - `Notificar_mais_de_100_tokens_envia_em_lotes` → 150 tokens → 2 requisições (100 + 50).

  Run: `dotnet test backend/GpMarket.Api.Tests` → FAIL.

- [ ] **Step 2: Implementar** os arquivos acima e registrar em `Program.cs`: `AddSingleton<IFilaNotificacoes, FilaNotificacoes>()`, `AddHttpClient<ExpoPushClient>()`, `AddScoped<NotificadorPedidoEncerramento>()`, `AddHostedService<NotificacoesWorker>()`. Serialização em camelCase.

- [ ] **Step 3:** `dotnet test backend/GpMarket.Api.Tests` → PASS; `dotnet build backend/GpMarket.Api` sem warnings novos.

- [ ] **Step 4: Commit** — "Envia notificação push pela Expo".

### Task 3: Disparar no pedido de encerramento

**Files:**
- Modify: `backend/GpMarket.Api/Services/AluguelService.cs:222-237` (construtor recebe `IFilaNotificacoes`)
- Test: `backend/GpMarket.Api.Tests/AluguelServicePedidoEncerramentoTests.cs`, `backend/GpMarket.Api.Tests/Fakes/FakeAluguelRepository.cs` (só os métodos usados aqui; os demais `throw new NotImplementedException()`), `Fakes/FakeFilaNotificacoes.cs`

**Interfaces:**
- Consumes: `IFilaNotificacoes.Enfileirar`, `AvisoPedidoEncerramento` (Task 2).

- [ ] **Step 1: Testes que falham:**
  - `Primeiro_pedido_enfileira_aviso_com_barraca_aluguel_e_nome` → 1 aviso com os ids e `ClienteNome` do aluguel.
  - `Pedido_repetido_nao_enfileira_de_novo` → pedir 2× → 1 aviso.
  - `Pedir_desfazer_e_pedir_de_novo_enfileira_duas_vezes` → 2 avisos.
  - `Codigo_de_aluguel_finalizado_nao_enfileira` → resultado com falha; 0 avisos.

  Run: `dotnet test backend/GpMarket.Api.Tests` → FAIL.

- [ ] **Step 2: Implementar:** dentro do `if (aluguel.EncerramentoSolicitadoEm is null)`, depois do `AtualizarAsync`, chamar `fila.Enfileirar(new(aluguel.BarracaId, aluguel.Id, aluguel.ClienteNome))`. Ajustar o registro de `AluguelService` se preciso.

- [ ] **Step 3:** `dotnet test backend/GpMarket.Api.Tests` → PASS. Com a API rodando e um token falso registrado (Task 1), `PUT /api/publico/alugueis/{codigo}/pedido-encerramento` → `204`, e o log mostra a tentativa de envio (a Expo deve recusar o token falso, e o pedido continua salvo).

- [ ] **Step 4: Commit** — "Avisa os celulares da barraca quando o cliente pede para encerrar".

### Task 4: App — registrar o celular e abrir o aluguel pela notificação

**Files:**
- Modify: `mobile/package.json` (via `npx expo install expo-notifications`)
- Modify: `mobile/app.json` (plugin `expo-notifications`; `android.googleServicesFile: "./google-services.json"` fica para a Task 5)
- Create: `mobile/src/api/dispositivos.ts`
- Create: `mobile/src/lib/notificacoes.ts`
- Modify: `mobile/src/app/_layout.tsx` (handler + toque na notificação)
- Modify: `mobile/src/app/barraca/[id]/_layout.tsx` (registrar ao carregar a barraca)

**Interfaces:**
- Consumes: `PUT /api/barracas/{id}/dispositivos` com `{ tokenPush, plataforma }` (Task 1).
- Produces:
  - `dispositivosApi.registrar(barracaId: string, tokenPush: string, plataforma: 'android' | 'ios'): Promise<void>`
  - `registrarCelular(barracaId: string): Promise<void>` em `lib/notificacoes.ts` — no Expo Go, na web ou sem permissão: retorna sem fazer nada; nunca lança.
  - `configurarNotificacoes(): void` — `setNotificationHandler` com `shouldShowBanner: true, shouldShowList: true, shouldPlaySound: true, shouldSetBadge: false`.
  - `useAbrirAluguelPelaNotificacao(): void` — trata app frio (`getLastNotificationResponseAsync`) e app aberto (`addNotificationResponseReceivedListener`); toque padrão (`DEFAULT_ACTION_IDENTIFIER`) com `data.aluguelId` → `router.push('/aluguel/' + id)`, depois `clearLastNotificationResponseAsync()`.

- [ ] **Step 1:** `cd mobile && npx expo install expo-notifications`; adicionar `"expo-notifications"` em `plugins` do `app.json`.

- [ ] **Step 2: Implementar `registrarCelular`** nesta ordem: sair se `Platform.OS === 'web'` ou Expo Go → `setNotificationChannelAsync('pedidos', { name: 'Pedidos de encerramento', importance: AndroidImportance.MAX, vibrationPattern: [0, 250, 250, 250] })` no Android → `getPermissionsAsync`, e `requestPermissionsAsync` se não concedida → sair se não concedida → `getExpoPushTokenAsync({ projectId })`, com `projectId = Constants.expoConfig?.extra?.eas?.projectId ?? Constants.easConfig?.projectId`; sem `projectId`, sair → `dispositivosApi.registrar`. Tudo em `try/catch` silencioso (`console.warn` em `__DEV__`).

- [ ] **Step 3:** Chamar `configurarNotificacoes()` no topo de `_layout.tsx` (fora do componente) e `useAbrirAluguelPelaNotificacao()` dentro dele. Chamar `registrarCelular(barraca.id)` no `barraca/[id]/_layout.tsx` uma vez quando a barraca carrega (`useEffect` em `barraca?.id`).

- [ ] **Step 4:** `npx tsc --noEmit` e `npx expo lint` em `mobile/` → sem erros. No Expo Go (Android): abrir uma barraca não mostra erro nem pede permissão; o resto do app funciona igual.

- [ ] **Step 5: Commit** — "Registra o celular e abre o aluguel ao tocar na notificação".

### Task 5: Configuração da EAS/Firebase e teste no APK (com o usuário)

Esta task precisa de contas e ações do usuário; quem executa guia o usuário passo a passo, sem inventar credenciais.

**Files:**
- Create: `mobile/eas.json` (perfis `development` e `preview` com `android.buildType: "apk"`)
- Modify: `mobile/app.json` (`extra.eas.projectId` gerado por `eas init`; `android.googleServicesFile`)
- Create: `mobile/google-services.json` (baixado pelo usuário do Firebase; conferir com ele se entra no git — o arquivo não é segredo, mas é decisão dele)
- Modify: `README.md` (seção curta: como gerar o APK de teste e onde ficam as credenciais)

- [ ] **Step 1:** Usuário cria conta Expo; `npx eas-cli@latest login` e `npx eas-cli@latest init` em `mobile/` → `projectId` no `app.json`.
- [ ] **Step 2:** Usuário cria o projeto no Firebase com o pacote `br.com.gpmarket.app`, baixa o `google-services.json` para `mobile/`, gera a chave de conta de serviço e envia para a EAS (Credentials → FCM V1 service account key). Consultar `https://docs.expo.dev/push-notifications/fcm-credentials/` antes de orientar.
- [ ] **Step 3:** `npx eas-cli@latest build -p android --profile preview` → instalar o APK no celular, apontando para a API (`EXPO_PUBLIC_API_URL` no perfil `preview` do `eas.json`).
- [ ] **Step 4: Verificação ponta a ponta:** abrir a barraca (aceitar permissão) → linha nova em `barraca_dispositivos` → pedir encerramento pela página do QR com o app (a) em segundo plano e (b) fechado → notificação chega com o texto certo → tocar abre o aluguel.
- [ ] **Step 5: Commit** — "Configura a EAS e o Firebase para as notificações".
