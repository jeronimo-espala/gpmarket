# Painel web do dono — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Página `/painel`, só leitura e só para donos, com o movimento do dia ao vivo e o financeiro por período. Inclui o registro de quem criou e quem encerrou cada aluguel.

**Architecture:** Migration V8 com `criado_por_id`/`encerrado_por_id`, gravados pelo `AluguelService` a partir do usuário logado. Um `PainelController → PainelService → PainelRepository` devolve os totais prontos. Os cálculos ficam numa classe estática pura (`PainelCalculos`), que reusa `CalculoAluguel`. A página fica em `wwwroot/painel`, com HTML e JS sem framework, como a do `/admin`.

**Tech Stack:** .NET 10 Web API, EF Core + Npgsql, Flyway (SQL), xUnit, JS puro com DOM montado por `createElement` (CSP com Trusted Types).

**Spec:** `docs/superpowers/specs/2026-12-15-painel-do-dono-design.md`

## Global Constraints

- Camadas: Controller → Service → Repository. Esquema só por Flyway: nada de `dotnet ef migrations`.
- Datas em UTC no banco. "Dia" = dia em **America/Sao_Paulo**.
- Período do financeiro: `de` e `ate` inclusivos, pelo dia local de `finalizado_em`, no máximo 366 dias. Sem parâmetros, os últimos 30 dias até hoje.
- Dinheiro conta no dia em que o aluguel foi **finalizado**. Cancelados não somam valor.
- Desconto = valor de tabela − cobrado, nunca negativo. Valor de tabela = `CalculoAluguel` aplicado com `ValorTabela` e as mesmas datas (`FimDaCobranca`).
- Rateio de um aluguel entre itens e modalidades: na proporção de `valor_unitario × quantidade` de cada linha.
- `porAjudante`: todos os números pela data de encerramento. `usuarioId` null = "Não registrado".
- Página: nada de `innerHTML`, nada de script ou estilo de outro domínio, JS e CSS em arquivos separados. Token em `sessionStorage` (`gp_token`). A seleção de barraca vai em `localStorage` (`gp_painel_barraca`).
- Acesso: `[Authorize(Roles = "dono")]` no controller e `[AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]` nas rotas com barraca.
- CSV: separador `;`, vírgula decimal, UTF-8 com BOM, sem telefone do cliente.
- Textos para o usuário em português.

## Review Focus

1. Aluguel encerrado às 23:30 de Brasília (02:30 UTC do dia seguinte) cai no dia local certo, tanto no "hoje" quanto no `porDia` (teste na Task 2).
2. Aluguel antigo, com `criado_por_id`/`encerrado_por_id` nulos, aparece como "Não registrado" sem quebrar (Task 2 e Task 3).
3. Nome de item ou de usuário com `;`, aspas, quebra de linha ou começando com `=`, `+`, `-` ou `@` sai no CSV entre aspas e sem virar fórmula (Task 3).
4. Período inválido (`de > ate`, mais de 366 dias) responde 400 com mensagem, nunca 500 (Task 4).
5. Barraca sem nenhum aluguel: ticket médio 0 sem divisão por zero, `porDia` com todos os dias zerados e cobrado acima da tabela dá desconto 0 (Task 2).

---

## File Structure

| Arquivo | Responsabilidade |
|---|---|
| `database/migrations/V8__registra_quem_criou_e_encerrou_aluguel.sql` | Colunas e índice |
| `backend/GpMarket.Api/Models/Aluguel.cs` | + `CriadoPorId`, `CriadoPor`, `EncerradoPorId`, `EncerradoPor` |
| `backend/GpMarket.Api/Data/AppDbContext.cs` | Mapeamento das colunas novas |
| `backend/GpMarket.Api/Services/AluguelService.cs`, `IAluguelService.cs`, `Controllers/AlugueisController.cs` | Gravar quem fez |
| `backend/GpMarket.Api/Services/CalculoAluguel.cs` | + `ValorTabela` |
| `backend/GpMarket.Api/Services/Painel/FusoBarraca.cs` | Dia local ↔ UTC |
| `backend/GpMarket.Api/Services/Painel/PainelCalculos.cs` | Cálculos puros: tabela, desconto, rateio, financeiro, hoje |
| `backend/GpMarket.Api/Services/Painel/CsvFinanceiro.cs` | Gera o CSV |
| `backend/GpMarket.Api/Services/Painel/IPainelService.cs`, `PainelService.cs` | Orquestra repositório, relógio e cálculos |
| `backend/GpMarket.Api/Repositories/IPainelRepository.cs`, `PainelRepository.cs` | Consultas do painel |
| `backend/GpMarket.Api/Dtos/PainelDtos.cs` | Respostas |
| `backend/GpMarket.Api/Controllers/PainelController.cs`, `PaginaPainelController.cs` | Rotas da API e da página |
| `backend/GpMarket.Api/Seguranca/SegurancaPublica.cs` | `/painel` recebe a CSP de página |
| `backend/GpMarket.Api/wwwroot/painel/index.html`, `painel.css`, `painel.js` | Página |
| `backend/GpMarket.Api.Tests/...` | Testes (abaixo) |
| `README.md` | Seção "Painel do dono" |

