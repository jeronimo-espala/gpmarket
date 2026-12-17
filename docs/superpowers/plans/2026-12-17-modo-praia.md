# Modo da praia (lotada / tranquila) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** O dono escolhe o modo do dia da barraca; cada aluguel nasce com o modo da barraca e
o app e a página do cliente se comportam conforme esse modo.

**Architecture:** Coluna `modo` em `barracas` e `alugueis` (V13), substituindo
`localizacao_cliente`. Backend: enum `ModoPraia`, endpoint só do dono para trocar, aluguel
copia o modo na criação, endpoints públicos olham `aluguel.Modo`. App: seletor na tela da
barraca, novo aluguel e tela do aluguel ramificam pelo modo, e o código removido em
`f7cc8bc` volta do histórico (`git show f7cc8bc^:<caminho>`).

**Tech Stack:** ASP.NET Core + EF Core (PostgreSQL), xUnit com fakes; Expo/React Native,
`node --test` para `src/**/*.test.ts`.

**Spec:** `docs/superpowers/specs/2026-12-17-modo-praia-design.md`

## Global Constraints

- Textos do modo no banco e na API: `"lotada"` e `"tranquila"`. Padrão `lotada`.
- Rótulos no app: "Praia lotada" e "Praia tranquila".
- Só o dono troca o modo (`[AcessoBarraca(..., soDono: true)]` → 403 para ajudante).
- O modo do aluguel é gravado na criação e nunca muda.
- `AluguelPublicoResponse.LocalizacaoAtiva` mantém o nome (a página `wwwroot/cliente` não muda);
  passa a valer `aluguel.Modo == Tranquila`.
- Mensagens de erro em português, no estilo das existentes.
- Arquitetura Controller → Service → Repository.
- **Antes da Task 1:** a árvore tem mudanças sem commit (selo de pagamento) em
  `aluguel/[id]/index.tsx`, `FichaAluguel.tsx`, `historico.tsx`, `pagamento.ts(.test)`,
  `SeloPagamento.tsx`. Elas precisam estar commitadas pelo usuário antes; nenhum commit deste
  plano pode incluí-las por acidente (commits sempre por caminho).

## Review Focus

- Dono troca para tranquila com aluguéis lotados abertos → esses aluguéis continuam sem
  localização na página e sem bloco "Onde está" no app (teste na Task 2).
- Ajudante abre a tela da barraca → vê o modo, sem conseguir tocar para trocar; servidor
  devolve 403 se tentar (teste na Task 3 via `AcessoBarracaAttribute`, já coberto; checar UI na Task 6).
- Barraca antiga com `localizacao_cliente = true` → vira `tranquila` na migration (verificação
  SQL na Task 1).
- Pedido de encerramento num aluguel lotado (alguém com o código) → conflito, sem push para a
  barraca (teste na Task 2).
- Modo vindo da API com valor desconhecido (app velho/novo) → app trata como `lotada` (teste
  na Task 5).

---

### Task 1: Banco e modelo do modo

**Files:**
- Create: `database/migrations/V13__adiciona_modo_na_barraca_e_no_aluguel.sql`
- Modify: `backend/GpMarket.Api/Models/Barraca.cs`, `Models/Aluguel.cs`,
  `Data/AppDbContext.cs`, `Data/EnumTextoConverter.cs`

**Interfaces:**
- Produces: `enum ModoPraia { Lotada, Tranquila }` (em `Models/Barraca.cs`);
  `Barraca.Modo` e `Aluguel.Modo` (`ModoPraia`, padrão `Lotada`);
  `EnumTextos.ModoPraia : IReadOnlyDictionary<ModoPraia,string>` (`lotada`/`tranquila`).
  `Barraca.LocalizacaoCliente` é removida (quebra a compilação até as Tasks 2–4; faça as Tasks
  1–4 em sequência e rode o build ao fim da Task 4 se necessário).

