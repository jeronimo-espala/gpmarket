# GpMarket — Aluguel de cadeiras e guarda-sóis de praia

| Camada   | Tecnologia                              | Pasta      |
|----------|-----------------------------------------|------------|
| Banco    | PostgreSQL 17 (Docker)                  | `docker-compose.yml` |
| Back-end | .NET 10 Web API + EF Core + Npgsql      | `backend/GpMarket.Api` |
| Mobile   | React Native (Expo + TypeScript)        | `mobile` |

## 1. Banco de dados

```bash
docker compose up -d
```

Sobe o Postgres em `localhost:5432` (db/usuário/senha: `gpmarket`) e roda o **Flyway**,
que aplica as migrations de `database/migrations` e encerra.

### Migrations (Flyway)

O esquema do banco é versionado com Flyway, em SQL puro. O EF Core é usado só como ORM:
**não use `dotnet ef migrations`**.

Para mudar o banco:

1. Crie um arquivo em `database/migrations` com o próximo número:
   `V2__adiciona_coluna_x_em_barracas.sql` (prefixo `V`, número, **dois** underscores, descrição).
2. Ajuste a entidade e o mapeamento em `backend/GpMarket.Api/Data/AppDbContext.cs` para bater com o SQL.
3. Aplique:

   ```bash
   docker compose run --rm flyway migrate   # aplica as pendentes
   docker compose run --rm flyway info      # mostra o que já foi aplicado
   ```

Regras:

- **Nunca edite uma migration já aplicada**: o Flyway valida o checksum e falha. Corrija com uma nova versão.
- Faça o commit da migration junto com a mudança de código que depende dela.
- O histórico fica na tabela `flyway_schema_history`.

## 2. Back-end

```bash
cd backend/GpMarket.Api
dotnet run
```

- A API sobe em `http://localhost:5080`. O banco precisa estar migrado (passo 1).
- Swagger: http://localhost:5080/swagger (só pela rede local)

### Login, usuários e papéis

Todas as rotas do dono exigem login: `Authorization: Bearer <token>`. Papéis de usuário:
`admin`, `dono` e `ajudante`. Quem decide o acesso a uma barraca é o vínculo: cada barraca tem um
dono e vários ajudantes (um ajudante pode estar em várias barracas, um dono também).

**Primeiro admin.** Não há cadastro aberto. Crie o admin pela linha de comando da API:

```bash
cd backend/GpMarket.Api
dotnet run -- criar-admin <usuario>
```

O comando pede a senha duas vezes (também lê duas linhas da entrada padrão quando recebe pipe).
Se o usuário já existe, redefine a senha e derruba as sessões dele. Depois entre em
`/admin` para criar os donos, os ajudantes e as barracas.

**Regra da senha** (`Services/Senhas.cs`): de 12 a 128 caracteres, com letra maiúscula, minúscula,
número e caractere especial, e sem conter o login.

| Método | Rota | Descrição |
|--------|------|-----------|
| POST | `/api/auth/login` | `{ "usuario", "senha" }`. Devolve `{ "token", "usuario" }`. Limitado por IP (429) |
| POST | `/api/auth/logout` | Encerra a sessão. Body opcional `{ "tokenPush": "..." }` também para as notificações deste celular |
| GET  | `/api/auth/eu` | Usuário logado |
| PUT  | `/api/auth/senha` | `{ "senhaAtual", "novaSenha" }` |

A sessão vale 90 dias e é renovada ao ser usada, no máximo uma vez por hora. A troca de senha é limitada a 5 tentativas por minuto por usuário.

### Página e endpoints do admin

A página `/admin` (HTML + JS puro em `wwwroot/admin`) usa o mesmo login e só aceita quem é `admin`.
Os endpoints, todos só para `admin`:

| Método | Rota | Descrição |
|--------|------|-----------|
| GET/POST | `/api/admin/usuarios` | Lista / cria usuário (`nome`, `usuario`, `papel`, `cpf`, `telefone`, `email`, `ativo`, `senha`) |
| GET/PUT  | `/api/admin/usuarios/{id}` | Detalhe / edita (a senha não muda aqui) |
| PUT      | `/api/admin/usuarios/{id}/senha` | `{ "novaSenha" }` |
| GET/POST | `/api/admin/barracas` | Lista (`?busca=`) / cria barraca |
| GET/PUT/DELETE | `/api/admin/barracas/{id}` | Detalhe / edita / exclui |