Comando de teste usado abaixo (da raiz do repo): `dotnet test backend/GpMarket.Api.Tests --filter <Classe>`.

---

### Task 1: Registrar quem criou e quem encerrou o aluguel

**Files:**
- Create: `database/migrations/V8__registra_quem_criou_e_encerrou_aluguel.sql`
- Modify: `backend/GpMarket.Api/Models/Aluguel.cs`, `backend/GpMarket.Api/Data/AppDbContext.cs`, `backend/GpMarket.Api/Services/IAluguelService.cs`, `backend/GpMarket.Api/Services/AluguelService.cs`, `backend/GpMarket.Api/Controllers/AlugueisController.cs`, `backend/GpMarket.Api.Tests/Fakes/FakeAluguelRepository.cs`
- Test: `backend/GpMarket.Api.Tests/AluguelServiceAutoriaTests.cs`

**Interfaces:**
- Produces: `Aluguel.CriadoPorId : Guid?`, `Aluguel.CriadoPor : Usuario?`, `Aluguel.EncerradoPorId : Guid?`, `Aluguel.EncerradoPor : Usuario?`.
- Produces (assinaturas novas de `IAluguelService`): `CriarAsync(Guid barracaId, Guid usuarioId, CriarAluguelRequest request)`, `FinalizarAsync(Guid id, Guid usuarioId, FinalizarAluguelRequest request)`, `CancelarAsync(Guid id, Guid usuarioId)`.

- [ ] **Step 1: Escrever a migration** exatamente como no spec (seção 1): duas colunas `uuid REFERENCES usuarios (id)` que aceitam nulo, sem `ON DELETE`, e `CREATE INDEX ix_alugueis_barraca_finalizado_em ON alugueis (barraca_id, finalizado_em);`. Cabeçalho comentado no estilo das outras migrations, explicando que aluguéis anteriores ficam nulos.

- [ ] **Step 2: Aplicar e conferir**

Run (raiz): `docker compose up -d && docker compose run --rm flyway migrate && docker compose run --rm flyway info`
Expected: V8 com estado `Success`.

- [ ] **Step 3: Modelo e mapeamento.** Propriedades acima em `Aluguel`. No `AppDbContext`: colunas `criado_por_id` e `encerrado_por_id`, `HasOne(a => a.CriadoPor).WithMany().HasForeignKey(a => a.CriadoPorId).OnDelete(DeleteBehavior.Restrict)` (o mesmo para `EncerradoPor`) e `HasIndex(a => new { a.BarracaId, a.FinalizadoEm })`.

- [ ] **Step 4: Completar o `FakeAluguelRepository`** para o fluxo de criação: listas públicas `Precos : List<BarracaPreco>`. `BarracaExisteAsync` → true. `ObterPrecosAsync` filtra `Precos`. `QuantidadesAlugadasAsync` → dicionário vazio. `CodigoAcessoExisteAsync` → false. `AdicionarAsync` adiciona em `Alugueis`. `ObterPorIdAsync` busca em `Alugueis`.

- [ ] **Step 5: Escrever os testes que falham** em `AluguelServiceAutoriaTests`:

