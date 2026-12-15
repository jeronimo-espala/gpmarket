# Pagamento do aluguel Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** O aluguel guarda forma de pagamento (Pix/dinheiro/cartão), se paga agora ou no fim, e quando o dono confirmou "Recebi"; o app cobra na criação por padrão e marca "A receber" o que não foi confirmado.

**Architecture:** Três colunas novas em `alugueis` (Flyway V9). A API recebe pagamento na criação e no encerramento e ganha duas rotas: confirmar recebimento e trocar forma. No app, `lib/pagamento.ts` concentra as regras puras (testadas com `node --test`); as telas Novo aluguel, Pix, Aluguel, Encerrar, lista de ativos e histórico usam essas regras.

**Tech Stack:** ASP.NET Core + EF Core + PostgreSQL/Flyway (xUnit com fakes); Expo Router / React Native (TypeScript, `node --test`).

**Spec:** `docs/superpowers/specs/2026-12-15-pagamento-do-aluguel-design.md`

## Global Constraints

- Backend segue Controller → Service → Repository; regras no Service.
- Textos de enum no banco: `pix` / `dinheiro` / `cartao` (via `EnumTextos`, igual aos outros enums).
- O app nunca marca como pago sem ação explícita do dono ("Recebi").
- Aluguéis existentes continuam como hoje: `pagar_no_fim = true`; os já finalizados ganham `pago_em = finalizado_em` (senão o histórico inteiro viraria "A receber") — *chamada do plano, além do spec*.
- Compatibilidade com app antigo instalado nos testadores: `CriarAluguelRequest` sem os campos novos se comporta como hoje (pagar no fim).
- Pagar agora: valor sugerido = primeiro bloco (Σ valor unitário × quantidade); depois de criado, `valor_total` não muda ao encerrar.
- Rótulos no app: "Pix", "Dinheiro", "Cartão"; selo "A receber"; botão "Recebi".
- Página do cliente (QR) e painel web não mudam.

## Review Focus

1. Duplo toque em "Recebi" (ou rede lenta e repetição) → não deve dar erro nem mudar a hora do primeiro recebimento. Teste: `Receber_duas_vezes_mantem_a_primeira_hora` (Task 2).
2. Pagou agora mas encerrou com app mandando `valorTotal` → o valor pago não pode ser trocado por trás. Teste: `Finalizar_pago_agora_mantem_valor_total` (Task 2).
3. App antigo cria aluguel sem campos de pagamento → não pode quebrar (400). Teste: `Criar_sem_campos_de_pagamento_fica_para_o_fim` (Task 1).
4. Confirmar recebimento de aluguel cancelado → conflito, não marca pago. Teste: `Receber_cancelado_da_conflito` (Task 2).
5. Pagar agora sem forma ou com forma inválida → 400 com mensagem clara. Teste: `Criar_pagar_agora_sem_forma_e_invalido` (Task 1).

---

### Task 1: Banco, modelo e criar aluguel com pagamento

**Files:**
- Create: `database/migrations/V9__adiciona_pagamento_no_aluguel.sql`
- Modify: `backend/GpMarket.Api/Models/Aluguel.cs`, `backend/GpMarket.Api/Data/EnumTextoConverter.cs`, `backend/GpMarket.Api/Data/AppDbContext.cs`, `backend/GpMarket.Api/Dtos/AluguelDtos.cs`, `backend/GpMarket.Api/Services/AluguelService.cs`, `backend/GpMarket.Api/Services/CalculoAluguel.cs`
- Test: `backend/GpMarket.Api.Tests/AluguelServicePagamentoTests.cs`

