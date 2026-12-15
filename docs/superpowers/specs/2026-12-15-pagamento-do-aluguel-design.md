# Pagamento do aluguel: forma e momento

## Por quê

Os donos preferem cobrar na hora de alugar, para o cliente não ir embora sem pagar ou tentar
passar a perna. Hoje o aluguel não guarda nada de pagamento: ao finalizar, o app só abre a tela
do Pix. O dono precisa registrar como recebeu (Pix, dinheiro ou cartão) e saber de relance quem
ainda não pagou.

## Fatos do uso real

- Quase toda cobrança é por diária.
- O cliente sempre devolve no mesmo dia: na prática é sempre uma diária só.
- O normal é cobrar na hora; deixar para o fim é exceção.

## Objetivos

- Ao criar o aluguel, escolher **Pagar agora** (padrão) ou **Pagar no fim**.
- Escolher a forma: Pix, dinheiro ou cartão de crédito. Dá para trocar depois.
- O dono confirma **"Recebi"**; até lá o aluguel aparece como **"A receber"**.
- Selo "A receber" visível na lista de ativos e no histórico.

## Fora do escopo

- Confirmação automática do Pix (exige intermediário de pagamento; projeto futuro).
- Vários pagamentos no mesmo aluguel / formas misturadas.
- Estorno ao cancelar um aluguel já pago (fica fora do app).
- Página do cliente (QR) e painel admin web não mudam.

## Anti-objetivos

- O app nunca marca como pago sem o dono confirmar "Recebi".
- Aluguéis que já existem continuam funcionando como hoje.

## Abordagens

- **A) Campos no próprio aluguel** (escolhida). Três colunas novas em `alugueis`, reaproveita
  `valor_total` e o fluxo atual. Pequena; se um dia houver vários pagamentos, migra-se para B.
- **B) Tabela `aluguel_pagamentos`** (vários por aluguel). Pronta para pagamentos mistos e Pix
  automático, mas é código e telas a mais para um caso que não acontece. Descartada por ora.

## Desenho (abordagem A)

### Banco (migration V9)

| Coluna | Tipo | Regra |
|---|---|---|
| `forma_pagamento` | varchar(20), null | `pix` / `dinheiro` / `cartao` |
| `pagar_no_fim` | boolean not null, default false | linhas já existentes recebem `true` (comportam-se como hoje) |
| `pago_em` | timestamptz, null | quando o dono confirmou "Recebi"; vazio = a receber. Aluguéis já finalizados recebem `finalizado_em`, para o histórico antigo não virar "A receber" |

### Regras

- **Pagar agora**: na criação vão a forma e o valor. Valor sugerido = primeiro bloco de cada item
  (valor unitário × quantidade × 1); o dono pode mudar. O valor vira o `valor_total` do aluguel.
  - Depois de criar: se Pix, abre a tela do Pix com esse valor e um botão "Recebi"; se dinheiro
    ou cartão, uma confirmação "Recebi R$ X em dinheiro/cartão". Só então segue para o QR do cliente.
  - Se o dono sair sem confirmar, o aluguel fica criado e "A receber".
- **Encerrar um aluguel pago na hora**: só fecha; `valor_total` não muda. A folha mostra "Já pago
  R$ X". *Chamada minha:* para itens por hora/período, se a tabela der mais que o pago, a folha
  mostra "Pela tabela daria R$ Y" só como aviso; cobrar o extra fica a critério do dono, fora do app.
- **Encerrar um aluguel "no fim"**: como hoje (valor calculado, editável) e mais a escolha da forma.
  Pix → tela do Pix com "Recebi"; dinheiro/cartão → "Recebi" na própria folha.
- **Trocar a forma**: na tela do aluguel, a qualquer momento (inclusive no histórico, para corrigir).
- **Desfazer "Recebi"**: *chamada minha*, sem isso no começo; se marcou errado, troca-se a forma.
- **Cancelar**: sem mudança.

### Telas (app do dono)

- Novo aluguel: bloco "Pagamento" com Agora/No fim, forma (3 botões) e valor (só em "Agora").
- Tela do aluguel: linha "Pago R$ X no Pix às 9h12" ou selo "A receber", com "Trocar forma".
- Lista de ativos e histórico: selo "A receber" quando `pago_em` está vazio (ativo combinado "no fim" mostra "Paga no fim", em cinza); forma no histórico.
- Tela principal da barraca: faixa vermelha "N encerrados sem receber · R$ X" (finalizados sem `pago_em` nos últimos 7 dias); toca e abre a lista deles. Some quando não há nenhum.

## Fica para o plano

Formato dos endpoints (criar com pagamento, confirmar recebimento, trocar forma), textos exatos
e layout dos componentes, seguindo Controller → Service → Repository.
