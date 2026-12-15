// Painel do dono da barraca: só leitura. Sem framework; o DOM é montado com
// createElement/textContent (a CSP exige Trusted Types: nada de innerHTML).
'use strict';

const FUSO = 'America/Sao_Paulo';
const ATUALIZA_MS = 30_000;
const RELOGIO_MS = 60_000;
const raiz = document.getElementById('raiz');
const botaoSair = document.getElementById('sair');
const cabecalhoBarraca = document.getElementById('barraca-cabecalho');

class ErroApi extends Error {
  constructor(mensagens) { super(mensagens[0]); this.mensagens = mensagens; }
}

function el(tag, props, ...filhos) {
  const e = document.createElement(tag);
  if (props) {
    for (const [k, v] of Object.entries(props)) {
      if (k === 'texto') e.textContent = v;
      else if (k === 'aoClicar') e.addEventListener('click', v);
      else if (k === 'aoMudar') e.addEventListener('change', v);
      else if (k === 'aoEnviar') e.addEventListener('submit', v);
      else if (k === 'classe') e.className = v;
      else if (v !== undefined && v !== null && v !== false) e.setAttribute(k, v === true ? '' : v);
    }
  }
  for (const f of filhos.flat()) if (f != null) e.append(f);
  return e;
}

function limpar(no) { while (no.firstChild) no.removeChild(no.firstChild); }
function mostrar(...nos) { limpar(raiz); raiz.append(...nos); }

// ---------- formatação (sempre no horário de Brasília) ----------
const fmtReais = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' });
const fmtHora = new Intl.DateTimeFormat('pt-BR', { timeZone: FUSO, hour: '2-digit', minute: '2-digit' });
const fmtHoraSeg = new Intl.DateTimeFormat('pt-BR', { timeZone: FUSO, hour: '2-digit', minute: '2-digit', second: '2-digit' });
const fmtData = new Intl.DateTimeFormat('pt-BR', { timeZone: FUSO, day: '2-digit', month: '2-digit' });
const fmtIso = new Intl.DateTimeFormat('en-CA', { timeZone: FUSO, year: 'numeric', month: '2-digit', day: '2-digit' });

function reais(n) { return fmtReais.format(n ?? 0); }
function hora(iso) { return fmtHora.format(new Date(iso)); }
/** "AAAA-MM-DD" (data do financeiro) ou instante ISO → "dd/mm". */
function dataCurta(valor) {
  if (/^\d{4}-\d{2}-\d{2}$/.test(valor)) { const [, m, d] = valor.split('-'); return d + '/' + m; }
  return fmtData.format(new Date(valor));
}
/** Hoje (ou hoje + dias) no fuso de Brasília, como "AAAA-MM-DD". */
function diaIso(deslocamentoDias = 0) {
  return fmtIso.format(new Date(Date.now() + deslocamentoDias * 86_400_000));
}
function duracao(desdeIso, ateIso) {
  const min = Math.max(0, Math.floor(((ateIso ? new Date(ateIso) : new Date()) - new Date(desdeIso)) / 60_000));
  const h = Math.floor(min / 60);
  return h ? h + 'h' + String(min % 60).padStart(2, '0') : min + ' min';
}
const NOMES_MODALIDADE = { hora: 'hora', diaria: 'diária', periodo: 'período' };
function descreverItens(itens) {
  return itens.map((i) => i.quantidade + '× ' + i.nome + ' (' +
    (i.modalidade === 'periodo' ? 'período ' + i.duracaoHoras + 'h' : NOMES_MODALIDADE[i.modalidade] || i.modalidade) + ')').join(', ');
}

// ---------- API ----------
function token() { return sessionStorage.getItem('gp_token'); }