```csharp
[Fact] Criar_grava_quem_criou()          // r.Sucesso; repo.Alugueis.Single().CriadoPorId == usuario; EncerradoPorId == null
[Fact] Finalizar_grava_quem_encerrou()   // aluguel ativo criado por A; FinalizarAsync(id, B, new(null)) → CriadoPorId == A, EncerradoPorId == B
[Fact] Cancelar_grava_quem_encerrou()    // CancelarAsync(id, B) → EncerradoPorId == B, Status == Cancelado
[Fact] Finalizar_aluguel_ja_encerrado_nao_muda_quem_encerrou() // finalizado por B; FinalizarAsync(id, C) → Falha Conflito; EncerradoPorId continua B
```

Para criar, use um `BarracaPreco` com `BarracaItem` (mesma `BarracaId`, `Ativo = true`, `QuantidadeTotal = 10`, `Modalidade = Hora`, `Valor = 20m`).

- [ ] **Step 6: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter AluguelServiceAutoriaTests`
Expected: erro de compilação (assinaturas antigas).

- [ ] **Step 7: Implementar.** O `AluguelService` recebe o `usuarioId` e grava os campos. `AlugueisController` passa `User.UsuarioId()` (de `Seguranca/UsuarioLogado.cs`). `DesfazerPedidoEncerramentoAsync` não muda.

- [ ] **Step 8: Rodar a suíte inteira**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: tudo PASS.

- [ ] **Step 9: Commit**

```bash
git add database/migrations/V8__registra_quem_criou_e_encerrou_aluguel.sql backend/GpMarket.Api/Models/Aluguel.cs backend/GpMarket.Api/Data/AppDbContext.cs backend/GpMarket.Api/Services/IAluguelService.cs backend/GpMarket.Api/Services/AluguelService.cs backend/GpMarket.Api/Controllers/AlugueisController.cs backend/GpMarket.Api.Tests/Fakes/FakeAluguelRepository.cs backend/GpMarket.Api.Tests/AluguelServiceAutoriaTests.cs
git commit -m "Registra quem criou e quem encerrou cada aluguel"
```

---

### Task 2: Cálculos do painel (puros)

**Files:**
- Modify: `backend/GpMarket.Api/Services/CalculoAluguel.cs`
- Create: `backend/GpMarket.Api/Services/Painel/FusoBarraca.cs`, `backend/GpMarket.Api/Services/Painel/PainelCalculos.cs`, `backend/GpMarket.Api/Dtos/PainelDtos.cs`
- Test: `backend/GpMarket.Api.Tests/PainelCalculosTests.cs`

**Interfaces:**
- Consumes: `Aluguel` com `Itens` (cada um com `BarracaItem.Nome`), `CriadoPor` e `EncerradoPor` carregados (Task 1).
- Produces:
  - `CalculoAluguel.ValorTabela(IEnumerable<AluguelItem> itens, DateTime inicio, DateTime fim) : decimal`. Mesma regra de `ValorTotal`, usando `ValorTabela`. Refatore as duas para um único laço privado com o seletor de preço.
  - `FusoBarraca.Fuso : TimeZoneInfo`: `FindSystemTimeZoneById("America/Sao_Paulo")`. Se não encontrar, um fuso fixo de −03:00 (o Brasil não tem horário de verão desde 2019).
  - `FusoBarraca.DiaLocal(DateTime utc) : DateOnly`, `FusoBarraca.InicioDoDiaUtc(DateOnly dia) : DateTime` (Kind Utc).
  - `PainelCalculos.Desconto(Aluguel a) : decimal`: só para finalizado; `max(0, tabela − ValorTotal)`.
  - `PainelCalculos.Ratear(Aluguel a) : List<(AluguelItem Item, decimal Valor)>`: divide `ValorTotal` pelo peso `ValorUnitario × Quantidade`, arredonda em 2 casas e joga a sobra na última linha para a soma bater exatamente. Peso total 0 → partes iguais.
  - `PainelCalculos.Financeiro(IReadOnlyList<Aluguel> encerrados, DateOnly de, DateOnly ate) : FinanceiroResponse`
  - `PainelCalculos.Hoje(IReadOnlyList<Aluguel> ativos, IReadOnlyList<Aluguel> encerradosHoje, IReadOnlyList<BarracaItem> itens, DateTime agoraUtc) : HojeResponse`
  - DTOs em `PainelDtos.cs` (nomes de campo do spec, seção 3):

```csharp
public record PainelBarracaResponse(Guid Id, string Nome, string Praia, string Cidade, bool Ativa);
public record PainelPessoa(Guid Id, string Nome);
public record PainelItemResumo(string Nome, int Quantidade, string Modalidade, int? DuracaoHoras);
public record PainelOcupacao(string Nome, int Alugadas, int Total);
public record HojeResumo(decimal RecebidoHoje, int FinalizadosHoje, int CanceladosHoje, int NaRua, decimal EmAndamento, List<PainelOcupacao> UnidadesNaRua);
public record NaRuaLinha(Guid Id, DateTime IniciadoEm, string? Cliente, List<PainelItemResumo> Itens, decimal ValorAteAgora, DateTime? EncerramentoSolicitadoEm, PainelPessoa? CriadoPor);
public record EncerradoLinha(Guid Id, string Status, DateTime IniciadoEm, DateTime FinalizadoEm, List<PainelItemResumo> Itens, decimal? ValorTotal, decimal? ValorCalculado, decimal? ValorTabela, decimal Desconto, PainelPessoa? CriadoPor, PainelPessoa? EncerradoPor);
public record HojeResponse(HojeResumo Resumo, List<NaRuaLinha> NaRua, List<EncerradoLinha> EncerradosHoje, DateTime AtualizadoEm);
public record FinanceiroTotal(decimal Recebido, int Alugueis, int Cancelados, decimal TicketMedio, decimal Descontos);
public record FinanceiroDia(DateOnly Data, decimal Recebido, int Alugueis);
public record FinanceiroItem(string Nome, int Unidades, decimal Recebido);
public record FinanceiroModalidade(string Modalidade, decimal Recebido);
public record FinanceiroAjudante(Guid? UsuarioId, string Nome, string? Papel, int Alugou, decimal Recebeu, int Cancelou);
public record FinanceiroResponse(DateOnly De, DateOnly Ate, FinanceiroTotal Total, List<FinanceiroDia> PorDia, List<FinanceiroItem> PorItem, List<FinanceiroModalidade> PorModalidade, List<FinanceiroAjudante> PorAjudante);
```

Regras que o implementador não deduz sozinho:
- Cancelados: `ValorCalculado`, `ValorTabela` e `ValorTotal` = null e `Desconto` = 0.
- `NaRua` em ordem: primeiro os com `EncerramentoSolicitadoEm` (pelo pedido mais antigo), depois por `IniciadoEm` crescente. `EncerradosHoje` por `FinalizadoEm` decrescente.
- `UnidadesNaRua`: um por item da lista `itens` (ativos), ordenado por nome. `Alugadas` = soma das quantidades nos ativos.
- `PorItem.Unidades` = soma das quantidades dos finalizados. `PorItem` e `PorModalidade` ordenados por `Recebido` decrescente. Modalidade em texto de `EnumTextos.Modalidade`.
- `PorAjudante`: ordenado por `Recebeu` decrescente, com "Não registrado" (`UsuarioId` null, `Papel` null) por último. `Papel` vem de `EnumTextos.PapelUsuario`.
- `TicketMedio` = `Recebido / Alugueis` arredondado em 2 casas, 0 quando não há aluguéis.

- [ ] **Step 1: Escrever os testes que falham** (`PainelCalculosTests`). Use um helper `Aluguel Finalizado(DateTime inicioUtc, DateTime fimUtc, decimal cobrado, params AluguelItem[] itens)`.

```csharp
[Fact] ValorTabela_usa_preco_de_tabela()            // tabela 20, combinado 15, hora, 2h → ValorTabela 40, ValorTotal 30
[Fact] Desconto_contra_tabela()                     // tabela 20/h, combinado 15/h, 2h, cobrado 25 → 15m
[Fact] Desconto_nunca_negativo()                    // cobrado 50 com tabela 40 → 0m
[Fact] Desconto_para_no_pedido_de_encerramento()    // pedido em 1h, finalizado em 3h, tabela 20/h → ValorTabela 20
[Fact] Ratear_divide_pelo_peso_e_soma_exato()       // cobrado 100; linhas 1×(un 10) e 2×(un 10) → 33.33 e 66.67; soma 100
[Fact] Ratear_peso_zero_divide_igual()              // un 0 nas duas linhas, cobrado 10 → 5 e 5
[Fact] DiaLocal_23h30_de_Brasilia_e_o_mesmo_dia()   // 2026-12-16T02:30Z → 2026-12-15
[Fact] Financeiro_porDia_inclui_dias_zerados()      // de 01/12 a 03/12, um aluguel em 02/12 → 3 entradas, 0 / x / 0
[Fact] Financeiro_vazio_nao_divide_por_zero()       // lista vazia → Total(0,0,0,0,0), PorDia com 30 zeros para 30 dias
[Fact] Financeiro_cancelado_nao_soma()              // 1 finalizado 50 + 1 cancelado → Recebido 50, Alugueis 1, Cancelados 1
[Fact] PorAjudante_separa_alugou_e_recebeu()        // criado por A e finalizado por B (40) → A: Alugou 1, Recebeu 0; B: Alugou 0, Recebeu 40
[Fact] PorAjudante_sem_registro_vai_por_ultimo()    // aluguel com CriadoPor/EncerradoPor null → última linha, UsuarioId null, Nome "Não registrado"
[Fact] Hoje_ordena_pedido_de_encerramento_primeiro()
[Fact] Hoje_ocupacao_por_item()                     // item total 20, dois ativos com 3 e 2 → Alugadas 5, Total 20
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter PainelCalculosTests`
Expected: erro de compilação (tipos inexistentes).

- [ ] **Step 3: Implementar** `CalculoAluguel.ValorTabela`, `FusoBarraca`, `PainelDtos` e `PainelCalculos`, com as assinaturas acima.

- [ ] **Step 4: Rodar**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: tudo PASS.

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api/Services/CalculoAluguel.cs backend/GpMarket.Api/Services/Painel backend/GpMarket.Api/Dtos/PainelDtos.cs backend/GpMarket.Api.Tests/PainelCalculosTests.cs
git commit -m "Adiciona os cálculos do painel do dono"
```

