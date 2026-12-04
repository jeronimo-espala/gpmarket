-- Barraca de praia: quem disponibiliza cadeiras e guarda-sóis para aluguel.
-- Mapeada em backend/GpMarket.Api/Data/AppDbContext.cs (entidade Barraca).

CREATE TABLE barracas (
    id             uuid             PRIMARY KEY,
    nome           varchar(120)     NOT NULL,
    descricao      varchar(500),
    telefone       varchar(20),
    praia          varchar(120)     NOT NULL,
    cidade         varchar(120)     NOT NULL,
    estado         char(2)          NOT NULL,
    latitude       double precision,
    longitude      double precision,
    ativa          boolean          NOT NULL DEFAULT true,
    criado_em      timestamptz      NOT NULL,
    atualizado_em  timestamptz      NOT NULL
);

CREATE INDEX ix_barracas_cidade_praia ON barracas (cidade, praia);
