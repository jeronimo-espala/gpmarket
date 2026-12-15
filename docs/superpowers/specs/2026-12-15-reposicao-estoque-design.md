# Reposição de estoque do dia — design

## Por quê

Em certas horas do dia as cadeiras e guarda-sóis levados para a praia acabam e o dono manda buscar
mais. Hoje o app só conhece a "quantidade total" do cadastro do item, então o disponível fica zerado
(e os aluguéis saem com aviso de falta) até alguém editar o cadastro, o que muda o total para sempre.
O dono precisa registrar um reforço que vale **só para aquele dia**.

## Objetivos

- O dono registra uma reposição por item: "+10 cadeiras" (ou "−2" para corrigir/retirar).
- A reposição vale só no dia em que foi feita (dia no fuso America/Sao_Paulo). No dia seguinte o
  item volta à quantidade total do cadastro, sem ninguém zerar nada.
- Disponível = quantidade total + reposições de hoje − alugadas agora. Vale para a tela de novo
  aluguel, os avisos de falta e a ocupação do painel do dono (aba Hoje).
- Cada reposição guarda quem fez e quando.

## Fora do escopo

- Ajudante não repõe (só o dono).
- Não há "estoque da manhã" obrigatório: a quantidade total do cadastro continua sendo o que vai
  para a praia num dia normal.
- Não há tela de histórico de reposições de dias anteriores (o registro fica guardado para o futuro).

## Abordagens

1. **Registro de cada reposição (escolhida).** Tabela nova, uma linha por reposição. Guarda quem e
   quando, não tem conflito entre duas pessoas, correção é um lançamento negativo.
2. Campo "reforço de hoje" + data no item. Mais simples, mas sem histórico e com risco de uma
   gravação sobrescrever a outra.
3. Estoque do dia informado toda manhã. Reflete a areia com exatidão, mas é tarefa diária
   obrigatória; se esquecerem, o estoque fica errado.

## Como fica

**Banco** (migration V11) — tabela `barraca_item_reposicoes`:

| campo | tipo | observação |
|---|---|---|
| id | uuid PK | |
| barraca_item_id | uuid NOT NULL FK → barraca_itens ON DELETE CASCADE | |
| quantidade | integer NOT NULL, CHECK (quantidade <> 0) | positivo repõe, negativo retira |
| criado_por_id | uuid NULL FK → usuarios ON DELETE SET NULL | quem lançou |
| criado_em | timestamptz NOT NULL | define o dia em que vale |

Índice em (barraca_item_id, criado_em).

**Regras**
- Só o dono da barraca (mesma checagem `soDono` dos itens).
- Uma retirada não pode deixar o estoque do dia (total + reposições de hoje) negativo → recusada
  com mensagem clara. Pode, sim, ficar abaixo do que está alugado (o disponível mostra 0, como hoje).
- "Hoje" = de 00:00 a 23:59 em America/Sao_Paulo, igual ao painel do dono.

**Backend**
- `POST api/itens/{id}/reposicoes` `{ quantidade }` → devolve o item com o estoque do dia.
- A disponibilidade, a criação do aluguel (avisos) e o painel Hoje passam a somar as reposições de hoje.
- `BarracaItemResponse` e `DisponibilidadeItemResponse` ganham `reposicaoHoje` (soma do dia).

**App**
- Na Tabela da barraca, cada item mostra "Hoje: 40 (30 + 10 repostas)" quando houver reposição, e o
  dono tem um botão **Repor** que abre uma folha com campo de quantidade (+ / −).
- A tela de novo aluguel já usa o disponível do servidor, então reflete sozinha.

**Painel do dono:** a ocupação da aba Hoje usa o estoque do dia como total.

## Fica com quem implementar

- Texto exato e visual da folha de reposição (seguir o estilo de `ItemFolha`).
- Testes de serviço para: soma do dia, virada do dia, retirada que deixaria negativo, ajudante barrado.
