-- Pagamento do aluguel: forma (pix/dinheiro/cartao), se o cliente paga no fim, e quando o dono
-- confirmou "Recebi" (pago_em vazio = a receber). Aluguéis anteriores: pagar no fim (como era);
-- os já finalizados contam como recebidos na hora do encerramento.
-- Mapeadas em backend/GpMarket.Api/Data/AppDbContext.cs (Aluguel).
ALTER TABLE alugueis
    ADD COLUMN forma_pagamento varchar(20)
        CONSTRAINT ck_alugueis_forma_pagamento CHECK (forma_pagamento IN ('pix', 'dinheiro', 'cartao')),
    ADD COLUMN pagar_no_fim boolean NOT NULL DEFAULT true,
    ADD COLUMN pago_em timestamptz;

ALTER TABLE alugueis ALTER COLUMN pagar_no_fim SET DEFAULT false;
UPDATE alugueis SET pago_em = finalizado_em WHERE status = 'finalizado';