O corpo de barracas separa os dados da barraca do vínculo:
`{ "barraca": { ...mesmos campos de PUT /api/barracas/{id} }, "donoId": "...", "ajudanteIds": [] }`.
`donoId` deve ser de um usuário `dono` e `ajudanteIds` só de usuários `ajudante`.

### Painel do dono (web)

A página `/painel` (HTML + JS puro em `wwwroot/painel`) é o acesso gerencial do dono pelo navegador,
**só para ver**: o que está na rua agora (atualiza a cada 30 s), o que foi encerrado hoje e o
financeiro por período. Usa o mesmo login do app e só aceita quem é `dono`; mostra só as barracas
de que ele é dono. Ajudante e admin recebem `403`; barraca de outro dono, `404`.

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/painel/barracas` | Barracas do dono logado |
| GET | `/api/painel/barracas/{id}/hoje` | Resumo do dia, aluguéis na rua e encerrados hoje |
| GET | `/api/painel/barracas/{id}/financeiro?de=AAAA-MM-DD&ate=AAAA-MM-DD` | Totais, por dia, por item, por modalidade e por ajudante. Sem datas: últimos 30 dias. Máximo 366 dias |
| GET | `/api/painel/barracas/{id}/financeiro.csv?de=&ate=` | Um aluguel encerrado por linha (`;`, vírgula decimal, UTF-8 com BOM) |

Regras das contas (`Services/Painel/PainelCalculos.cs`):

- o "dia" é o de Brasília (`America/Sao_Paulo`); o dinheiro entra no dia em que o aluguel foi finalizado, e cancelado não soma;
- desconto = valor de tabela − valor cobrado (nunca negativo), com o valor de tabela calculado pela mesma regra de tempo;
- o valor de um aluguel com vários itens é dividido entre eles na proporção de `valor_unitario × quantidade`.

**Quem fez cada aluguel.** Desde a migration V8, a API grava em `alugueis.criado_por_id` quem criou e
em `encerrado_por_id` quem finalizou ou cancelou, a partir do login (o app não muda). Aluguéis
anteriores aparecem como "Não registrado".

### Permissões na barraca

| Ação na barraca | Dono | Ajudante | Admin (página web) |
|---|---|---|---|
| Ver barraca, Na rua, Histórico, Tabela | sim | sim | n/a |
| Alugar, encerrar, cancelar, desfazer pedido, Pix, QR | sim | sim | n/a |
| Criar/editar/excluir itens e preços | sim | não (403) | n/a |
| Editar barraca (dados, Pix, local) | sim | não (403) | sim |
| Criar barraca, escolher dono e ajudantes | não | não | sim |
| Excluir barraca | não | não | sim |

Sem vínculo com a barraca, e barraca inexistente, a resposta é a mesma: `404` (um id alheio não se
distingue de um que não existe). Ajudante numa ação só do dono recebe `403`. O app não cria nem
exclui barraca: `POST /api/barracas` e `DELETE /api/barracas/{id}` não existem mais.

### Endpoints de Barraca

| Método | Rota                    | Descrição |
|--------|-------------------------|-----------|
| GET    | `/api/barracas?busca=&apenasAtivas=` | Lista só as barracas do usuário (busca por nome, praia ou cidade), cada uma com `meuPapel` |
| GET    | `/api/barracas/{id}`    | Detalhe |
| PUT    | `/api/barracas/{id}`    | Atualiza (só dono) |

A barraca pode ter uma chave Pix (`pixTipoChave`: `cpf`, `cnpj`, `email`, `telefone` ou `aleatoria`,
e `pixChave`). As duas vão juntas ou ficam as duas vazias. O back-end valida (inclusive os
dígitos de CPF/CNPJ) e grava a chave no formato que o Pix exige: CPF/CNPJ só com dígitos,
telefone `+55DDDNUMERO`, e-mail minúsculo e chave aleatória como UUID minúsculo.

### Endpoints de Itens e Preços

Leitura para dono e ajudante; criar, editar e excluir só o dono.

Itens são genéricos (guarda-sol, cadeira de praia, mesa...) e controlados por quantidade.
Cada item tem opções de preço por modalidade: `hora`, `diaria` ou `periodo` (com `duracaoHoras`).

| Método | Rota | Descrição |
|--------|------|-----------|
| GET    | `/api/barracas/{barracaId}/itens?apenasAtivos=` | Lista os itens, cada um com seus preços |
| GET    | `/api/itens/{id}` | Detalhe, com os preços |
| POST   | `/api/barracas/{barracaId}/itens` | Cria `{ "nome", "quantidadeTotal", "ativo" }`. Nome repetido na barraca: `409` |
| PUT    | `/api/itens/{id}` | Atualiza |
| DELETE | `/api/itens/{id}` | Exclui (com os preços). Item já alugado: `409`, desative em vez de excluir |
| POST   | `/api/itens/{itemId}/precos` | Cria `{ "modalidade", "duracaoHoras", "valor", "ativo" }`. Opção repetida: `409` |
| PUT    | `/api/precos/{id}` | Atualiza |
| DELETE | `/api/precos/{id}` | Exclui. Sempre permitido: o aluguel guarda cópia do valor |

### Endpoints de Aluguel

Fluxo: no app, o dono escolhe os itens (quantidade e opção de preço, podendo editar o
valor) e cria o aluguel. O app mostra um QR code com o `linkCliente`; o cliente lê com a
câmera, abre a página web e compartilha a localização do celular. Ao finalizar, a API
calcula o valor sugerido e o dono pode cobrar outro, negociado com o cliente.

Dono ou ajudante da barraca (app):

| Método | Rota | Descrição |
|--------|------|-----------|
| GET  | `/api/barracas/{barracaId}/disponibilidade` | Itens ativos, quantidade livre e opções de preço |
| POST | `/api/barracas/{barracaId}/alugueis` | Cria o aluguel e devolve `linkCliente` para o QR. Não bloqueia por falta de unidade ou item/preço inativo: devolve `avisos` |
| GET  | `/api/barracas/{barracaId}/alugueis?status=ativo` | Lista (`ativo`, `finalizado`, `cancelado`) |
| GET  | `/api/alugueis/{id}` | Detalhe |
| POST | `/api/alugueis/{id}/finalizar` | Encerra. Body opcional `{ "valorTotal": 70.00 }` (valor negociado); sem ele, grava o calculado |
| POST | `/api/alugueis/{id}/cancelar` | Cancela |

Cliente (página web do QR, sem login; responde `410 Gone` quando o aluguel não está mais ativo):

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | `/api/publico/alugueis/{codigoAcesso}` | Resumo (sem nome/telefone do cliente) |
| PUT | `/api/publico/alugueis/{codigoAcesso}/localizacao` | `{ "latitude", "longitude", "precisaoMetros" }` |

Valor calculado (`Services/CalculoAluguel.cs`): valor unitário × quantidade × unidades de
tempo iniciadas, no mínimo 1. Hora: 2h10 = 3 horas. Período de 4h usado por 5h = 2 períodos.
Diária: blocos de 24h.

O endereço base do link fica em `appsettings.json` (`Aluguel:LinkClienteBase`).

### Página do cliente (QR)

A própria API serve a página em `/a/{codigoAcesso}` (`wwwroot/cliente`: `index.html`, `pagina.js`,
`pagina.css`, sem framework). Ela mostra o resumo do aluguel, o botão para enviar a localização
e o botão **"Quero encerrar o aluguel"**, que chamam as rotas de `api/publico`.

**Pedido de encerramento.** O cliente pede pela página (`PUT .../pedido-encerramento`) e o app do
dono mostra o aluguel no topo da lista "Na rua", com uma faixa vermelha e vibração. O aluguel
continua `ativo` até o dono finalizar, mas **o tempo cobrado para na hora do pedido**. O cliente
(`DELETE .../pedido-encerramento`) ou o dono (`DELETE api/alugueis/{id}/pedido-encerramento`)
podem desfazer o pedido: aí o tempo volta a contar desde o início. Se o cliente for até a barraca,
o dono simplesmente finaliza pelo app, como sempre.

**Segurança** (`Seguranca/SegurancaPublica.cs`):

- limite por IP: 60 leituras e 20 escritas por minuto (429 com `Retry-After`);
- o código do link é validado (10 caracteres do alfabeto gerado) antes de ir ao banco;
- CSP estrita (só scripts e estilos da própria página, com Trusted Types), sem iframe,
  `Referrer-Policy: no-referrer` (o código está no endereço), sem cache nas respostas da API;
- sem CORS nas rotas públicas: outro site não consegue chamar a API pelo navegador do cliente;
- corpo de no máximo 1 KB nas rotas públicas (64 KB no resto);
- erro inesperado vira um 500 genérico, sem a página de detalhes do ambiente de desenvolvimento;
- **trava de rede local só no Swagger**: uma requisição que chega por proxy/túnel (tem
  `X-Forwarded-For`, `CF-Connecting-IP` etc.) não alcança `/swagger` (404). Todas as outras rotas
  respondem pelo túnel e são protegidas por login (rotas do dono, `/api/auth`, `/api/admin`) ou
  são públicas de propósito (`/a`, `/cliente`, `/api/publico`, e as páginas `/admin` e `/painel`, que só servem o HTML e pedem login para os dados). Configurável em
  `Seguranca:RotasDoDonoSoNaRedeLocal` (o nome ficou, mas hoje a chave controla só o Swagger);
- login limitado a 10 tentativas por minuto por IP;
- os cabeçalhos de segurança e o 500 genérico valem para tudo, menos o Swagger.

O navegador só libera a localização em página **https**. Para testar com o celular, abra um
túnel https para a API e use o endereço dele no link:

```bash
cloudflared tunnel --url http://localhost:5080        # mostra https://<algo>.trycloudflare.com
Aluguel__LinkClienteBase=https://<algo>.trycloudflare.com/a dotnet run
```

O endereço do túnel muda a cada vez. Pelo túnel responde tudo, menos o Swagger (as rotas do dono
exigem login), mas ainda assim feche quando terminar de testar. O app continua usando a `EXPO_PUBLIC_API_URL` de sempre.

## Produção (VPS)

Tudo roda em Docker numa VPS Ubuntu, pelos arquivos de `deploy/`: Postgres, Flyway, a API
(`backend/GpMarket.Api/Dockerfile`) e o **Caddy**, que faz o HTTPS automático (Let's Encrypt).
Só o Caddy publica portas (80 e 443): o Docker passa por cima do firewall, então o Postgres e a
API ficam só na rede interna.

No servidor, o projeto fica em `/opt/gpmarket`, e o `/opt/gpmarket/deploy/.env` (fora do git,
modelo em `deploy/.env.example`) guarda o `DOMINIO` e a senha do banco. Sem domínio próprio,
use o sslip.io (`<ip-com-traços>.sslip.io`).

**Deploy** (na raiz do projeto; envia API, migrations e `deploy/`, aplica as migrations e sobe):

```bash
deploy/deploy.sh root@<ip-da-vps>
```

**Primeiro admin** (num terminal, porque pede a senha):

```bash
ssh -t root@<ip-da-vps> 'cd /opt/gpmarket/deploy && docker compose exec api dotnet GpMarket.Api.dll criar-admin <login>'
```

**Backup**: `deploy/backup.sh` roda todo dia às 03:30 UTC (cron em `/etc/cron.d/gpmarket-backup`)
e guarda 14 dias em `/opt/gpmarket/backups`. Restaurar:
`zcat <arquivo>.sql.gz | docker compose exec -T postgres psql -U gpmarket -d gpmarket`.

**Logs**: `docker compose logs -f api` (em `/opt/gpmarket/deploy`).

O Caddy está na lista `Seguranca:ProxiesConfiaveis` (IP fixo `172.30.0.10`): é dele que a API
aceita o `X-Forwarded-For`. Sem isso, os limites por IP valeriam para todos os clientes juntos.

## 3. Mobile

```bash
cd mobile
npm install
npm start
```

A URL da API fica em `mobile/src/config.ts` (padrão `http://10.0.2.2:5080`, que é o
localhost visto pelo emulador Android). Para celular físico com Expo Go, use o IP da sua máquina:

