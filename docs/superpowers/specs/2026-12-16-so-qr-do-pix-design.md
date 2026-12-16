# Só o QR do Pix, com "Cliente #07"

Substitui o fluxo de `2026-12-16-qr-unico-pagamento-design.md`.

## Por quê

Testando na praia, o dono quer **uma etapa só**: criar o aluguel e mostrar o QR do Pix. Sem
nome, sem telefone e sem a página do cliente. Para diferenciar os aluguéis, cada um ganha um
número do dia ("Cliente #07"). Se o dono quiser mandar o Pix pelo WhatsApp, ele digita o
celular do cliente na própria tela do Pix.

## Decisões do usuário (2026-12-16)

- O número recomeça todo dia, por barraca. O rótulo é "Cliente #07".
- A página do cliente sai do fluxo e do app: o QR dela, o link no WhatsApp e tudo de localização
  e do pedido de encerramento. O código do servidor e a página ficam no repositório, desligados
  do app, para poder voltar um dia.
- A chave Pix vai para o cliente só pelo WhatsApp, e só quando o dono quiser.

## Fluxo

- **Pix, pagar agora**: criar leva à tela do Pix (QR do banco), com "Cliente #07" em cima,
  "Recebi R$ X", "Ainda não caiu" e "Enviar pelo WhatsApp". Depois de confirmar ou sair, o app
  volta para a barraca.
- **Dinheiro ou cartão, pagar agora**: como hoje, já vem como recebido. O app volta direto para
  a barraca, sem QR.
- **Pagar no fim**: o app volta direto para a barraca. No encerramento, nada muda (a tela do Pix
  recebe o mesmo bloco do WhatsApp).
- **Enviar pelo WhatsApp** (tela do Pix): abre um campo de celular, já preenchido se o aluguel
  tiver um, e o botão "Abrir WhatsApp". Ao tocar, o número é salvo no aluguel e o WhatsApp abre
  com a mensagem atual (valor, chave e copia e cola). Sem link da página.
- **Novo aluguel**: some a seção do cliente (nome e telefone), inclusive o link "+ Anotar".

## Banco (migration V12)

| Tabela | Campo | Tipo | Regra |
|---|---|---|---|
| `alugueis` | `numero_do_dia` | smallint, null | 1, 2, 3… por barraca e por dia de Brasília, contado pelo `iniciado_em`. Antigos ficam null. Índice único `(barraca_id, dia de Brasília de iniciado_em, numero_do_dia)`. |

O próximo número é o maior do dia + 1, incluindo cancelados (o número não volta). Se dois
aparelhos criarem ao mesmo tempo, o índice único barra o repetido e o servidor tenta de novo
com o número seguinte.

## API

- `AluguelResponse` ganha `NumeroDoDia` (int?).
- Novo `PUT api/alugueis/{id}/cliente-telefone` com `{ clienteTelefone }`. Telefone vazio
  apaga o número. Mesma regra de acesso dos outros endpoints do aluguel (dono ou ajudante da
  barraca). Até 20 caracteres.

## App

- Título do aluguel nas listas e na tela: `Cliente #07`; com nome, `Cliente #07 · João`. Sem
  número (aluguéis antigos): o nome, ou os itens, como já está.
- A tela do aluguel perde o botão "Mostrar o QR de novo" e o bloco de localização. A ficha não
  mostra mais a linha da localização.
- A rota `/aluguel/[id]/qr` e `textosQr` saem do app.

## Fora do escopo

- Apagar a página do cliente, os endpoints públicos e a coluna/opção de localização da barraca
  (a opção continua no painel admin, mas o app ignora).
- O bloco de pagamento da página (feito hoje) fica no servidor, sem uso.

## Testes

- Backend: o número começa em 1 no dia, segue 2, 3; outra barraca tem a própria contagem; o
  primeiro do dia seguinte volta a 1 (pelo dia de Brasília: 02h50 UTC ainda é o dia anterior);
  conta os cancelados; repetido no índice → tenta o seguinte. O endpoint do telefone salva,
  limpa e respeita o acesso.
- App: `nomeDoAluguel` com número, número e nome, e sem número.
