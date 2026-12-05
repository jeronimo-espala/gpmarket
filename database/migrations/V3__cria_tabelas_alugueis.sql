-- Aluguel: o dono da barraca escolhe os itens e a modalidade no app, que cria o aluguel
-- e mostra um QR code com um link contendo codigo_acesso. O cliente lê o QR com a câmera,
-- abre uma página web e compartilha a localização do celular, gravada aqui.
-- O link só aceita localização enquanto o aluguel está 'ativo'.
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs (Aluguel, AluguelItem).

CREATE TABLE alugueis (
    id                  uuid              PRIMARY KEY,
    barraca_id          uuid              NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    codigo_acesso       varchar(16)       NOT NULL,
    cliente_nome        varchar(120),
    cliente_telefone    varchar(20),
    latitude            double precision  CHECK (latitude BETWEEN -90 AND 90),
    longitude           double precision  CHECK (longitude BETWEEN -180 AND 180),
    precisao_metros     double precision  CHECK (precisao_metros >= 0),
    localizacao_origem  varchar(20)       CHECK (localizacao_origem IN ('cliente', 'manual')),
    localizacao_em      timestamptz,
    status              varchar(20)       NOT NULL DEFAULT 'ativo'
                                          CHECK (status IN ('ativo', 'finalizado', 'cancelado')),
    iniciado_em         timestamptz       NOT NULL,
    finalizado_em       timestamptz,
    valor_total         numeric(10,2)     CHECK (valor_total >= 0), -- editável pelo dono ao finalizar
    criado_em           timestamptz       NOT NULL,
    atualizado_em       timestamptz       NOT NULL,
    CONSTRAINT uq_alugueis_codigo_acesso UNIQUE (codigo_acesso),
    -- Localização: ou vem completa (lat, long, origem, data) ou não vem.
    CONSTRAINT ck_alugueis_localizacao CHECK (
        (latitude IS NULL AND longitude IS NULL AND localizacao_origem IS NULL AND localizacao_em IS NULL)
        OR (latitude IS NOT NULL AND longitude IS NOT NULL AND localizacao_origem IS NOT NULL AND localizacao_em IS NOT NULL)
    ),
    -- Só aluguel encerrado (finalizado ou cancelado) tem data de fim.
    CONSTRAINT ck_alugueis_finalizado_em CHECK ((status = 'ativo') = (finalizado_em IS NULL))
);

CREATE INDEX ix_alugueis_barraca_status ON alugueis (barraca_id, status);

-- Cada linha é um item da barraca com a quantidade alugada. valor_tabela é o preço unitário
-- copiado de barraca_precos no momento do aluguel; valor_unitario é o que foi cobrado
-- (começa igual e o dono pode editar). Mudar o preço depois não altera aluguéis já feitos.
-- Um item com histórico de aluguel não pode ser excluído (desative-o); excluir a barraca
-- apaga tudo em cascata. A FK do item é DEFERRABLE INITIALLY DEFERRED para que, na
-- cascata da barraca, a checagem rode só no fim da transação, depois que os aluguéis
-- também foram apagados (sem isso o Postgres barra a exclusão da barraca).
CREATE TABLE aluguel_itens (
    id               uuid           PRIMARY KEY,
    aluguel_id       uuid           NOT NULL REFERENCES alugueis (id) ON DELETE CASCADE,
    barraca_item_id  uuid           NOT NULL REFERENCES barraca_itens (id) DEFERRABLE INITIALLY DEFERRED,
    quantidade       integer        NOT NULL CHECK (quantidade > 0),
    modalidade       varchar(20)    NOT NULL CHECK (modalidade IN ('hora', 'diaria', 'periodo')),
    duracao_horas    integer,
    valor_tabela     numeric(10,2)  NOT NULL CHECK (valor_tabela >= 0),
    valor_unitario   numeric(10,2)  NOT NULL CHECK (valor_unitario >= 0),
    CONSTRAINT ck_aluguel_itens_duracao CHECK (
        (modalidade = 'periodo' AND duracao_horas IS NOT NULL AND duracao_horas > 0)
        OR (modalidade <> 'periodo' AND duracao_horas IS NULL)
    )
);

CREATE INDEX ix_aluguel_itens_aluguel ON aluguel_itens (aluguel_id);
CREATE INDEX ix_aluguel_itens_barraca_item ON aluguel_itens (barraca_item_id);