---

### Task 3: CSV do financeiro

**Files:**
- Create: `backend/GpMarket.Api/Services/Painel/CsvFinanceiro.cs`
- Test: `backend/GpMarket.Api.Tests/CsvFinanceiroTests.cs`

**Interfaces:**
- Consumes: `FusoBarraca`, `PainelCalculos.Desconto`, `CalculoAluguel` (Task 2).
- Produces: `CsvFinanceiro.Gerar(IReadOnlyList<Aluguel> encerrados) : byte[]`. UTF-8 **com** BOM, linhas `\r\n`, ordem por `FinalizadoEm` crescente.

Cabeçalho exato: `Data;Início;Fim;Status;Itens;Valor cobrado;Valor calculado;Valor de tabela;Desconto;Criado por;Encerrado por`

- Data `dd/MM/yyyy`, horas `HH:mm`, ambas no fuso local. Valores com `F2` em cultura `pt-BR` (`70,00`), vazio para cancelados.
- Itens: `2× Guarda-sol (hora); 1× Cadeira (período 4h)`.
- Pessoa nula → `Não registrado`.
- Campo com `;`, `"`, `\r` ou `\n` vai entre aspas, com as aspas duplicadas. Campo que começa com `=`, `+`, `-` ou `@` ganha um `'` na frente (antes de aplicar as aspas).