- [ ] **Step 1: Escrever a migration**

```sql
-- Modo do dia: "lotada" (só o QR do Pix) ou "tranquila" (nome, celular e página do cliente).
-- Substitui a opção do admin localizacao_cliente. O aluguel guarda o modo em que nasceu.
ALTER TABLE barracas ADD COLUMN modo varchar(20) NOT NULL DEFAULT 'lotada'
    CONSTRAINT ck_barracas_modo CHECK (modo IN ('lotada', 'tranquila'));
UPDATE barracas SET modo = 'tranquila' WHERE localizacao_cliente;
ALTER TABLE barracas DROP COLUMN localizacao_cliente;

ALTER TABLE alugueis ADD COLUMN modo varchar(20) NOT NULL DEFAULT 'lotada'
    CONSTRAINT ck_alugueis_modo CHECK (modo IN ('lotada', 'tranquila'));
```

- [ ] **Step 2: Modelo e mapeamento** — `ModoPraia` + `EnumTextos.ModoPraia`; mapear
  `modo` nas duas entidades com `HasMaxLength(20)`, `EnumTextoConverter<ModoPraia>` e
  `HasDefaultValue(ModoPraia.Lotada)`; remover o mapeamento de `localizacao_cliente`.

- [ ] **Step 3: Verificar a migration** no banco local (docker-compose de dev): aplicar e rodar
  `SELECT modo, count(*) FROM barracas GROUP BY modo;` — barracas que tinham a localização
  ligada aparecem como `tranquila`.

- [ ] **Step 4: Commit** (junto com a Task 2, quando o build voltar a passar).

### Task 2: Aluguel nasce com o modo e a página obedece

**Files:**
- Modify: `Repositories/IAluguelRepository.cs`, `Repositories/AluguelRepository.cs`,
  `Services/AluguelService.cs`, `Dtos/AluguelDtos.cs`
- Modify: `Tests/Fakes/FakeAluguelRepository.cs`, `Tests/AluguelServiceLocalizacaoTests.cs`,
  `Tests/AluguelServicePedidoEncerramentoTests.cs`
- Create: `Tests/AluguelServiceModoTests.cs`

**Interfaces:**
- Consumes: `ModoPraia`, `Aluguel.Modo`, `Barraca.Modo` (Task 1).
- Produces: `IAluguelRepository.ObterModoDaBarracaAsync(Guid barracaId) : Task<ModoPraia?>`
  (null = barraca não existe), usado em `CriarAsync` no lugar de `BarracaExisteAsync`.
  `AluguelResponse` ganha `string Modo` (logo após `NumeroDoDia`).
  `FakeAluguelRepository.ModoBarraca` (`ModoPraia`, padrão `Lotada`).