**Interfaces:**
- Produces:
  - `enum FormaPagamento { Pix, Dinheiro, Cartao }` (em `Models/Aluguel.cs`); `EnumTextos.FormaPagamento` → `"pix" | "dinheiro" | "cartao"`.
  - `Aluguel.FormaPagamento : FormaPagamento?`, `Aluguel.PagarNoFim : bool`, `Aluguel.PagoEm : DateTime?`.
  - `CalculoAluguel.ValorPrimeiroBloco(IEnumerable<AluguelItem> itens) : decimal`.
  - `CriarAluguelRequest(string? ClienteNome, string? ClienteTelefone, List<CriarAluguelItemRequest> Itens, bool? PagarNoFim = null, string? FormaPagamento = null, decimal? ValorPago = null, bool Recebido = false)`; `ValorPago` com `[Range(typeof(decimal), "0", "99999999")]`.
  - `AluguelResponse` ganha `string? FormaPagamento, bool PagarNoFim, DateTime? PagoEm`, logo após `ValorTotalCalculado` (antes de `Itens`).
  - Helper privado no service: `Resultado`-friendly `static bool TryForma(string? texto, out FormaPagamento forma)` e mensagem `"Forma de pagamento inválida. Use: pix, dinheiro, cartao."`.

- [ ] **Step 1: Migration V9**

```sql
-- Pagamento do aluguel: forma (pix/dinheiro/cartao), se o cliente paga no fim, e quando o dono
-- confirmou "Recebi" (pago_em vazio = a receber). Aluguéis anteriores: pagar no fim (como era);
-- os já finalizados contam como recebidos na hora do encerramento.
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs (Aluguel).
ALTER TABLE alugueis
    ADD COLUMN forma_pagamento varchar(20)
        CONSTRAINT ck_alugueis_forma_pagamento CHECK (forma_pagamento IN ('pix', 'dinheiro', 'cartao')),
    ADD COLUMN pagar_no_fim boolean NOT NULL DEFAULT true,
    ADD COLUMN pago_em timestamptz;

ALTER TABLE alugueis ALTER COLUMN pagar_no_fim SET DEFAULT false;
UPDATE alugueis SET pago_em = finalizado_em WHERE status = 'finalizado';
```

- [ ] **Step 2: Escrever os testes que falham** (mesmo arranjo de `AluguelServiceAutoriaTests`: `FakeAluguelRepository`, preço de diária R$ 50, quantidade 2)

```csharp
[Fact] Criar_sem_campos_de_pagamento_fica_para_o_fim
    // new CriarAluguelRequest(null, null, [new(preco.Id, 2, null)])
    → Sucesso; a.PagarNoFim == true; a.PagoEm == null; a.ValorTotal == null; a.FormaPagamento == null
[Fact] Criar_pagar_agora_usa_primeiro_bloco_e_fica_a_receber
    // PagarNoFim: false, FormaPagamento: "pix"
    → a.ValorTotal == 100m; a.FormaPagamento == FormaPagamento.Pix; a.PagoEm == null; resposta.FormaPagamento == "pix"
[Fact] Criar_pagar_agora_com_valor_combinado
    // PagarNoFim: false, FormaPagamento: "dinheiro", ValorPago: 80m, Recebido: true
    → a.ValorTotal == 80m; a.PagoEm == a.IniciadoEm
[Fact] Criar_pagar_agora_sem_forma_e_invalido
    // PagarNoFim: false, FormaPagamento: null   → !Sucesso, Falha == TipoFalha.Invalido
    // PagarNoFim: false, FormaPagamento: "boleto" → mensagem "Forma de pagamento inválida. Use: pix, dinheiro, cartao."
[Fact] Criar_pagar_no_fim_ignora_valor_e_recebido
    // PagarNoFim: true, FormaPagamento: "cartao", ValorPago: 80m, Recebido: true
    → a.ValorTotal == null; a.PagoEm == null; a.FormaPagamento == FormaPagamento.Cartao
```
Mais em `CalculoAluguelTests` (criar se não existir, no mesmo projeto): `ValorPrimeiroBloco` de [hora R$ 20 ×1, período 4h R$ 30 ×2] == 80m.