- [ ] **Step 1: Testes que falham**

```csharp
[Fact] Comeca_com_BOM_e_cabecalho()
[Fact] Linha_de_finalizado_formata_pt_BR()      // 02/12/2026;09:00;11:00;finalizado;1× Guarda-sol (hora);30,00;40,00;40,00;10,00;Ana;Bruno
[Fact] Cancelado_tem_valores_vazios()
[Fact] Campo_com_ponto_e_virgula_e_aspas_e_escapado()   // item 'Mesa; "grande"' → "…""grande""…"
[Fact] Campo_que_comeca_com_igual_nao_vira_formula()    // usuário "=HYPERLINK(…)" → começa com '=… protegido por '
[Fact] Sem_registro_escreve_Nao_registrado()
```

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter CsvFinanceiroTests` → erro de compilação.
- [ ] **Step 3: Implementar** `CsvFinanceiro.Gerar`.
- [ ] **Step 4: Rodar** `dotnet test backend/GpMarket.Api.Tests` → tudo PASS.
- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api/Services/Painel/CsvFinanceiro.cs backend/GpMarket.Api.Tests/CsvFinanceiroTests.cs
git commit -m "Gera o CSV do financeiro do painel"
```

---

### Task 4: API do painel

**Files:**
- Create: `backend/GpMarket.Api/Repositories/IPainelRepository.cs`, `backend/GpMarket.Api/Repositories/PainelRepository.cs`, `backend/GpMarket.Api/Services/Painel/IPainelService.cs`, `backend/GpMarket.Api/Services/Painel/PainelService.cs`, `backend/GpMarket.Api/Controllers/PainelController.cs`, `backend/GpMarket.Api.Tests/Fakes/FakePainelRepository.cs`
- Modify: `backend/GpMarket.Api/Program.cs` (DI), `backend/GpMarket.Api.Tests/AcessoBarracaTests.cs`
- Test: `backend/GpMarket.Api.Tests/PainelServiceTests.cs`, `backend/GpMarket.Api.Tests/AcessoBarracaTests.cs`

