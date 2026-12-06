-- Celulares que recebem notificação push da barraca (dono, ajudante...).
-- O app registra o token da Expo (ExponentPushToken[...]) ao abrir a barraca; quando o cliente
-- pede para encerrar pela página do QR, o backend manda o push para todos os tokens da barraca.
-- O token é único: o mesmo celular registrado em outra barraca passa a valer só para a nova.
-- Token que a Expo diz não existir mais (DeviceNotRegistered) é apagado pelo backend.
-- Mapeada em backend/GpMarket.Api/Data/AppDbContext.cs (BarracaDispositivo).

CREATE TABLE barraca_dispositivos (
    id            uuid         PRIMARY KEY,
    barraca_id    uuid         NOT NULL REFERENCES barracas (id) ON DELETE CASCADE,
    token_push    varchar(255) NOT NULL,
    plataforma    varchar(10)  NOT NULL CHECK (plataforma IN ('android', 'ios')),
    criado_em     timestamptz  NOT NULL DEFAULT now(),
    atualizado_em timestamptz  NOT NULL DEFAULT now(),
    CONSTRAINT uq_barraca_dispositivos_token_push UNIQUE (token_push)
);

CREATE INDEX ix_barraca_dispositivos_barraca_id ON barraca_dispositivos (barraca_id);
