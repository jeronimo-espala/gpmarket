-- Itens que uma barraca aluga e a tabela de preços de cada um.
-- O item é genérico (guarda-sol, cadeira de praia, mesa, cooler...) e controlado por
-- quantidade: o dono informa quantas unidades tem, não cadastra cada unidade.
-- O preço é configurado pelo dono por item e modalidade (hora, diária ou período de X horas).
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs (BarracaItem, BarracaPreco).

CREATE TABLE barraca_itens (
    id                uuid           PRIMARY KEY,
    barraca_id        uuid           NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    nome              varchar(60)    NOT NULL,
    quantidade_total  integer        NOT NULL CHECK (quantidade_total >= 0),
    ativo             boolean        NOT NULL DEFAULT true,
    criado_em         timestamptz    NOT NULL,
    atualizado_em     timestamptz    NOT NULL,
    CONSTRAINT uq_barraca_itens_barraca_nome UNIQUE (barraca_id, nome)
);

-- Um item pode ter várias modalidades ao mesmo tempo; o dono escolhe ao alugar.
-- duracao_horas só é preenchida na modalidade 'periodo' (ex: 4 = período de 4 horas).
CREATE TABLE barraca_precos (
    id               uuid           PRIMARY KEY,
    barraca_item_id  uuid           NOT NULL REFERENCES barraca_itens (id) ON DELETE CASCADE,
    modalidade       varchar(20)    NOT NULL CHECK (modalidade IN ('hora', 'diaria', 'periodo')),
    duracao_horas    integer,
    valor            numeric(10,2)  NOT NULL CHECK (valor >= 0),
    ativo            boolean        NOT NULL DEFAULT true,
    criado_em        timestamptz    NOT NULL,
    atualizado_em    timestamptz    NOT NULL,
    CONSTRAINT ck_barraca_precos_duracao CHECK (
        (modalidade = 'periodo' AND duracao_horas IS NOT NULL AND duracao_horas > 0)
        OR (modalidade <> 'periodo' AND duracao_horas IS NULL)
    ),
    -- Não repete a mesma opção (ex: duas "diárias" de guarda-sol).
    CONSTRAINT uq_barraca_precos_opcao
        UNIQUE NULLS NOT DISTINCT (barraca_item_id, modalidade, duracao_horas)
);