- [ ] **Step 1: Testes que falham** em `AluguelServiceModoTests`:
  - `Criar_copia_o_modo_da_barraca` (Theory lotada/tranquila): `repo.ModoBarraca = m` →
    `r.Valor!.Modo == EnumTextos.ModoPraia[m]` e `repo.Alugueis.Single().Modo == m`.
  - `Trocar_o_modo_da_barraca_nao_muda_aluguel_aberto`: aluguel criado com `Tranquila`, depois
    `aluguel.Barraca!.Modo = Lotada` → `ObterPublicoAsync(codigo).Valor!.LocalizacaoAtiva == true`.
  - `Criar_em_barraca_inexistente_da_nao_encontrado`: fake devolve null → `TipoFalha.NaoEncontrado`.
  Ajustar `AluguelServiceLocalizacaoTests.NovoAluguel(bool)` para pôr `Modo` no **aluguel**
  (`localizacao ? Tranquila : Lotada`); a mensagem de conflito passa a
  `"Este aluguel não usa a localização do cliente."`.
  Em `AluguelServicePedidoEncerramentoTests`: `PedirEncerramento_em_aluguel_lotado_da_conflito`
  → `TipoFalha.Conflito`, mensagem `"Este aluguel não usa a página do cliente."`,
  `EncerramentoSolicitadoEm` segue null e `fila` vazia. Os testes existentes de pedido passam a
  criar o aluguel com `Modo = Tranquila`.

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter "Modo|Localizacao|PedidoEncerramento"`.

- [ ] **Step 3: Implementar** — `CriarAsync` busca o modo, devolve NaoEncontrado se null e
  grava `Modo` no aluguel; `ObterPublicoAsync` usa `aluguel.Modo == Tranquila` para
  `LocalizacaoAtiva`; `RegistrarLocalizacaoAsync` e `PedirEncerramentoAsync` barram aluguel
  lotado com as mensagens acima (`DesfazerPedidoEncerramentoAsync` não muda); `ToResponse`
  preenche `Modo`.

- [ ] **Step 4: Rodar de novo** — mesmo filtro: PASS.

### Task 3: Dono troca o modo da barraca

**Files:**
- Modify: `Controllers/BarracasController.cs`, `Services/IBarracaService.cs`,
  `Services/BarracaService.cs`, `Dtos/BarracaDtos.cs`
- Create: `Tests/BarracaServiceModoTests.cs`

**Interfaces:**
- Produces: `PUT api/barracas/{id}/modo` com `TrocarModoRequest([Required] string Modo)`,
  `[AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]`, devolve `BarracaResponse`.
  `IBarracaService.TrocarModoAsync(Guid id, string modo, PapelNaBarraca papel) : Task<Resultado<BarracaResponse>>`.
  `BarracaResponse` troca `bool LocalizacaoCliente` por `string Modo` (mesma posição).

- [ ] **Step 1: Testes que falham** (com `FakeBarracaRepository`):
  - `TrocarModo_grava_e_devolve` (`"tranquila"` → `Valor!.Modo == "tranquila"`, barraca com
    `Tranquila` e `AtualizadoEm` atualizado).
  - `TrocarModo_com_texto_invalido_da_invalido` (`"cheia"` → `TipoFalha.Invalido`,
    mensagem `"Modo inválido. Use lotada ou tranquila."`, modo não muda).
  - `TrocarModo_em_barraca_inexistente_da_nao_encontrado`.
  - O acesso só do dono já é coberto por `AcessoBarracaTests` (soDono → 403 para ajudante).

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test ... --filter BarracaServiceModo`.

- [ ] **Step 3: Implementar** o serviço e a action (aceita o texto sem diferenciar maiúsculas,
  depois de `Trim`), seguindo o padrão de `Resultado` → `ActionResult` usado em
  `AlugueisController`.

- [ ] **Step 4: Rodar de novo** — PASS.

### Task 4: Admin perde a opção de localização

**Files:**
- Modify: `Dtos/AdminDtos.cs`, `Services/Admin/BarracaAdminService.cs`,
  `wwwroot/admin/admin.js`, `Tests/BarracaAdminServiceTests.cs`

**Interfaces:**
- Produces: `BarracaAdminRequest` sem `LocalizacaoCliente`; `BarracaAdminResponse` sem o campo.

- [ ] **Step 1:** Remover os testes de localização de `BarracaAdminServiceTests`
  (`ReqLocalizacao` e os que usam) e o campo dos DTOs/serviço; em `admin.js` remover a coluna
  da lista (linha ~250), o checkbox e o `localizacaoCliente` do corpo enviado (~287–326).
- [ ] **Step 2: Build e testes completos** — `dotnet build backend && dotnet test backend/GpMarket.Api.Tests`: tudo PASS, sem referência a `LocalizacaoCliente` (`grep -rn LocalizacaoCliente backend --include=*.cs` vazio fora de `bin/obj`).
- [ ] **Step 3: Commit** das Tasks 1–4 por caminho:
  `git commit -m "Barraca e aluguel ganham o modo lotada ou tranquila" -- database/migrations/V13__adiciona_modo_na_barraca_e_no_aluguel.sql backend/`

