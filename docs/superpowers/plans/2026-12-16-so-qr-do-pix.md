# Só o QR do Pix, com "Cliente #07" — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Criar o aluguel leva direto ao QR do Pix com "Cliente #07"; o WhatsApp do cliente só é digitado na tela do Pix; a página do cliente sai do app.

**Architecture:** Nova coluna `numero_do_dia` preenchida no `CriarAsync` (o repositório numera e tenta de novo se o índice único barrar). Novo endpoint para salvar o telefone do cliente. No app, o título do aluguel passa a ser o número; a tela do Pix ganha o envio pelo WhatsApp com campo de celular; QR do cliente e localização saem.

**Tech Stack:** ASP.NET Core + EF Core (Npgsql), Flyway, xUnit; Expo/React Native, `node --test`.

**Spec:** `docs/superpowers/specs/2026-12-16-so-qr-do-pix-design.md`

## Global Constraints

- Migration `V12__adiciona_numero_do_dia_no_aluguel.sql`; campo aprovado pelo usuário: `numero_do_dia smallint null`, índice único `(barraca_id, ((iniciado_em AT TIME ZONE 'America/Sao_Paulo')::date), numero_do_dia)`.
- Dia de Brasília: `EstoqueDoDia.InicioDeHojeUtc(agoraUtc)`.
- Rótulo: `Cliente #07` (2 dígitos, `#10` em diante sem zero); com nome: `Cliente #07 · João`.
- Backend: Controller → Service → Repository. Endpoint novo com `[AcessoBarraca(OrigemBarraca.Aluguel, "id")]`.
- Página do cliente e endpoints públicos ficam no servidor, sem mudança.

## Review Focus

- Virada do dia: aluguel às 23h50 de Brasília (02h50 UTC do dia seguinte) ainda conta no dia anterior — teste na Task 1.
- Dois ajudantes criando ao mesmo tempo: o índice barra o repetido e o segundo recebe o número seguinte — verificação com Postgres real na Task 1.
- Cancelado no meio do dia: o número não volta — teste na Task 1.
- Telefone apagado (campo vazio) no envio pelo WhatsApp: botão desabilitado; endpoint com vazio grava null — testes nas Tasks 2 e 4.
- Aluguel antigo sem número: o título segue nome ou itens — teste na Task 3.

---

### Task 1: Número do dia no aluguel

**Files:**
- Create: `database/migrations/V12__adiciona_numero_do_dia_no_aluguel.sql`
- Modify: `backend/GpMarket.Api/Models/Aluguel.cs`, `Data/AppDbContext.cs` (coluna `numero_do_dia`)
- Modify: `Repositories/IAluguelRepository.cs`, `Repositories/AluguelRepository.cs`, `Tests/Fakes/FakeAluguelRepository.cs`
- Modify: `Services/AluguelService.cs` (`CriarAsync`, `ToResponse`), `Dtos/AluguelDtos.cs` (`AluguelResponse.NumeroDoDia`)
- Create: `backend/GpMarket.Api.Tests/AluguelServiceNumeroDoDiaTests.cs`

**Interfaces:**
- Produces: `Aluguel.NumeroDoDia` (`short?`); `AluguelResponse.NumeroDoDia` (`int?`, JSON `numeroDoDia`).
- Produces: `Task AdicionarNumeradoAsync(Aluguel aluguel, DateTime inicioDoDiaUtc)` no repositório, no lugar de `AdicionarAsync` dentro do `CriarAsync`: número = maior `NumeroDoDia` da barraca com `IniciadoEm >= inicioDoDiaUtc` (todos os status) + 1; com violação de unicidade (`PostgresException.SqlState == "23505"` no índice `ux_alugueis_numero_do_dia`), recalcula e tenta de novo, até 5 vezes.

- [ ] **Step 1: Testes que falham** (pelo `CriarAsync` com o fake, que implementa a mesma regra em memória)
  - `Primeiro_do_dia_e_1_e_os_seguintes_somam` → 1, 2, 3.
  - `Outra_barraca_tem_contagem_propria` → 1.
  - `Conta_cancelados` → com #1 cancelado, o próximo é 2.
  - `Aluguel_de_ontem_nao_conta` → com um aluguel `IniciadoEm = InicioDeHojeUtc(agora).AddMinutes(-10)` e número 5, o novo é 1.
  - `Inicio_do_dia_e_o_de_Brasilia` → `EstoqueDoDia.InicioDeHojeUtc(2026-12-17T02:50Z) == 2026-12-16T03:00Z`.
  - `Resposta_traz_o_numero` → `r.Valor!.NumeroDoDia == 1`.
- [ ] **Step 2:** `dotnet test --filter AluguelServiceNumeroDoDiaTests` → FAIL (não compila).
- [ ] **Step 3:** Migration, modelo, repositório real e fake, serviço e DTO.
- [ ] **Step 4:** `dotnet test` → tudo PASS.
- [ ] **Step 5: Postgres real** — subir um Postgres 17 temporário na porta 5433, rodar o Flyway com `database/migrations` e conferir: a migration aplica; dois `INSERT` com o mesmo `(barraca, dia, numero)` dão 23505. Derrubar o container no fim.
- [ ] **Step 6:** Commit `Aluguel ganha o número do dia`.

