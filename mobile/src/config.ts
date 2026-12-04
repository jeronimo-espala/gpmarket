// URL da API .NET.
// - Emulador Android: http://10.0.2.2:5080
// - Celular físico (Expo Go): use o IP da sua máquina na rede, ex: http://192.168.0.10:5080
// Pode ser sobrescrita com a variável EXPO_PUBLIC_API_URL.
export const API_URL = process.env.EXPO_PUBLIC_API_URL ?? 'http://10.0.2.2:5080';
