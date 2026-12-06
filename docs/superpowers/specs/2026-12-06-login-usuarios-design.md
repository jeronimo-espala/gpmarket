# Login, usuários e acesso às barracas

## Por quê

O app vai para a Play Store, aberto para qualquer um instalar. Hoje ele não tem login: a única
proteção é que as rotas do dono só respondem na rede local (`Seguranca/SegurancaPublica.cs`),
e `GET /api/barracas` devolve todas as barracas para quem perguntar. Para o app funcionar pela
internet, cada pessoa precisa entrar com usuário e senha e enxergar só as barracas dela.

Quem controla tudo é o administrador do sistema: ele cria os logins, cria as barracas e diz quem
é o dono e quem são os ajudantes de cada uma. Ninguém se cadastra sozinho.

## Objetivos

- Login com usuário e senha no app, para donos e ajudantes.
- Cada pessoa vê só as barracas a que está vinculada (como dono ou ajudante).
- Toda rota do dono checa o vínculo, não só a listagem: barraca, itens, preços, aluguéis,
  disponibilidade e dispositivos. Saber o id de uma barraca alheia não dá acesso a nada.
- Página web simples de administração: criar, editar e desativar usuários, redefinir senha,
  criar e editar barracas e vincular dono e ajudantes.
- Rotas do dono acessíveis pela internet (fim da trava de rede local), protegidas pelo login.

## Fora do escopo

- Autocadastro e "esqueci minha senha" por e-mail/SMS: quem esqueceu pede ao admin.
- Excluir usuário: só desativar.
- Login social, biometria, 2FA.
- Permissões configuráveis por barraca além de dono/ajudante.
- Migrar os dados atuais: o banco de barracas é zerado (decisão do usuário).
- Hospedagem de produção e build da Play Store (URL definitiva da API, HTTPS obrigatório,
  proxies confiáveis). Continua como hoje: túnel na mesma máquina, HTTPS na ponta do túnel.
  Vira um passo próprio antes de publicar. *(chamada minha)*

## Anti-objetivos

- Um usuário ver ou alterar qualquer dado de barraca a que não está vinculado.
- Ajudante conseguir mudar a chave Pix (clientes pagariam para outra pessoa).
- Pedir senha de novo no meio do trabalho na praia: a sessão é longa.
- Quebrar a página pública do cliente (`/a/{codigo}`, `/api/publico`), que continua sem login.
- Senha guardada em texto, ou o token de sessão guardado em claro no banco.

## Restrições

- Backend: Controller → Service → Repository → Banco; esquema via Flyway em SQL puro
  (`database/migrations`), EF Core só como ORM; nada de `dotnet ef migrations`.
- Nunca editar migration já aplicada: tudo entra numa V7 nova.
- Página do admin no mesmo padrão da página do cliente (HTML + JS puro em `wwwroot`, CSP
  estrita: só scripts e estilos da própria origem, nada inline).
- App em Expo; desenvolvimento continua no Expo Go.

## Abordagens

1. **Sessão guardada no banco (escolhida).** No login a API gera um token aleatório, guarda só
   o hash (SHA-256) numa tabela `sessoes` e devolve o token; o app manda
   `Authorization: Bearer <token>` em toda requisição. Senha com o `PasswordHasher` do .NET
   (PBKDF2), sem o Identity completo. Desativar um usuário ou redefinir a senha derruba as
   sessões na hora. Custa uma consulta ao banco por requisição, irrelevante nesse porte.
2. **JWT.** Não consulta o banco, mas desativar alguém não corta o acesso na hora; resolver isso
   exige token curto + refresh token, mais peças para pouco ganho.
3. **ASP.NET Identity completo.** Cria tabelas próprias pensadas para migrations do EF (briga
   com o Flyway) e traz muito mais do que o necessário.

## Papéis e permissões

Papel do usuário (global): `admin`, `dono` ou `ajudante`. O vínculo com a barraca é que decide o
acesso: `barracas.dono_id` (um dono por barraca) e `barraca_ajudantes` (vários ajudantes; um
ajudante pode estar em várias barracas; um dono pode ter várias barracas).

