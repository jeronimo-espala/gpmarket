# Notificação push quando o cliente pede para encerrar

## Por quê

Quando o cliente pede para encerrar o aluguel pela página do QR, o dono só fica sabendo se
estiver com a tela "Na rua" aberta (ela consulta a API a cada 3s). Com o app em segundo plano
ou o celular no bolso, nada chega. O dono precisa ser avisado no celular, como uma mensagem do
WhatsApp/Instagram, sem abrir nem atualizar o app.

## Objetivos

- Notificação push no celular do dono quando um cliente pede encerramento, com o app fechado,
  em segundo plano ou aberto.
- Vários celulares por barraca (dono, ajudante): todos recebem.
- Tocar na notificação abre a tela daquele aluguel.

## Fora do escopo

- Login do dono e acesso às rotas do dono pela internet (hoje só pela rede local). O celular
  precisa estar na rede local ao menos uma vez para registrar o token; o push em si chega por
  qualquer rede.
- Notificar outros eventos (cliente desfez o pedido, localização nova etc.).
- Tela de configurações de notificação.

## Anti-objetivos

- O envio do push nunca pode atrasar nem fazer falhar o pedido de encerramento do cliente.
- O app não pode quebrar no Expo Go: lá simplesmente não registra token.

## Restrições

- Expo Go no Android não recebe push remoto. O push só é testado num APK gerado pela EAS
  (perfil "preview"), uma vez antes de publicar. O desenvolvimento do resto segue no Expo Go.
- Exige conta Expo (EAS) e projeto Firebase (FCM) com `google-services.json` e a chave do FCM
  cadastrada na EAS. Pacote Android: `br.com.gpmarket.app`.
- Android 13+: o app precisa pedir a permissão de notificação.
- Backend segue Controller → Service → Repository; esquema do banco via Flyway.

## Abordagens

1. **Expo Push Service (escolhida).** Backend faz um POST HTTP para a API de push da Expo,
   que entrega via FCM (Android) e APNs (iOS). Sem chave no servidor, iPhone incluso, gratuito,
   funciona em produção. Depende da Expo além do Google.
2. **FCM/APNs direto.** Backend usa o SDK do Firebase com chave de serviço e trata a Apple à
   parte. Menos um intermediário, mais configuração e código. Fica como saída futura: troca só
   no backend e no tipo de token que o app envia.
3. **Só atualização rápida com o app aberto** (já feito: 3s). Não resolve o celular no bolso.

## Design

### Banco — `V6__cria_tabela_barraca_dispositivos.sql` (campos aprovados)

| campo | tipo |
|---|---|
| `id` | uuid PK |
| `barraca_id` | uuid FK → `barracas`, `ON DELETE CASCADE` |
| `token_push` | varchar(255), único |
| `plataforma` | varchar(10), `android` \| `ios` |
| `criado_em`, `atualizado_em` | timestamptz |

### Backend

- `PUT /api/barracas/{id}/dispositivos` (rota do dono) com `{ tokenPush, plataforma }`: cria ou
  atualiza pelo token (upsert). Se o token já era de outra barraca, passa para esta.
- Em `AluguelService.PedirEncerramentoAsync`, **só no primeiro pedido** (quando
  `EncerramentoSolicitadoEm` passa de null para preenchido): manda o push para todos os tokens
  da barraca, sem segurar a resposta e sem propagar erro (só loga).
- Serviço de envio (ex.: `INotificacaoPushService`) chamando `https://exp.host/--/api/v2/push/send`.
  Se a Expo responder `DeviceNotRegistered` para um token, apaga o token.
- Conteúdo: título "Cliente pediu para encerrar"; corpo com o nome do cliente quando houver
  (ex.: "João quer encerrar o aluguel. Vá cobrar."), senão texto genérico; `data` com o id do
  aluguel. Sem horário no texto: a notificação já mostra a hora. *(minha escolha)*

### App

- Adicionar `expo-notifications` (e config em `app.json`, incluindo `google-services.json` e o
  `projectId` da EAS).
- Ao entrar na barraca: se não for Expo Go e for aparelho físico, pede permissão, pega o token
  Expo e chama a rota acima. Falhas são silenciosas (o resto do app funciona igual).
- Canal Android com importância alta, para aparecer como pop-up com som.
- Toque na notificação: abre `aluguel/[id]` usando o id que veio em `data`.
- Com o app aberto, a notificação também aparece (a tela "Na rua" continua vibrando e
  atualizando a cada 3s).

### Teste

- Backend: testes do upsert do token, do envio só no primeiro pedido, de que falha na Expo não
  afeta o pedido e da remoção do token em `DeviceNotRegistered`.
- Ponta a ponta: APK "preview" da EAS no celular, pedir encerramento pela página do QR com o app
  em segundo plano e com o app fechado.

## Deixado para quem for construir

- Nomes exatos de classes e DTOs, seguindo o padrão do projeto.
- Forma de disparar o envio sem bloquear (ex.: fila em memória com `BackgroundService` ou
  `Task.Run` com escopo próprio) — o importante é não depender do `DbContext` da requisição.
- Consultar a documentação do `expo-notifications` da SDK 58 antes de escrever o código do app.
