# Localização do cliente opcional — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** O admin liga/desliga, por barraca, a localização do cliente; desligada, o app e a página do cliente escondem tudo de localização, mas o link/QR continua para o cliente pedir o encerramento.

**Architecture:** Coluna `barracas.localizacao_cliente` (Flyway V10), editada só pelo `BarracaAdminRequest`, exposta em `BarracaResponse`, `BarracaAdminResponse` e `AluguelPublicoResponse`. O servidor recusa `PUT …/localizacao` quando desligada. O app lê o valor da barraca (contexto na tela da barraca; `barracasApi.obter` nas telas de aluguel e QR); textos do QR ficam numa função pura testada.

**Tech Stack:** ASP.NET Core + EF Core + PostgreSQL/Flyway (xUnit com fakes); JS puro em `wwwroot`; Expo Router / React Native (TypeScript, `node --test`).

**Spec:** `docs/superpowers/specs/2026-12-15-localizacao-opcional-design.md`

## Global Constraints

- Backend segue Controller → Service → Repository; regras no Service.
- Coluna: `localizacao_cliente boolean NOT NULL`; barracas existentes = `true`; padrão para novas = `false`.
- Só o admin muda o valor: o campo fica em `BarracaAdminRequest` (não em `BarracaRequest`); o `PUT /api/barracas/{id}` do dono nunca o altera.
- `BarracaAdminRequest.LocalizacaoCliente` é `bool?`: nulo ao criar → `false`; nulo ao atualizar → mantém o atual.
- Com a localização ligada, tudo segue exatamente como hoje (textos, fluxos, consulta do QR).
- Link/QR continua existindo com a localização desligada; criar aluguel continua abrindo o QR (Pix na hora passa pela tela do Pix antes, como hoje).
- Rótulo no painel admin: "Localização do cliente".
- Texto do QR desligado: "Ele aponta a câmera do celular e abre o aluguel. Quando for embora, pode pedir pra encerrar por lá."

## Review Focus

1. Link antigo (QR mostrado antes do admin desligar) tenta enviar localização → servidor recusa com 409 e mensagem clara; página não quebra. Teste: `RegistrarLocalizacao_com_localizacao_desligada_da_conflito` (Task 1).
2. Dono salva a barraca pelo app depois do admin ligar → não pode desligar de volta. Teste: `Atualizar_pelo_dono_nao_muda_localizacao_cliente` (Task 1).
3. Admin edita outro campo e o front manda sem `localizacaoCliente` → mantém. Teste: `Atualizar_admin_sem_campo_mantem_localizacao` (Task 1).
4. Barraca nova sem o campo nasce desligada. Teste: `Criar_admin_sem_campo_nasce_desligada` (Task 1).
5. Tela do aluguel/QR antes da barraca carregar (ou falha ao buscar) → não pisca o bloco de localização como "não enviou" para quem não tem o recurso; mostrar bloco só quando `localizacaoCliente === true`. Coberto por `textosQr` (Task 4) e revisão manual.

---

### Task 1: Backend — coluna, DTOs, regra de envio

**Files:**
- Create: `database/migrations/V10__adiciona_localizacao_cliente_na_barraca.sql`
- Modify: `backend/GpMarket.Api/Models/Barraca.cs`, `backend/GpMarket.Api/Data/AppDbContext.cs`, `backend/GpMarket.Api/Dtos/AdminDtos.cs`, `backend/GpMarket.Api/Dtos/BarracaDtos.cs`, `backend/GpMarket.Api/Dtos/AluguelDtos.cs`, `backend/GpMarket.Api/Services/Admin/BarracaAdminService.cs`, `backend/GpMarket.Api/Services/BarracaService.cs`, `backend/GpMarket.Api/Services/AluguelService.cs`
- Test: `backend/GpMarket.Api.Tests/BarracaAdminServiceTests.cs`, `backend/GpMarket.Api.Tests/AluguelServicePedidoEncerramentoTests.cs` (ou novo `AluguelServiceLocalizacaoTests.cs`), teste do `BarracaService` existente se houver (senão `BarracaServiceTests.cs` novo)

**Interfaces:**
- Produces (JSON camelCase): `localizacaoCliente: boolean` em `BarracaResponse` e `BarracaAdminResponse`; `localizacaoAtiva: boolean` em `AluguelPublicoResponse`; request admin aceita `localizacaoCliente?: boolean | null` no nível de cima (ao lado de `donoId`, `ajudanteIds`).