```bash
EXPO_PUBLIC_API_URL=http://192.168.0.10:5080 npm start
```

Antes de dar como pronto: `npm run typecheck`.

### Login e push

O app abre na tela de login; o token fica guardado no celular e vai em todas as chamadas. Há
**sair** e **trocar senha**. O ajudante não vê os controles de edição (lápis da barraca, adicionar e
editar item e preço). Um celular registrado em várias barracas recebe os pushes de todas; ao sair,
o app remove o token de push e o celular para de receber.

### Estrutura

- Navegação com **Expo Router**: cada arquivo em `src/app/` é uma tela.
  - `index.tsx`: escolher a barraca (só aparecem as do usuário).
  - `barraca/editar.tsx`: editar a barraca (só dono; o app não cadastra barraca, isso é no `/admin`).
  - `barraca/[id]/`: abas da barraca, que são **Na rua**, **Histórico** e **Tabela** (itens e preços).
  - `aluguel/novo.tsx`: escolher itens, opção de preço e quantidade; o tempo começa a contar ao criar.
  - `aluguel/[id]/qr.tsx`: QR do `linkCliente` com o brilho da tela no máximo.
  - `aluguel/[id]/index.tsx`: detalhe, encerrar (com valor combinado) e cancelar.
  - `aluguel/[id]/pix.tsx`: abre depois de encerrar e mostra o QR do Pix já com o valor, ou envia
    a chave e o Pix copia e cola pelo WhatsApp. O código é o BR Code estático, gerado no celular
    (`src/lib/pix.ts`). O app não confirma o pagamento: o dono confere no banco.