### Task 5: Regras do modo no app (lib testável)

**Files:**
- Create: `mobile/src/lib/modoPraia.ts`, `mobile/src/lib/modoPraia.test.ts`
- Modify: `mobile/src/api/barracas.ts`, `mobile/src/api/alugueis.ts`

**Interfaces:**
- Produces:
  - `type ModoPraia = 'lotada' | 'tranquila'`
  - `modoDe(valor: string | null | undefined): ModoPraia` — `'tranquila'` só para esse texto; o resto vira `'lotada'`.
  - `ROTULO_MODO: Record<ModoPraia, string>` = `{ lotada: 'Praia lotada', tranquila: 'Praia tranquila' }`
  - `destinoDepoisDeCriar(modo: ModoPraia, pagarAgora: boolean, forma: FormaPagamento): 'pix' | 'qr' | 'voltar'`
    (`FormaPagamento` de `api/alugueis.ts`).
  - `mensagemPixWhatsApp(p: { barracaNome: string; valor: number; chave: string; codigo: string; link?: string | null }): string`
  - `Barraca.modo: string` (sai `localizacaoCliente`), `Aluguel.modo: string`,
    `barracasApi.trocarModo(id: string, modo: ModoPraia) => request<Barraca>(PUT /api/barracas/{id}/modo, { modo })`.

- [ ] **Step 1: Testes que falham** em `modoPraia.test.ts`:
  - `modoDe('tranquila') === 'tranquila'`; `modoDe('lotada')`, `modoDe('cheia')`, `modoDe(null)` → `'lotada'`.
  - `destinoDepoisDeCriar`: lotada+agora+pix → `'pix'`; lotada+agora+dinheiro → `'voltar'`;
    lotada+fim → `'voltar'`; tranquila+agora+pix → `'qr'`; tranquila+agora+cartao → `'qr'`;
    tranquila+fim → `'qr'`.
  - `mensagemPixWhatsApp` sem link: igual ao texto atual da tela do Pix
    (`Olá! Seu aluguel na X ficou em R$ …` / linha vazia / `Pix: …` / linha vazia /
    `Ou use o Pix copia e cola:` / código). Com link: o mesmo, mais linha vazia e
    `Acompanhe seu aluguel: <link>` no fim.
- [ ] **Step 2:** `cd mobile && npm test` — falha.
- [ ] **Step 3: Implementar** `modoPraia.ts` (valor formatado com `reais` de `lib/formato`) e os tipos/API.
- [ ] **Step 4:** `npm test` e `npx tsc --noEmit` — o tsc vai apontar os usos de `localizacaoCliente`; eles saem nas Tasks 6–7.

### Task 6: Seletor do modo e novo aluguel

**Files:**
- Modify: `mobile/src/app/barraca/[id]/index.tsx`, `mobile/src/app/aluguel/novo.tsx`,
  `mobile/src/app/aluguel/[id]/pix.tsx`

**Interfaces:**
- Consumes: Task 5 (`modoDe`, `ROTULO_MODO`, `destinoDepoisDeCriar`, `mensagemPixWhatsApp`, `trocarModo`).

- [ ] **Step 1: Tela da barraca** — carrega a barraca (`barracasApi.obter`) e mostra os dois
  rótulos lado a lado (usar `components/Escolha.tsx` se servir). Dono: tocar troca na hora
  (otimista, desfaz e mostra erro se a API falhar). Ajudante: só o modo atual, sem toque.
