'use strict';
// Página do cliente: resumo do aluguel, pagamento, envio da localização e pedido de encerramento.
// Sem innerHTML (a CSP exige Trusted Types): tudo é montado com createElement/textContent.

const $ = (id) => document.getElementById(id);
const codigo = decodeURIComponent(location.pathname.split('/').filter(Boolean).pop() || '');
const api = '/api/publico/alugueis/' + encodeURIComponent(codigo);

// Confere de tempos em tempos se a barraca já encerrou ou desfez o pedido.
const RECARREGAR_MS = 30000;

const TXT_ENCERRADO = ['Aluguel encerrado', 'Este aluguel já foi encerrado pela barraca. Obrigado e volte sempre!'];
const TXT_NAO_ENCONTRADO = ['Aluguel não encontrado', 'Confira se leu o QR code certo. Se precisar, peça para a barraca mostrar de novo.'];
const TXT_MUITAS = 'Muitas tentativas seguidas. Espere um minuto e tente de novo.';

let ativo = false;

// ---------- Toldo ----------

// Número de faixas que cabe na largura, para o recorte fechar nas bordas.
function desenharToldo() {
  const NS = 'http://www.w3.org/2000/svg';
  const svg = $('toldo');
  const largura = svg.clientWidth || window.innerWidth;
  const n = Math.max(4, Math.round(largura / 34));
  const w = largura / n, r = w / 2, h = 16;
  svg.setAttribute('viewBox', `0 0 ${largura} ${h + r}`);
  svg.style.height = (h + r) + 'px';
  svg.replaceChildren(...Array.from({ length: n }, (_, i) => {
    const x = i * w;
    const p = document.createElementNS(NS, 'path');
    p.setAttribute('fill', i % 2 ? '#FFFFFF' : '#0E2A47');
    p.setAttribute('d', `M${x},0 H${x + w} V${h} A${r},${r} 0 0 1 ${x},${h} Z`);
    return p;
  }));
}

// ---------- Utilidades ----------

const reais = (v) => {
  const inteiro = Number.isInteger(v);
  return 'R$ ' + v.toLocaleString('pt-BR', { minimumFractionDigits: inteiro ? 0 : 2, maximumFractionDigits: 2 });
};
const modalidade = (m, horas) =>
  m === 'hora' ? 'por hora' : m === 'diaria' ? 'a diária' : `por ${horas} ${horas === 1 ? 'hora' : 'horas'}`;
const hora = (iso) => new Date(iso).toLocaleTimeString('pt-BR', { hour: '2-digit', minute: '2-digit' });

function el(tag, classe, texto) {
  const e = document.createElement(tag);
  if (classe) e.className = classe;
  if (texto != null) e.textContent = texto;
  return e;
}

function mostrarErro(caixa, ...linhas) {
  caixa.replaceChildren(...linhas.map((t) => el('p', null, t)));
  caixa.hidden = false;
}

/** Troca o texto do botão por um "girando..." enquanto a ação roda. */
async function ocupado(botao, texto, acao) {
  const antes = Array.from(botao.childNodes);
  botao.disabled = true;
  const giro = el('span', 'giro');
  giro.setAttribute('aria-hidden', 'true');
  botao.replaceChildren(giro, document.createTextNode(' ' + texto));
  try {
    return await acao();
  } finally {
    botao.disabled = false;
    botao.replaceChildren(...antes);
  }
}

function encerrar([titulo, texto]) {
  ativo = false;
  $('carregando').hidden = true;
  $('aluguel').hidden = true;
  $('encerrado').hidden = false;
  $('encerrado-titulo').textContent = titulo;
  $('encerrado-texto').textContent = texto;
}

/** Chamada à API. 410 e 404 encerram a página; os demais erros sobem para quem chamou. */
async function chamar(caminho, metodo, corpo) {
  const res = await fetch(api + caminho, {
    method: metodo,
    headers: corpo ? { 'Content-Type': 'application/json' } : { Accept: 'application/json' },
    body: corpo ? JSON.stringify(corpo) : undefined,
    cache: 'no-store',
  });
  if (res.status === 410) { encerrar(TXT_ENCERRADO); throw new Error('encerrado'); }
  if (res.status === 404) { encerrar(TXT_NAO_ENCONTRADO); throw new Error('encerrado'); }
  if (res.status === 429) throw new Error('limite');
  if (!res.ok) throw new Error('api');
  return res.status === 204 ? null : res.json();
}