- [ ] **Step 3: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter "AluguelServicePagamentoTests|CalculoAluguel"`
Expected: erro de compilação (campos/tipos inexistentes).

- [ ] **Step 4: Implementar**

Modelo + `EnumTextos.FormaPagamento` + mapeamento (`forma_pagamento` varchar 20 com `EnumTextoConverter<FormaPagamento>`, `pagar_no_fim`, `pago_em`). Em `CriarAsync`: `PagarNoFim ?? true`; se forma informada e inválida → Invalido; se pagar agora e sem forma → Invalido `"Escolha a forma de pagamento."`; pagar agora → `ValorTotal = ValorPago ?? ValorPrimeiroBloco(itens)` e `PagoEm = Recebido ? agora : null`; pagar no fim → só grava a forma (se veio). `ToResponse` preenche os três campos novos.

- [ ] **Step 5: Rodar todos os testes do backend**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: todos PASS (os testes antigos que constroem `CriarAluguelRequest`/`AluguelResponse` continuam compilando).

- [ ] **Step 6: Commit**

```bash
git add database/migrations/V9__adiciona_pagamento_no_aluguel.sql backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "Guarda forma e momento do pagamento ao criar o aluguel"
```

### Task 2: Encerrar com pagamento, confirmar recebimento e trocar forma (API)

**Files:**
- Modify: `backend/GpMarket.Api/Dtos/AluguelDtos.cs`, `backend/GpMarket.Api/Services/IAluguelService.cs`, `backend/GpMarket.Api/Services/AluguelService.cs`, `backend/GpMarket.Api/Controllers/AlugueisController.cs`
- Test: `backend/GpMarket.Api.Tests/AluguelServicePagamentoTests.cs`

**Interfaces:**
- Consumes: Task 1 (`FormaPagamento`, campos do `Aluguel`, helper de forma).
- Produces:
  - `FinalizarAluguelRequest(decimal? ValorTotal, string? FormaPagamento = null, bool Recebido = false)`.
  - `record FormaPagamentoRequest([Required] string? FormaPagamento)`.
  - `IAluguelService.ReceberAsync(Guid id, FormaPagamentoRequest request) : Task<Resultado<AluguelResponse>>`
  - `IAluguelService.TrocarFormaPagamentoAsync(Guid id, FormaPagamentoRequest request) : Task<Resultado<AluguelResponse>>`
  - Rotas (com `[AcessoBarraca(OrigemBarraca.Aluguel, "id")]`): `POST api/alugueis/{id}/recebido`, `PUT api/alugueis/{id}/forma-pagamento`.

- [ ] **Step 1: Escrever os testes que falham**

```csharp
[Fact] Finalizar_pago_agora_mantem_valor_total
    // criado PagarNoFim:false, "pix", ValorPago 100, Recebido true; FinalizarAsync(..., new(250m))
    → a.ValorTotal == 100m; a.Status == Finalizado
[Fact] Finalizar_no_fim_com_recebido_grava_forma_e_hora
    // criado no fim; FinalizarAsync(..., new(70m, "cartao", true))
    → a.ValorTotal == 70m; a.FormaPagamento == Cartao; a.PagoEm == a.FinalizadoEm
[Fact] Finalizar_no_fim_pix_sem_recebido_fica_a_receber
    // FinalizarAsync(..., new(70m, "pix", false)) → a.PagoEm == null; a.FormaPagamento == Pix
[Fact] Finalizar_recebido_sem_forma_e_invalido
    // new(70m, null, true) → TipoFalha.Invalido; aluguel continua Ativo
[Fact] Receber_marca_pago_e_forma
    // ativo pago agora, a receber; ReceberAsync(id, new("pix")) → a.PagoEm != null; FormaPagamento == Pix
[Fact] Receber_duas_vezes_mantem_a_primeira_hora
    // ReceberAsync duas vezes ("pix", depois "dinheiro") → Sucesso nas duas; PagoEm igual à primeira; forma == Dinheiro
[Fact] Receber_cancelado_da_conflito
    → TipoFalha.Conflito; PagoEm == null
[Fact] Trocar_forma_nao_mexe_em_pago_em
    // pago agora + recebido em pix; TrocarFormaPagamentoAsync(id, new("dinheiro")) → forma == Dinheiro; PagoEm inalterado
[Fact] Trocar_forma_vale_no_historico_e_nao_em_cancelado
    // finalizado → Sucesso; cancelado → TipoFalha.Conflito
