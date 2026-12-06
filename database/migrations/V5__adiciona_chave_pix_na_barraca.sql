-- Chave Pix da barraca: o app gera o QR/copia e cola do Pix com o valor ao encerrar o aluguel.
-- A chave fica gravada já no formato que o Pix exige para o tipo (o backend normaliza):
--   cpf/cnpj: só dígitos; telefone: +55DDDNUMERO; email: minúsculo; aleatoria: UUID minúsculo.

ALTER TABLE barracas
    ADD COLUMN pix_tipo_chave varchar(20)
        CHECK (pix_tipo_chave IN ('cpf', 'cnpj', 'email', 'telefone', 'aleatoria')),
    ADD COLUMN pix_chave varchar(77),
    ADD CONSTRAINT ck_barracas_pix_completo
        CHECK ((pix_tipo_chave IS NULL) = (pix_chave IS NULL));