- [ ] **Step 2: Novo aluguel** — carrega o modo da barraca (`barracasApi.obter(barracaId)`).
  No tranquilo, voltam os campos Nome (`maxLength 120`) e Celular (`maxLength 20`, mesma
  validação de DDD de `lib/celular.ts`, bloqueia salvar se incompleto) sempre visíveis, sem o
  link "+ Anotar" (base: `git show 4ac1211^:mobile/src/app/aluguel/novo.tsx`). Depois de criar,
  usar `destinoDepoisDeCriar(modoDe(novo.modo), agora, forma)`: `'pix'` → `/aluguel/[id]/pix`
  com `receber: '1'`; `'qr'` → `/aluguel/[id]/qr` com `receber: '1'` se for Pix pagar agora;
  `'voltar'` → `router.back()`.
- [ ] **Step 3: Tela do Pix** — trocar o texto inline por `mensagemPixWhatsApp`, passando
  `link: aluguel.linkCliente` só quando `modoDe(aluguel.modo) === 'tranquila'`.
- [ ] **Step 4:** `npx tsc --noEmit` sem erros nesses arquivos; `npm test` PASS.

### Task 7: Tela do aluguel tranquilo volta (QR, localização, mapa)

**Files:**
- Restore (de `f7cc8bc^`): `mobile/src/app/aluguel/[id]/qr.tsx`,
  `features/aluguel/MapaAteCliente.tsx`, `MapaAteCliente.web.tsx`,
  `acompanharPosicao.ts`, `acompanharPosicao.test.ts`, `textosQr.ts`, `textosQr.test.ts`,
  `usePosicaoERumo.ts`
- Modify: `mobile/src/app/_layout.tsx` (rota `aluguel/[id]/qr` de volta),
  `mobile/src/app/aluguel/[id]/index.tsx`, `features/aluguel/FichaAluguel.tsx`, e quem
  renderiza a ficha (`barraca/[id]/index.tsx`, `historico.tsx`, `aluguel/a-receber.tsx`)

**Interfaces:**
- Consumes: `modoDe(aluguel.modo)` (Task 5). A ficha decide a linha da localização pelo modo do
  próprio aluguel, sem prop nova (`localizacao` antiga não volta).

- [ ] **Step 1:** `git checkout f7cc8bc^ -- <arquivos restaurados>`; recolocar a rota no
  `_layout.tsx` como estava (`git show f7cc8bc -- mobile/src/app/_layout.tsx`). No `qr.tsx`, trocar
  qualquer uso de `localizacaoCliente` da barraca por `modoDe(aluguel.modo) === 'tranquila'`.
- [ ] **Step 2: Tela do aluguel** — com aluguel tranquilo, voltam o ícone "Mostrar o QR de novo"
  (só ativo) e o bloco "Onde está" (mapa até o cliente quando ativo, ponto quando encerrado),
  partindo do trecho removido em `f7cc8bc`, mas decidido por `aluguel.modo` em vez de buscar a
  barraca. Manter as mudanças do selo de pagamento que já estão no arquivo.
- [ ] **Step 3: Ficha** — a linha "Localização recebida / Cliente ainda não enviou a
  localização" volta só para aluguel tranquilo.
- [ ] **Step 4:** `npm test` (inclui os testes restaurados) e `npx tsc --noEmit`: PASS, sem
  referência a `localizacaoCliente` (`grep -rn localizacaoCliente mobile/src` vazio).
- [ ] **Step 5: Commit** das Tasks 5–7 por caminho:
  `git commit -m "App ganha o modo praia lotada ou tranquila" -- mobile/src`
  (as mudanças do selo já estarão commitadas — ver Global Constraints).

### Task 8: Conferência no aparelho

- [ ] Subir backend local e o app no Expo Go (ver memória de teste via WSL). Roteiro: dono
  troca para tranquila → novo aluguel com nome e Pix → QR da página → abrir o link no celular,
  enviar localização e pedir encerramento → app mostra mapa e aviso. Trocar para lotada →
  aluguel tranquilo aberto continua com mapa; novo aluguel vai direto ao QR do Pix. Entrar como
  ajudante → seletor sem toque.
