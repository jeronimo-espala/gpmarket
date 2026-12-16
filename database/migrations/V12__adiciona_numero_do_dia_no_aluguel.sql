-- "Cliente #07": número do aluguel que recomeça todo dia (Brasília), por barraca. Aluguéis
-- anteriores ficam sem número. O índice único barra o repetido quando dois aparelhos criam ao
-- mesmo tempo; o servidor então tenta o número seguinte (Repositories/AluguelRepository.cs).
-- Mapeada em backend/GpMarket.Api/Data/AppDbContext.cs (Aluguel).
ALTER TABLE alugueis ADD COLUMN numero_do_dia smallint CONSTRAINT ck_alugueis_numero_do_dia CHECK (numero_do_dia > 0);

CREATE UNIQUE INDEX ux_alugueis_numero_do_dia
    ON alugueis (barraca_id, ((iniciado_em AT TIME ZONE 'America/Sao_Paulo')::date), numero_do_dia)
    WHERE numero_do_dia IS NOT NULL;
