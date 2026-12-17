# Modo da praia: lotada ou tranquila

Complementa `2026-12-16-so-qr-do-pix-design.md` (que vira o modo "praia lotada") e substitui
`2026-12-15-localizacao-opcional-design.md` (a opção do admin sai).

## Por quê

O movimento muda conforme o dia. No sábado lotado o dono quer o mínimo de toques: criar o
aluguel e mostrar o QR do Pix. Na terça tranquila dá tempo de anotar nome e celular e de usar a
página do cliente (localização e pedido de encerramento), como nas primeiras versões. O dono
escolhe o modo do dia.

## Decisões do usuário (2026-12-16)

- Dois modos por barraca: **Praia lotada** (fluxo de hoje) e **Praia tranquila** (fluxo antigo).
- **Só o dono troca o modo**, pelo app, com um toque. O ajudante vê o modo, mas não muda.
- O modo vale para a barraca toda até o dono trocar de novo.
- O modo substitui a opção "localização do cliente" do admin: no modo tranquilo a localização
  vem ligada.
- Cada aluguel segue o modo em que nasceu. Trocar o modo no meio do dia não muda os abertos.
- "Cliente #07" continua nos dois modos. Com nome: "Cliente #07 · João".
- Abordagem A: o modo fica guardado na barraca e no aluguel.

## Abordagens consideradas

- **A (escolhida):** coluna `modo` na barraca e no aluguel, removendo `localizacao_cliente`. Um
  conceito só, com nome claro, e cabe um terceiro modo no futuro.
- **B:** reaproveitar `localizacao_cliente` como o modo, editável pelo dono, mais um sim/não no
  aluguel. Mexe menos no banco, mas o nome engana e não cresce.
- **C:** deduzir o modo do aluguel (ex.: tem nome ou celular). Não funciona: no tranquilo os dois
  são opcionais, e no lotado o celular pode entrar pela tela do Pix.

## Banco (migration V13)

| Tabela | Campo | Tipo | Regra |
|---|---|---|---|
| `barracas` | `modo` | varchar, não nulo, padrão `'lotada'`, check `lotada`/`tranquila` | Só o dono muda. Barracas com `localizacao_cliente = true` passam a `tranquila`. |
| `barracas` | `localizacao_cliente` | removida | Depois de copiada para `modo`. |
| `alugueis` | `modo` | varchar, não nulo, padrão `'lotada'`, mesmo check | Copiado da barraca na criação, nunca muda. Antigos ficam `lotada`. |

## API

- Enum `ModoPraia { Lotada, Tranquila }` em `Barraca` e `Aluguel`.
- `BarracaResponse` troca `LocalizacaoCliente` por `Modo`. `AluguelResponse` ganha `Modo`.
- Novo `PUT api/barracas/{id}/modo` com `{ modo }`. **Só o dono** da barraca; ajudante recebe 403.
- Criar aluguel copia `barraca.Modo` para `aluguel.Modo`.
- Página do cliente e endpoints públicos (localização, pedido de encerramento): passam a olhar
  `aluguel.Modo == Tranquila` no lugar de `barraca.LocalizacaoCliente`. Aluguel do modo lotado
  continua sem localização na página.
- Painel admin: some a opção "localização do cliente" (DTOs de admin perdem o campo).

## App

- **Tela da barraca:** seletor "Praia lotada / Praia tranquila". Para o dono, troca com um
  toque. Para o ajudante, aparece só o modo atual, sem poder mudar.
- **Novo aluguel**, conforme o modo da barraca:
  - Lotada: como hoje.
  - Tranquila: voltam os campos Nome e Celular, ambos opcionais (celular com a mesma validação
    de DDD de hoje). Depois de criar, o app mostra o **QR da página do cliente** em qualquer
    forma de pagamento. No Pix pagar agora, a tela do QR tem o "Recebi" (como antes de
    `f7cc8bc`). A página já tem "Copiar Pix", por isso não há dois QRs seguidos.
- **Tela do aluguel**, conforme o modo do aluguel:
  - Lotada: como hoje.
  - Tranquila: voltam o botão "Mostrar o QR de novo", o bloco "Onde está" com o mapa até o
    cliente, e o aviso do pedido de encerramento.
- A ficha do aluguel volta a mostrar a linha da localização nos aluguéis do modo tranquilo.
- O código removido em `f7cc8bc` (rota `/aluguel/[id]/qr`, `textosQr`, `MapaAteCliente`,
  `acompanharPosicao`, `usePosicaoERumo`) volta do histórico, com seus testes.

## Decisões do construtor (podem ser revistas)

- Na tela do Pix, "Enviar pelo WhatsApp" de um aluguel tranquilo inclui o link da página do
  cliente na mensagem. No lotado, segue sem link.
- O painel admin não mostra o modo (é decisão do dono no dia).

## Fora do escopo

- Trocar o modo automaticamente (por dia da semana ou movimento).
- Mudar o modo de um aluguel já criado.

## Testes

- Backend: migration leva `localizacao_cliente = true` para `tranquila`; aluguel copia o modo da
  barraca e não muda quando a barraca troca; `PUT modo` aceita o dono e barra ajudante e
  estranho; endpoints públicos aceitam localização e pedido de encerramento só em aluguel
  tranquilo.
- App: escolha da tela depois de criar (lotada/tranquila × forma × agora/no fim); testes
  restaurados de `acompanharPosicao` e `textosQr`.
