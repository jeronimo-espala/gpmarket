-- Pedido de encerramento: o cliente, na página do QR, avisa que quer encerrar o aluguel.
-- O status continua 'ativo' (quem encerra e cobra é o dono, pelo app); a partir desse
-- momento o tempo deixa de contar no valor calculado. O cliente ou o dono podem desfazer
-- o pedido (volta a NULL), e aí o tempo volta a contar desde o início.
-- Mapeada em backend/GpMarket.Api/Data/AppDbContext.cs (Aluguel.EncerramentoSolicitadoEm).

ALTER TABLE alugueis
    ADD COLUMN encerramento_solicitado_em timestamptz,
    ADD CONSTRAINT ck_alugueis_encerramento_solicitado_em
        CHECK (encerramento_solicitado_em IS NULL OR encerramento_solicitado_em >= iniciado_em);
