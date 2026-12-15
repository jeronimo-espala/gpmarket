-- Quem fez cada aluguel: criado_por_id é o usuário (dono ou ajudante) que criou no app;
-- encerrado_por_id é quem finalizou ou cancelou. A API grava os dois a partir do login.
-- Aluguéis anteriores a esta versão ficam com os dois nulos ("não registrado" no painel).
-- Usuário não é apagado (só desativado), então sem ON DELETE.
-- O índice em (barraca_id, finalizado_em) serve às consultas por período do painel do dono.
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs (Aluguel).

ALTER TABLE alugueis
    ADD COLUMN criado_por_id    uuid REFERENCES usuarios (id),
    ADD COLUMN encerrado_por_id uuid REFERENCES usuarios (id);

CREATE INDEX ix_alugueis_barraca_finalizado_em ON alugueis (barraca_id, finalizado_em);
