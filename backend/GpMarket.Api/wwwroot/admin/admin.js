// Página do administrador. Sem framework; o DOM é montado com createElement/textContent
// (a CSP exige Trusted Types: nada de innerHTML).
'use strict';

const REGRA_SENHA = 'Use 12 caracteres ou mais, com letra maiúscula, letra minúscula, número e caractere especial.';
const PAPEIS = ['admin', 'dono', 'ajudante'];
const TIPOS_PIX = ['cpf', 'cnpj', 'email', 'telefone', 'aleatoria'];
const raiz = document.getElementById('raiz');
const botaoSair = document.getElementById('sair');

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
function sair() {
  sessionStorage.removeItem('gp_token');
  botaoSair.hidden = true;
  telaLogin();
}

botaoSair.addEventListener('click', async () => {
  try { await api('POST', '/api/auth/logout', { tokenPush: null }); } catch { /* sai mesmo assim */ }
  sair();
});

function campo(rotulo, entrada, dica) {
  return el('div', null, el('label', { texto: rotulo, for: entrada.id }), entrada, dica ? el('p', { classe: 'regra', texto: dica }) : null);
}
function entrada(id, valor, tipo, extras) {
  const i = el('input', { id, name: id, type: tipo || 'text', autocomplete: 'off', ...(extras || {}) });
  i.value = valor ?? '';
  return i;
}

// ---------- login ----------
function telaLogin(mensagem) {
  const caixa = el('div');
  if (mensagem) caixa.append(aviso(mensagem));
  const usuario = entrada('usuario', '', 'text', { autocomplete: 'username', required: true });
  const senha = entrada('senha', '', 'password', { autocomplete: 'current-password', required: true });
  const botao = el('button', { type: 'submit', texto: 'Entrar' });
  const form = el('form', {
    aoEnviar: async (ev) => {
      ev.preventDefault();
      botao.disabled = true;
      limpar(caixa);
      try {
        const r = await api('POST', '/api/auth/login', { usuario: usuario.value.trim(), senha: senha.value }, true);
        if (!r.usuario || r.usuario.papel !== 'admin') {
          // Quem não é admin não deve ficar com sessão aberta.
          await fetch('/api/auth/logout', { method: 'POST', headers: { Authorization: 'Bearer ' + r.token, 'Content-Type': 'application/json' }, body: JSON.stringify({ tokenPush: null }) }).catch(() => {});
          throw new ErroApi(['Esta página é só para o administrador.']);
        }
        sessionStorage.setItem('gp_token', r.token);
        botaoSair.hidden = false;
        telaPrincipal('usuarios');
      } catch (e) {
        caixa.append(aviso(e.mensagens || [e.message]));
        botao.disabled = false;
      }
    },
  }, el('h2', { texto: 'Entrar' }), campo('Usuário', usuario), campo('Senha', senha), el('div', { classe: 'linha-botoes' }, botao));
  mostrar(caixa, form);
  usuario.focus();
}

// ---------- estrutura com abas ----------
function telaPrincipal(aba) {
  const abas = el('div', { classe: 'abas' },
    el('button', { type: 'button', texto: 'Usuários', classe: aba === 'usuarios' ? 'ativa' : '', aoClicar: () => telaPrincipal('usuarios') }),
    el('button', { type: 'button', texto: 'Barracas', classe: aba === 'barracas' ? 'ativa' : '', aoClicar: () => telaPrincipal('barracas') }));
  const conteudo = el('div');
  mostrar(abas, conteudo);
  if (aba === 'usuarios') listaUsuarios(conteudo, '', '');
  else listaBarracas(conteudo);
}

function tabela(colunas, linhas) {
  const t = el('table', { classe: 'tabela' },
    el('thead', null, el('tr', null, colunas.map((c) => el('th', { texto: c })))),
    el('tbody', null, linhas));
  return el('div', { classe: 'tabela-rolagem' }, t);
}

async function carregar(conteudo, fn) {
  try { await fn(); } catch (e) { conteudo.prepend(aviso(e.mensagens || [e.message])); }
}

