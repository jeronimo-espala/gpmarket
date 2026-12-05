-- Itens que uma barraca disponibiliza para aluguel, e a tabela de preços da barraca.
-- Cada linha de guarda_sois/cadeiras_praia é um item físico, identificado por um código
-- único dentro da barraca, para que o aluguel saiba exatamente qual item saiu.
-- O preço não fica no item: é configurado pelo dono em barraca_precos, por tipo de item
-- e modalidade de cobrança (hora, diária ou período de X horas).
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs (GuardaSol, CadeiraPraia, BarracaPreco).

CREATE TABLE guarda_sois (
    id             uuid           PRIMARY KEY,
    barraca_id     uuid           NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    codigo         varchar(20)    NOT NULL,
    descricao      varchar(200),
    ativo          boolean        NOT NULL DEFAULT true,
    criado_em      timestamptz    NOT NULL,
    atualizado_em  timestamptz    NOT NULL,
    CONSTRAINT uq_guarda_sois_barraca_codigo UNIQUE (barraca_id, codigo)
);

CREATE TABLE cadeiras_praia (
    id             uuid           PRIMARY KEY,
    barraca_id     uuid           NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    codigo         varchar(20)    NOT NULL,
    descricao      varchar(200),
    ativa          boolean        NOT NULL DEFAULT true,
    criado_em      timestamptz    NOT NULL,
    atualizado_em  timestamptz    NOT NULL,
    CONSTRAINT uq_cadeiras_praia_barraca_codigo UNIQUE (barraca_id, codigo)
);

-- Uma barraca pode oferecer várias modalidades ao mesmo tempo; o cliente escolhe ao alugar.
-- duracao_horas só é preenchida na modalidade 'periodo' (ex: 4 = período de 4 horas).
CREATE TABLE barraca_precos (
    id             uuid           PRIMARY KEY,
    barraca_id     uuid           NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    tipo_item      varchar(20)    NOT NULL CHECK (tipo_item IN ('guarda_sol', 'cadeira_praia')),
    modalidade     varchar(20)    NOT NULL CHECK (modalidade IN ('hora', 'diaria', 'periodo')),
    duracao_horas  integer,
    valor          numeric(10,2)  NOT NULL CHECK (valor >= 0),
    ativo          boolean        NOT NULL DEFAULT true,
    criado_em      timestamptz    NOT NULL,
    atualizado_em  timestamptz    NOT NULL,
    CONSTRAINT ck_barraca_precos_duracao CHECK (
        (modalidade = 'periodo' AND duracao_horas IS NOT NULL AND duracao_horas > 0)
        OR (modalidade <> 'periodo' AND duracao_horas IS NULL)
    ),
    -- Não repete a mesma opção (ex: duas "diárias" de guarda-sol) na mesma barraca.
    CONSTRAINT uq_barraca_precos_opcao
        UNIQUE NULLS NOT DISTINCT (barraca_id, tipo_item, modalidade, duracao_horas)
);
