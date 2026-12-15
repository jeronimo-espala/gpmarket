# Reposição de estoque do dia Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** O dono registra reposições (+/−) por item que valem só no dia (Brasília); o disponível, os avisos do aluguel e a ocupação do painel passam a usar total + reposições de hoje.

**Architecture:** Tabela nova `barraca_item_reposicoes` (uma linha por lançamento). Uma consulta compartilhada soma as reposições da barraca desde o início do dia local; serviços de item, aluguel e painel somam esse valor ao `QuantidadeTotal`. App mostra o estoque do dia na Tabela e abre uma folha "Repor" só para o dono.

**Tech Stack:** ASP.NET Core + EF Core (Npgsql), Flyway (SQL), xUnit; Expo/React Native + TypeScript, `node --test`.

**Spec:** `docs/superpowers/specs/2026-12-15-reposicao-estoque-design.md`

## Global Constraints

- Backend em camadas Controller → Service → Repository → Banco; regra de negócio só no Service.
- "Hoje" = dia local em America/Sao_Paulo, via `FusoBarraca.DiaLocal` / `FusoBarraca.InicioDoDiaUtc` (`Services/Painel/FusoBarraca.cs`).
- Só o dono repõe: `[AcessoBarraca(OrigemBarraca.Item, "id", soDono: true)]`.
- Campos da tabela exatamente como aprovados: `id uuid PK`, `barraca_item_id uuid NOT NULL FK → barraca_itens ON DELETE CASCADE`, `quantidade integer NOT NULL CHECK (quantidade <> 0)`, `criado_por_id uuid NULL FK → usuarios ON DELETE SET NULL`, `criado_em timestamptz NOT NULL`; índice `(barraca_item_id, criado_em)`.
- Textos para o usuário em português, mensagens de erro em frase completa.
- `QuantidadeTotal` nas respostas continua sendo o número do cadastro; o reforço vai em campo separado `ReposicaoHoje`.

## Review Focus

- Virada do dia: reposição feita 23:59 de Brasília não conta às 00:01 do dia seguinte; feita 00:01 conta (teste na Task 2, `Reposicao_de_ontem_nao_conta`).
- Retirada maior que o estoque do dia é recusada, mas retirada que deixa o estoque abaixo do alugado é aceita e o disponível mostra 0 (Task 2 e Task 3).
- Quantidade 0 ou vazia é recusada com mensagem, não grava linha (Task 2).
- Toque duplo no botão Repor não lança duas vezes: botão desabilitado enquanto envia (Task 5, verificação manual).
- Editar a quantidade total do cadastro depois de uma reposição mantém a reposição somada (Task 2, `Editar_total_mantem_reposicao_de_hoje`).

---

### Task 1: Banco, modelo e consulta das reposições do dia

**Files:**
- Create: `database/migrations/V11__cria_tabela_reposicoes_de_estoque.sql`
- Create: `backend/GpMarket.Api/Models/BarracaItemReposicao.cs`
- Create: `backend/GpMarket.Api/Repositories/ReposicoesConsulta.cs`
- Create: `backend/GpMarket.Api/Services/EstoqueDoDia.cs`
- Modify: `backend/GpMarket.Api/Data/AppDbContext.cs`
- Test: `backend/GpMarket.Api.Tests/EstoqueDoDiaTests.cs`

**Interfaces:**
- Produces:
  - `class BarracaItemReposicao { Guid Id; Guid BarracaItemId; BarracaItem? BarracaItem; int Quantidade; Guid? CriadoPorId; DateTime CriadoEm; }`
  - `AppDbContext.BarracaItemReposicoes` (`DbSet<BarracaItemReposicao>`), mapeado para `barraca_item_reposicoes` com colunas snake_case.
  - `static class ReposicoesConsulta { static Task<Dictionary<Guid,int>> ReposicoesDesdeAsync(this AppDbContext db, Guid barracaId, DateTime desdeUtc) }` — soma `quantidade` por `barraca_item_id` dos itens da barraca com `criado_em >= desdeUtc`, `AsNoTracking`.
  - `static class EstoqueDoDia { static DateTime InicioDeHojeUtc(DateTime agoraUtc); static int Disponivel(int total, int reposicaoHoje, int alugadas) }` — `Disponivel = Math.Max(0, total + reposicaoHoje - alugadas)`.

- [ ] **Step 1: Escrever os testes**