async function api(metodo, caminho, corpo, semToken) {
  const cabecalhos = { Accept: 'application/json' };
  if (corpo !== undefined) cabecalhos['Content-Type'] = 'application/json';
  if (!semToken && token()) cabecalhos.Authorization = 'Bearer ' + token();
  let resp;
  try {
    resp = await fetch(caminho, { method: metodo, headers: cabecalhos, body: corpo === undefined ? undefined : JSON.stringify(corpo) });
  } catch {
    throw new ErroApi(['Não foi possível falar com o servidor.']);
  }
  if (resp.status === 401 && !semToken) { sair(); throw new ErroApi(['Sessão expirada. Entre de novo.']); }
  if (resp.status === 204) return null;
  let dados = null;
  try { dados = await resp.json(); } catch { /* sem corpo */ }
  if (!resp.ok) throw new ErroApi(mensagensDeErro(dados, resp.status));
  return dados;
}

function mensagensDeErro(dados, status) {
  const msgs = [];
  if (dados && dados.errors) for (const lista of Object.values(dados.errors)) msgs.push(...[].concat(lista));
  if (!msgs.length && dados && dados.detail) msgs.push(dados.detail);
  if (!msgs.length && dados && dados.title) msgs.push(dados.title);
  if (!msgs.length) msgs.push('Erro ' + status + '.');
  return msgs;
}

function aviso(mensagens, ok) {
  const caixa = el('div', { classe: ok ? 'aviso ok' : 'aviso', role: ok ? 'status' : 'alert' });
  for (const m of [].concat(mensagens)) caixa.append(el('p', { texto: m }));
  return caixa;
}

// ---------- sessão ----------
let barracas = [];
let timers = [];
function pararTimers() { timers.forEach(clearInterval); timers = []; }

function sair() {
  sessionStorage.removeItem('gp_token');
  pararTimers();
  botaoSair.hidden = true;
  limpar(cabecalhoBarraca);
  telaLogin();
}

botaoSair.addEventListener('click', async () => {
  try { await api('POST', '/api/auth/logout', { tokenPush: null }); } catch { /* sai mesmo assim */ }
  sair();
});

function telaLogin(mensagem) {
  const caixa = el('div');
  if (mensagem) caixa.append(aviso(mensagem));
  const usuario = el('input', { id: 'usuario', name: 'usuario', autocomplete: 'username', required: true });
  const senha = el('input', { id: 'senha', name: 'senha', type: 'password', autocomplete: 'current-password', required: true });
  const botao = el('button', { type: 'submit', texto: 'Entrar' });
  const form = el('form', {
    aoEnviar: async (ev) => {
      ev.preventDefault();
      botao.disabled = true;
      limpar(caixa);
      try {
        const r = await api('POST', '/api/auth/login', { usuario: usuario.value.trim(), senha: senha.value }, true);
        if (!r.usuario || r.usuario.papel !== 'dono') {
          // Quem não é dono não deve ficar com sessão aberta.
          await fetch('/api/auth/logout', { method: 'POST', headers: { Authorization: 'Bearer ' + r.token, 'Content-Type': 'application/json' }, body: JSON.stringify({ tokenPush: null }) }).catch(() => {});
          throw new ErroApi(['Este painel é só para donos de barraca.']);
        }
        sessionStorage.setItem('gp_token', r.token);
        await iniciar();
      } catch (e) {
        caixa.append(aviso(e.mensagens || [e.message]));
        botao.disabled = false;
      }
    },
  }, el('h2', { texto: 'Entrar' }),
  el('label', { for: 'usuario', texto: 'Usuário' }), usuario,
  el('label', { for: 'senha', texto: 'Senha' }), senha,
  el('div', { classe: 'linha-botoes' }, botao));
  mostrar(caixa, form);
  usuario.focus();
}

// ---------- barraca escolhida ----------
function barracaAtual() {
  const salva = localStorage.getItem('gp_painel_barraca');
  return barracas.find((b) => b.id === salva) || barracas[0];
}

