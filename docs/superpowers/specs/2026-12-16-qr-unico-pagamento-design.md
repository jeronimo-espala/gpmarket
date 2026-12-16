# QR único: o cliente paga e manda o comprovante pela própria página

## Por quê

Os donos dizem que na praia é muita correria: não dá tempo de digitar nome e celular do
cliente. Hoje, num aluguel pago no Pix, o cliente lê **dois QRs** em sequência: o do Pix (no
app do banco) e o da página do aluguel (localização e pedido de encerramento). O telefone do
cliente só é digitado para mandar o Pix pelo WhatsApp.

## Fatos

- Nome e telefone do cliente já são opcionais no novo aluguel.
- O QR do Pix é lido pelo app do banco, que não abre nenhum link depois do pagamento. Por isso
  não dá para ir do pagamento direto ao envio do comprovante.
- O cliente não consegue ler um QR que está na tela do próprio celular. Na página dele, o
  caminho é o Pix **copia e cola**.
- Comprovante falso de Pix é golpe comum: um print no WhatsApp não prova que o dinheiro caiu.

## Objetivos

- **Um QR só.** O dono cria o aluguel sem digitar nada e mostra só o QR da página do cliente.
- A página do cliente mostra o valor, o botão **"Copiar Pix"** e o botão **"Enviar comprovante
  no WhatsApp"**, que abre a conversa com o número da barraca e a mensagem já escrita.
- Assim o telefone do cliente chega ao dono sem ele digitar: quem manda a mensagem é o cliente.
- Em dinheiro ou cartão nada muda para o dono. Ele confirma "Recebi" e a página mostra "Pago".

## Fora do escopo

- Confirmação automática do Pix por intermediário (Mercado Pago, Efí, Asaas…). Fica para uma
  fase 2.
- Cliente digitar o próprio nome na página.
- Ler o comprovante e marcar como pago sozinho.

## Anti-objetivos

- A página nunca marca como pago. O "Recebi" continua só com o dono, que confere no banco.
- A página continua sem mostrar nome e telefone do cliente.
- Aluguéis já existentes e a tela do Pix atual continuam funcionando.

## Desenho

### Banco

Nada muda. Usa `forma_pagamento`, `pagar_no_fim`, `pago_em` e `valor_total` (V9), a chave Pix
da barraca (V5) e `barracas.telefone`.

### Situação do pagamento na página do cliente

| Situação do aluguel | O que a página mostra |
|---|---|
| Pagar agora, Pix, `pago_em` vazio | Valor, "Copiar Pix", "Enviar comprovante no WhatsApp" |
| Pagar agora, dinheiro/cartão, `pago_em` vazio | "Pague R$ X na barraca" (sem botões) |
| `pago_em` preenchido | "Pago R$ X ✓" (forma), sem cobrança |
| Pagar no fim | Nada de pagamento |

A página só abre aluguel **ativo** (encerrado dá "Este aluguel já foi encerrado."). Por isso
quem paga no fim continua acertando como hoje: a tela do Pix no app do dono, no encerramento.

Barraca **sem chave Pix**: não aparece "Copiar Pix". Barraca **sem telefone**: o botão do
WhatsApp vira o texto "Mostre o comprovante na barraca".

A página já se recarrega sozinha quando está visível. Quando o dono toca em "Recebi", ela
passa para "Pago" sem o cliente fazer nada.

### API pública (`GET api/publico/alugueis/{codigo}`)

`AluguelPublicoResponse` ganha um campo `Pagamento` (null quando não há nada a mostrar):

```
Pagamento {
  Situacao: "pagar_pix" | "pagar_na_barraca" | "pago"
  Valor: decimal
  Forma: "pix" | "dinheiro" | "cartao" | null
  PixCopiaECola: string | null   // só em pagar_pix e com chave cadastrada
  WhatsAppBarraca: string | null // só dígitos, formato wa.me; só em pagar_pix
}
```

- O código copia e cola passa a ser gerado no **backend**, em C#: um `PixCopiaECola` em
  `Services/`, com testes, seguindo o mesmo formato de `mobile/src/lib/pix.ts`, incluindo o
  `codigoAcesso` como identificador. O app continua com o dele. Os dois devem gerar o mesmo
  texto, e um teste com o mesmo exemplo nos dois lados garante isso.
- Nenhum endpoint novo e nenhuma escrita nova na página.

### Mensagem do WhatsApp (montada na página)

> Olá! Paguei o Pix de R$ 30,00 do aluguel (2 cadeiras, 1 guarda-sol) na {Barraca}. Segue o comprovante.

O cliente só anexa o print e envia. Para o dono achar o aluguel, valem o valor e os itens.

### App do dono

- **Novo aluguel → Pagar agora → Pix**: vai **direto para o QR do cliente**, sem passar pela
  tela do Pix. O QR ganha, embaixo, o botão **"Recebi R$ X"**. Também ganha o link "Mostrar QR
  do Pix", para o cliente que prefere ler o Pix na tela do dono (abre a tela atual do Pix).
  Se o dono sair sem confirmar, o aluguel fica "A receber", como hoje.
- **Dinheiro/cartão**: como hoje (confirma "Recebi" e depois vai ao QR).
- **Botão "Pular" no QR**: quando a barraca não usa localização e o aluguel já está pago, o QR
  só serve para pedir o encerramento. O botão de saída passa a se chamar "Pular" e fica no
  topo, além do "Pronto" embaixo, para o dono seguir sem mostrar o QR.
- **Última forma usada**: o novo aluguel já vem com a forma do último aluguel feito **neste
  aparelho** (guardada no aparelho, não no banco). No primeiro uso, Pix.
- Telefone da barraca: na edição da barraca, o campo passa a explicar "É para onde os clientes
  mandam o comprovante do Pix".

## Testes

- Backend: o `PixCopiaECola` com valor, chave de cada tipo e CRC conferido contra o exemplo do
  app. A situação do pagamento em cada linha da tabela acima. A resposta pública sem nome e
  telefone do cliente.
- Página: o texto do WhatsApp e a codificação no link `wa.me`. "Copiar" funcionando em https.
- App: a navegação depois de criar (Pix → QR com "Recebi"; dinheiro → Recebi → QR) e a última
  forma lembrada.

## Fica para o plano

Textos e layout da página, ordem dos commits (backend e página primeiro, app depois) e o deploy.
