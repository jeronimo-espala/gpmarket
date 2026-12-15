# Painel web do dono da barraca — design

Data: 2026-12-15

## Intenção

O dono quer acompanhar a barraca de longe, pelo navegador, sem estar lá e sem depender
do celular de quem está operando. Ele quer ver três coisas: o que está alugado agora (ao vivo),
o que já foi encerrado no dia e o histórico financeiro. Também quer saber **qual ajudante** fez
cada aluguel. Hoje o sistema não guarda isso.

## Objetivos

1. Página web `/painel`, com o mesmo login do app, **só para usuários com papel `dono`**, mostrando
   apenas as barracas de que ele é dono.
2. **Na rua agora:** aluguéis ativos, atualizados sozinhos a cada 30 s.
3. **Encerrados hoje:** finalizados e cancelados no dia.
4. **Financeiro:** totais de um período, por dia, por item, por modalidade e por ajudante,
   com exportação em CSV.
5. **Registrar quem criou e quem encerrou** cada aluguel (migration V8). A API grava isso a partir
   do usuário logado, sem mudança no app.

## Fora do escopo

- Qualquer ação pela web: encerrar, cancelar, editar preço ou barraca. **A página só mostra.**
- Acesso de ajudante ou de admin ao painel.
- Mapa com a posição dos clientes (o app já tem).
- Mostrar o ajudante dentro do app mobile (fica para depois).
- Preencher o ajudante dos aluguéis antigos: eles aparecem como "não registrado".

## O que não pode acontecer

- Um dono ver dados de barraca que não é dele, ou um ajudante entrar no painel.
- Afrouxar a CSP ou carregar script de outro domínio (CDN de gráficos etc.).
- Somar o financeiro no navegador a partir de todos os aluguéis: os totais vêm prontos da API.

## Restrições

- Arquitetura do backend: Controller → Service → Repository (como o resto do projeto).
- Esquema por Flyway (SQL puro em `database/migrations`). Nada de `dotnet ef migrations`.
- A página segue as regras de `/admin`: HTML + JS sem framework, o DOM montado com
  `createElement`/`textContent` (Trusted Types, nada de `innerHTML`), CSS e JS em arquivos
  separados, e a CSP de página de `SegurancaPublica`.
- Datas ficam em UTC no banco. "Dia" para o dono é o dia em **America/Sao_Paulo**.

## Abordagens consideradas

- **A. Página própria `/painel` servida pela API, no molde do `/admin`, com endpoints
  `api/painel/...` que devolvem os totais prontos.** Escolhida. Segue o que já funciona,
  não muda o deploy (o Caddy já repassa tudo para a API) e mantém a CSP.
- B. Versão web do app (Expo web). Descartada: o app não tem `react-native-web`, as telas são
  de celular e seria mais um build e mais um serviço no deploy.
- C. Juntar ao `/admin`. Descartada: mistura as permissões de admin e dono e mostra ao dono uma
  página feita para outra pessoa.

## Design

### 1. Banco — migration `V8__registra_quem_criou_e_encerrou_aluguel.sql`

Campos aprovados pelo usuário:

```sql
ALTER TABLE alugueis
    ADD COLUMN criado_por_id    uuid REFERENCES usuarios (id),
    ADD COLUMN encerrado_por_id uuid REFERENCES usuarios (id);

CREATE INDEX ix_alugueis_barraca_finalizado_em ON alugueis (barraca_id, finalizado_em);
```

- Os dois campos aceitam nulo (aluguéis antigos). Sem `ON DELETE`: usuário não é apagado, só desativado.
- O índice em `(barraca_id, finalizado_em)` serve às consultas por período *(decisão minha)*.
- `Aluguel` ganha `CriadoPorId`, `CriadoPor`, `EncerradoPorId` e `EncerradoPor`, mapeados no `AppDbContext`.

### 2. Gravação de quem fez

- `AluguelService.CriarAsync` grava `CriadoPorId`; `FinalizarAsync` e `CancelarAsync` gravam
  `EncerradoPorId`. Todos usam o usuário logado (`User.UsuarioId()`), que o controller passa ao service.
