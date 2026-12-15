# Mapa até o cliente — design

## Por quê
Na correria da praia, o dono ou o ajudante precisa saber **para que lado ir** (esquerda ou direita) para achar o cliente — principalmente quando o cliente pede para encerrar e é preciso ir cobrar. Hoje a tela do aluguel mostra só o pino do cliente num mapa com o norte para cima; quem olha tem que se orientar sozinho.

## O que muda
Na tela do aluguel (`mobile/src/app/aluguel/[id]/index.tsx`), seção "Onde está", enquanto o aluguel está **ativo** e tem a localização do cliente:

- O mapa mostra **o celular (ponto azul) e o cliente (pino)**, com uma **linha reta** entre os dois.
- O mapa **gira com o celular**: o topo da tela é para onde a pessoa está virada. Pino à esquerda na tela = cliente à esquerda dela.
- Acima do mapa, a **distância**: "Cliente a 85 m". Abaixo de ~15 m: "Cliente bem perto" (o GPS não é preciso o bastante para mais que isso).
- O botão "Abrir no app de mapas" continua como está.

Vale sempre que a tela tiver a localização do cliente, não só quando ele pede para encerrar (decisão do Jeronimo).

## Abordagens consideradas
1. **Mapa com os dois pontos, norte para cima** — o mais simples, mas a pessoa ainda precisa se orientar para saber o lado.
2. **Mapa que gira com o celular** — **escolhida**: responde "esquerda ou direita" direto e mantém o mapa com as referências em volta. Custo: depende da bússola, que pode oscilar.
3. **Só seta de bússola + distância, sem mapa** — mais rápida de ler, mas perde as referências e fica instável perto do cliente.

Rota pelas ruas (Directions API) descartada: a areia não está na malha de ruas, a rota sairia errada, e teria custo de API.

## Decisões minhas (para conferir)
- **Só em aluguel ativo.** Aluguel finalizado ou cancelado continua com o mapa parado de hoje (só o pino); não faz sentido ligar GPS e bússola para um aluguel encerrado.
- **A posição do celular não vai para o servidor.** Cada celular mostra a própria posição; o dono não vê onde o ajudante está. Nada muda no backend.
- **Sem permissão de localização ou sem GPS:** cai no mapa de hoje (só o cliente) com a nota "Ative a localização para ver o caminho até o cliente."
- **Mapa sem arrastar/girar com o dedo** neste modo: ele se ajusta sozinho para mostrar os dois pontos, e a tela já é uma lista que rola (arrastar mapa dentro de lista atrapalha). Zoom com pinça pode ficar.
- **GPS e bússola ligados só com a tela aberta e em foco**; desligam ao sair da tela ou mandar o app para o fundo (bateria).
- **Bússola suavizada:** só gira o mapa quando a direção muda alguns graus, para não tremer.
- Web: continua mostrando só as coordenadas (o `react-native-maps` não roda na web).

## Fica para quem constrói
- Nome e lugar do componente novo (sugestão: `mobile/src/features/aluguel/MapaAteCliente.tsx` + `.web.tsx`), e como enquadrar os dois pontos com a rotação (centro no meio dos dois, zoom pela distância).
- Cálculo de distância (haversine) numa função pura separada.

## Fora do escopo
- Rota por ruas, navegação passo a passo.
- Compartilhar a posição do dono/ajudante com outros celulares ou com o cliente.
- Mudanças no aviso de push ou no backend.
- Atualização contínua da posição do cliente pela página do QR: a página já reenvia a posição junto com o pedido de encerramento, e isso basta (decisão do Jeronimo).
