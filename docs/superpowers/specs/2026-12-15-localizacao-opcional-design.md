# Localização do cliente opcional por barraca — design

## Por quê

Muitos donos de barraca não precisam acompanhar onde o cliente está na areia. A localização
passa a ser um extra que o admin liga para quem quiser. O link/QR do aluguel continua existindo
para todos, porque pela página o cliente também pode pedir o encerramento.

## Objetivos

- O admin liga/desliga "Localização do cliente" por barraca no painel admin.
- Barracas existentes ficam **ligadas** (nada muda para quem usa). Barracas novas nascem **desligadas**.
- Com a localização desligada, nada sobre localização aparece no app nem na página do cliente,
  e o servidor recusa envio de localização.
- Com a localização ligada, tudo segue exatamente como hoje.

## Fora do escopo

- O dono não vê nem muda essa opção no app (só o admin).
- Nada muda no painel web (/painel) além do que já vier da resposta.

## Abordagens

1. **Campo na barraca (escolhida).** Coluna `localizacao_cliente` em `barracas`, editada só pelo admin,
   exposta nas respostas da barraca, do aluguel e da página pública. Simples e direta.
2. Tabela de "recursos" por barraca (feature flags genéricas). Mais flexível para extras futuros,
   mas é estrutura demais para um único extra hoje.
3. QR some de vez quando desligado — descartada pelo usuário: o link serve para o cliente pedir o encerramento.

## Como fica

**Banco:** `barracas.localizacao_cliente boolean NOT NULL`, existentes = `true`, padrão para novas = `false`.

**Backend**
- `BarracaAdminRequest` ganha `bool? LocalizacaoCliente` (fora de `BarracaRequest`, para o dono não
  mexer pelo app). Nulo ao criar = `false`; nulo ao atualizar = mantém.
- `BarracaAdminResponse`, `BarracaResponse`, `AluguelResponse` e a resposta pública do aluguel expõem o valor.
- `PUT /api/publico/.../localizacao` com a barraca desligada → recusado (Conflito, mensagem clara).

**Painel admin:** checkbox "Localização do cliente" no formulário da barraca, ao lado de "Ativa".

**App, com a localização desligada**
- Criar aluguel continua abrindo o QR (Pix na hora continua passando pela tela do Pix antes).
- Tela do QR: texto "Ele aponta a câmera do celular e abre o aluguel. Quando for embora, pode pedir pra
  encerrar por lá."; sem o status "Esperando o cliente ler o código" e sem a consulta repetida;
  botão "Pronto". Mensagem do WhatsApp sem a linha "📍 … envie sua localização".
- Tela do aluguel: sem o bloco do mapa / aviso "não enviou a localização". Ícone do QR continua.
- Cartões da tela da barraca: sem a linha "Localização recebida / ainda não enviou".

**Página do cliente, com a localização desligada:** resumo e "pedir encerramento", sem o bloco de
enviar localização.

## Deixado para quem constrói

Nomes internos, textos de erro do servidor, e o layout exato do checkbox no painel admin.
