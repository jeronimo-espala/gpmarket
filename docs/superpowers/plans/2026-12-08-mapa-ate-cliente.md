# Mapa até o cliente — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Na tela do aluguel ativo, mostrar o celular e o cliente no mesmo mapa, girando com a bússola, com a distância, para o dono/ajudante saber para que lado ir.

**Architecture:** Funções puras de geografia em `mobile/src/lib/geo.ts` (testadas com o test runner nativo do Node, sem dependência nova). Um hook `usePosicaoERumo` liga GPS e bússola do `expo-location` só com a tela em foco e o app em primeiro plano. Um componente `MapaAteCliente` (com versão `.web.tsx`) desenha os dois pontos, a linha e a distância, e move a câmera do `react-native-maps` com centro, rumo e zoom calculados. A tela do aluguel usa esse componente só quando o aluguel está ativo.

**Tech Stack:** Expo 58 / React Native 0.88, `expo-location`, `react-native-maps` (Google Maps no Android), TypeScript 6, `node --test` (Node 26, roda `.ts` direto).

**Spec:** `docs/superpowers/specs/2026-12-08-mapa-ate-cliente-design.md`

## Global Constraints

- Só no app (`mobile/`). Nada muda no backend nem na página do cliente (`wwwroot/cliente`).
- A posição do celular **nunca** vai para o servidor.
- Só para aluguel com `status === 'ativo'` e com `latitude`/`longitude` do cliente. Finalizado/cancelado: mapa parado de hoje (`MapaPonto`).
- Sem permissão ou sem GPS: mapa de hoje (só o cliente) + nota exata: `Ative a localização para ver o caminho até o cliente.`
- Distância: `Cliente a 85 m` (arredondada a 5 m); abaixo de 15 m: `Cliente bem perto`; a partir de 1000 m: `Cliente a 1,2 km`.
- Mapa sem arrastar, sem girar, sem inclinar e sem zoom com o dedo: a câmera é toda do app (decisão minha — o spec deixava o zoom com pinça como opcional, mas cada giro da bússola reposicionaria a câmera e desfaria o zoom).
- O mapa só gira quando o rumo muda 5° ou mais.
- GPS e bússola ligados só com a tela em foco e o app em primeiro plano.
- Textos da interface em português, no tom do app.
- Nada de dependência nova no `package.json` (só o script `test`).
- Commits só com os arquivos da tarefa; a árvore tem mudanças não relacionadas que não devem entrar.

## Review Focus

- **Celular sem bússola ou bússola devolvendo -1:** o mapa fica com o norte para cima e o resto funciona. Coberto pelo teste `rumoValido` na Tarefa 1.
- **Rumo cruzando o norte (359° → 2°):** isso é uma mudança de 3°, não de 357°, então o mapa não pode dar uma volta inteira. Coberto pelo teste `mudouRumo` na Tarefa 1.
- **Cliente muito perto (0–5 m) ou muito longe (vários km):** o zoom fica preso entre 14 e 19 e o texto continua legível. Coberto pelos testes `zoomParaEnquadrar` e `textoDistancia` na Tarefa 1.
- **Localização do celular desligada no meio do uso:** o `watchPositionAsync` falha e a tela cai no mapa de hoje com a nota, sem travar. Verificado no teste manual da Tarefa 3, passo 4.
- **Sair da tela ou mandar o app para o fundo:** GPS e bússola desligam. Verificado no teste manual da Tarefa 3, passo 5.

---

### Task 1: Funções de geografia

**Files:**
- Create: `mobile/src/lib/geo.ts`
- Create: `mobile/src/lib/geo.test.ts`
- Modify: `mobile/package.json` (script `test`)
- Modify: `mobile/tsconfig.json` (`allowImportingTsExtensions: true`, porque o teste importa `./geo.ts` com extensão, que é o que o Node exige)