- [ ] **Step 1: Migration V10**

```sql
ALTER TABLE barracas ADD COLUMN localizacao_cliente boolean NOT NULL DEFAULT true;
ALTER TABLE barracas ALTER COLUMN localizacao_cliente SET DEFAULT false;
```

- [ ] **Step 2: Testes que falham**
  - `Criar_admin_sem_campo_nasce_desligada`: `CriarAsync` com `LocalizacaoCliente = null` → `resp.LocalizacaoCliente == false`.
  - `Criar_admin_com_campo_true_liga`: → `true`.
  - `Atualizar_admin_sem_campo_mantem_localizacao`: barraca com `true`, `AtualizarAsync` com `null` → continua `true`.
  - `Atualizar_admin_com_false_desliga`: → `false`.
  - `Atualizar_pelo_dono_nao_muda_localizacao_cliente`: barraca com `true`, `BarracaService.AtualizarAsync` (rota do dono) → continua `true`.
  - `ObterPublico_informa_localizacao_ativa`: barraca `false` → `LocalizacaoAtiva == false`; `true` → `true`.
  - `RegistrarLocalizacao_com_localizacao_desligada_da_conflito`: barraca `false` → `TipoFalha.Conflito`, mensagem "Esta barraca não usa a localização do cliente.", aluguel sem `Latitude`.
  - `RegistrarLocalizacao_com_localizacao_ligada_grava` (já pode existir; manter passando).

- [ ] **Step 3: Rodar e ver falhar** — `cd backend && dotnet test` → falha de compilação/asserts dos novos testes.