```csharp
public class EstoqueDoDiaTests
{
    [Fact] public void Inicio_de_hoje_e_meia_noite_de_Brasilia() =>
        Assert.Equal(new DateTime(2026, 12, 15, 3, 0, 0, DateTimeKind.Utc),
            EstoqueDoDia.InicioDeHojeUtc(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc)));

    [Fact] public void Inicio_de_hoje_antes_das_tres_utc_ainda_e_ontem() =>
        Assert.Equal(new DateTime(2026, 12, 14, 3, 0, 0, DateTimeKind.Utc),
            EstoqueDoDia.InicioDeHojeUtc(new DateTime(2026, 12, 15, 2, 59, 0, DateTimeKind.Utc)));

    [Theory]
    [InlineData(30, 10, 35, 5)] [InlineData(30, 0, 30, 0)] [InlineData(30, -5, 30, 0)] [InlineData(30, 10, 0, 40)]
    public void Disponivel_soma_reposicao_e_nunca_negativo(int total, int rep, int alugadas, int esperado) =>
        Assert.Equal(esperado, EstoqueDoDia.Disponivel(total, rep, alugadas));
}
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter EstoqueDoDiaTests`
Expected: erro de compilação (`EstoqueDoDia` não existe).

- [ ] **Step 3: Implementar** migration (com comentário de cabeçalho no estilo das anteriores: o que é, regra do dia, onde está mapeada), modelo, mapeamento no `AppDbContext` (seguir o bloco de `BarracaPreco`), `ReposicoesConsulta` e `EstoqueDoDia` (usa `FusoBarraca`).

- [ ] **Step 4: Rodar e ver passar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter EstoqueDoDiaTests` → PASS. Run: `dotnet build backend/GpMarket.Api` → sem erros.

- [ ] **Step 5: Commit** — `git commit -m "Tabela e consulta das reposições de estoque do dia"`

---

### Task 2: Registrar reposição (API do item)

**Files:**
- Modify: `backend/GpMarket.Api/Dtos/BarracaItemDtos.cs`
- Modify: `backend/GpMarket.Api/Repositories/IBarracaItemRepository.cs`, `BarracaItemRepository.cs`
- Modify: `backend/GpMarket.Api/Services/IBarracaItemService.cs`, `BarracaItemService.cs`
- Modify: `backend/GpMarket.Api/Controllers/BarracaItensController.cs`
- Create: `backend/GpMarket.Api.Tests/Fakes/FakeBarracaItemRepository.cs`
- Test: `backend/GpMarket.Api.Tests/BarracaItemReposicaoTests.cs`

**Interfaces:**
- Consumes: `BarracaItemReposicao`, `db.ReposicoesDesdeAsync`, `EstoqueDoDia.InicioDeHojeUtc` (Task 1).
- Produces:
  - `record ReposicaoRequest([Required, Range(-100000, 100000)] int? Quantidade)`
  - `BarracaItemResponse` ganha `int ReposicaoHoje` logo após `QuantidadeTotal`.
  - `IBarracaItemRepository.ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) : Task<Dictionary<Guid,int>>` e `AdicionarReposicaoAsync(BarracaItemReposicao r) : Task`.
  - `IBarracaItemService.RegistrarReposicaoAsync(Guid itemId, Guid usuarioId, ReposicaoRequest request) : Task<Resultado<BarracaItemResponse>>`
  - `POST api/itens/{id:guid}/reposicoes` → 200 com `BarracaItemResponse`; usa `User.UsuarioId()`.
  - `BarracaItemService` recebe `TimeProvider relogio` no construtor (já registrado em `Program.cs`).

Regras de `RegistrarReposicaoAsync`:
- Item inexistente → `NaoEncontrado`, "Item não encontrado."
- `Quantidade` 0 → `Invalido`, "Informe quantas unidades chegaram (ou use um número negativo para retirar)."
- `QuantidadeTotal + reposicaoHoje + Quantidade < 0` → `Conflito`, `$"Não dá para retirar {-q}: o estoque de hoje de {Nome} é {estoque}."`
- Grava com `CriadoPorId = usuarioId`, `CriadoEm = relogio agora`; resposta já com o novo `ReposicaoHoje`.
- `Listar/Obter/Criar/Atualizar` preenchem `ReposicaoHoje` com a soma de hoje (Criar = 0).

- [ ] **Step 1: Escrever os testes** (fake guarda uma `List<BarracaItemReposicao>` e filtra por `desdeUtc`; `FakeTimeProvider` existente)

```csharp
// relógio em 15/12/2026 12:00 UTC (09:00 Brasília); item Cadeira QuantidadeTotal = 30
[Fact] Repor_soma_no_dia          // +10 → r.Valor.ReposicaoHoje == 10, QuantidadeTotal == 30, linha gravada com CriadoPorId == dono
[Fact] Duas_reposicoes_acumulam   // +10, +5 → ReposicaoHoje == 15
[Fact] Reposicao_de_ontem_nao_conta // linha em 15/12 02:59 UTC (23:59 de 14/12) → Listar mostra 0; linha em 15/12 03:01 UTC → 10
[Fact] Retirar_dentro_do_estoque  // −2 → ReposicaoHoje == -2
[Fact] Retirar_alem_do_estoque_e_recusado // −31 → TipoFalha.Conflito, mensagem "Não dá para retirar 31: o estoque de hoje de Cadeira é 30.", nada gravado
[Fact] Zero_e_recusado            // 0 → TipoFalha.Invalido, nada gravado
[Fact] Item_inexistente           // → TipoFalha.NaoEncontrado
[Fact] Editar_total_mantem_reposicao_de_hoje // +10, depois AtualizarAsync(QuantidadeTotal = 20) → ReposicaoHoje == 10, QuantidadeTotal == 20
```

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter BarracaItemReposicaoTests` → erro de compilação.