**Interfaces:**
- Produces (todas exportadas de `mobile/src/lib/geo.ts`; `Ponto` é `{ latitude: number; longitude: number }`, declarado aqui para não depender de componente — `features/barraca/MapaPonto.tsx` continua com o seu, que é estruturalmente igual):
  - `distanciaMetros(a: Ponto, b: Ponto): number`: haversine, raio da Terra 6371000 m
  - `textoDistancia(metros: number): string`
  - `centroEntre(a: Ponto, b: Ponto): Ponto`: média simples das coordenadas
  - `zoomParaEnquadrar(metros: number, latitude: number, alturaDp: number): number`
  - `rumoValido(trueHeading: number, magHeading: number): number | null`
  - `mudouRumo(anterior: number | null, novo: number, limiar?: number): boolean` (limiar padrão 5)

- [ ] **Step 1: Write the failing tests** em `mobile/src/lib/geo.test.ts`, com `import { test } from 'node:test'`, `import assert from 'node:assert/strict'` e `import { ... } from './geo.ts'`:

```ts
const praia = { latitude: -23.9935, longitude: -46.2565 };

test('distanciaMetros: mesmo ponto é zero', () => assert.equal(distanciaMetros(praia, praia), 0));
test('distanciaMetros: 0,001° de latitude ≈ 111 m', () => {
  const d = distanciaMetros(praia, { ...praia, latitude: praia.latitude + 0.001 });
  assert.ok(Math.abs(d - 111.2) < 0.5, String(d));
});

test('textoDistancia', () => {
  assert.equal(textoDistancia(0), 'Cliente bem perto');
  assert.equal(textoDistancia(14.9), 'Cliente bem perto');
  assert.equal(textoDistancia(15), 'Cliente a 15 m');
  assert.equal(textoDistancia(87), 'Cliente a 85 m');
  assert.equal(textoDistancia(88), 'Cliente a 90 m');
  assert.equal(textoDistancia(999), 'Cliente a 1,0 km'); // 999 arredonda para 1000 m: passa para km
  assert.equal(textoDistancia(1234), 'Cliente a 1,2 km');
});

test('centroEntre', () =>
  assert.deepEqual(centroEntre({ latitude: -24, longitude: -46 }, { latitude: -23, longitude: -45 }), { latitude: -23.5, longitude: -45.5 }));

test('zoomParaEnquadrar', () => {
  assert.ok(Math.abs(zoomParaEnquadrar(100, -23, 200) - 17.55) < 0.01);
  assert.equal(zoomParaEnquadrar(5, -23, 200), 19);
  assert.equal(zoomParaEnquadrar(0, -23, 200), 19);
  assert.equal(zoomParaEnquadrar(20000, -23, 200), 14);
});

test('rumoValido', () => {
  assert.equal(rumoValido(90, 85), 90);
  assert.equal(rumoValido(-1, 85), 85);   // sem norte verdadeiro: usa o magnético
  assert.equal(rumoValido(-1, -1), null); // sem bússola
});

test('mudouRumo', () => {
  assert.equal(mudouRumo(null, 10), true);
  assert.equal(mudouRumo(10, 14), false);
  assert.equal(mudouRumo(10, 15), true);
  assert.equal(mudouRumo(359, 2), false); // cruza o norte: 3°
  assert.equal(mudouRumo(358, 5), true);  // cruza o norte: 7°
});
```

- [ ] **Step 2: Add `"test": "node --test src/**/*.test.ts"` to `mobile/package.json` scripts and `"allowImportingTsExtensions": true` to `compilerOptions` in `mobile/tsconfig.json`**

- [ ] **Step 3: Run to verify it fails**

Run: `cd mobile && npm test`
Expected: FAIL — não encontra `./geo.ts`.

- [ ] **Step 4: Implement `mobile/src/lib/geo.ts`**

Regras que o teste não deixa óbvias:
- `textoDistancia`: `< 15` → `Cliente bem perto`; senão arredonda para o múltiplo de 5 mais próximo; se o arredondado `>= 1000`, mostra em km com uma casa e vírgula (`(m/1000).toFixed(1).replace('.', ',')`).
- `zoomParaEnquadrar`: a linha entre os dois pontos pode ficar em qualquer direção depois do giro, então tem que caber na menor dimensão do mapa (a altura), com folga de 1,5×:
  ```ts
  const mpp = (metros * 1.5) / alturaDp;            // metros por dp desejados
  const z = Math.log2((156543.03392 * Math.cos(latitude * Math.PI / 180)) / mpp);
  return Math.min(19, Math.max(14, z));            // metros 0 → mpp 0 → z Infinity → 19
  ```
