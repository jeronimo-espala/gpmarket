-- Reposição de estoque do dia: quando as cadeiras ou guarda-sóis levados para a praia acabam,
-- o dono manda buscar mais e lança aqui "+10" (ou "-2" para retirar/corrigir).
-- Cada lançamento vale só no dia (de Brasília) em que foi feito: o estoque do dia de um item é
-- barraca_itens.quantidade_total + soma das reposições de hoje. No dia seguinte volta ao total.
-- criado_por_id é o dono que lançou (só o dono repõe).
-- Mapeada em backend/GpMarket.Api/Data/AppDbContext.cs (BarracaItemReposicao).

CREATE TABLE barraca_item_reposicoes (
    id               uuid         PRIMARY KEY,
    barraca_item_id  uuid         NOT NULL REFERENCES barraca_itens (id) ON DELETE CASCADE,
    quantidade       integer      NOT NULL CHECK (quantidade <> 0),
    criado_por_id    uuid         REFERENCES usuarios (id) ON DELETE SET NULL,
    criado_em        timestamptz  NOT NULL
);

CREATE INDEX ix_barraca_item_reposicoes_item_criado_em
    ON barraca_item_reposicoes (barraca_item_id, criado_em);
