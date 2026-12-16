# QR único com pagamento na página do cliente — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** O dono mostra um QR só; a página do cliente cobra o Pix (copia e cola) e abre o WhatsApp da barraca para o comprovante.

**Architecture:** O backend passa a gerar o Pix copia e cola e devolve um bloco `pagamento` na resposta pública do aluguel (sem endpoint novo). A página estática `wwwroot/cliente` desenha esse bloco. No app, Pix "agora" vai direto ao QR do cliente, que ganha "Recebi", "Mostrar QR do Pix" e "Pular".

**Tech Stack:** ASP.NET Core (C#, xUnit), HTML/JS puro em `wwwroot/cliente`, Expo/React Native (TypeScript, `node --test`), `expo-secure-store`.

**Spec:** `docs/superpowers/specs/2026-12-16-qr-unico-pagamento-design.md`

## Global Constraints

- Sem migration: usa `ValorTotal`, `FormaPagamento`, `PagarNoFim`, `PagoEm` do aluguel e `Telefone`, `Cidade`, `PixChave` da barraca.
- A página nunca marca como pago; o "Recebi" é só do dono.
- A resposta pública continua sem nome e telefone do cliente.
- Backend: Controller → Service → Repository. Nada de lógica no controller.
- Textos da página: "Copiar Pix", "Enviar comprovante no WhatsApp", "Mostre o comprovante na barraca", "Pague R$ X na barraca", "Pago R$ X ✓".
- Mensagem do WhatsApp: `Olá! Paguei o Pix de R$ 30,00 do aluguel (2 cadeiras, 1 guarda-sol) na {Barraca}. Segue o comprovante.`
- Commits em português, um por task.

## Review Focus

- Barraca com Pix mas sem telefone (ou telefone só com lixo, ex. "-"): `WhatsAppBarraca` null e a página mostra "Mostre o comprovante na barraca" — teste na Task 2.
- Aluguel Pix "agora" sem chave cadastrada: situação `pagar_pix` com `PixCopiaECola` null; a página não mostra "Copiar Pix", mas mostra o WhatsApp — teste na Task 2.
- `ValorTotal` null ou 0: `pagamento` null, a página não mostra cobrança — teste na Task 2.
- Nome da barraca/cidade com acento e longos: copia e cola idêntico ao do app (truncamento e ASCII) — teste na Task 1 com o segundo exemplo.
- O dono confirma "Recebi" enquanto o cliente está na página: a recarga automática troca a cobrança por "Pago" sem apagar o que o cliente está fazendo — verificação manual na Task 3.

---

### Task 1: Pix copia e cola no backend

**Files:**
- Create: `backend/GpMarket.Api/Services/PixCopiaECola.cs`
- Create: `backend/GpMarket.Api.Tests/PixCopiaEColaTests.cs`
- Create: `mobile/src/lib/pix.test.ts`

**Interfaces:**
- Produces: `public static class PixCopiaECola { public static string Gerar(string chave, decimal valor, string nome, string cidade, string? identificador); }` — mesmo algoritmo de `mobile/src/lib/pix.ts` (campos EMV, nome até 25 e cidade até 15 em ASCII maiúsculo, txid só alfanumérico até 25 ou `***`, CRC16-CCITT-FALSE em hexa maiúsculo). Valor com ponto e 2 casas (`CultureInfo.InvariantCulture`).

- [ ] **Step 1: Testes que falham** (C# e TS, mesmos exemplos — gerados pelo `pix.ts` atual)

```csharp
[Fact]
public void Gera_igual_ao_app_com_telefone() => Assert.Equal(
    "00020126360014br.gov.bcb.pix0114+5521999990000520400005303986540530.005802BR5913BARRACA DO ZE6014RIO DE JANEIRO62140510ABCDEFGHJK63046AE5",
    PixCopiaECola.Gerar("+5521999990000", 30m, "Barraca do Zé", "Rio de Janeiro", "ABCDEFGHJK"));

[Fact]
public void Corta_nome_e_cidade_e_usa_txid_padrao() => Assert.Equal(
    "00020126330014br.gov.bcb.pix011152998224725520400005303986540512.505802BR5925BARRACA ACAO PRAIA GRANDE6015SAO JOAO DE MER62070503***63042BF9",
    PixCopiaECola.Gerar("52998224725", 12.5m, "Barraca Ação Praia Grande Muito Longa", "São João de Meriti", ""));
```

Em `mobile/src/lib/pix.test.ts`, os mesmos dois casos com `pixCopiaECola({ chave, valor, nome, cidade, identificador })` e `assert.equal`.

- [ ] **Step 2: Rodar e ver falhar**

Run: `cd backend && dotnet test --filter PixCopiaEColaTests`
Expected: FAIL (tipo `PixCopiaECola` não existe). `cd mobile && npm test` passa (trava o comportamento atual do app).

- [ ] **Step 3: Implementar `PixCopiaECola.Gerar`** conforme a interface. Remoção de acento: `Normalize(NormalizationForm.FormD)` e tirar `UnicodeCategory.NonSpacingMark`; depois o mesmo regex do `textoSimples` do app.

- [ ] **Step 4: Rodar e ver passar**

Run: `cd backend && dotnet test --filter PixCopiaEColaTests`
Expected: PASS (2 testes).

- [ ] **Step 5: Commit** — `git commit -m "Backend gera o Pix copia e cola igual ao app"`

---

### Task 2: Bloco de pagamento na resposta pública

**Files:**
- Create: `backend/GpMarket.Api/Services/PagamentoPublico.cs`
- Modify: `backend/GpMarket.Api/Dtos/AluguelDtos.cs` (novo record + campo em `AluguelPublicoResponse`)
- Modify: `backend/GpMarket.Api/Services/AluguelService.cs:275` (`ObterPublicoAsync`)
- Create: `backend/GpMarket.Api.Tests/AluguelServicePagamentoPublicoTests.cs`

**Interfaces:**
- Consumes: `PixCopiaECola.Gerar` (Task 1).
- Produces:
  - `public record PagamentoPublicoResponse(string Situacao, decimal Valor, string? Forma, string? PixCopiaECola, string? WhatsAppBarraca);` — `Situacao` ∈ `"pagar_pix" | "pagar_na_barraca" | "pago"`; `Forma` via `EnumTextos.FormaPagamento`.
  - `AluguelPublicoResponse` ganha o último parâmetro `PagamentoPublicoResponse? Pagamento` (JSON `pagamento`).
  - `public static class PagamentoPublico { public static PagamentoPublicoResponse? Montar(Aluguel aluguel); public static string? NumeroWhatsApp(string? telefone); }`

Regras de `Montar` (nesta ordem): `PagarNoFim` → null; `ValorTotal` null ou ≤ 0 → null; `PagoEm` preenchido → `pago`; `FormaPagamento == Pix` → `pagar_pix` com `PixCopiaECola` (só se a barraca tem `PixChave`; nome `Barraca.Nome`, cidade `Barraca.Cidade`, identificador `CodigoAcesso`) e `WhatsAppBarraca = NumeroWhatsApp(Barraca.Telefone)`; senão → `pagar_na_barraca`. Em `pago` e `pagar_na_barraca`, Pix e WhatsApp vêm null.

`NumeroWhatsApp`: mesmas regras de `mobile/src/lib/whatsapp.ts` (`numeroWhatsApp`); sem dígitos → null.

- [ ] **Step 1: Testes que falham** — no padrão de `AluguelServiceLocalizacaoTests` (`FakeAluguelRepository`, `ObterPublicoAsync(Codigo)`):

```csharp
// Pix agora, não pago, com chave e telefone "(21) 99999-0000"
Assert.Equal("pagar_pix", p.Situacao); Assert.Equal(30m, p.Valor); Assert.Equal("pix", p.Forma);
Assert.StartsWith("000201", p.PixCopiaECola); Assert.Equal("5521999990000", p.WhatsAppBarraca);
// Pix agora sem chave → PixCopiaECola null, WhatsApp presente
// Pix agora, telefone "-" ou null → WhatsAppBarraca null
// Dinheiro agora, não pago → "pagar_na_barraca", Pix e WhatsApp null
// PagoEm preenchido (cartão) → "pago", Forma "cartao", Pix e WhatsApp null
// PagarNoFim = true → Pagamento null
// ValorTotal null e ValorTotal 0 → Pagamento null
// NumeroWhatsApp: "+351 912 345 678" → "351912345678"; "021 99999-0000" → "5521999990000"
```

Nome do teste no padrão da casa, ex.: `ObterPublico_pix_nao_pago_traz_copia_e_cola_e_whatsapp`.

- [ ] **Step 2: Rodar e ver falhar** — `cd backend && dotnet test --filter AluguelServicePagamentoPublicoTests` → FAIL (não compila).

- [ ] **Step 3: Implementar** `PagamentoPublico`, o record e passar `PagamentoPublico.Montar(aluguel)` no `new AluguelPublicoResponse(...)`.

- [ ] **Step 4: Rodar tudo** — `cd backend && dotnet test` → PASS (inclui `SegurancaPublicaTests`, que não pode quebrar).

- [ ] **Step 5: Commit** — `git commit -m "Página do cliente recebe a situação do pagamento"`

---

### Task 3: Página do cliente mostra a cobrança

**Files:**
- Modify: `backend/GpMarket.Api/wwwroot/cliente/index.html` (nova `<div id="pagamento" hidden>` logo depois de `<ul id="itens">`)
- Modify: `backend/GpMarket.Api/wwwroot/cliente/pagina.js` (`desenharPagamento(p, a)` chamada em `desenhar`)
- Modify: `backend/GpMarket.Api/wwwroot/cliente/pagina.css`

**Interfaces:**
- Consumes: `a.pagamento` (Task 2): `{ situacao, valor, forma, pixCopiaECola, whatsAppBarraca }` ou `null`.

Desenho por situação:
- `null` → bloco escondido.
- `pagar_pix` → título com `reais(valor)`; botão "Copiar Pix" (só se `pixCopiaECola`): `navigator.clipboard.writeText`, o texto do botão vira "Copiado ✓" por 3 s; sem clipboard, mostra o código num `<textarea readonly>` selecionado. Dica: "Cole no app do seu banco, na opção Pix copia e cola." Link-botão "Enviar comprovante no WhatsApp" para `https://wa.me/{whatsAppBarraca}?text=` + `encodeURIComponent(mensagem)` com `target="_blank" rel="noopener"`; sem número, o parágrafo "Mostre o comprovante na barraca".
- `pagar_na_barraca` → "Pague {reais(valor)} na barraca".
- `pago` → "Pago {reais(valor)} ✓" e a forma ("no Pix", "em dinheiro", "no cartão").

Mensagem: `` `Olá! Paguei o Pix de ${reais(valor)} do aluguel (${resumo}) na ${barracaNome}. Segue o comprovante.` `` com `resumo` = itens como `"2 cadeiras, 1 guarda-sol"` (`${quantidade} ${nome.toLowerCase()}`, separados por `, `).

A recarga silenciosa (`carregar(true)`) redesenha o bloco; não redesenhar enquanto o texto do botão é "Copiado ✓" não é necessário (some sozinho).

- [ ] **Step 1: Implementar** HTML, JS e CSS (botões no mesmo estilo de `#enviar` e `.secundario`).

- [ ] **Step 2: Verificar no navegador** — subir a API local (`docker compose up` como de costume), criar pelo app/curl um aluguel Pix "agora" sem "Recebi" e abrir `/a/{codigo}` (o `linkCliente`):
  - aparece o valor, "Copiar Pix" copia o mesmo código que a tela do Pix do app mostra;
  - o botão do WhatsApp abre `wa.me/55…?text=Olá!%20Paguei…`;
  - confirmar "Recebi" no app → em até um ciclo de recarga a página mostra "Pago R$ X ✓ no Pix";
  - barraca sem telefone → "Mostre o comprovante na barraca";
  - aluguel em dinheiro não recebido → "Pague R$ X na barraca"; "pagar no fim" → nada.

- [ ] **Step 3: Commit** — `git commit -m "Página do cliente cobra o Pix e abre o WhatsApp da barraca"`

---

### Task 4: Novo aluguel vai direto ao QR e lembra a forma

**Files:**
- Create: `mobile/src/lib/formaLembrada.ts`
- Modify: `mobile/src/app/aluguel/novo.tsx:92-96` e o estado inicial de `forma`

**Interfaces:**
- Produces: `lerUltimaForma(): Promise<FormaPagamento | null>` e `salvarUltimaForma(f: FormaPagamento): Promise<void>` com `expo-secure-store`, chave `ultima_forma_pagamento`, falhando em silêncio na web (como `sessao.ts`). Valor lido que não está em `FORMAS` → null.
- Produces (para a Task 5): a rota `/aluguel/[id]/qr` aceita o parâmetro `receber: '1'`.

- [ ] **Step 1: Implementar `formaLembrada.ts`**; em `novo.tsx`, ler ao montar (se null, fica Pix) e salvar a forma usada depois de criar com sucesso um aluguel "agora".

- [ ] **Step 2: Trocar a navegação** — Pix "agora" passa a ir para `router.replace({ pathname: '/aluguel/[id]/qr', params: { id: novo.id, receber: '1' } })`. Dinheiro/cartão e "no fim" ficam como estão.

- [ ] **Step 3: Verificar** — `cd mobile && npx tsc --noEmit && npm test` → sem erros. No Expo Go: criar em dinheiro, abrir novo aluguel → já vem "Dinheiro".

- [ ] **Step 4: Commit** — `git commit -m "Novo aluguel lembra a forma e no Pix vai direto ao QR"`

---

### Task 5: QR com "Recebi", "Mostrar QR do Pix" e "Pular"

**Files:**
- Modify: `mobile/src/app/aluguel/[id]/qr.tsx`
- Modify: `mobile/src/app/barraca/editar.tsx:167` (ajuda do telefone)

**Interfaces:**
- Consumes: parâmetro `receber: '1'` (Task 4); `alugueisApi.receber(id, 'pix')` (já existe); rota `/aluguel/[id]/pix` com `receber: '1'`, `seguir: 'qr'` (já existe).

- [ ] **Step 1: "Recebi"** — com `receber === '1'` e `aluguel.pagoEm === null`, mostrar acima dos outros botões o `Botao` variante escura `Recebi ${reais(aluguel.valorTotal)}`. Ao tocar: `alugueisApi.receber(id, 'pix')`, vibração `Confirm`, recarrega o aluguel e o botão some. Em erro, `Aviso` com `mensagemDe(e)`.

- [ ] **Step 2: "Mostrar QR do Pix"** — nas mesmas condições, `Botao` variante contorno que faz `router.push({ pathname: '/aluguel/[id]/pix', params: { id, receber: '1' } })` (sem `seguir`: o "Recebi" de lá faz `back` e volta ao QR, que recarrega no foco).

  Confirmar em `pix.tsx` que, sem `seguir`, `seguirAdiante` volta para trás; se não voltar, ajustar só esse caso.

- [ ] **Step 3: "Pular"** — quando a barraca não usa localização (`usaLocal === false`) e `aluguel.pagoEm !== null`, mostrar no topo direito um texto-botão "Pular" que faz `router.back()`. O "Pronto" de baixo continua.

- [ ] **Step 4: Ajuda do telefone da barraca** — em `editar.tsx`, o campo "Telefone (opcional)" ganha `ajuda="É para onde os clientes mandam o comprovante do Pix."`.

- [ ] **Step 5: Verificar no Expo Go** (`--go`, ver memória de teste via WSL):
  - Pix "agora": cai no QR com "Recebi R$ X"; tocar → botão some e a página do cliente mostra "Pago";
  - "Mostrar QR do Pix" → QR do banco; "Recebi" lá → volta ao QR já pago;
  - sair sem confirmar → aluguel fica "A receber";
  - barraca sem localização + dinheiro → "Pular" visível.
  Run: `cd mobile && npx tsc --noEmit && npm test` → sem erros.

- [ ] **Step 6: Commit** — `git commit -m "QR do cliente confirma o Pix e deixa pular"`

---

Depois das 5 tasks: deploy do backend na VPS (`deploy.sh`) antes de publicar o app, porque o app novo depende da página nova.