**Interfaces:**
- Consumes: Tasks 2 e 3.
- Produces:
  - `IPainelRepository`:
    - `Task<List<Barraca>> BarracasDoDonoAsync(Guid donoId)` (ordem por nome)
    - `Task<List<Aluguel>> AtivosAsync(Guid barracaId)`
    - `Task<List<Aluguel>> EncerradosEntreAsync(Guid barracaId, DateTime deUtc, DateTime ateUtcExclusivo)`: status ≠ ativo e `deUtc <= FinalizadoEm < ateUtcExclusivo`
    - `Task<List<BarracaItem>> ItensAtivosAsync(Guid barracaId)`
    - Os aluguéis vêm `AsNoTracking`, com `Itens.BarracaItem`, `CriadoPor` e `EncerradoPor`.
  - `IPainelService` (recebe `IPainelRepository` e `TimeProvider`):
    - `Task<List<PainelBarracaResponse>> BarracasAsync(Guid donoId)`
    - `Task<HojeResponse> HojeAsync(Guid barracaId)`
    - `Task<Resultado<FinanceiroResponse>> FinanceiroAsync(Guid barracaId, DateOnly? de, DateOnly? ate)`
    - `Task<Resultado<(byte[] Conteudo, string NomeArquivo)>> FinanceiroCsvAsync(Guid barracaId, DateOnly? de, DateOnly? ate)`. Nome: `financeiro-AAAA-MM-DD-a-AAAA-MM-DD.csv`.
  - `PainelController`: `[ApiController]`, `[Authorize(Roles = "dono")]`, `[Route("api/painel")]`. Actions: `Barracas()` em `GET barracas`, `Hoje(Guid id)` em `GET barracas/{id:guid}/hoje`, `Financeiro(Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)` em `GET barracas/{id:guid}/financeiro` e `FinanceiroCsv(...)` em `GET barracas/{id:guid}/financeiro.csv`. As três com barraca levam `[AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]`. O CSV responde `File(conteudo, "text/csv; charset=utf-8", nome)`.

Mensagens de período inválido (`TipoFalha.Invalido` → 400):
- `de > ate`: "A data inicial é depois da final."
- mais de 366 dias: "Escolha um período de até 366 dias."
- Só uma das duas datas: a que falta é preenchida (só `de` → `ate` = hoje; só `ate` → `de` = `ate` − 29 dias).

- [ ] **Step 1: Testes que falham** (`PainelServiceTests`, com `FakePainelRepository` e `FakeTimeProvider` em `2026-12-15T15:00Z`):

```csharp
[Fact] Financeiro_sem_datas_usa_ultimos_30_dias()      // De == 2026-11-16, Ate == 2026-12-15
[Fact] Financeiro_consulta_intervalo_utc_do_dia_local() // de=ate=2026-12-15 → fake recebe 2026-12-15T03:00Z e 2026-12-16T03:00Z
[Fact] Financeiro_de_depois_de_ate_da_400()            // Falha == Invalido, mensagem acima
[Fact] Financeiro_mais_de_366_dias_da_400()
[Fact] Hoje_busca_encerrados_do_dia_local()             // fake recebe 2026-12-15T03:00Z .. 2026-12-16T03:00Z
[Fact] Csv_nome_do_arquivo_tem_o_periodo()
```

Em `AcessoBarracaTests.Isenta`, acrescente `|| (c == typeof(PainelController) && m.Name == nameof(PainelController.Barracas))` e escreva:

