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