// ---------- usuários ----------
async function listaUsuarios(conteudo, papel, busca, mensagem) {
  limpar(conteudo);
  if (mensagem) conteudo.append(aviso(mensagem, true));
  const filtroPapel = el('select', { 'aria-label': 'Filtrar por papel', aoMudar: () => listaUsuarios(conteudo, filtroPapel.value, campoBusca.value) },
    el('option', { value: '', texto: 'Todos os papéis' }), PAPEIS.map((p) => el('option', { value: p, texto: p })));
  filtroPapel.value = papel;
  const campoBusca = el('input', { type: 'search', placeholder: 'Buscar nome ou usuário', 'aria-label': 'Buscar' });
  campoBusca.value = busca;
  const filtro = el('form', { classe: 'filtro', aoEnviar: (ev) => { ev.preventDefault(); listaUsuarios(conteudo, filtroPapel.value, campoBusca.value.trim()); } },
    filtroPapel, campoBusca, el('button', { type: 'submit', classe: 'secundario', texto: 'Filtrar' }));
  conteudo.append(
    el('div', { classe: 'topo' }, el('h2', { texto: 'Usuários' }), el('button', { type: 'button', texto: '+ novo usuário', aoClicar: () => formUsuario(conteudo, null) })),
    filtro);
  await carregar(conteudo, async () => {
    const q = new URLSearchParams();
    if (papel) q.set('papel', papel);
    if (busca) q.set('busca', busca);
    const lista = await api('GET', '/api/admin/usuarios' + (q.toString() ? '?' + q : ''));
    if (!lista.length) { conteudo.append(el('p', { classe: 'vazio', texto: 'Nenhum usuário encontrado.' })); return; }
    conteudo.append(tabela(['Nome', 'Usuário', 'Papel', 'CPF', 'Ativo', ''], lista.map((u) => el('tr', null,
      el('td', { texto: u.nome }), el('td', { texto: u.usuario }), el('td', { texto: u.papel }),
      el('td', { texto: u.cpf || '' }), el('td', { texto: u.ativo ? '✓' : 'não' }),
      el('td', { classe: 'acoes' },
        el('button', { type: 'button', classe: 'secundario', texto: 'editar', aoClicar: () => formUsuario(conteudo, u) }),
        el('button', { type: 'button', classe: 'secundario', texto: 'redefinir senha', aoClicar: () => formSenha(conteudo, u) }))))));
  });
}

function formUsuario(conteudo, u) {
  limpar(conteudo);
  const erros = el('div');
  const nome = entrada('nome', u?.nome, 'text', { required: true, maxlength: 120 });
  const usuario = entrada('login', u?.usuario, 'text', { required: true, maxlength: 60 });
  const papel = el('select', { id: 'papel', name: 'papel' }, PAPEIS.map((p) => el('option', { value: p, texto: p })));
  papel.value = u?.papel || 'dono';
  const cpf = entrada('cpf', u?.cpf, 'text', { maxlength: 20 });
  const telefone = entrada('telefone', u?.telefone, 'tel', { maxlength: 20 });
  const email = entrada('email', u?.email, 'email', { maxlength: 254 });
  const ativo = el('input', { id: 'ativo', type: 'checkbox' });
  ativo.checked = u ? u.ativo : true;
  const senha = u ? null : entrada('senha-nova', '', 'password', { autocomplete: 'new-password', required: true, maxlength: 128 });
  const botao = el('button', { type: 'submit', texto: 'Salvar' });
  const form = el('form', {
    aoEnviar: async (ev) => {
      ev.preventDefault();
      botao.disabled = true;
      limpar(erros);
      const corpo = {
        nome: nome.value.trim(), usuario: usuario.value.trim(), papel: papel.value,
        cpf: cpf.value.trim() || null, telefone: telefone.value.trim() || null, email: email.value.trim() || null,
        ativo: ativo.checked, senha: senha ? senha.value : null,
      };
      try {
        if (u) await api('PUT', '/api/admin/usuarios/' + u.id, corpo);
        else await api('POST', '/api/admin/usuarios', corpo);
        listaUsuarios(conteudo, '', '', 'Usuário salvo.');
      } catch (e) { erros.append(aviso(e.mensagens || [e.message])); botao.disabled = false; }
    },
  },
  el('h2', { texto: u ? 'Editar usuário' : 'Novo usuário' }),
  campo('Nome', nome), campo('Usuário (login)', usuario), campo('Papel', papel),
  campo('CPF', cpf), campo('Telefone', telefone), campo('E-mail', email),
  el('label', { classe: 'marca' }, ativo, 'Ativo'),
  senha ? campo('Senha', senha, REGRA_SENHA) : null,
  el('div', { classe: 'linha-botoes' }, botao, el('button', { type: 'button', classe: 'secundario', texto: 'Cancelar', aoClicar: () => listaUsuarios(conteudo, '', '') })));
  conteudo.append(erros, form);
  nome.focus();
}