- [ ] **Step 3: Implementar** DTO, repositório (`ReposicoesDesdeAsync` delega para `db.ReposicoesDesdeAsync`), serviço e action no controller.

- [ ] **Step 4: Rodar a suíte toda** — `dotnet test backend/GpMarket.Api.Tests` → PASS (inclui `AcessoBarracaTests`, que confere que a action nova tem `AcessoBarraca`).

- [ ] **Step 5: Commit** — `git commit -m "Dono registra reposição de estoque do dia"`

---

### Task 3: Disponibilidade e avisos do aluguel usam o estoque do dia

**Files:**
- Modify: `backend/GpMarket.Api/Dtos/AluguelDtos.cs` (`DisponibilidadeItemResponse`)
- Modify: `backend/GpMarket.Api/Repositories/IAluguelRepository.cs`, `AluguelRepository.cs`
- Modify: `backend/GpMarket.Api/Services/AluguelService.cs`
- Modify: `backend/GpMarket.Api.Tests/Fakes/FakeAluguelRepository.cs`
- Test: `backend/GpMarket.Api.Tests/AluguelServiceReposicaoTests.cs`

**Interfaces:**
- Consumes: `db.ReposicoesDesdeAsync`, `EstoqueDoDia` (Task 1).
- Produces:
  - `DisponibilidadeItemResponse` ganha `int ReposicaoHoje` logo após `QuantidadeTotal`; `QuantidadeDisponivel = EstoqueDoDia.Disponivel(total, rep, alugada)`.
  - `IAluguelRepository.ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) : Task<Dictionary<Guid,int>>`
  - `FakeAluguelRepository.Reposicoes` (`Dictionary<Guid,int>`, devolvido como está) e `ItensAtivos` se a disponibilidade precisar.
- `AluguelService` usa `DateTime.UtcNow` como o resto do serviço para calcular o início do dia.

- [ ] **Step 1: Escrever os testes**

```csharp
[Fact] Disponibilidade_soma_reposicao_de_hoje   // total 10, Reposicoes[item]=5 → QuantidadeDisponivel == 15, ReposicaoHoje == 5, QuantidadeTotal == 10
[Fact] Criar_sem_aviso_quando_reposicao_cobre   // total 10, rep 5, pede 12 → Avisos vazio
[Fact] Criar_avisa_alem_do_estoque_do_dia       // total 10, rep 5, pede 16 → aviso "Guarda-sol: pediu 16, disponíveis 15."
```

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter AluguelServiceReposicaoTests`.

- [ ] **Step 3: Implementar** — em `DisponibilidadeAsync` e no bloco de avisos de `CriarAsync`, buscar `ReposicoesDesdeAsync(barracaId, EstoqueDoDia.InicioDeHojeUtc(DateTime.UtcNow))` e usar `EstoqueDoDia.Disponivel`.

- [ ] **Step 4: Rodar a suíte toda** — `dotnet test backend/GpMarket.Api.Tests` → PASS.

- [ ] **Step 5: Commit** — `git commit -m "Disponibilidade do aluguel conta a reposição do dia"`

---

### Task 4: Ocupação do painel do dono usa o estoque do dia

**Files:**
- Modify: `backend/GpMarket.Api/Repositories/IPainelRepository.cs`, `PainelRepository.cs`
- Modify: `backend/GpMarket.Api/Services/Painel/PainelService.cs`, `PainelCalculos.cs`
- Modify: `backend/GpMarket.Api.Tests/Fakes/FakePainelRepository.cs`, `PainelCalculosTests.cs`

**Interfaces:**
- Consumes: `db.ReposicoesDesdeAsync` (Task 1).
- Produces:
  - `IPainelRepository.ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) : Task<Dictionary<Guid,int>>`
  - `PainelCalculos.Hoje(ativos, encerradosHoje, itens, IReadOnlyDictionary<Guid,int> reposicoesHoje, agoraUtc)` — `PainelOcupacao.Total = QuantidadeTotal + reposicoesHoje[item]`.
- `PainelService.HojeAsync` passa `FusoBarraca.InicioDoDiaUtc(hoje)` como `desdeUtc`. O JS do painel não muda.

- [ ] **Step 1: Escrever o teste** em `PainelCalculosTests`: `Hoje_ocupacao_soma_reposicao` — Cadeira total 40, reposição 10, 3 alugadas → ocupação `("Cadeira", 3, 50)`. Atualizar as chamadas existentes de `Hoje` com `new Dictionary<Guid,int>()`.

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter PainelCalculosTests`.