```csharp
[Fact] Painel_so_para_dono() // typeof(PainelController) tem [Authorize(Roles = "dono")]; Hoje/Financeiro/FinanceiroCsv têm AcessoBarraca com SoDono == true
```

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter "PainelServiceTests|AcessoBarracaTests"` → erro de compilação.
- [ ] **Step 3: Implementar** repository, service e controller. Registrar `IPainelRepository`/`IPainelService` como Scoped no `Program.cs`.
- [ ] **Step 4: Rodar** `dotnet test backend/GpMarket.Api.Tests` → tudo PASS.
- [ ] **Step 5: Verificar contra o banco local.** Suba a API (`cd backend/GpMarket.Api && dotnet run`). Faça login com um usuário dono (`POST /api/auth/login`) e chame com `curl` as quatro rotas:
  - Esperado: 200 e JSON com os campos acima. O CSV abre com `Data;Início;…`.
  - Com token de ajudante: 403. Com barraca de outro dono: 404. Com `de=2026-12-10&ate=2026-12-01`: 400.
  - Se faltar dado, crie usuários e barraca pelo `/admin` e um aluguel pelo app ou por `POST /api/barracas/{id}/alugueis`.
- [ ] **Step 6: Commit**

```bash
git add backend/GpMarket.Api/Repositories/IPainelRepository.cs backend/GpMarket.Api/Repositories/PainelRepository.cs backend/GpMarket.Api/Services/Painel backend/GpMarket.Api/Controllers/PainelController.cs backend/GpMarket.Api/Program.cs backend/GpMarket.Api.Tests/Fakes/FakePainelRepository.cs backend/GpMarket.Api.Tests/PainelServiceTests.cs backend/GpMarket.Api.Tests/AcessoBarracaTests.cs
git commit -m "Adiciona a API do painel do dono"
```

---

### Task 5: Página `/painel` — login, barraca e aba Hoje

**Files:**
- Create: `backend/GpMarket.Api/Controllers/PaginaPainelController.cs`, `backend/GpMarket.Api/wwwroot/painel/index.html`, `backend/GpMarket.Api/wwwroot/painel/painel.css`, `backend/GpMarket.Api/wwwroot/painel/painel.js`
- Modify: `backend/GpMarket.Api/Seguranca/SegurancaPublica.cs` (`PrefixosPaginas` += `"/painel"`), `backend/GpMarket.Api.Tests/SegurancaPublicaTests.cs`

**Interfaces:**
- Consumes: rotas da Task 4 e `/api/auth/login|logout|eu`.
- Produces (em `painel.js`, usados pela Task 6): `el(tag, props, ...filhos)`, `api(metodo, caminho, corpo, semToken)`, `reais(n)`, `hora(iso)`, `dataCurta(isoOuData)` (sempre com `timeZone: 'America/Sao_Paulo'`), `barracaAtual()` e `telaAba(nome)` com `nome` ∈ `'hoje' | 'financeiro'`.

- [ ] **Step 1: Teste que falha.** Em `SegurancaPublicaTests.Paginas_recebem_csp_de_pagina`, acrescente `[InlineData("/painel")]` e `[InlineData("/painel/painel.js")]`.
- [ ] **Step 2:** `dotnet test backend/GpMarket.Api.Tests --filter SegurancaPublicaTests` → FAIL nas duas linhas novas.
- [ ] **Step 3: Implementar** `SegurancaPublica` e `PaginaPainelController` (cópia do `PaginaAdminController` com `HttpGet("painel")` e o arquivo `painel/index.html`).
- [ ] **Step 4: Página.** `index.html` igual ao do admin (mesmos ícones e meta, título "GpMarket · Painel", `h1` "GPMARKET · PAINEL"). O CSS reaproveita as variáveis e fontes de `admin/admin.css`. O JS começa com o mesmo bloco de `el`, `api`, `aviso` e sessão do `admin.js`. Comportamento:
  - Login: depois de `POST /api/auth/login`, se `usuario.papel !== 'dono'`, chama logout e mostra "Este painel é só para donos de barraca."
  - `GET /api/painel/barracas`. Lista vazia → "Você ainda não tem barraca cadastrada." Mais de uma → `<select>` no topo; a escolha fica em `localStorage.gp_painel_barraca` (id que não está mais na lista é ignorado).
  - Abas "Hoje" e "Financeiro". A aba Financeiro fica como um espaço vazio até a Task 6.
  - Hoje: cartões, ocupação, as tabelas "Na rua agora" e "Encerrados hoje" e "Atualizado às HH:MM:SS", tudo conforme o spec (seção 4).
  - Polling de 30 s com `setInterval`, pausado em `document.hidden` e retomado (com uma carga imediata) no `visibilitychange`. O tempo decorrido é recalculado a cada 60 s no navegador.
  - Erro de rede no polling: mantém os dados na tela e mostra um aviso discreto "Sem conexão — tentando de novo".
- [ ] **Step 5: Verificar.**
  - Run: `node --check backend/GpMarket.Api/wwwroot/painel/painel.js` → sem erro.
  - Com a API rodando, abra `http://localhost:5080/painel` e confira: entra com dono, ajudante é recusado, as tabelas aparecem e o console não mostra violação de CSP ou Trusted Types.
  - Crie um aluguel pelo app e veja ele aparecer em até 30 s.
