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
- Swagger: http://localhost:5080/swagger

### Endpoints de Barraca

| Método | Rota                    | Descrição |
|--------|-------------------------|-----------|
| GET    | `/api/barracas?busca=&apenasAtivas=` | Lista (busca por nome, praia ou cidade) |
| GET    | `/api/barracas/{id}`    | Detalhe |
| POST   | `/api/barracas`         | Cria |
| PUT    | `/api/barracas/{id}`    | Atualiza |
| DELETE | `/api/barracas/{id}`    | Exclui |

### Endpoints de Itens e Preços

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

Dono da barraca (app):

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

### Estrutura

- Navegação com **Expo Router**: cada arquivo em `src/app/` é uma tela.
  - `index.tsx`: escolher a barraca.
  - `barraca/editar.tsx`: cadastrar a barraca, ou editar quando recebe `?id=`.
  - `barraca/[id]/`: abas da barraca, que são **Na rua**, **Histórico** e **Tabela** (itens e preços).
  - `aluguel/novo.tsx`: escolher itens, opção de preço e quantidade; o tempo começa a contar ao criar.
  - `aluguel/[id]/qr.tsx`: QR do `linkCliente` com o brilho da tela no máximo.
  - `aluguel/[id]/index.tsx`: detalhe, encerrar (com valor combinado) e cancelar.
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

Antes de gerar o app para a loja, o mapa (`react-native-maps`) precisa de uma chave do Google Maps:
ative o *Maps SDK for Android* no Google Cloud e informe a chave no plugin `react-native-maps`
(`androidGoogleMapsApiKey`) em `app.json`. No Expo Go o mapa funciona sem chave.
