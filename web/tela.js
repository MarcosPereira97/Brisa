// Tela: regras que rodam dentro do youtube.com no app.
// O Swift põe antes deste arquivo a linha `const TELA_CSS = "...";` com o estilo.css.
(() => {
  if (window.__tela) return;
  window.__tela = true;

  const INICIO = '/feed/subscriptions';
  let TESTE = ''; try { TESTE = localStorage.getItem('tela-teste') || ''; } catch (e) {}

  // ---------- caminhos: início vira Inscrições, Shorts vira vídeo normal ----------
  function destino(url) {
    let u;
    try { u = new URL(url, location.href); } catch (e) { return null; }
    if (!/(^|\.)youtube\.com$/.test(u.hostname)) return null;
    // a página inicial do YouTube é a aba Indicações: não redireciona mais
    const m = u.pathname.match(/^\/shorts\/([\w-]{6,})/);
    if (m) return '/watch?v=' + m[1];
    if (u.pathname === '/feed/shorts') return INICIO;
    return null;
  }
  const agora = destino(location.href);
  if (agora) { location.replace(agora); return; }

  // tema escuro sempre e modo teatro ligado (player em cima, duas colunas embaixo)
  document.cookie = 'wide=1; domain=.youtube.com; path=/; max-age=31536000; secure';
  // tema: escuro por padrão; o botão de sol/lua da barra nativa troca (o Swift põe TELA_CLARO antes deste arquivo)
  const html = document.documentElement;
  let claro = typeof TELA_CLARO !== 'undefined' && TELA_CLARO === true;
  const aplicarTema = () => {
    if (claro) {
      if (html.hasAttribute('dark')) html.removeAttribute('dark');
      if (!html.hasAttribute('tela-claro')) html.setAttribute('tela-claro', '');
    } else {
      if (!html.hasAttribute('dark')) html.setAttribute('dark', '');
      if (html.hasAttribute('tela-claro')) html.removeAttribute('tela-claro');
    }
  };
  aplicarTema();
  new MutationObserver(aplicarTema).observe(html, { attributes: true, attributeFilter: ['dark', 'tela-claro'] });
  window.telaTema = (c) => { claro = !!c; aplicarTema(); };

  // coluna "A seguir" na página do vídeo: o Swift põe TELA_SEM_REC; telaRecomendacoes(true/false) troca na hora
  let semRec = typeof TELA_SEM_REC !== 'undefined' && TELA_SEM_REC === true;
  const aplicarRec = () => { if (semRec) html.setAttribute('tela-sem-recomendacoes', ''); else html.removeAttribute('tela-sem-recomendacoes'); };
  aplicarRec();
  window.telaRecomendacoes = (mostrar) => { semRec = !mostrar; aplicarRec(); };

  // estilo
  function porEstilo() {
    if (TESTE.includes('semcss') || document.getElementById('tela-estilo')) return;
    const s = document.createElement('style');
    s.id = 'tela-estilo';
    let css = typeof TELA_CSS === 'string' ? TELA_CSS : '';
    const faixa = TESTE.match(/css(\d+)-(\d+)/);
    if (faixa) { // teste: só as regras de a até b
      const regras = []; let prof = 0, ini = 0;
      const limpo = css.replace(/\/\*[\s\S]*?\*\//g, '');
      for (let i = 0; i < limpo.length; i++) {
        if (limpo[i] === '{') prof++;
        else if (limpo[i] === '}') { prof--; if (prof === 0) { regras.push(limpo.slice(ini, i + 1)); ini = i + 1; } }
      }
      window.__telaRegras = regras;
      css = regras.slice(+faixa[1], +faixa[2]).join('\n');
    }
    s.textContent = css;
    (document.head || html).appendChild(s);
  }
  porEstilo();
  document.addEventListener('DOMContentLoaded', porEstilo);

  // cliques em link de Shorts ou no logo: desvia antes do YouTube navegar
  document.addEventListener('click', (ev) => {
    const a = ev.target.closest && ev.target.closest('a[href]');
    if (!a) return;
    const d = destino(a.href);
    if (!d) return;
    ev.preventDefault();
    ev.stopImmediatePropagation();
    ir(d);
  }, true);

  function ir(caminho) { location.assign(caminho); }
  window.telaIr = ir;

  // navegação interna do YouTube (sem recarregar a página)
  window.addEventListener('yt-navigate-start', (ev) => {
    // encadeamento opcional: o evento às vezes vem com commandMetadata sem webCommandMetadata
    const url = ev.detail?.url || ev.detail?.endpoint?.commandMetadata?.webCommandMetadata?.url;
    const d = url && destino(url);
    if (d) { location.replace(d); }
  });

  // ---------- arrumação de cada página ----------
  function teatro() {
    const flexy = document.querySelector('ytd-watch-flexy:not([hidden])');
    if (!flexy || location.pathname !== '/watch') return true;
    if (flexy.hasAttribute('theater') || flexy.hasAttribute('fullscreen')) return true;
    const b = document.querySelector('.ytp-size-button');
    if (b) { b.click(); return flexy.hasAttribute('theater'); }
    return false;
  }

  // capas em alta: no Assistir mais tarde o YouTube manda a capa pequena (feita pra lista estreita)
  function capaBoa(img) {
    const m = (img.getAttribute('src') || '').match(/^https:\/\/i\.ytimg\.com\/vi(?:_webp)?\/([\w-]{11})\/(?!hq720)/);
    if (!m || !img.closest('ytd-playlist-video-renderer')) return;
    const id = m[1];
    const baixa = () => { if (img.dataset.telaCapa === 'baixa') return; img.dataset.telaCapa = 'baixa'; img.src = 'https://i.ytimg.com/vi/' + id + '/hqdefault.jpg'; };
    // avisos ao lado dos do YouTube, nunca no lugar: ele usa o "carregou" pra mostrar a capa
    if (!img.dataset.telaOuve) {
      img.dataset.telaOuve = '1';
      img.addEventListener('error', baixa);
      // sem a versão em alta, às vezes o YouTube devolve uma imagem cinza de 120 px em vez de erro
      img.addEventListener('load', () => { if (img.naturalWidth && img.naturalWidth < 400 && /hq720/.test(img.src)) baixa(); });
    }
    if (img.dataset.telaCapa !== 'baixa') img.src = 'https://i.ytimg.com/vi/' + id + '/hq720.jpg';
  }
  const olheiroCapas = new MutationObserver((ms) => {
    for (const m of ms) {
      if (m.type === 'attributes' && m.target.tagName === 'IMG') capaBoa(m.target);
      else for (const n of m.addedNodes) if (n.nodeType === 1) {
        if (n.tagName === 'IMG') capaBoa(n); else if (n.querySelectorAll) n.querySelectorAll('ytd-playlist-video-renderer img').forEach(capaBoa);
      }
    }
  });

  // foto do canal nos cartões do Assistir mais tarde: o YouTube não manda nessa página,
  // então busca uma vez por canal e guarda no localStorage
  const AVATARES = 'tela-avatares';
  let avatares = {};
  try { avatares = JSON.parse(localStorage.getItem(AVATARES) || '{}'); } catch (e) {}
  const buscando = {};
  let gravar = null;
  function guardarAvatares() {
    clearTimeout(gravar);
    gravar = setTimeout(() => { try { localStorage.setItem(AVATARES, JSON.stringify(avatares)); } catch (e) {} }, 800);
  }
  let emCurso = 0; const fila = [];
  const vez = () => new Promise((ok) => { if (emCurso < 3) { emCurso++; ok(); } else fila.push(ok); });
  const liberar = () => { const prox = fila.shift(); if (prox) prox(); else emCurso--; };
  async function buscarAvatar(id) {
    if (buscando[id]) return buscando[id];
    buscando[id] = (async () => {
      await vez();
      try {
      const ctx = window.ytcfg && ytcfg.get && ytcfg.get('INNERTUBE_CONTEXT');
      if (!ctx) return null;
      const r = await fetch('/youtubei/v1/browse?prettyPrint=false', {
        method: 'POST', credentials: 'omit', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ context: ctx, browseId: id }),
      });
      const t = await r.text();
      const m = t.match(/"avatar":\{(?:"avatarViewModel":\{"image":\{"sources"|"thumbnails"):\[\{"url":"([^"]+)"/);
      if (!m) return null;
      const url = m[1].replace(/=s\d+-/, '=s88-');
      avatares[id] = url; guardarAvatares();
      return url;
      } finally { liberar(); }
    })().catch(() => null);
    return buscando[id];
  }
  function canalDoCartao(el) {
    const d = el.data || (el.__data && el.__data.data);
    const run = d && d.shortBylineText && d.shortBylineText.runs && d.shortBylineText.runs[0];
    const id = run && run.navigationEndpoint && run.navigationEndpoint.browseEndpoint && run.navigationEndpoint.browseEndpoint.browseId;
    return id && /^UC[\w-]{22}$/.test(id) ? id : null;
  }
  function porAvatares() {
    if (location.pathname !== '/playlist') return;
    document.querySelectorAll('ytd-browse:not([hidden]) ytd-playlist-video-renderer').forEach((el) => {
      const id = canalDoCartao(el);
      const meta = el.querySelector('#meta');
      let a = el.querySelector('a.tela-avatar');
      if (!id || !meta) { if (a) a.remove(); return; }
      if (!a || a.parentElement !== meta) {
        if (a) a.remove();
        a = document.createElement('a'); a.className = 'tela-avatar';
        a.appendChild(document.createElement('img'));
        meta.prepend(a);
      }
      if (a.dataset.canal === id) return;   // o YouTube reaproveita o cartão pra outro vídeo: confere sempre
      a.dataset.canal = id;
      a.href = '/channel/' + id;
      const img = a.firstChild;
      img.removeAttribute('src');
      const usar = (url) => { if (url && a.dataset.canal === id) img.src = url; };
      if (avatares[id]) usar(avatares[id]); else buscarAvatar(id).then(usar);
    });
  }
  // capas em alta e fotos de canal só valem nas playlists: fora delas, nada fica ligado
  let relogioAvatares = null, olhandoCapas = false;
  function ligarPlaylist() {
    const naPlaylist = location.pathname === '/playlist';
    if (naPlaylist && !olhandoCapas) {
      olheiroCapas.observe(document, { subtree: true, childList: true, attributes: true, attributeFilter: ['src'] });
      olhandoCapas = true;
      document.querySelectorAll('ytd-playlist-video-renderer img').forEach(capaBoa);
      porAvatares();
      relogioAvatares = setInterval(porAvatares, 1200);
    } else if (!naPlaylist && olhandoCapas) {
      olheiroCapas.disconnect(); olhandoCapas = false;
      clearInterval(relogioAvatares); relogioAvatares = null;
    }
  }
  window.addEventListener('yt-navigate-finish', ligarPlaylist);
  document.addEventListener('DOMContentLoaded', ligarPlaylist);

  // ---------- modo cinema: só o vídeo na janela, com controles no estilo do Apple TV ----------
  // Ligado pelo Swift (botão de TV na barra, ⌘⇧C). A página avisa o Swift pelo canal "tela".
  // no Mac a ponte é o WebKit; no Windows (windows/), o WebView2
  const avisar = (msg) => {
    try {
      if (window.webkit && window.webkit.messageHandlers) window.webkit.messageHandlers.tela.postMessage(msg);
      else if (window.chrome && window.chrome.webview) window.chrome.webview.postMessage(msg);
    } catch (e) {}
  };
  const player = () => document.getElementById('movie_player');
  let cinema = false, painel = null, sumir = null, relogio = null, arrastando = false;
  // a página do YouTube não aceita montar HTML a partir de texto (Trusted Types), então tudo é criado elemento por elemento
  const SVG = 'http://www.w3.org/2000/svg';
  const ICONES = {
    voltar: { p: ['M11.5 4.5V2L7 5.5l4.5 3.5V6.5a6.5 6.5 0 1 1-6.36 7.8 1 1 0 1 0-1.96.4A8.5 8.5 0 1 0 11.5 4.5z'], t: '10' },
    avancar: { p: ['M12.5 4.5V2L17 5.5l-4.5 3.5V6.5a6.5 6.5 0 1 0 6.36 7.8 1 1 0 1 1 1.96.4A8.5 8.5 0 1 1 12.5 4.5z'], t: '10' },
    tocar: { p: ['M8 5.2v13.6c0 .8.9 1.3 1.6.8l10.2-6.8a1 1 0 0 0 0-1.6L9.6 4.4C8.9 3.9 8 4.4 8 5.2z'] },
    pausar: { p: ['M7.2 4.5h1.8c.66 0 1.2.54 1.2 1.2v12.6c0 .66-.54 1.2-1.2 1.2H7.2c-.66 0-1.2-.54-1.2-1.2V5.7c0-.66.54-1.2 1.2-1.2z', 'M15 4.5h1.8c.66 0 1.2.54 1.2 1.2v12.6c0 .66-.54 1.2-1.2 1.2H15c-.66 0-1.2-.54-1.2-1.2V5.7c0-.66.54-1.2 1.2-1.2z'] },
    sair: { p: ['M6.4 5 5 6.4 10.6 12 5 17.6 6.4 19l5.6-5.6 5.6 5.6 1.4-1.4-5.6-5.6L19 6.4 17.6 5 12 10.6z'] },
  };
  function icone(nome) {
    const d = ICONES[nome], svg = document.createElementNS(SVG, 'svg');
    svg.setAttribute('viewBox', '0 0 24 24');
    d.p.forEach((c) => { const path = document.createElementNS(SVG, 'path'); path.setAttribute('d', c); svg.appendChild(path); });
    if (d.t) {
      const t = document.createElementNS(SVG, 'text');
      t.setAttribute('x', '12'); t.setAttribute('y', '16.2'); t.setAttribute('text-anchor', 'middle');
      t.textContent = d.t; svg.appendChild(t);
    }
    return svg;
  }
  function el(tag, classe, filhos, titulo) {
    const e = document.createElement(tag);
    if (classe) e.className = classe;
    if (titulo) e.title = titulo;
    (filhos || []).forEach((f) => e.appendChild(typeof f === 'string' ? document.createTextNode(f) : f));
    return e;
  }
  const relogioTexto = (t) => {
    t = Math.max(0, Math.floor(t || 0));
    const h = Math.floor(t / 3600), m = Math.floor((t % 3600) / 60), sg = t % 60;
    return (h ? h + ':' + String(m).padStart(2, '0') : m) + ':' + String(sg).padStart(2, '0');
  };
  function tocando() { const p = player(); return p && p.getPlayerState ? p.getPlayerState() === 1 : false; }
  function alternarPlay() { const p = player(); if (!p) return; tocando() ? p.pauseVideo() : p.playVideo(); atualizarPainel(); mostrarControles(); }
  function pular(seg) { const p = player(); if (!p || !p.getCurrentTime) return; p.seekTo(Math.max(0, p.getCurrentTime() + seg), true); atualizarPainel(); mostrarControles(); }
  function montarPainel() {
    if (painel) return painel;
    const bSair = el('button', 'tc-sair', [icone('sair')], textos.sair || 'Sair do modo cinema (Esc)');
    const bVolta = el('button', 'tc-pulo', [icone('voltar')], textos.voltar || 'Voltar 10 segundos (←)'); bVolta.dataset.seg = '-10';
    const bPlay = el('button', 'tc-play', [], textos.tocar || 'Tocar ou pausar (espaço)');
    const bAvanca = el('button', 'tc-pulo', [icone('avancar')], textos.avancar || 'Avançar 10 segundos (→)'); bAvanca.dataset.seg = '10';
    painel = el('div', '', [
      el('div', 'tc-topo', [bSair, el('div', 'tc-titulo')]),
      el('div', 'tc-meio', [bVolta, bPlay, bAvanca]),
      el('div', 'tc-base', [el('span', 'tc-agora', ['0:00']), el('div', 'tc-trilho', [el('div', 'tc-feito'), el('div', 'tc-bola')]), el('span', 'tc-resta', ['0:00'])]),
    ]);
    painel.id = 'tela-cinema';
    painel.querySelector('.tc-sair').onclick = (e) => { e.stopPropagation(); avisar({ acao: 'sairCinema' }); };
    painel.querySelector('.tc-play').onclick = (e) => { e.stopPropagation(); alternarPlay(); };
    painel.querySelectorAll('.tc-pulo').forEach((b) => { b.onclick = (e) => { e.stopPropagation(); pular(+b.dataset.seg); }; });
    // clique no vídeo toca/pausa; clique duplo põe a janela em tela cheia
    painel.addEventListener('click', (e) => { if (e.target === painel || e.target.classList.contains('tc-meio')) alternarPlay(); });
    painel.addEventListener('dblclick', (e) => { if (e.target === painel || e.target.classList.contains('tc-meio')) { alternarPlay(); avisar({ acao: 'telaCheia' }); } });
    painel.addEventListener('mousemove', mostrarControles);
    const trilho = painel.querySelector('.tc-trilho');
    const irPara = (e) => {
      const p = player(); if (!p || !p.getDuration) return;
      const r = trilho.getBoundingClientRect();
      const f = Math.min(1, Math.max(0, (e.clientX - r.left) / r.width));
      p.seekTo(f * p.getDuration(), true); atualizarPainel(f);
    };
    trilho.addEventListener('mousedown', (e) => { e.stopPropagation(); arrastando = true; irPara(e); });
    window.addEventListener('mousemove', (e) => { if (arrastando) irPara(e); });
    window.addEventListener('mouseup', () => { arrastando = false; });
    trilho.addEventListener('click', (e) => e.stopPropagation());
    document.body.appendChild(painel);
    return painel;
  }
  function atualizarPainel(fracao) {
    if (!painel) return;
    const p = player();
    const dur = p && p.getDuration ? p.getDuration() : 0;
    const agora = p && p.getCurrentTime ? p.getCurrentTime() : 0;
    const f = fracao != null ? fracao : (dur ? agora / dur : 0);
    painel.querySelector('.tc-feito').style.width = (f * 100) + '%';
    painel.querySelector('.tc-bola').style.left = (f * 100) + '%';
    painel.querySelector('.tc-agora').textContent = relogioTexto(fracao != null ? f * dur : agora);
    painel.querySelector('.tc-resta').textContent = '-' + relogioTexto(dur - (fracao != null ? f * dur : agora));
    const play = painel.querySelector('.tc-play');
    const est = tocando() ? 'pausar' : 'tocar';
    if (play.dataset.est !== est) { play.dataset.est = est; play.replaceChildren(icone(est)); }
    const titulo = (document.querySelector('ytd-watch-metadata h1') || {}).textContent || document.title.replace(/ - YouTube$/, '');
    painel.querySelector('.tc-titulo').textContent = titulo.trim();
  }
  function mostrarControles() {
    if (!cinema) return;
    html.setAttribute('tela-cinema-controles', '');
    avisar({ acao: 'controles', ver: true });
    clearTimeout(sumir);
    sumir = setTimeout(() => {
      if (!cinema || arrastando || !tocando()) return;
      if (painel && painel.matches(':hover') && document.querySelector('#tela-cinema button:hover, #tela-cinema .tc-trilho:hover')) { mostrarControles(); return; }
      html.removeAttribute('tela-cinema-controles');
      avisar({ acao: 'controles', ver: false });
    }, 2600);
  }
  function teclasCinema(e) {
    if (!cinema || e.metaKey || e.ctrlKey || e.altKey) return;
    const k = e.key;
    let usou = true;
    if (k === ' ' || k === 'k' || k === 'K') alternarPlay();
    else if (k === 'ArrowLeft' || k === 'j' || k === 'J') pular(-10);
    else if (k === 'ArrowRight' || k === 'l' || k === 'L') pular(10);
    else if (k === 'Escape') avisar({ acao: 'sairCinema' });
    else usou = false;
    if (usou) { e.preventDefault(); e.stopImmediatePropagation(); }
  }
  window.addEventListener('keydown', teclasCinema, true);
  window.telaMostrarControles = mostrarControles;
  window.telaCinema = (ligar) => {
    ligar = !!ligar && location.pathname === '/watch';
    if (ligar === cinema) return cinema;
    if (ligar) { try { montarPainel(); } catch (e) { painel = null; return false; } }
    cinema = ligar;
    if (ligar) {
      html.setAttribute('tela-cinema', '');
      if (document.activeElement && document.activeElement.blur) document.activeElement.blur();
      atualizarPainel();
      relogio = setInterval(() => { if (html.hasAttribute('tela-cinema-controles')) atualizarPainel(); }, 250);
      mostrarControles();
    } else {
      html.removeAttribute('tela-cinema');
      html.removeAttribute('tela-cinema-controles');
      clearInterval(relogio); clearTimeout(sumir);
      avisar({ acao: 'controles', ver: true });
    }
    // o player do YouTube recalcula o tamanho do vídeo no resize
    setTimeout(() => window.dispatchEvent(new Event('resize')), 30);
    setTimeout(() => window.dispatchEvent(new Event('resize')), 300);
    return cinema;
  };
  window.addEventListener('yt-navigate-start', () => { if (cinema) avisar({ acao: 'sairCinema' }); });

  // brilho colorido no hover: o YouTube escreve no cartão uma cor tirada da capa (pra pintar o fundo,
  // que o estilo anula). Aqui a cor vai pra --tela-brilho, e a sombra da capa usa ela.
  // O filtro de atributo faz o olheiro só acordar quando um cartão entra ou sai do hover.
  // o YouTube escreve a cor no cartão um instante depois do mouse entrar (por atributo ou classe,
  // conforme a versão), então lê quando o mouse entra no cartão, sem olheiro na página toda
  function lerBrilho(el) {
    const c = (el.style.backgroundColor || '').match(/rgba?\((\d+),\s*(\d+),\s*(\d+)/);
    if (c) el.style.setProperty('--tela-brilho', c[1] + ',' + c[2] + ',' + c[3]);
    return !!c;
  }
  let cartaoAtual = null;
  document.addEventListener('mouseover', (e) => {
    const el = e.target.closest && e.target.closest('ytd-rich-item-renderer');
    if (!el || el === cartaoAtual) return;
    cartaoAtual = el;
    if (!lerBrilho(el)) [80, 250, 600].forEach((t) => setTimeout(() => { if (cartaoAtual === el) lerBrilho(el); }, t));
  }, { passive: true, capture: true });

  // ---------- troca de aba por dentro do site (sem recarregar o YouTube inteiro) ----------
  // As abas da barra chamam telaNavegar(caminho). Ele pede a troca pro próprio YouTube, do mesmo jeito
  // que um clique num link do site, e espera o endereço mudar. Se não mudar em 2,5 s, devolve false
  // e o Swift recarrega a página como antes.
  const PAGINAS = {
    '/feed/subscriptions': { id: 'FEsubscriptions', tipo: 'WEB_PAGE_TYPE_BROWSE' },
    '/': { id: 'FEwhat_to_watch', tipo: 'WEB_PAGE_TYPE_BROWSE' },
    '/playlist?list=WL': { id: 'VLWL', tipo: 'WEB_PAGE_TYPE_PLAYLIST' },
    '/feed/history': { id: 'FEhistory', tipo: 'WEB_PAGE_TYPE_BROWSE' },
    '/feed/playlists': { id: 'FEplaylist_aggregation', tipo: 'WEB_PAGE_TYPE_BROWSE' },
    '/feed/channels': { id: 'FEchannels', tipo: 'WEB_PAGE_TYPE_CHANNELS' },
  };
  const aqui = () => location.pathname + location.search;
  window.telaNavegar = (caminho) => new Promise((pronto) => {
    const p = PAGINAS[caminho];
    const app = document.querySelector('ytd-app');
    if (!p || !app) return pronto(false);
    // clicou na aba em que já está: volta pro topo, como nos apps da Apple
    if (aqui() === caminho) { window.scrollTo({ top: 0, behavior: 'smooth' }); return pronto(true); }
    const endpoint = {
      commandMetadata: { webCommandMetadata: { url: caminho, webPageType: p.tipo, rootVe: 0 } },
      browseEndpoint: { browseId: p.id },
    };
    try {
      app.dispatchEvent(new CustomEvent('yt-navigate', { bubbles: true, composed: true, detail: { endpoint } }));
    } catch (e) { return pronto(false); }
    const inicio = Date.now();
    const olhar = setInterval(() => {
      if (aqui() === caminho) { clearInterval(olhar); pronto(true); }
      else if (Date.now() - inicio > 2500) { clearInterval(olhar); pronto(false); }
    }, 50);
  });

  // tela cheia do player: o navegador avisa quando entra e sai; o estilo usa html[tela-tela-cheia].
  // (dentro do app o YouTube não marca o ytd-watch-flexy com fullscreen, então não dá pra depender dele)
  function marcarTelaCheia() {
    const el = document.fullscreenElement || document.webkitFullscreenElement;
    if (el) html.setAttribute('tela-tela-cheia', ''); else html.removeAttribute('tela-tela-cheia');
    // pra conferir depois qual elemento foi pra tela cheia (modo de teste)
    window.__telaTelaCheia = el ? (el.tagName.toLowerCase() + (el.id ? '#' + el.id : '')) : null;
    setTimeout(() => window.dispatchEvent(new Event('resize')), 50);
  }
  document.addEventListener('fullscreenchange', marcarTelaCheia);
  document.addEventListener('webkitfullscreenchange', marcarTelaCheia);

  // ---------- idioma dos textos que o Brisa põe na página ----------
  // O Swift entrega TELA_TEXTOS (Textos.swift) no idioma escolhido; telaIdioma() troca na hora.
  let textos = (typeof TELA_TEXTOS === 'object' && TELA_TEXTOS) || {};
  function aplicarTextos() {
    let st = document.getElementById('tela-textos');
    if (!st) { st = document.createElement('style'); st.id = 'tela-textos'; (document.head || html).appendChild(st); }
    st.textContent = ':root{--tela-a-seguir:' + JSON.stringify(textos.aSeguir || 'A seguir') + '}';
    if (painel) {
      const dicas = [['.tc-sair', textos.sair], ['.tc-play', textos.tocar]];
      dicas.forEach(([sel, txt]) => { const b = painel.querySelector(sel); if (b && txt) b.title = txt; });
      const pulos = painel.querySelectorAll('.tc-pulo');
      if (pulos[0] && textos.voltar) pulos[0].title = textos.voltar;
      if (pulos[1] && textos.avancar) pulos[1].title = textos.avancar;
    }
  }
  aplicarTextos();
  document.addEventListener('DOMContentLoaded', aplicarTextos);
  window.telaIdioma = (t) => { textos = t || {}; aplicarTextos(); };

  function arrumar() {
    porEstilo();
    let n = 0;
    const tentar = () => { if (!teatro() && n++ < 20) setTimeout(tentar, 250); };
    tentar();
  }
  window.addEventListener('yt-navigate-finish', arrumar);
  document.addEventListener('DOMContentLoaded', arrumar);
})();