- `rumoValido`: `trueHeading >= 0` → ele; senão `magHeading >= 0` → ele; senão `null`.
- `mudouRumo`: diferença angular `Math.abs(((novo - anterior + 540) % 360) - 180)` comparada com `>= limiar`; `anterior === null` → `true`.

- [ ] **Step 5: Run to verify it passes**

Run: `cd mobile && npm test && npm run typecheck`
Expected: todos os testes PASS; `tsc` sem erros.

- [ ] **Step 6: Commit**

```bash
git add mobile/src/lib/geo.ts mobile/src/lib/geo.test.ts mobile/package.json mobile/tsconfig.json
git commit -m "Adiciona cálculos de distância, zoom e rumo para o mapa até o cliente"
```

---

### Task 2: Hook de posição e rumo

**Files:**
- Create: `mobile/src/features/aluguel/usePosicaoERumo.ts`

**Interfaces:**
- Consumes: `Ponto`, `rumoValido`, `mudouRumo` de `../../lib/geo`
- Produces:
  ```ts
  export type EstadoPosicao =
    | { tipo: 'buscando' }
    | { tipo: 'indisponivel' }                          // sem permissão, GPS desligado ou erro
    | { tipo: 'ok'; posicao: Ponto; rumo: number | null };
  export function usePosicaoERumo(ligado: boolean): EstadoPosicao;
  ```

- [ ] **Step 1: Implement `usePosicaoERumo(ligado)`**

Comportamento:
- Com `ligado === false`: não pede permissão, não liga nada, devolve `{ tipo: 'indisponivel' }`.
- Liga com `useFocusEffect` (de `expo-router`, como a tela do aluguel faz) **e** só enquanto `AppState.currentState === 'active'`. Ao perder o foco, ir para o fundo ou desmontar, chama `.remove()` nas duas assinaturas. Ao voltar para `'active'`, religa.
- `Location.requestForegroundPermissionsAsync()`; se não for `granted` → `indisponivel`.
- `Location.watchPositionAsync({ accuracy: Location.Accuracy.High, distanceInterval: 3, timeInterval: 2000 }, ...)`. Se rejeitar (localização do celular desligada) → `indisponivel`.
- `Location.watchHeadingAsync(h => ...)`: `rumoValido(h.trueHeading, h.magHeading)`. Só atualiza o estado quando `mudouRumo(atual, novo)` for verdadeiro (é isso que evita o tremor). Se a assinatura da bússola falhar, segue com `rumo: null`.
- Fica em `buscando` até chegar a primeira posição.
- Guarda as assinaturas num ref e confere um flag `cancelado`, para que uma resposta assíncrona que chega depois da limpeza não religue nada nem mexa no estado.

- [ ] **Step 2: Verify**

Run: `cd mobile && npm run typecheck && npm run lint`
Expected: sem erros. (O comportamento é verificado no aparelho na Tarefa 3.)

- [ ] **Step 3: Commit**

```bash
git add mobile/src/features/aluguel/usePosicaoERumo.ts
git commit -m "Adiciona hook de posição e bússola que só liga com a tela em foco"
```

---

### Task 3: Componente MapaAteCliente na tela do aluguel

**Files:**
- Create: `mobile/src/features/aluguel/MapaAteCliente.tsx`
- Create: `mobile/src/features/aluguel/MapaAteCliente.web.tsx`
- Modify: `mobile/src/app/aluguel/[id]/index.tsx:235-239` (o bloco `<View style={styles.mapa}>` da seção "Onde está")

**Interfaces:**
- Consumes: `usePosicaoERumo` (Tarefa 2); `distanciaMetros`, `textoDistancia`, `centroEntre`, `zoomParaEnquadrar`, `Ponto` (Tarefa 1); `MapaPonto` de `../barraca/MapaPonto`
- Produces: `export function MapaAteCliente({ cliente, estiloMapa }: { cliente: Ponto; estiloMapa: StyleProp<ViewStyle> }): JSX.Element`. `estiloMapa` é o `styles.mapa` da tela (altura de 200, borda), passado para o componente não duplicar o estilo.

- [ ] **Step 1: Implement `MapaAteCliente.tsx`**