// ---------- Tela ----------

/** Se a barraca usa a localização do cliente (vem da API a cada carga). */
let localizacaoAtiva = true;

function mostrarEnviado(enviado) {
  $('pedir').hidden = enviado;
  $('enviado').hidden = !enviado;
}

function mostrarPedido(solicitadoEm) {
  const pedido = !!solicitadoEm;
  $('pedido-feito').hidden = !pedido;
  if (pedido) $('pedido-hora').textContent = `Pedido feito às ${hora(solicitadoEm)}. A barraca já foi avisada e vai até você para cobrar.`;
  $('encerrar-inicio').hidden = pedido;
  $('encerrar-confirmar').hidden = true;
  $('continuar-area').hidden = !pedido;
  $('erro-encerrar').hidden = true;
}

function desenhar(a) {
  document.title = `${a.barracaNome}: seu aluguel`;
  $('barraca').textContent = a.barracaNome;
  $('praia').textContent = a.praia;
  $('itens').replaceChildren(...a.itens.map((i) => {
    const info = el('div');
    info.append(el('div', 'nome', i.nome),
      el('div', 'preco', `${reais(i.valorUnitario)} ${modalidade(i.modalidade, i.duracaoHoras)}, cada`));
    const li = el('li');
    li.append(el('span', 'qtd', String(i.quantidade)), info);
    return li;
  }));
  $('cabecalho').hidden = false;
  $('carregando').hidden = true;
  $('aluguel').hidden = false;
  localizacaoAtiva = a.localizacaoAtiva !== false;
  // O campo vale "aluguel tranquilo": só nele a página pede localização e encerramento.
  document.querySelector('.encerrar-bloco').hidden = !localizacaoAtiva;
  if (!localizacaoAtiva) {
    // Aluguel lotado: a página mostra só o resumo e o pagamento (o servidor recusa localização e encerramento).
    $('pedir').hidden = true;
    $('enviado').hidden = true;
  } else {
    mostrarEnviado(a.localizacaoEnviada);
  }
  mostrarPedido(a.encerramentoSolicitadoEm);
  desenharPagamento(a);
}

// ---------- Pagamento ----------

const FORMA_TEXTO = { pix: 'no Pix', dinheiro: 'em dinheiro', cartao: 'no cartão' };

/** Texto pronto para o cliente mandar no WhatsApp da barraca, junto do comprovante. */
function mensagemComprovante(a) {
  const resumo = a.itens.map((i) => `${i.quantidade}x ${i.nome.toLowerCase()}`).join(', ');
  return `Olá! Paguei o Pix de ${reais(a.pagamento.valor)} do aluguel (${resumo}) na ${a.barracaNome}. Segue o comprovante.`;
}

function desenharPagamento(a) {
  const p = a.pagamento;
  $('pagamento').hidden = !p;
  if (!p) return;
  $('pag-pix').hidden = p.situacao !== 'pagar_pix';
  $('pag-barraca').hidden = p.situacao !== 'pagar_na_barraca';
  $('pag-pago').hidden = p.situacao !== 'pago';

  if (p.situacao === 'pagar_pix') {
    $('pix-valor').textContent = reais(p.valor);
    $('pix-copiar-area').hidden = !p.pixCopiaECola;
    $('pix-codigo').value = p.pixCopiaECola || '';
    const zap = p.whatsAppBarraca;
    $('pix-whatsapp').hidden = !zap;
    $('pix-sem-whatsapp').hidden = !!zap;
    if (zap) $('pix-whatsapp').href = `https://wa.me/${zap}?text=${encodeURIComponent(mensagemComprovante(a))}`;
  } else if (p.situacao === 'pagar_na_barraca') {
    $('pag-barraca-texto').textContent = `Pague ${reais(p.valor)} na barraca.`;
  } else {
    $('pag-pago-texto').textContent = `Pago ${reais(p.valor)} ✓`;
    $('pag-pago-forma').textContent = FORMA_TEXTO[p.forma] ? `Pagamento ${FORMA_TEXTO[p.forma]}. Obrigado!` : 'Obrigado!';
  }
}

