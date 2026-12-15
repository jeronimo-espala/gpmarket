-- Localização do cliente vira opcional por barraca (o admin liga para quem quiser).
-- As barracas que já existem continuam usando; as novas nascem sem.
ALTER TABLE barracas ADD COLUMN localizacao_cliente boolean NOT NULL DEFAULT true;
ALTER TABLE barracas ALTER COLUMN localizacao_cliente SET DEFAULT false;