- O valor que corre nas fichas é calculado no app (`src/lib/tempo.ts`), com a mesma regra de
  `CalculoAluguel.cs`: se mudar uma, mude a outra.
- `src/components/`: peças visuais reutilizáveis (Botao, Campo, Folha, Toldo...).
- `src/features/`: partes de uma tela específica, como os painéis de edição da tabela.
- `src/api/`: chamadas à API. `ApiError` traz o status HTTP, para tratar casos como o `409`.

### Identidade visual (`src/theme.ts`)

O tema vem da lona de guarda-sol e da tabela de preços pintada à mão, e foi pensado para
quem usa o app **na areia, sob sol forte e com uma mão só**:

- Contraste alto. Cores: tinta `#0E2A47`, lona `#FFC21A`, sinal `#D7261E`, areia `#F3EEE4`.
- Fonte Barlow: Condensed para números e títulos, normal para texto.
- Ação principal com 64dp, embaixo, no alcance do polegar. Nenhum alvo de toque menor que 48dp.
- O toldo listrado (`components/Toldo.tsx`) é o elemento de destaque: use com moderação.

### Play Store

App **GpMarket**, package `br.com.gpmarket.app` (definido em `app.json`; **não muda depois de publicar**).

As chaves do Google **não ficam no git** (o repositório é público). O `app.config.js` as lê do ambiente:

- `GOOGLE_MAPS_API_KEY`: chave do *Maps SDK for Android* (mapa do `react-native-maps`).
  No Expo Go o mapa funciona sem chave.
- `GOOGLE_SERVICES_JSON`: caminho do `google-services.json` do Firebase (push no Android).
  Padrão: `./google-services.json`.

No computador, copie `mobile/.env.example` para `mobile/.env.local` e coloque o
`google-services.json` (baixado do console do Firebase) em `mobile/`. Os dois ficam fora do git.

Para o build na EAS, cadastre as mesmas variáveis no projeto:

```bash
eas env:create --name GOOGLE_MAPS_API_KEY --value <chave> --visibility sensitive --environment production --environment preview --environment development
eas env:create --name GOOGLE_SERVICES_JSON --type file --value ./google-services.json --visibility secret --environment production --environment preview --environment development
```

Restrinja as duas chaves no Google Cloud Console: só apps Android com o package
`br.com.gpmarket.app` e o SHA-1 do certificado (`eas credentials` mostra o SHA-1).