async function copiarPix() {
  const botao = $('pix-copiar');
  const codigo = $('pix-codigo');
  try {
    await navigator.clipboard.writeText(codigo.value);
    botao.textContent = 'Copiado ✓';
    setTimeout(() => { botao.textContent = 'Copiar Pix'; }, 3000);
  } catch {
    // Sem área de transferência (navegador antigo ou página sem https): mostra o código para copiar à mão.
    codigo.hidden = false;
    codigo.focus();
    codigo.select();
  }
}

async function carregar(silencioso) {
  try {
    const a = await chamar('', 'GET');
    ativo = true;
    // Não atrapalha quem está no meio da confirmação.
    if (silencioso && !$('encerrar-confirmar').hidden) return;
    desenhar(a);
  } catch (e) {
    if (silencioso || e.message === 'encerrado') return;
    $('carregando').textContent = e.message === 'limite'
      ? TXT_MUITAS
      : e instanceof TypeError
        ? 'Sem conexão. Confira a internet e recarregue a página.'
        : 'Não deu para abrir o aluguel agora. Recarregue a página em instantes.';
  }
}

// ---------- Localização ----------

// Acima disto a leitura veio do Wi-Fi ou da antena, não do GPS: o pino cairia na rua ou no mar.
// O mesmo limite do app (PRECISAO_ACEITAVEL_M no geo.ts).
const PRECISAO_ACEITAVEL_M = 50;
// Com isto já dá para achar o guarda-sol: para de procurar e envia.
const PRECISAO_BOA_M = 15;

// A primeira leitura costuma ser a pior (Wi-Fi/antena). Fica ouvindo o GPS e guarda a melhor,
// até ficar boa ou acabar o tempo. Sem nenhuma leitura no tempo: falha com código 3 (tempo esgotado).
function melhorPosicao(tempoLimite, aoMelhorar) {
  return new Promise((ok, falha) => {
    let melhor = null, acabou = false, id = null, relogio = null;
    const fim = (erro) => {
      if (acabou) return;
      acabou = true;
      if (id !== null) navigator.geolocation.clearWatch(id);
      clearTimeout(relogio);
      if (melhor) ok(melhor);
      else falha(erro || { code: 3 });
    };
    id = navigator.geolocation.watchPosition((pos) => {
      if (acabou || (melhor && pos.coords.accuracy >= melhor.coords.accuracy)) return;
      melhor = pos;
      if (aoMelhorar) aoMelhorar(pos.coords.accuracy);
      if (pos.coords.accuracy <= PRECISAO_BOA_M) fim();
    }, (e) => {
      if (e.code === 1) fim(e); // negou a permissão: não adianta esperar
    }, { enableHighAccuracy: true, maximumAge: 0 });
    if (acabou) navigator.geolocation.clearWatch(id); // achou na hora, antes de ter o id
    else relogio = setTimeout(fim, tempoLimite);
  });
}

// Só envia leitura de GPS. Uma leitura ruim falha com 'impreciso' e não apaga a que a barraca já tem.
async function enviarPosicao(tempoLimite, aoMelhorar) {
  const pos = await melhorPosicao(tempoLimite, aoMelhorar);
  if (pos.coords.accuracy > PRECISAO_ACEITAVEL_M) {
    const erro = new Error('impreciso');
    erro.precisao = pos.coords.accuracy;
    throw erro;
  }
  await chamar('/localizacao', 'PUT', {
    latitude: pos.coords.latitude,
    longitude: pos.coords.longitude,
    precisaoMetros: pos.coords.accuracy,
  });
}

const formatarMetros = (m) => m >= 1000 ? `${(m / 1000).toFixed(1).replace('.', ',')} km` : `${Math.round(m)} m`;

const podeLocalizar = () => window.isSecureContext && !!navigator.geolocation;