### Task 2: Salvar o telefone do cliente

**Files:** `Controllers/AlugueisController.cs`, `Services/IAluguelService.cs`, `Services/AluguelService.cs`, `Dtos/AluguelDtos.cs`, Test `AluguelServiceTelefoneTests.cs`

**Interfaces:**
- Produces: `PUT api/alugueis/{id}/cliente-telefone`, corpo `ClienteTelefoneRequest(string? ClienteTelefone)` com `[MaxLength(20)]`; `Task<Resultado<AluguelResponse>> TrocarTelefoneClienteAsync(Guid id, ClienteTelefoneRequest request)`; vazio/espaços → null; aluguel inexistente → `NaoEncontrado`.

- [ ] Testes: grava `"(21) 99999-0000"`; `"  "` grava null; id inexistente → `TipoFalha.NaoEncontrado`. RED → implementar → `dotnet test` PASS → commit `Dono salva o celular do cliente no aluguel`.

### Task 3: Título "Cliente #07" e novo aluguel sem cliente

**Files:** `mobile/src/api/alugueis.ts` (`numeroDoDia: number | null`, `trocarTelefone`), `mobile/src/features/aluguel/FichaAluguel.tsx` (`nomeDoAluguel`), Create `mobile/src/features/aluguel/nomeDoAluguel.test.ts`, `mobile/src/app/aluguel/novo.tsx`

**Interfaces:**
- Produces: `nomeDoAluguel(a: Pick<Aluguel, 'clienteNome' | 'itens' | 'numeroDoDia'>): string`; `alugueisApi.trocarTelefone(id: string, telefone: string | null): Promise<Aluguel>`.

- [ ] Teste: `{numeroDoDia: 7, clienteNome: null}` → `'Cliente #07'`; `{numeroDoDia: 12, clienteNome: 'João'}` → `'Cliente #12 · João'`; `{numeroDoDia: null, clienteNome: 'João'}` → `'João'`; `{numeroDoDia: null, clienteNome: null, itens: [2 Cadeira]}` → `'2 Cadeira'`. (Se importar o `.tsx` atrapalhar o `node --test`, mover `resumoItens`/`nomeDoAluguel` para `src/lib/nomeAluguel.ts` e reexportar.)
- [ ] `novo.tsx`: tirar a seção do cliente, os estados `cliente`/`telefone`/`anotar` e os estilos; criar com `clienteNome: null, clienteTelefone: null`. Navegação: Pix agora → `router.replace('/aluguel/[id]/pix', { id, receber: '1' })`; o resto → `router.back()`.
- [ ] Ficha: com número, o rodapé volta a mostrar os itens (o título não é mais os itens).
- [ ] `npx tsc --noEmit && npm test` → PASS → commit `Aluguel aparece como Cliente #07 e nasce sem nome`.

### Task 4: WhatsApp com o celular na tela do Pix

**Files:** `mobile/src/app/aluguel/[id]/pix.tsx`

- [ ] Em cima do valor: `Cliente #07` (com `nomeDoAluguel`).
- [ ] O botão de envio vira "Enviar pelo WhatsApp". Tocando, some o QR e aparece um `Campo` "Celular do cliente" (`keyboardType="phone-pad"`, `autoFocus`, já preenchido com `clienteTelefone`), o botão "Abrir WhatsApp" (desabilitado sem dígitos) e "Voltar ao QR". "Abrir WhatsApp" chama `alugueisApi.trocarTelefone`, depois `abrirWhatsApp(numero, mensagem())`; se salvar falhar, abre o WhatsApp mesmo assim e não mostra erro.
- [ ] Some o `Share` ("Enviar Pix por mensagem") e o parâmetro `seguir`; `seguirAdiante` vira `router.back()`.
- [ ] `KeyboardAvoidingView` para o teclado não cobrir o campo.
- [ ] `npx tsc --noEmit && npm test` → PASS → commit `Tela do Pix envia pelo WhatsApp com o celular digitado na hora`.

### Task 5: Tirar a página do cliente do app

**Files:** Delete `mobile/src/app/aluguel/[id]/qr.tsx`, `mobile/src/features/aluguel/textosQr.ts` (e teste, se houver); Modify `mobile/src/app/aluguel/[id]/index.tsx` (sem `IconeAcao` do QR, sem `usaLocal`/mapa/bloco de localização), `mobile/src/app/barraca/[id]/index.tsx` (`localizacao={false}` → remover a prop e a linha da ficha), `FichaAluguel.tsx` (sem a linha de localização). `MapaAteCliente` e afins ficam se ainda forem usados em outro lugar; se ficarem órfãos, apagar.

- [ ] `grep -rn "aluguel/\[id\]/qr\|textosQr\|MapaAteCliente\|localizacaoCliente" mobile/src` → só sobra o tipo em `api/barracas.ts`.
- [ ] `npx tsc --noEmit && npm test` → PASS → commit `App deixa de usar a página do cliente`.

---

Depois: deploy do backend (`deploy/deploy.sh`) — a migration V12 roda no deploy — e teste no iPhone contra produção.