| Ação na barraca | Dono | Ajudante | Admin (página web) |
|---|---|---|---|
| Ver barraca, Na rua, Histórico, Tabela | sim | sim | — |
| Alugar, encerrar, cancelar, desfazer pedido, Pix, QR | sim | sim | — |
| Criar/editar/excluir itens e preços | sim | **não** (403) | — |
| Editar barraca (dados, Pix, local) | sim | **não** (403) | sim |
| Criar barraca, escolher dono e ajudantes | não | não | sim |
| Excluir barraca | não | não | sim |

- No app ninguém cria barraca: o botão "Cadastrar barraca" sai.
- No app, o ajudante não vê os controles de edição (lápis da barraca, adicionar/editar item e
  preço); a API bloqueia do mesmo jeito.
- O admin não usa o app para operar barracas (não está vinculado a nenhuma). Se entrar no app,
  vê a lista vazia. *(chamada minha)*
- Usuário só pode ser vinculado conforme o papel: `dono_id` aponta para usuário `dono`, e
  `barraca_ajudantes` só aceita usuário `ajudante`. *(chamada minha: evita confusão de papéis)*
- Não dá para desativar um dono que ainda tem barracas: a API responde 409 e a página pede
  para trocar o dono dessas barracas antes. Assim nenhuma barraca fica sem alguém que possa
  editar a tabela e o Pix. *(chamada minha)*

## Banco — `V7__cria_usuarios_e_sessoes.sql`

Começa apagando tudo o que é de barraca (`DELETE` em `barracas` com os `CASCADE` existentes, ou
`TRUNCATE ... CASCADE` nas tabelas de barraca, itens, preços, aluguéis e dispositivos).

### `usuarios`

| campo | tipo | obs |
|---|---|---|
| `id` | uuid PK | |
| `nome` | varchar(120) NOT NULL | |
| `usuario` | varchar(60) NOT NULL | login; único sem diferenciar maiúsculas (índice único em `lower(usuario)`); só letras, números, `.`, `_`, `-` |
| `senha_hash` | varchar(255) NOT NULL | formato do `PasswordHasher` |
| `papel` | varchar(10) NOT NULL | CHECK `admin`, `dono`, `ajudante` |
| `cpf` | char(11) | só dígitos, dígitos verificadores validados; único quando preenchido |
| `telefone` | varchar(20) | |
| `email` | varchar(254) | |
| `ativo` | boolean NOT NULL DEFAULT true | |
| `criado_em`, `atualizado_em` | timestamptz NOT NULL | |

CPF, telefone e e-mail são obrigatórios para `dono` e `ajudante` (validado no Service) e
opcionais para `admin`.

### `sessoes`

| campo | tipo | obs |
|---|---|---|
| `id` | uuid PK | |
| `usuario_id` | uuid NOT NULL FK → `usuarios` ON DELETE CASCADE | |
| `token_hash` | char(64) NOT NULL UNIQUE | SHA-256 em hex do token |
| `criado_em` | timestamptz NOT NULL | |
| `expira_em` | timestamptz NOT NULL | |
| `ultimo_uso_em` | timestamptz NOT NULL | |

### Mudanças em tabelas existentes

- `barracas.dono_id` uuid NOT NULL FK → `usuarios` (sem cascade: não se apaga usuário).
  Índice em `dono_id`.
- `barraca_ajudantes`: `barraca_id` FK → `barracas` ON DELETE CASCADE, `usuario_id` FK →
  `usuarios`, PK (`barraca_id`, `usuario_id`), `criado_em`. Índice em `usuario_id`.
- `barraca_dispositivos.usuario_id` uuid NOT NULL FK → `usuarios` ON DELETE CASCADE: quem
  registrou o celular. Serve para parar o push quando a pessoa sai do app ou perde o vínculo.
- `barraca_dispositivos`: a unicidade muda de `token_push` para (`token_push`, `barraca_id`).
  Quem está em várias barracas recebe o push de todas, não só da última que abriu. O
  `DispositivoService` deixa de "mover" o token entre barracas; o logout apaga todas as
  linhas daquele token. *(chamada minha)*