function formSenha(conteudo, u) {
  limpar(conteudo);
  const erros = el('div');
  const nova = entrada('nova-senha', '', 'password', { autocomplete: 'new-password', required: true, maxlength: 128 });
  const botao = el('button', { type: 'submit', texto: 'Redefinir senha' });
  const form = el('form', {
    aoEnviar: async (ev) => {
      ev.preventDefault();
      botao.disabled = true;
      limpar(erros);
      try {
        await api('PUT', '/api/admin/usuarios/' + u.id + '/senha', { novaSenha: nova.value });
        listaUsuarios(conteudo, '', '', 'Senha redefinida. As sessões abertas desse usuário foram encerradas.');
      } catch (e) { erros.append(aviso(e.mensagens || [e.message])); botao.disabled = false; }
    },
  },
  el('h2', { texto: 'Redefinir senha' }), el('p', { texto: u.nome + ' (' + u.usuario + ')' }),
  campo('Nova senha', nova, REGRA_SENHA),
  el('div', { classe: 'linha-botoes' }, botao, el('button', { type: 'button', classe: 'secundario', texto: 'Cancelar', aoClicar: () => listaUsuarios(conteudo, '', '') })));
  conteudo.append(erros, form);
  nova.focus();
}

// ---------- barracas ----------
async function listaBarracas(conteudo, mensagem) {
  limpar(conteudo);
  if (mensagem) conteudo.append(aviso(mensagem, true));
  conteudo.append(el('div', { classe: 'topo' }, el('h2', { texto: 'Barracas' }), el('button', { type: 'button', texto: '+ nova barraca', aoClicar: () => formBarraca(conteudo, null) })));
  await carregar(conteudo, async () => {
    const lista = await api('GET', '/api/admin/barracas');
    if (!lista.length) { conteudo.append(el('p', { classe: 'vazio', texto: 'Nenhuma barraca cadastrada.' })); return; }
    conteudo.append(tabela(['Barraca', 'Local', 'Dono', 'Ajudantes', 'Ativa', 'Localização', ''], lista.map((b) => el('tr', null,
      el('td', { texto: b.nome }), el('td', { texto: b.praia + ' · ' + b.cidade + '/' + b.estado }),
      el('td', { texto: b.dono.nome }), el('td', { texto: b.ajudantes.map((a) => a.nome).join(', ') }),
      el('td', { texto: b.ativa ? '✓' : 'não' }),
      el('td', { texto: b.localizacaoCliente ? '✓' : 'não' }),
      el('td', { classe: 'acoes' },
        el('button', { type: 'button', classe: 'secundario', texto: 'editar', aoClicar: () => formBarraca(conteudo, b) }),
        el('button', { type: 'button', classe: 'secundario', texto: 'excluir', aoClicar: () => excluirBarraca(conteudo, b) }))))));
  });
}

async function excluirBarraca(conteudo, b) {
  if (!confirm('Excluir a barraca "' + b.nome + '"? Isso não pode ser desfeito.')) return;
  try {
    await api('DELETE', '/api/admin/barracas/' + b.id);
    listaBarracas(conteudo, 'Barraca excluída.');
  } catch (e) { conteudo.prepend(aviso(e.mensagens || [e.message])); }
}