- [ ] **Step 3: Implementar** repositório, serviço e cálculo.

- [ ] **Step 4: Rodar a suíte toda** — `dotnet test backend/GpMarket.Api.Tests` → PASS.

- [ ] **Step 5: Commit** — `git commit -m "Painel do dono conta a reposição do dia na ocupação"`

---

### Task 5: App — estoque do dia na Tabela e folha Repor

**Files:**
- Modify: `mobile/src/api/itens.ts`, `mobile/src/api/alugueis.ts`
- Create: `mobile/src/lib/estoque.ts`, `mobile/src/lib/estoque.test.ts`
- Create: `mobile/src/features/tabela/ReposicaoFolha.tsx`
- Modify: `mobile/src/app/barraca/[id]/tabela.tsx`

**Interfaces:**
- Consumes: `POST /api/itens/{id}/reposicoes` `{ quantidade }` → `Item` (Task 2); `reposicaoHoje` em `Item` e `Disponibilidade`.
- Produces:
  - `Item.reposicaoHoje: number`, `Disponibilidade.reposicaoHoje: number`
  - `itensApi.repor(id: string, quantidade: number): Promise<Item>`
  - `textoEstoqueHoje(total: number, reposicaoHoje: number): string | null`
  - `<ReposicaoFolha item={Item | undefined} onFechar={() => void} onSalvo={() => void} />`

- [ ] **Step 1: Escrever o teste** `estoque.test.ts`:

```ts
assert.equal(textoEstoqueHoje(30, 0), null);
assert.equal(textoEstoqueHoje(30, 10), 'Hoje: 40 (30 + 10 repostas)');
assert.equal(textoEstoqueHoje(30, 1), 'Hoje: 31 (30 + 1 reposta)');
assert.equal(textoEstoqueHoje(30, -2), 'Hoje: 28 (30 − 2 retiradas)');
assert.equal(textoEstoqueHoje(30, -1), 'Hoje: 29 (30 − 1 retirada)');
```

- [ ] **Step 2: Rodar e ver falhar** — `cd mobile && npm test` → falha (módulo não existe).

- [ ] **Step 3: Implementar**
  - `estoque.ts` e `itensApi.repor`.
  - `ReposicaoFolha`: no estilo de `ItemFolha` (`Folha`, `Campo`, `Botao`, `Aviso`); título "Repor {nome}"; dois botões de sinal "Repor" / "Retirar" e campo numérico de quantidade (inteiro > 0); botão "Salvar" desabilitado enquanto envia; erro do servidor no `Aviso`; sucesso fecha e chama `onSalvo` (recarrega a lista).
  - `tabela.tsx`: abaixo da quantidade do item, o texto de `textoEstoqueHoje` quando não for nulo; botão "Repor" no cartão do item só quando `podeEditar`; `accessibilityLabel` do item inclui o texto do dia.

- [ ] **Step 4: Verificar** — `cd mobile && npm test && npm run typecheck && npm run lint` → tudo passa. Teste manual no Expo Go (ver memória de teste via WSL): como dono, repor +10 numa cadeira → Tabela mostra "Hoje: 40 (30 + 10 repostas)" e Novo aluguel mostra o disponível maior; retirar mais que o estoque → mensagem do servidor; tocar duas vezes rápido em Salvar → só um lançamento; como ajudante, botão Repor não aparece.

- [ ] **Step 5: Commit** — `git commit -m "App mostra o estoque do dia e o dono repõe pela Tabela"`