## Backend

### Autenticação

- `POST /api/auth/login` `{ usuario, senha }` → `{ token, usuario: { id, nome, usuario, papel } }`.
  Usuário inexistente, senha errada e usuário desativado dão a mesma resposta (401, "Usuário
  ou senha inválidos"). Rate limit por IP (política nova, ~10 tentativas/minuto).
- `POST /api/auth/logout` → apaga a sessão atual (e o token push enviado no corpo, se houver).
- `GET /api/auth/eu` → dados do usuário logado (o app usa para validar a sessão ao abrir).
- `PUT /api/auth/senha` `{ senhaAtual, novaSenha }` → troca a própria senha; derruba as outras
  sessões do usuário e mantém a atual.
- Token: 32 bytes aleatórios (`RandomNumberGenerator`), em base64url. Validade de **90 dias,
  renovada a cada uso** (atualizar `expira_em`/`ultimo_uso_em` no máximo uma vez por hora para
  não escrever no banco a cada requisição). Sessão vencida ou de usuário inativo → 401.
- Senha forte, valendo para todo usuário (criada pelo admin, redefinida ou trocada no app, e no
  `criar-admin`): **mínimo de 12 caracteres, com pelo menos 1 letra maiúscula, 1 minúscula, 1
  número e 1 caractere especial** (qualquer coisa que não seja letra, número ou espaço), e não
  pode conter o próprio nome de usuário. Máximo de 128 caracteres. A API devolve uma mensagem
  dizendo exatamente o que falta; o app e a página do admin mostram a regra junto do campo.
  *(regra pedida pelo usuário; o tamanho 12 é chamada minha)*
- Implementação: um `AuthenticationHandler` próprio (esquema "Sessao") que lê o Bearer, busca a
  sessão pelo hash e monta o `ClaimsPrincipal` (id, papel). Controllers do dono e do admin com
  `[Authorize]`; admin com `[Authorize(Roles = "admin")]`. Rotas públicas e de login com
  `[AllowAnonymous]`.

### Acesso às barracas

- Um serviço de acesso (ex.: `IAcessoBarraca`) responde, para o usuário logado e uma barraca,
  se ele é `dono`, `ajudante` ou nada. Rotas que recebem `itemId`, `precoId` ou `aluguelId`
  descobrem a barraca a partir do registro.
- Sem vínculo → **404** (de fora, a barraca alheia não existe). Vínculo de ajudante em ação só
  do dono → **403**.
- `GET /api/barracas` passa a devolver só as barracas do usuário logado (como dono ou
  ajudante). Cada barraca vem com o campo `meuPapel` (`dono` | `ajudante`) para o app decidir
  o que mostrar.
- `POST /api/barracas` e `DELETE /api/barracas/{id}` deixam de existir para o app (passam a
  ser do admin). `PUT /api/barracas/{id}` continua para o dono.
- `PUT /api/barracas/{id}/dispositivos` grava também `usuario_id`. Ao tirar um ajudante de
  uma barraca (ou trocar o dono), os dispositivos dele naquela barraca são apagados.

### Admin — `/api/admin/...` (só papel `admin`)

- Usuários: listar (com filtro por papel e busca), obter, criar, editar (nome, usuário, papel,
  CPF, telefone, e-mail, ativo), redefinir senha (`PUT .../senha`, o admin digita a nova).
  Desativar ou redefinir senha apaga as sessões do usuário e os dispositivos dele.
  Desativar dono que ainda tem barracas → 409 (ver Papéis e permissões).
  Mudar o papel de alguém que está vinculado a barracas com outro papel → 409.
- Barracas: listar todas (com dono e ajudantes), obter, criar, editar (todos os campos da
  barraca + `donoId` + lista de `ajudanteIds`), excluir (mesma regra de hoje).
- Usuário/CPF repetido → 409.

### Primeiro admin

Comando de linha na própria API: `dotnet run -- criar-admin <usuario>` pede a senha no
terminal e cria o usuário `admin` (ou redefine a senha se já existir). *(chamada minha: não deixa
senha em arquivo de configuração)*

### Segurança

- Sai a trava "rotas do dono só na rede local" para as rotas da API; elas passam a depender do
  login. O Swagger continua bloqueado de fora (só rede local / desenvolvimento).
- A página do admin (`/admin`) e `/api/auth` e `/api/admin` ficam acessíveis pela internet, com
  os mesmos cabeçalhos de segurança da página do cliente (CSP estrita) e rate limit no login.
- A página do cliente e `/api/publico` não mudam.

## Página do admin — `wwwroot/admin`

HTML + JS + CSS puro, servida em `/admin`, mesma identidade visual da página do cliente.
Login próprio (o mesmo `POST /api/auth/login`, recusa quem não é `admin`); token guardado em
`sessionStorage` (fechou a aba, sai). *(chamada minha)*

```
GPMARKET · ADMIN                                  [sair]
─────────────────────────────────────────────────────
[ Usuários ]  [ Barracas ]

Usuários                               [+ novo usuário]
Nome            Usuário   Papel     CPF          Ativo
João Silva      joao      dono      123.456...   ✓    [editar] [redefinir senha]
Ana Souza       ana       ajudante  987.654...   ✓    [editar] [redefinir senha]

Barracas                               [+ nova barraca]
Barraca do João   Praia Grande/SP   dono: João   ajudantes: Ana   [editar]
```

No formulário da barraca: campos da barraca (os mesmos do app, menos o mapa — latitude e
longitude o dono marca pelo GPS no app), dono escolhido numa lista de donos ativos e ajudantes
marcados numa lista de ajudantes ativos.

## App

- **Tela de login** (nova, rota `/login`): usuário, senha, "Entrar". Mensagem de erro da API.
- **Token** guardado com `expo-secure-store` (dependência nova). Na web (só desenvolvimento),
  cai para memória/`localStorage`.
- **Contexto de sessão** no `_layout.tsx` raiz: ao abrir, lê o token e chama `GET /api/auth/eu`;
  sem token ou 401 → `/login`. Sem conexão → mantém o usuário entrado com os dados salvos e
  deixa as telas mostrarem o erro de rede de sempre.
- `api/http.ts` acrescenta `Authorization` em toda requisição; qualquer 401 limpa a sessão e
  manda para `/login`.
- **Tela inicial** (`index.tsx`): sem "Cadastrar barraca"; texto de lista vazia passa a ser
  "Você ainda não está em nenhuma barraca. Fale com o administrador." Se a pessoa tem uma
  barraca só, abre direto nela (com `replace`, para o voltar não cair numa lista de um item).
  No topo, ações "Trocar senha" e "Sair".
- **Trocar senha**: tela simples (senha atual, nova, repetir nova).
- **Sair**: chama `/api/auth/logout` mandando o token push deste celular, apaga o token local,
  volta para `/login`.
- **Ajudante** (`meuPapel === 'ajudante'`): sem o lápis de editar barraca; Tabela só leitura
  (sem adicionar/editar itens e preços). Vê Na rua e Histórico normalmente.
- `barraca/editar.tsx` deixa de criar barraca (só edita).

## Testes

Seguem o padrão de `GpMarket.Api.Tests` (fakes de repositório):

- Login: senha certa/errada, usuário inativo, sessão vencida, renovação da validade.
- Acesso: dono, ajudante e estranho em cada tipo de rota (barraca, item, preço, aluguel,
  dispositivo) → 200 / 403 / 404 conforme a tabela de permissões.
- Admin: criar usuário com CPF inválido/repetido, desativar derruba sessões, vínculo com papel
  errado recusado, trocar ajudantes apaga dispositivos.

## Fica para quem implementar

- Nomes exatos de classes, DTOs e arquivos, seguindo o que o projeto já usa.
- Layout fino da página do admin e da tela de login, dentro do tema existente (`theme.ts`,
  `pagina.css`).
- Atualizar o README (endpoints novos, comando `criar-admin`, fim da trava de rede local).