- As outras ações (desfazer pedido de encerramento etc.) não mudam esses campos.
- Testes cobrindo os três casos.

### 3. API do painel — `PainelController` + `PainelService` + `PainelRepository`

Todas as rotas exigem login com papel `dono`, e a barraca precisa ser do usuário (`barracas.dono_id`).
Barraca alheia ou inexistente: `404`. Papel diferente de `dono`: `403`.
Para isso, reusa `[AcessoBarraca(..., soDono: true)]`, que devolve 404 para quem não tem vínculo,
e `[Authorize(Roles = "dono")]` no controller. Como essa checagem roda antes, admin e ajudante
recebem 403 em qualquer rota do painel *(esclarecido na revisão; a regra de não ver barraca alheia
não muda)*.

| Método | Rota | Devolve |
|---|---|---|
| GET | `/api/painel/barracas` | Barracas de que o usuário é dono: `id`, `nome`, `praia`, `cidade`, `ativa` |
| GET | `/api/painel/barracas/{id}/hoje` | Resumo do dia + na rua + encerrados hoje (abaixo) |
| GET | `/api/painel/barracas/{id}/financeiro?de=AAAA-MM-DD&ate=AAAA-MM-DD` | Totais do período (abaixo) |
| GET | `/api/painel/barracas/{id}/financeiro.csv?de=&ate=` | Um aluguel encerrado por linha, para planilha |

**`/hoje`**, com o dia de hoje em America/Sao_Paulo:
- `resumo`: `recebidoHoje` (soma de `valor_total` dos finalizados hoje), `finalizadosHoje`,
  `canceladosHoje`, `naRua` (quantidade de ativos), `emAndamento` (soma do valor calculado dos ativos
  até agora) e `unidadesNaRua` por item (`nome`, `alugadas`, `total`).
- `naRua[]`: `id`, `iniciadoEm`, `cliente` (nome, se houver), `itens` (resumo: nome, quantidade,
  modalidade), `valorAteAgora`, `encerramentoSolicitadoEm`, `criadoPor` (nome ou null).
  Os pedidos de encerramento vêm primeiro; depois, do mais antigo para o mais novo.
- `encerradosHoje[]`: `id`, `status`, `iniciadoEm`, `finalizadoEm`, `itens`, `valorTotal`,
  `valorCalculado`, `valorTabela` (soma de valor_tabela × quantidade × unidades de tempo, para
  mostrar o desconto), `desconto`, `criadoPor`, `encerradoPor`. Do mais recente para o mais antigo.
- `atualizadoEm`: hora do servidor.

**`/financeiro`** (período pelo dia de encerramento em America/Sao_Paulo, `de` e `ate` inclusivos,
no máximo 366 dias; sem parâmetros, os últimos 30 dias):
- `total`: `recebido`, `alugueis` (finalizados), `cancelados`, `ticketMedio`, `descontos`
  (valor de tabela − cobrado, só quando positivo; ver "Desconto" abaixo).
- `porDia[]`: `data`, `recebido`, `alugueis`. Todos os dias do período aparecem, inclusive os zerados.
- `porItem[]`: `nome`, `unidades`, `recebido`. O valor de um aluguel com vários itens é dividido
  na proporção de `valor_unitario × quantidade` de cada linha *(decisão minha: o valor negociado
  é do aluguel inteiro, não de cada item)*.
- `porModalidade[]`: mesma divisão, agrupada por `hora`, `diaria` e `periodo`.
- `porAjudante[]`: `usuarioId` (null = não registrado), `nome`, `papel`, `alugou` (dos aluguéis
  encerrados no período, quantos ele criou), `recebeu` (soma de `valor_total` dos que ele finalizou),
  `cancelou`. Tudo usa a mesma data de encerramento, para os números baterem com os totais da tela
  *(decisão minha)*.

O dinheiro entra no dia em que o aluguel foi **finalizado**, como no Histórico do app.
Cancelados não somam valor.

