// Completa o app.json com as chaves do Google, que ficam fora do git (o repositório é público).
//
// - GOOGLE_MAPS_API_KEY: chave do Maps SDK for Android.
// - GOOGLE_SERVICES_JSON: caminho do google-services.json (Firebase, para o push).
//
// No computador, as duas vêm do mobile/.env.local (ignorado pelo git; veja o .env.example).
// No build da EAS, vêm das variáveis de ambiente do projeto na EAS.
module.exports = ({ config }) => ({
  ...config,
  android: {
    ...config.android,
    googleServicesFile: process.env.GOOGLE_SERVICES_JSON ?? './google-services.json',
  },
  plugins: [
    ...config.plugins,
    ['react-native-maps', { androidGoogleMapsApiKey: process.env.GOOGLE_MAPS_API_KEY }],
  ],
});