function montarSeletorBarraca() {
  limpar(cabecalhoBarraca);
  if (barracas.length === 1) {
    cabecalhoBarraca.append(el('span', { classe: 'nome-barraca', texto: barracas[0].nome }));
    return;
  }
  const sel = el('select', { 'aria-label': 'Barraca', aoMudar: () => { localStorage.setItem('gp_painel_barraca', sel.value); telaAba(abaAtual); } },
    barracas.map((b) => el('option', { value: b.id, texto: b.nome + (b.ativa ? '' : ' (inativa)') })));
  sel.value = barracaAtual().id;
  cabecalhoBarraca.append(sel);
}

async function iniciar() {
  botaoSair.hidden = false;
  try {
    barracas = await api('GET', '/api/painel/barracas');
  } catch (e) {
    if (token()) mostrar(aviso(e.mensagens || [e.message]));
    return;
  }
  if (!barracas.length) {
    mostrar(el('p', { classe: 'vazio', texto: 'Você ainda não tem barraca cadastrada.' }));
    return;
  }
  montarSeletorBarraca();
  telaAba('hoje');
}

// ---------- abas ----------
let abaAtual = 'hoje';
function telaAba(nome) {
  abaAtual = nome;
  pararTimers();
  const abas = el('div', { classe: 'abas', role: 'tablist' },
    [['hoje', 'Hoje'], ['financeiro', 'Financeiro']].map(([id, texto]) =>
      el('button', { type: 'button', role: 'tab', 'aria-selected': String(id === nome), texto, classe: id === nome ? 'ativa' : '', aoClicar: () => telaAba(id) })));
  const conteudo = el('div');
  mostrar(abas, conteudo);
  if (nome === 'hoje') abaHoje(conteudo);
  else abaFinanceiro(conteudo);
}

function cartao(rotulo, valor, detalhe) {
  return el('div', { classe: 'cartao-numero' },
    el('p', { classe: 'rotulo', texto: rotulo }), el('p', { classe: 'valor', texto: valor }),
    detalhe ? el('p', { classe: 'detalhe', texto: detalhe }) : null);
}

function tabela(colunas, linhas, vazio) {
  if (!linhas.length) return el('p', { classe: 'vazio', texto: vazio });
  const t = el('table', { classe: 'tabela' },
    el('thead', null, el('tr', null, colunas.map(([texto, classe]) => el('th', { texto, classe, scope: 'col' })))),
    el('tbody', null, linhas));
  return el('div', { classe: 'tabela-rolagem' }, t);
}

function pessoa(p) { return p ? p.nome : 'Não registrado'; }