- [ ] **Step 4: Implementar**
  - `Barraca.LocalizacaoCliente` (`bool`, default C# `false`); mapping `localizacao_cliente` com `HasDefaultValue(false)` no `AppDbContext`, no mesmo estilo de `Ativa`.
  - `BarracaAdminRequest(..., List<Guid> AjudanteIds, bool? LocalizacaoCliente = null)`; em `BarracaAdminService.CriarAsync`/`AtualizarAsync`: `if (r.LocalizacaoCliente is { } l) barraca.LocalizacaoCliente = l;` (ao criar, `null` já deixa `false`).
  - Acrescentar `bool LocalizacaoCliente` em `BarracaAdminResponse` e `BarracaResponse` (e nos `ToResponse`). `BarracaService.Aplicar` não toca no campo.
  - `AluguelPublicoResponse` ganha `bool LocalizacaoAtiva` (depois de `Status`); `ObterPublicoAsync` preenche com `aluguel.Barraca!.LocalizacaoCliente`.
  - `RegistrarLocalizacaoAsync`: depois de achar o aluguel ativo, se `!aluguel.Barraca!.LocalizacaoCliente` → `Resultado<bool>.Erro(TipoFalha.Conflito, "Esta barraca não usa a localização do cliente.")`. Fakes precisam devolver o aluguel com `Barraca` preenchida (o repositório real já faz `Include(a => a.Barraca)` em `ObterPorCodigoAcessoAsync`).

- [ ] **Step 5: Rodar** — `cd backend && dotnet test` → todos passam.

- [ ] **Step 6: Commit** — `git commit -m "Localização do cliente opcional por barraca na API"`

---

### Task 2: Painel admin — checkbox

**Files:**
- Modify: `backend/GpMarket.Api/wwwroot/admin/admin.js` (formulário da barraca, ~linhas 280–325; tabela ~linha 249)

**Interfaces:**
- Consumes: `localizacaoCliente` na resposta e no request admin (Task 1).

- [ ] **Step 1:** No formulário, checkbox `id: 'b-localizacao'`, rótulo "Localização do cliente", no mesmo padrão do `b-ativa` (`el('label', { classe: 'marca' }, …)`), logo depois de "Ativa". Valor inicial: `b ? b.localizacaoCliente : false`.
- [ ] **Step 2:** No objeto enviado, `localizacaoCliente: localizacao.checked` no nível de cima (ao lado de `donoId` e `ajudanteIds`, não dentro de `barraca`).
- [ ] **Step 3:** Na lista de barracas, coluna "Localização" com `✓` / `não`, igual à coluna "Ativa" (cabeçalho incluído).
- [ ] **Step 4: Verificar** — `node --check backend/GpMarket.Api/wwwroot/admin/admin.js` sem erro; com a API local (`dotnet run`), abrir `/admin`, criar barraca (vem desmarcado), marcar, salvar, reabrir (vem marcado).
- [ ] **Step 5: Commit** — `git commit -m "Painel admin liga a localização do cliente por barraca"`

---

### Task 3: Página do cliente

**Files:**
- Modify: `backend/GpMarket.Api/wwwroot/cliente/pagina.js`

**Interfaces:**
- Consumes: `localizacaoAtiva` em `AluguelPublicoResponse` (Task 1).

- [ ] **Step 1:** Em `desenhar(a)`: se `a.localizacaoAtiva === false`, esconder `#pedir` e `#enviado` (ambos `hidden = true`) e não chamar `mostrarEnviado`; senão, como hoje. Nas recargas silenciosas o mesmo vale (é tudo via `desenhar`).
- [ ] **Step 2: Verificar** — `node --check …/pagina.js`; com a API local, abrir `/a/<codigo>` de uma barraca desligada: só resumo e "pedir encerramento"; ligada: igual a hoje.
- [ ] **Step 3: Commit** — `git commit -m "Página do cliente sem localização quando a barraca não usa"`

---

### Task 4: App

**Files:**
- Create: `mobile/src/features/aluguel/textosQr.ts`, `mobile/src/features/aluguel/textosQr.test.ts`
- Modify: `mobile/src/api/barracas.ts`, `mobile/src/app/aluguel/[id]/qr.tsx`, `mobile/src/app/aluguel/[id]/index.tsx`, `mobile/src/features/aluguel/FichaAluguel.tsx`, `mobile/src/app/barraca/[id]/index.tsx`

**Interfaces:**
- Consumes: `localizacaoCliente` em `Barraca` (Task 1).
- Produces: `textosQr(localizacao: boolean): { explicacao: string; mensagem: (link: string) => string }`.

- [ ] **Step 1: Teste que falha (`textosQr.test.ts`)**
  - `textosQr(true).explicacao === 'Ele aponta a câmera do celular, abre o aluguel e envia a localização para você achar o guarda-sol.'`
  - `textosQr(true).mensagem('L')` igual à mensagem atual do `qr.tsx` (com a linha `📍 Toque no link e envie sua localização, assim a gente te acha na areia.`).
  - `textosQr(false).explicacao === 'Ele aponta a câmera do celular e abre o aluguel. Quando for embora, pode pedir pra encerrar por lá.'`
  - `textosQr(false).mensagem('L')` contém `L` e `pedir pra encerrar`, e não contém `localização` nem `📍`.
- [ ] **Step 2:** `cd mobile && npm test` → falha (módulo não existe).
- [ ] **Step 3: Implementar**
  - `textosQr.ts`: textos de ligado copiados do `qr.tsx` atual; desligado: `Oi! Aqui está o seu aluguel na praia 🏖️\n${link}\n\n👋 Quando for embora da praia, é só pedir pra encerrar nessa página!`.
  - `barracas.ts`: `localizacaoCliente: boolean` em `Barraca`; incluir `'localizacaoCliente'` no `Omit` de `BarracaInput` (o dono não envia).
  - `qr.tsx`: buscar `barracasApi.obter(aluguel.barracaId)` uma vez; enquanto não carrega ou se falhar, o valor é `null` e conta como desligada (textos de ligado só quando `=== true`). Com `localizacaoCliente !== true`: textos de `textosQr(false)`, sem o bloco de status, sem a consulta repetida (`setInterval`) e botão "Pronto". Ligada: exatamente como hoje.
  - `aluguel/[id]/index.tsx`: buscar a barraca do aluguel (`barracasApi.obter(aluguel.barracaId)`) junto do carregamento; o bloco do mapa / "não enviou a localização" só aparece com `localizacaoCliente === true`. Ícone do QR continua.
  - `FichaAluguel.tsx`: nova prop `localizacao: boolean`; linha "Localização recebida / ainda não enviou" só com `true`. `barraca/[id]/index.tsx` passa `barraca.localizacaoCliente` (de `useBarraca()`).
- [ ] **Step 4: Verificar** — `cd mobile && npm test && npm run typecheck && npm run lint` → testes passam, typecheck limpo, lint só com os 9 erros antigos (react-hooks/set-state-in-effect) e nenhum novo.
- [ ] **Step 5: Commit** — `git commit -m "App esconde a localização quando a barraca não usa"`