async function formBarraca(conteudo, b) {
  limpar(conteudo);
  let usuarios;
  try {
    usuarios = await api('GET', '/api/admin/usuarios');
  } catch (e) { conteudo.append(aviso(e.mensagens || [e.message])); return; }
  const idsAjudantes = new Set((b?.ajudantes || []).map((a) => a.id));
  const donos = usuarios.filter((x) => x.papel === 'dono' && (x.ativo || x.id === b?.dono.id));
  const ajudantes = usuarios.filter((x) => x.papel === 'ajudante' && (x.ativo || idsAjudantes.has(x.id)));

  const erros = el('div');
  const nome = entrada('b-nome', b?.nome, 'text', { required: true, maxlength: 120 });
  const descricao = entrada('b-descricao', b?.descricao, 'text');
  const telefone = entrada('b-telefone', b?.telefone, 'tel', { maxlength: 20 });
  const praia = entrada('b-praia', b?.praia, 'text', { required: true });
  const cidade = entrada('b-cidade', b?.cidade, 'text', { required: true });
  const estado = entrada('b-estado', b?.estado, 'text', { required: true, maxlength: 2 });
  const pixTipo = el('select', { id: 'b-pix-tipo' }, el('option', { value: '', texto: '(sem Pix)' }), TIPOS_PIX.map((t) => el('option', { value: t, texto: t })));
  pixTipo.value = b?.pixTipoChave || '';
  const pixChave = entrada('b-pix-chave', b?.pixChave, 'text');
  const ativa = el('input', { id: 'b-ativa', type: 'checkbox' });
  ativa.checked = b ? b.ativa : true;
  const localizacao = el('input', { id: 'b-localizacao', type: 'checkbox' });
  localizacao.checked = b ? b.localizacaoCliente : false;
  const dono = el('select', { id: 'b-dono', required: true }, el('option', { value: '', texto: 'Escolha o dono' }), donos.map((d) => el('option', { value: d.id, texto: d.nome + ' (' + d.usuario + ')' })));
  dono.value = b?.dono.id || '';
  const marcas = ajudantes.map((a) => {
    const c = el('input', { type: 'checkbox', value: a.id });
    c.checked = idsAjudantes.has(a.id);
    return { c, rotulo: el('label', { classe: 'marca' }, c, a.nome + ' (' + a.usuario + ')') };
  });
  const botao = el('button', { type: 'submit', texto: 'Salvar' });
  const form = el('form', {
    aoEnviar: async (ev) => {
      ev.preventDefault();
      botao.disabled = true;
      limpar(erros);
      const corpo = {
        barraca: {
          nome: nome.value.trim(), descricao: descricao.value.trim() || null, telefone: telefone.value.trim() || null,
          praia: praia.value.trim(), cidade: cidade.value.trim(), estado: estado.value.trim().toUpperCase(),
          // O mapa é do dono (GPS no app): aqui só preserva o que já existe.
          latitude: b ? b.latitude : null, longitude: b ? b.longitude : null,
          pixTipoChave: pixTipo.value || null, pixChave: pixChave.value.trim() || null, ativa: ativa.checked,
        },
        donoId: dono.value || null,
        ajudanteIds: marcas.filter((m) => m.c.checked).map((m) => m.c.value),
        localizacaoCliente: localizacao.checked,
      };
      try {
        if (b) await api('PUT', '/api/admin/barracas/' + b.id, corpo);
        else await api('POST', '/api/admin/barracas', corpo);
        listaBarracas(conteudo, 'Barraca salva.');
      } catch (e) { erros.append(aviso(e.mensagens || [e.message])); botao.disabled = false; }
    },
  },
  el('h2', { texto: b ? 'Editar barraca' : 'Nova barraca' }),
  campo('Nome', nome), campo('Descrição', descricao), campo('Telefone', telefone),
  campo('Praia', praia), campo('Cidade', cidade), campo('Estado (UF)', estado),
  campo('Tipo da chave Pix', pixTipo), campo('Chave Pix', pixChave, 'Preencha o tipo e a chave juntos, ou deixe os dois vazios.'),
  el('label', { classe: 'marca' }, ativa, 'Ativa'),
  el('label', { classe: 'marca' }, localizacao, 'Localização do cliente'),
  campo('Dono', dono),
  el('h3', { texto: 'Ajudantes' }),
  marcas.length ? el('div', { classe: 'lista-marcas' }, marcas.map((m) => m.rotulo)) : el('p', { classe: 'vazio', texto: 'Nenhum ajudante ativo cadastrado.' }),
  el('div', { classe: 'linha-botoes' }, botao, el('button', { type: 'button', classe: 'secundario', texto: 'Cancelar', aoClicar: () => listaBarracas(conteudo) })));
  conteudo.append(erros, form);
  nome.focus();
}

// ---------- início ----------
if (token()) { botaoSair.hidden = false; telaPrincipal('usuarios'); } else telaLogin();