async function enviarLocalizacao() {
  const caixa = $('erro');
  caixa.hidden = true;

  // O navegador só libera a localização em página segura (https).
  if (!podeLocalizar()) {
    mostrarErro(caixa, 'Este navegador não deixou pegar a localização nesta página.',
      'Avise a barraca: o link precisa começar com https.');
    return;
  }

  try {
    await ocupado($('enviar'), 'Procurando você...', () => enviarPosicao(20000, (precisao) => {
      if (precisao > PRECISAO_BOA_M) $('enviar').lastChild.textContent = ` Melhorando a precisão (${Math.round(precisao)} m)...`;
    }));
    if (navigator.vibrate) navigator.vibrate(60);
    mostrarEnviado(true);
  } catch (e) {
    if (e.message === 'encerrado') return;
    if (e.message === 'impreciso') {
      mostrarErro(caixa, `O celular só achou você com precisão de ${formatarMetros(e.precisao)}: o pino poderia cair longe.`,
        'Ligue o GPS (no iPhone, a "Localização precisa"), fique num lugar aberto, longe de coberturas, e tente de novo.');
    } else if (e.code === 1) {
      mostrarErro(caixa, 'Você não permitiu a localização.',
        'Toque no cadeado ao lado do endereço, libere a Localização e tente de novo.');
    } else if (e.code === 2 || e.code === 3) {
      mostrarErro(caixa, 'O celular não achou sua posição.',
        'Confira se a localização (GPS) está ligada e tente de novo.');
    } else {
      mostrarErro(caixa, e.message === 'limite' ? TXT_MUITAS : 'Não deu para enviar agora. Confira a internet e tente de novo.');
    }
    mostrarEnviado(false);
  }
}

// ---------- Encerramento ----------

async function pedirEncerramento() {
  const caixa = $('erro-encerrar');
  caixa.hidden = true;
  try {
    await ocupado($('confirmar'), 'Avisando a barraca...', async () => {
      await chamar('/pedido-encerramento', 'PUT');
      // Ajuda a barraca a achar o cliente; se o GPS falhar, o pedido já foi feito mesmo assim.
      if (localizacaoAtiva && podeLocalizar()) {
        try {
          await enviarPosicao(10000);
          mostrarEnviado(true);
        } catch { /* sem localização: segue */ }
      }
    });
    if (navigator.vibrate) navigator.vibrate(60);
    await carregar(false);
    $('pedido-feito').focus();
  } catch (e) {
    if (e.message === 'encerrado') return;
    mostrarErro(caixa, e.message === 'limite' ? TXT_MUITAS : 'Não deu para avisar a barraca. Confira a internet e tente de novo.');
  }
}

async function continuarAluguel() {
  const caixa = $('erro-encerrar');
  caixa.hidden = true;
  try {
    await ocupado($('continuar'), 'Avisando a barraca...', () => chamar('/pedido-encerramento', 'DELETE'));
    mostrarPedido(null);
  } catch (e) {
    if (e.message === 'encerrado') return;
    mostrarErro(caixa, e.message === 'limite' ? TXT_MUITAS : 'Não deu para avisar a barraca. Confira a internet e tente de novo.');
  }
}

// ---------- Início ----------

desenharToldo();
addEventListener('resize', desenharToldo);

$('enviar').addEventListener('click', enviarLocalizacao);
$('reenviar').addEventListener('click', () => { mostrarEnviado(false); enviarLocalizacao(); });
$('encerrar').addEventListener('click', () => {
  $('encerrar-inicio').hidden = true;
  $('encerrar-confirmar').hidden = false;
  $('confirmar').focus();
});
$('voltar').addEventListener('click', () => {
  $('encerrar-confirmar').hidden = true;
  $('encerrar-inicio').hidden = false;
  $('encerrar').focus();
});
$('confirmar').addEventListener('click', pedirEncerramento);
$('continuar').addEventListener('click', continuarAluguel);
$('pix-copiar').addEventListener('click', copiarPix);

carregar(false);
setInterval(() => { if (ativo && document.visibilityState === 'visible') carregar(true); }, RECARREGAR_MS);
document.addEventListener('visibilitychange', () => { if (ativo && document.visibilityState === 'visible') carregar(true); });