```

- [ ] **Step 2: Rodar e ver falhar**

Run: `dotnet test backend/GpMarket.Api.Tests --filter AluguelServicePagamentoTests`
Expected: erro de compilação (métodos/params inexistentes).

- [ ] **Step 3: Implementar**

`FinalizarAsync`: valida forma (se veio) e `Recebido` exige forma **antes** de mudar o status; se `!PagarNoFim` mantém `ValorTotal` como está, senão regra atual; grava forma se veio; `Recebido` e `PagoEm` nulo → `PagoEm = agora`. `ReceberAsync`: 404 / cancelado → Conflito `"Aluguel cancelado."`; forma inválida → Invalido; grava forma; `PagoEm ??= agora`; `AtualizadoEm`. `TrocarFormaPagamentoAsync`: igual sem tocar em `PagoEm`. Controller: duas ações que chamam `this.Responder(...)`; finalizar continua aceitando body vazio (`request ?? new FinalizarAluguelRequest(null)`).

- [ ] **Step 4: Rodar todos os testes do backend**

Run: `dotnet test backend/GpMarket.Api.Tests`
Expected: todos PASS.

- [ ] **Step 5: Commit**

```bash
git add backend/GpMarket.Api backend/GpMarket.Api.Tests
git commit -m "Confirma recebimento e troca a forma de pagamento do aluguel"
```

### Task 3: Cliente da API e regras de pagamento no app

**Files:**
- Modify: `mobile/src/api/alugueis.ts`
- Create: `mobile/src/lib/pagamento.ts`, `mobile/src/lib/pagamento.test.ts`

**Interfaces:**
- Consumes: rotas e campos das Tasks 1–2.
- Produces:
  - `type FormaPagamento = 'pix' | 'dinheiro' | 'cartao'`; `Aluguel` ganha `formaPagamento: FormaPagamento | null; pagarNoFim: boolean; pagoEm: string | null`.
  - `NovoAluguel` ganha `pagarNoFim: boolean; formaPagamento: FormaPagamento | null; valorPago: number | null; recebido: boolean`.
  - `alugueisApi.finalizar(id: string, dados: { valorTotal: number | null; formaPagamento?: FormaPagamento | null; recebido?: boolean })` (troca a assinatura; atualizar o único chamador, `FinalizarFolha`).
  - `alugueisApi.receber(id: string, forma: FormaPagamento) : Promise<Aluguel>` → `POST /api/alugueis/{id}/recebido`.
  - `alugueisApi.trocarForma(id: string, forma: FormaPagamento) : Promise<Aluguel>` → `PUT /api/alugueis/{id}/forma-pagamento`.
  - Em `lib/pagamento.ts` (só `import type` de `../api/alugueis`, nada de react-native):
    - `FORMAS: { valor: FormaPagamento; rotulo: string }[]` = Pix, Dinheiro, Cartão (nessa ordem; serve direto ao componente `Escolha`).
    - `nomeForma(f: FormaPagamento): string`.
    - `valorPrimeiroBloco(linhas: { valor: number; quantidade: number }[]): number`.
    - `aReceber(a: Pick<Aluguel, 'status' | 'pagoEm'>): boolean` → `status !== 'cancelado' && pagoEm === null`.
    - `textoPagamento(a: Pick<Aluguel, 'status' | 'pagoEm' | 'formaPagamento' | 'valorTotal' | 'pagarNoFim'>, agora?: number): string`.

- [ ] **Step 1: Escrever os testes que falham** (`node:test`, estilo de `geo.test.ts`)

```ts
test('valorPrimeiroBloco', () => assert.equal(valorPrimeiroBloco([{ valor: 50, quantidade: 2 }, { valor: 15, quantidade: 1 }]), 115));
test('aReceber', () => {
  assert.equal(aReceber({ status: 'ativo', pagoEm: null }), true);
  assert.equal(aReceber({ status: 'finalizado', pagoEm: '2026-12-15T12:00:00Z' }), false);
  assert.equal(aReceber({ status: 'cancelado', pagoEm: null }), false);
});
test('textoPagamento', () => {
  // pago: "Pago R$ 100,00 no Pix" (com o "às HH:MM" de horario() se for o caso de reaproveitar)
  // ativo, pagar no fim, sem pago: "Paga no fim"
  // ativo, pagar agora, sem pago: "A receber R$ 100,00 no Pix"
  // finalizado sem forma (aluguel antigo) e pago: "Pago R$ 70,00"
});
```
O implementador fixa as strings exatas nos asserts seguindo esses quatro casos; formas: "no Pix", "em dinheiro", "no cartão".

- [ ] **Step 2: Rodar e ver falhar**

Run: `cd mobile && npm test`
Expected: FAIL (`pagamento.ts` não existe).

- [ ] **Step 3: Implementar `lib/pagamento.ts` e os tipos/métodos de `api/alugueis.ts`; ajustar a chamada de `finalizar` em `FinalizarFolha` para `{ valorTotal: numero }`.**

- [ ] **Step 4: Verificar**

Run: `cd mobile && npm test && npm run typecheck`
Expected: testes PASS, typecheck sem erros.

- [ ] **Step 5: Commit**

```bash
git add mobile/src/api/alugueis.ts mobile/src/lib/pagamento.ts mobile/src/lib/pagamento.test.ts mobile/src/features/aluguel/FinalizarFolha.tsx
git commit -m "Tipos e regras de pagamento do aluguel no app"
```

### Task 4: Novo aluguel cobra na hora (e Pix com "Recebi")

**Files:**
- Modify: `mobile/src/app/aluguel/novo.tsx`, `mobile/src/app/aluguel/[id]/pix.tsx`

**Interfaces:**
- Consumes: Task 3 (`FORMAS`, `valorPrimeiroBloco`, `alugueisApi.criar/receber`).
- Produces: tela Pix aceita params `{ id: string; receber?: '1'; seguir?: 'qr' }`.

- [ ] **Step 1: `novo.tsx` — seção "Pagamento"** acima de "Cliente": `Escolha` Agora/No fim (padrão `agora`), `Escolha` com `FORMAS` (padrão `pix`), e em "Agora" um `Campo` "Valor cobrado agora" (R$) começando no `valorPrimeiroBloco` das escolhas (o mesmo `total` que já existe) e que acompanha o total enquanto o dono não editar. Botão do rodapé:
  - Agora + Pix: "Começar e cobrar no Pix" → `criar` com `recebido: false` → `router.replace` para `/aluguel/[id]/pix` com `receber: '1', seguir: 'qr'`.
  - Agora + Dinheiro/Cartão: "Recebi R$ X · Começar" → `criar` com `recebido: true` → QR do cliente (como hoje).
  - No fim: "Começar aluguel" → `criar` com `pagarNoFim: true, valorPago: null, recebido: false` → QR.
  - Valor inválido em "Agora" bloqueia com a mesma ajuda de erro dos outros campos.

- [ ] **Step 2: `pix.tsx` — modo receber.** Com `receber === '1'` e `aluguel.pagoEm === null`: rodapé troca "Pronto" por "Recebi {reais(valor)}" (escuro, chama `alugueisApi.receber(id, 'pix')`) e "Ainda não caiu" (contorno). Os dois seguem: `seguir === 'qr'` → `router.replace` para o QR; senão `router.back()`. Erro da API aparece com `Aviso`. Sem `receber`, a tela continua como hoje.

- [ ] **Step 3: Verificar**

Run: `cd mobile && npm run typecheck && npm run lint`
Expected: sem erros. Manual (Expo Go, ver [[teste-expo-go-wsl]]): criar aluguel Pix → QR do Pix → "Recebi" → QR do cliente; criar em dinheiro → vai direto ao QR do cliente; criar "No fim" → como antes.

- [ ] **Step 4: Commit**

```bash
git add mobile/src/app/aluguel/novo.tsx "mobile/src/app/aluguel/[id]/pix.tsx"
git commit -m "Novo aluguel cobra na hora por padrão, com Pix confirmado pelo dono"
```

### Task 5: Encerrar e tela do aluguel com pagamento

**Files:**
- Modify: `mobile/src/features/aluguel/FinalizarFolha.tsx`, `mobile/src/app/aluguel/[id]/index.tsx`

**Interfaces:**
- Consumes: Task 3 (`textoPagamento`, `aReceber`, `FORMAS`, `finalizar/receber/trocarForma`); Task 4 (params da tela Pix).

- [ ] **Step 1: `FinalizarFolha`** em três casos:
  - **Já pago** (`pagoEm`): título "Encerrar"; mostra "Já pago {reais(valorTotal)} {forma}"; se `calculado > valorTotal`, nota "Pela tabela daria {reais(calculado)}."; botão "Encerrar" → `finalizar(id, { valorTotal: null })`.
  - **Pago agora, não confirmado** (`!pagarNoFim && !pagoEm`): valor fixo = `valorTotal` (sem campo), `Escolha` de forma (começa na do aluguel), botão como abaixo.
  - **No fim**: como hoje (valor editável) + `Escolha` de forma (começa na do aluguel ou Pix).
  - Botão nos dois últimos: Pix → "Cobrar {valor} no Pix" (`recebido: false`); Dinheiro/Cartão → "Recebi {valor}" (`recebido: true`).
- [ ] **Step 2: `index.tsx`**
  - `finalizado(a)`: se `a.pagoEm` → `router.back()`; senão `router.replace` para Pix com `receber: '1'` (sem `seguir`).
  - Bloco de pagamento junto do valor: `textoPagamento(aluguel)`; se `aReceber` e não for "no fim" ativo, botão "Recebi" (abre Pix com `receber: '1'` se a forma for Pix, senão chama `receber` direto); link "Trocar forma" abre uma `Folha` com `Escolha` de `FORMAS` → `trocarForma`, válido também no histórico.
  - O botão "Cobrar com Pix" do histórico só aparece com `aReceber(aluguel)` e passa `receber: '1'`.
- [ ] **Step 3: Verificar**

Run: `cd mobile && npm run typecheck && npm run lint`
Expected: sem erros. Manual: encerrar aluguel já pago (só fecha e volta); "no fim" em dinheiro (Recebi e volta); "no fim" em Pix (QR → Recebi); trocar forma no histórico.

- [ ] **Step 4: Commit**

```bash
git add mobile/src/features/aluguel/FinalizarFolha.tsx "mobile/src/app/aluguel/[id]/index.tsx"
git commit -m "Encerrar respeita o pagamento feito e a tela do aluguel mostra como foi pago"
```

### Task 6: Selo "A receber" na lista de ativos e no histórico

**Files:**
- Modify: `mobile/src/features/aluguel/FichaAluguel.tsx`, `mobile/src/app/barraca/[id]/historico.tsx`

**Interfaces:**
- Consumes: Task 3 (`aReceber`, `nomeForma`).

- [ ] **Step 1: `FichaAluguel`:** com `aReceber(aluguel)` mostra o selo "A receber" (texto `colors.sinal`, fonte forte), também no `accessibilityLabel`; para ativo "no fim", o selo diz "Paga no fim" em `colors.tintaSuave` (o dono sabe que é esperado). Aluguel pago: nada novo.
- [ ] **Step 2: `historico.tsx`:** abaixo do valor, `nomeForma(formaPagamento)` quando houver; com `aReceber` mostra "A receber" em `colors.sinal` no lugar da forma. O total do dia não muda.
- [ ] **Step 3: Verificar**

Run: `cd mobile && npm test && npm run typecheck && npm run lint`
Expected: tudo PASS/sem erros. Manual: lista com um aluguel pago, um a receber e um "no fim"; histórico com aluguel antigo (sem forma, pago) sem selo.

- [ ] **Step 4: Commit**

```bash
git add mobile/src/features/aluguel/FichaAluguel.tsx "mobile/src/app/barraca/[id]/historico.tsx"
git commit -m "Mostra quem ainda não pagou na lista e no histórico"
```

### Task 7: Faixa "encerrados sem receber" na tela principal

Pedido do usuário depois do plano: aluguel encerrado sem cobrar some da lista de ativos; a tela principal da barraca precisa avisar.

**Files:**
- Modify: `backend/GpMarket.Api/Repositories/IAluguelRepository.cs`, `backend/GpMarket.Api/Repositories/AluguelRepository.cs`, `backend/GpMarket.Api.Tests/Fakes/FakeAluguelRepository.cs`, `backend/GpMarket.Api/Services/IAluguelService.cs`, `backend/GpMarket.Api/Services/AluguelService.cs`, `backend/GpMarket.Api/Controllers/AlugueisController.cs`, `mobile/src/api/alugueis.ts`, `mobile/src/app/barraca/[id]/index.tsx`
- Create: `mobile/src/app/aluguel/a-receber.tsx`
- Test: `backend/GpMarket.Api.Tests/AluguelServicePagamentoTests.cs`

**Interfaces:**
- Consumes: Tasks 1–3, 5 (tela do aluguel com "Recebi"), 6 (`FichaAluguel`/linha do histórico como referência visual).
- Produces:
  - `IAluguelRepository.ListarEncerradosAReceberAsync(Guid barracaId, DateTime desde) : Task<List<Aluguel>>` — `Status == Finalizado && PagoEm == null && FinalizadoEm >= desde`, com itens, mais recente primeiro.
  - `IAluguelService.ListarEncerradosAReceberAsync(Guid barracaId) : Task<Resultado<List<AluguelResponse>>>` — janela fixa de 7 dias (`DateTime.UtcNow.AddDays(-7)`); barraca inexistente → NaoEncontrado.
  - Rota `GET api/barracas/{barracaId}/alugueis/a-receber` com `[AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]`.
  - `alugueisApi.encerradosAReceber(barracaId: string) : Promise<Aluguel[]>`.
  - Tela `/aluguel/a-receber` com param `{ barracaId: string }`.

- [ ] **Step 1: Testes que falham**

```csharp
[Fact] Encerrados_a_receber_lista_so_finalizados_sem_pagamento_dos_ultimos_7_dias
    // no fake: finalizado sem PagoEm há 1 dia (entra), há 8 dias (fica fora), finalizado pago (fora),
    // ativo sem PagoEm (fora), cancelado (fora)
    → só o primeiro