// ---------- aba Hoje ----------
function abaHoje(conteudo) {
  const barraca = barracaAtual();
  const estado = el('p', { classe: 'estado', 'aria-live': 'polite' });
  const corpo = el('div');
  conteudo.append(estado, corpo);
  let ultimo = null;
  let carregando = false;

  async function carregar() {
    if (carregando) return;
    carregando = true;
    try {
      ultimo = await api('GET', '/api/painel/barracas/' + barraca.id + '/hoje');
      desenhar();
      limpar(estado);
      estado.append(el('span', { texto: 'Atualizado às ' + fmtHoraSeg.format(new Date(ultimo.atualizadoEm)) + ' · atualiza sozinho a cada 30 s' }));
    } catch (e) {
      if (!token()) return;
      limpar(estado);
      if (ultimo) estado.append(el('span', { classe: 'offline', texto: 'Sem conexão — tentando de novo' }),
        el('span', { texto: '(dados de ' + fmtHoraSeg.format(new Date(ultimo.atualizadoEm)) + ')' }));
      else corpo.append(aviso(e.mensagens || [e.message]));
    } finally {
      carregando = false;
    }
  }

  function desenhar() {
    if (!ultimo) return;
    const { resumo, naRua, encerradosHoje } = ultimo;
    limpar(corpo);
    corpo.append(
      el('div', { classe: 'cartoes' },
        cartao('Recebido hoje', reais(resumo.recebidoHoje), resumo.finalizadosHoje + (resumo.finalizadosHoje === 1 ? ' aluguel encerrado' : ' aluguéis encerrados')),
        cartao('Na rua agora', String(resumo.naRua), resumo.naRua === 1 ? 'aluguel ativo' : 'aluguéis ativos'),
        cartao('Em andamento', reais(resumo.emAndamento), 'se todos encerrassem agora'),
        cartao('Cancelados hoje', String(resumo.canceladosHoje))),
      resumo.unidadesNaRua.length
        ? el('ul', { classe: 'ocupacao', 'aria-label': 'Unidades na rua por item' },
          resumo.unidadesNaRua.map((o) => el('li', null, el('strong', { texto: o.nome + ' ' }), o.alugadas + '/' + o.total)))
        : null,
      el('h3', { texto: 'Na rua agora' }),
      tabela([['Início'], ['Tempo', 'num'], ['Itens'], ['Cliente'], ['Ajudante'], ['Até agora', 'num']],
        naRua.map((a) => el('tr', { classe: a.encerramentoSolicitadoEm ? 'pedido' : '' },
          el('td', { classe: 'hora', texto: hora(a.iniciadoEm) }),
          el('td', { classe: 'num', texto: duracao(a.iniciadoEm) }),
          el('td', null, descreverItens(a.itens),
            a.encerramentoSolicitadoEm ? el('div', null, el('span', { classe: 'selo pedido', texto: 'pediu para encerrar às ' + hora(a.encerramentoSolicitadoEm) })) : null),
          el('td', { texto: a.cliente || '—' }),
          el('td', { texto: pessoa(a.criadoPor) }),
          el('td', { classe: 'num', texto: reais(a.valorAteAgora) }))),
        'Nada na rua agora.'),
      el('h3', { texto: 'Encerrados hoje' }),
      tabela([['Fim'], ['Duração', 'num'], ['Itens'], ['Alugou'], ['Encerrou'], ['Tabela', 'num'], ['Cobrado', 'num']],
        encerradosHoje.map((a) => {
          const cancelado = a.status === 'cancelado';
          return el('tr', { classe: cancelado ? 'cancelado' : '' },
            el('td', { classe: 'hora', texto: hora(a.finalizadoEm) }),
            el('td', { classe: 'num', texto: duracao(a.iniciadoEm, a.finalizadoEm) }),
            el('td', null, descreverItens(a.itens), cancelado ? el('div', null, el('span', { classe: 'selo cancelado', texto: 'cancelado' })) : null),
            el('td', { texto: pessoa(a.criadoPor) }),
            el('td', { texto: pessoa(a.encerradoPor) }),
            el('td', { classe: 'num', texto: cancelado ? '—' : reais(a.valorTabela) }),
            el('td', { classe: 'num' }, cancelado ? '—' : reais(a.valorTotal),
              a.desconto > 0 ? el('div', { classe: 'desconto', texto: '−' + reais(a.desconto) }) : null));
        }),
        'Nenhum aluguel encerrado hoje.'));
  }

  carregar();
  // Só consulta com a aba do navegador visível; ao voltar, atualiza na hora.
  timers.push(setInterval(() => { if (!document.hidden) carregar(); }, ATUALIZA_MS));
  timers.push(setInterval(desenhar, RELOGIO_MS)); // tempo decorrido
  aoVoltarParaAba = carregar;
}

let aoVoltarParaAba = null;
document.addEventListener('visibilitychange', () => {
  if (!document.hidden && aoVoltarParaAba && token()) aoVoltarParaAba();
});

// ---------- aba Financeiro ----------
function abaFinanceiro(conteudo) {
  aoVoltarParaAba = null;
  conteudo.append(el('p', { classe: 'vazio', texto: 'Em breve.' }));
}

if (token()) iniciar(); else telaLogin();