**Desconto** (decidido pelo usuário): é medido contra a **tabela**. Valor de tabela =
`CalculoAluguel` aplicado com `valor_tabela` no lugar de `valor_unitario`, com as mesmas datas
(incluindo a parada no pedido de encerramento). Desconto = tabela − cobrado, e vale 0 quando o
cobrado é maior. Assim entram tanto o preço combinado mais baixo no início quanto o valor
negociado no fim. Exemplo: tabela R$ 20/h, combinado R$ 15/h, 2 h, cobrado R$ 25 → desconto R$ 15.
O CSV também traz a coluna "valor de tabela".

**Onde se calcula** *(decisão minha, após a revisão)*: o valor calculado não fica no banco (vem de
`CalculoAluguel`, em C#). Para não duplicar a regra de preço em SQL, o repository busca os aluguéis
encerrados **do período** (no máximo 366 dias de uma barraca) numa projeção enxuta, com datas, itens,
valores e ids de quem criou e encerrou. O service monta todos os totais em C#, reusando
`CalculoAluguel`. Nunca se carrega o histórico inteiro, e o navegador não soma nada.

**CSV**: separador `;`, vírgula decimal e UTF-8 com BOM (abre direto no Excel em pt-BR).
Colunas: data, início, fim, status, itens, valor cobrado, valor calculado, valor de tabela, desconto, criado por, encerrado por.
O telefone do cliente fica de fora.

### 4. Página `/painel` (`wwwroot/painel/index.html`, `painel.js`, `painel.css`)

- `PaginaPainelController` serve `index.html` (igual a `PaginaAdminController`). `/painel` entra em
  `PrefixosPaginas` de `SegurancaPublica` para receber a CSP de página.
- **Login:** mesma tela e mesmo fluxo do admin (`/api/auth/login`). Se o usuário não for `dono`, a página
  avisa "Este painel é só para donos de barraca" e encerra a sessão. O token fica em
  `sessionStorage`, como no admin *(decisão minha: fechar a aba sai)*.
- **Topo:** nome da barraca (seletor, se houver mais de uma; a escolha fica no `localStorage`),
  hora da última atualização e "sair".
- **Aba "Hoje"** (padrão):
  - Cartões: Recebido hoje · Na rua agora · Em andamento (R$) · Encerrados hoje.
  - Ocupação por item: "Guarda-sol 12/20".
  - Tabela **Na rua agora**: início, tempo decorrido (atualizado no navegador a cada minuto),
    itens, cliente, ajudante e valor até agora. Linha em vermelho com "pediu para encerrar às HH:MM".
  - Tabela **Encerrados hoje**: fim, duração, itens, ajudante (alugou / encerrou), cobrado e
    tabela. Mostra o desconto quando o cobrado é menor que a tabela. Cancelados em cinza.
  - A API é consultada a cada 30 s, e só com a aba visível (`visibilitychange`).
- **Aba "Financeiro":**
  - Período: Hoje · 7 dias · 30 dias · Este mês · Mês passado · De/até.
  - Cartões: Recebido · Aluguéis · Ticket médio · Descontos · Cancelados.
  - Gráfico de barras de recebido por dia, em SVG gerado pelo JS, sem biblioteca. Ao passar o mouse, mostra o valor.
  - Tabelas: Por item · Por modalidade · Por ajudante (alugou, recebeu, cancelou).
  - Botão "Baixar CSV". O download precisa do token, então é feito com `fetch` + `Blob` + link temporário.
- Visual: o mesmo estilo do admin, adaptado para leitura (largura maior, números alinhados à direita
  com `tabular-nums`). Funciona no celular como página empilhada, mas o foco é o computador.
- 401 em qualquer chamada volta para o login.

### 5. Documentação

README: nova seção "Painel do dono" com as rotas, e a nota de que `criado_por` e `encerrado_por`
são gravados a partir do login.

## Fica a cargo de quem implementar

- Nomes internos de classes e DTOs, seguindo o padrão do projeto.
- O layout exato dentro do que está acima.
- A forma da projeção do período, desde que traga só o necessário.