```

- [ ] **Step 2: Rodar e ver falhar** — `dotnet test backend/GpMarket.Api.Tests --filter Encerrados_a_receber` → erro de compilação.

- [ ] **Step 3: Implementar repositório (EF + fake), service e rota.**

- [ ] **Step 4: Rodar todos os testes do backend** — `dotnet test backend/GpMarket.Api.Tests` → PASS.

- [ ] **Step 5: App.** Em `barraca/[id]/index.tsx`, junto da carga dos ativos, busca `encerradosAReceber`; se houver algum, mostra acima da lista uma faixa tocável em `colors.sinal`: "{n} encerrado(s) sem receber · {reais(soma de valorTotal)}" → `router.push('/aluguel/a-receber', { barracaId })`. Sem nenhum, a faixa não aparece. A tela `a-receber.tsx` (usa `Tela`, `usePuxarParaAtualizar`) lista nome do cliente, horário de encerramento, valor e forma; tocar abre `/aluguel/[id]`, onde está o "Recebi" (Task 5). Recarrega ao voltar ao foco; lista vazia → "Tudo recebido." 

- [ ] **Step 6: Verificar** — `cd mobile && npm test && npm run typecheck && npm run lint` sem erros. Manual: encerrar "no fim" em Pix e sair em "Ainda não caiu" → faixa aparece com 1 → abrir → Recebi → faixa some.

- [ ] **Step 7: Commit**

```bash
git add backend mobile/src/api/alugueis.ts "mobile/src/app/barraca/[id]/index.tsx" mobile/src/app/aluguel/a-receber.tsx
git commit -m "Avisa na tela principal os aluguéis encerrados sem receber"
```