- [ ] **Step 6:** `dotnet test backend/GpMarket.Api.Tests` → PASS. Commit:

```bash
git add backend/GpMarket.Api/Controllers/PaginaPainelController.cs backend/GpMarket.Api/wwwroot/painel backend/GpMarket.Api/Seguranca/SegurancaPublica.cs backend/GpMarket.Api.Tests/SegurancaPublicaTests.cs
git commit -m "Adiciona a página do painel do dono com a aba Hoje"
```

---

### Task 6: Aba Financeiro, gráfico e CSV

**Files:**
- Modify: `backend/GpMarket.Api/wwwroot/painel/painel.js`, `backend/GpMarket.Api/wwwroot/painel/painel.css`

**Interfaces:**
- Consumes: helpers da Task 5, `GET /api/painel/barracas/{id}/financeiro` e `.../financeiro.csv`.

- [ ] **Step 1: Implementar** a aba conforme o spec (seção 4):
  - Botões de período Hoje · 7 dias · 30 dias (padrão) · Este mês · Mês passado · De/até (dois `<input type="date">` e "Aplicar"). As datas são calculadas no fuso `America/Sao_Paulo` e enviadas como `AAAA-MM-DD`.
  - Cartões, as tabelas Por item, Por modalidade e Por ajudante (colunas Alugou, Recebeu, Cancelou) e mensagens 400 da API mostradas com `aviso`.
  - Gráfico: `<svg>` criado com `document.createElementNS`, uma `<rect>` por dia com altura proporcional a `recebido` (máximo 0 → todas as barras com altura 0), rótulos de data espaçados para não encavalar, um `<title>` em cada barra com "dd/mm — R$ x" e `role="img"` com `aria-label` resumindo o total. Sem biblioteca.
  - "Baixar CSV": `fetch` com o `Authorization` → `blob()` → `URL.createObjectURL` → `<a download>` temporário → `revokeObjectURL`.
  - Trocar de barraca recarrega a aba aberta.
- [ ] **Step 2: Verificar.**
  - `node --check backend/GpMarket.Api/wwwroot/painel/painel.js`.
  - No navegador: os períodos trocam os números, "De/até" invertido mostra a mensagem da API e o CSV baixa e abre no Excel/LibreOffice com acentos e vírgula decimal corretos.
  - O console não mostra violação de CSP.
- [ ] **Step 3: Commit**

```bash
git add backend/GpMarket.Api/wwwroot/painel
git commit -m "Adiciona a aba Financeiro do painel do dono"
```

---

### Task 7: README

**Files:**
- Modify: `README.md`

- [ ] **Step 1:** Seção "Painel do dono" depois da do admin:
  - o endereço `/painel`;
  - quem acessa;
  - a tabela das quatro rotas, com os parâmetros `de`/`ate`;
  - as regras de dia local, desconto e rateio em uma linha cada;
  - a nota de que `criado_por_id`/`encerrado_por_id` vêm do login (a partir da V8; os anteriores ficam "Não registrado").

  Acrescente `/painel` à lista de páginas públicas de propósito na seção de Segurança.
- [ ] **Step 2: Commit**

```bash
git add README.md
git commit -m "Documenta o painel do dono"
```
