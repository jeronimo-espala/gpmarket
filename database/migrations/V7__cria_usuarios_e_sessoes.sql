-- Login e controle de acesso.
-- Recomeça do zero: apaga tudo o que é de barraca (itens, preços, aluguéis e dispositivos vão junto
-- pelos CASCADE), porque toda barraca passa a ter um dono (barracas.dono_id NOT NULL).
-- usuarios: quem entra no app. O login (coluna usuario) é único sem diferenciar maiúsculas.
--   papel: admin (cadastra donos), dono (cuida das suas barracas) ou ajudante (opera barracas do dono).
--   CPF, telefone e e-mail são exigidos para dono e ajudante pelo Service; o CPF é único quando preenchido.
-- sessoes: uma linha por login feito; guarda só o SHA-256 (hex) do token, nunca o token.
-- barraca_ajudantes: quais ajudantes podem operar cada barraca (muitos para muitos).
-- barracas.dono_id: dono da barraca; usuário não é apagado, então sem CASCADE.
-- barraca_dispositivos: passa a registrar quem cadastrou o celular (usuario_id), e o mesmo token
--   pode valer para várias barracas (único por token + barraca).
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs.

TRUNCATE barracas CASCADE;

CREATE TABLE usuarios (
    id            uuid         PRIMARY KEY,
    nome          varchar(120) NOT NULL,
    usuario       varchar(60)  NOT NULL,
    senha_hash    varchar(255) NOT NULL,
    papel         varchar(10)  NOT NULL,
    cpf           char(11),
    telefone      varchar(20),
    email         varchar(254),
    ativo         boolean      NOT NULL DEFAULT true,
    criado_em     timestamptz  NOT NULL DEFAULT now(),
    atualizado_em timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT ck_usuarios_papel CHECK (papel IN ('admin', 'dono', 'ajudante'))
);

CREATE UNIQUE INDEX uq_usuarios_usuario ON usuarios (lower(usuario));
CREATE UNIQUE INDEX uq_usuarios_cpf ON usuarios (cpf) WHERE cpf IS NOT NULL;

CREATE TABLE sessoes (
    id            uuid        PRIMARY KEY,
    usuario_id    uuid        NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
    token_hash    char(64)    NOT NULL,
    criado_em     timestamptz NOT NULL DEFAULT now(),
    expira_em     timestamptz NOT NULL,
    ultimo_uso_em timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_sessoes_token_hash UNIQUE (token_hash)
);

CREATE INDEX ix_sessoes_usuario_id ON sessoes (usuario_id);

ALTER TABLE barracas
    ADD COLUMN dono_id uuid NOT NULL REFERENCES usuarios (id);

CREATE INDEX ix_barracas_dono_id ON barracas (dono_id);

CREATE TABLE barraca_ajudantes (
    barraca_id uuid        NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    usuario_id uuid        NOT NULL REFERENCES usuarios (id),
    criado_em  timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT pk_barraca_ajudantes PRIMARY KEY (barraca_id, usuario_id)
);

CREATE INDEX ix_barraca_ajudantes_usuario_id ON barraca_ajudantes (usuario_id);

ALTER TABLE barraca_dispositivos
    ADD COLUMN usuario_id uuid NOT NULL REFERENCES usuarios (id) ON DELETE CASCADE,
    DROP CONSTRAINT uq_barraca_dispositivos_token_push,
    ADD CONSTRAINT uq_barraca_dispositivos_token_barraca UNIQUE (token_push, barraca_id);

CREATE INDEX ix_barraca_dispositivos_usuario_id ON barraca_dispositivos (usuario_id);
