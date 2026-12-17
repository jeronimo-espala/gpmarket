-- Modo do dia: "lotada" (só o QR do Pix) ou "tranquila" (nome, celular e página do cliente).
-- Substitui a opção do admin localizacao_cliente. O aluguel guarda o modo em que nasceu.
ALTER TABLE barracas ADD COLUMN modo varchar(20) NOT NULL DEFAULT 'lotada'
    CONSTRAINT ck_barracas_modo CHECK (modo IN ('lotada', 'tranquila'));
UPDATE barracas SET modo = 'tranquila' WHERE localizacao_cliente;
ALTER TABLE barracas DROP COLUMN localizacao_cliente;

ALTER TABLE alugueis ADD COLUMN modo varchar(20) NOT NULL DEFAULT 'lotada'
    CONSTRAINT ck_alugueis_modo CHECK (modo IN ('lotada', 'tranquila'));