- `const estado = usePosicaoERumo(true)`.
- `estado.tipo !== 'ok'`: renderiza `<View style={estiloMapa}><MapaPonto ponto={cliente} /></View>`. Só quando for `indisponivel`, mostra embaixo a nota `Ative a localização para ver o caminho até o cliente.` (mesmo estilo de nota pequena da tela: `fonts.texto`, `size.pequeno`, `colors.tintaSuave`).
- `estado.tipo === 'ok'`:
  - Acima do mapa, `textoDistancia(distanciaMetros(estado.posicao, cliente))` em `fonts.titulo`, `size.destaque`, `colors.tinta`, com `accessibilityLiveRegion="polite"`.
  - `<View style={estiloMapa}>` com um `MapView` (`StyleSheet.absoluteFill`) com `scrollEnabled`, `zoomEnabled`, `rotateEnabled` e `pitchEnabled` todos `false`, `toolbarEnabled={false}` e `accessibilityLabel="Mapa com você e o cliente. O topo do mapa é para onde você está virado."`.
  - `Marker` do cliente: `pinColor={colors.lona}`, como no `MapaPonto`.
  - `Marker` "você": `anchor={{ x: 0.5, y: 0.5 }}` e um `View` filho (círculo de 18 dp, `colors.tinta`, borda de 3 dp em `colors.papel`). Use `tracksViewChanges={false}`, porque o marcador com `View` filho redesenha a cada quadro sem isso.
  - `Polyline` entre os dois: `strokeColor={colors.tinta}`, `strokeWidth={3}`, `lineDashPattern={[8, 6]}`.
  - Câmera: `initialCamera` e, num `useEffect` que depende de posição, rumo e cliente, `mapa.current?.animateCamera({ center: centroEntre(posicao, cliente), heading: rumo ?? 0, pitch: 0, zoom: zoomParaEnquadrar(distancia, cliente.latitude, 200) }, { duration: 300 })`.

- [ ] **Step 2: Implement `MapaAteCliente.web.tsx`**

Mesma assinatura. Devolve `<View style={estiloMapa}><MapaPonto ponto={cliente} /></View>`; o `MapaPonto.web` já mostra só as coordenadas. Não chama o hook.

- [ ] **Step 3: Use it in `mobile/src/app/aluguel/[id]/index.tsx`**

Na seção "Onde está", troque o `<View style={styles.mapa}><MapaPonto .../></View>` por:
- `ativo` → `<MapaAteCliente cliente={{ latitude: aluguel.latitude!, longitude: aluguel.longitude! }} estiloMapa={styles.mapa} />`
- senão → o bloco atual com `MapaPonto`, sem mudança.

A nota "Enviada pelo cliente às…" e o botão "Abrir no app de mapas" continuam como estão, nos dois casos.

- [ ] **Step 4: Verify (automático)**

Run: `cd mobile && npm test && npm run typecheck && npm run lint`
Expected: tudo passa, sem erros.

- [ ] **Step 5: Verify no aparelho**

A bússola não funciona em emulador, então o teste é num celular Android de verdade, com build de desenvolvimento (`expo-dev-client`) ou Expo Go.

1. Abra um aluguel ativo com localização do cliente. Pode ser um aluguel de teste em que a localização foi enviada de outro ponto pela página do QR. O app pede permissão; aceite. Esperado: aparecem a distância, o ponto azul, o pino amarelo e a linha tracejada.
2. Gire o corpo com o celular na mão. Esperado: o mapa gira e o pino fica do lado certo da tela. Parado, o mapa não treme.
3. Abra um aluguel finalizado. Esperado: o mapa de hoje, parado, só com o pino.
4. Desligue a localização do celular no painel de atalhos e reabra a tela. Esperado: o mapa de hoje e a nota "Ative a localização para ver o caminho até o cliente."
5. Saia da tela e mande o app para o fundo. Esperado: o ícone de localização em uso some da barra do Android em alguns segundos.

- [ ] **Step 6: Commit**

```bash
git add mobile/src/features/aluguel/MapaAteCliente.tsx mobile/src/features/aluguel/MapaAteCliente.web.tsx "mobile/src/app/aluguel/[id]/index.tsx"
git commit -m "Mostra o celular e o cliente no mapa do aluguel, girando com a bússola"
```
