// Fila: o modo fila do Brisa no Windows. Roda no youtube.com logo depois do tela.js.
// - botão "+ Fila" por cima da capa de qualquer vídeo (grade, busca, playlist, "A seguir")
// - quando o vídeo termina e há fila, o app toca o próximo (o autoplay do YouTube não entra)
// A fila mora no app (C#); aqui só chegam os ids (telaFilaIds) e o pedido de tocar (telaTocar).
(() => {
  if (window.__telaFila) return;
  window.__telaFila = true;

  const T = (typeof FILA_TEXTOS === 'object' && FILA_TEXTOS) || {};
  const avisar = (msg) => { try { window.chrome.webview.postMessage(msg); } catch (e) {} };
  let naFila = new Set();
  window.telaFilaIds = (ids) => { naFila = new Set(ids || []); atualizarBotao(); };

  // ---------- estilo do botão e do aviso ----------
  const css = `
    #tela-fila-botao { position: fixed; z-index: 2147483000; display: none; align-items: center; gap: 6px;
      padding: 6px 11px; border: 0; border-radius: 999px; cursor: pointer;
      font: 600 13px "Segoe UI Variable Text", "Segoe UI", sans-serif; color: #fff;
      background: rgba(20,20,26,.78); backdrop-filter: blur(14px); box-shadow: 0 4px 16px rgba(0,0,0,.35);
      transition: background .15s, transform .15s; }
    #tela-fila-botao:hover { background: rgba(10,132,255,.92); transform: scale(1.04); }
    #tela-fila-botao[data-na-fila] { background: rgba(48,209,88,.9); }
    #tela-fila-aviso { position: fixed; z-index: 2147483001; left: 50%; bottom: 32px; transform: translate(-50%, 20px);
      opacity: 0; pointer-events: none; padding: 10px 18px; border-radius: 12px;
      font: 600 14px "Segoe UI Variable Text", "Segoe UI", sans-serif; color: #fff;
      background: rgba(20,20,26,.88); backdrop-filter: blur(14px); box-shadow: 0 8px 28px rgba(0,0,0,.4);
      transition: opacity .2s, transform .2s; }
    #tela-fila-aviso[data-ver] { opacity: 1; transform: translate(-50%, 0); }
  `;
  function porEstilo() {
    if (document.getElementById('tela-fila-estilo')) return;
    const s = document.createElement('style'); s.id = 'tela-fila-estilo'; s.textContent = css;
    (document.head || document.documentElement).appendChild(s);
  }
  porEstilo();
  document.addEventListener('DOMContentLoaded', porEstilo);

  // ---------- cartões de vídeo ----------
  const CARTOES = [
    'ytd-rich-item-renderer', 'ytd-video-renderer', 'ytd-compact-video-renderer', 'ytd-grid-video-renderer',
    'ytd-playlist-video-renderer', 'ytd-playlist-panel-video-renderer', 'yt-lockup-view-model',
  ].join(',');
  const CAPAS = 'ytd-thumbnail, yt-thumbnail-view-model, a#thumbnail, .yt-lockup-view-model__content-image';

  function idDoLink(a) {
    try {
      const u = new URL(a.href, location.href);
      if (u.pathname !== '/watch') return null;
      const v = u.searchParams.get('v');
      return v && /^[\w-]{11}$/.test(v) ? v : null;
    } catch (e) { return null; }
  }
  function texto(raiz, seletores) {
    for (const s of seletores) {
      const e = raiz.querySelector(s);
      const t = e && (e.getAttribute('title') || e.textContent || '').trim();
      if (t) return t.replace(/\s+/g, ' ');
    }
    return '';
  }
  function dadosDoCartao(c) {
    const a = c.querySelector('a[href*="/watch?v="]');
    const id = a && idDoLink(a);
    if (!id) return null;
    return {
      id,
      titulo: texto(c, ['#video-title', '.yt-lockup-metadata-view-model__title', 'h3', '#title']),
      canal: texto(c, ['ytd-channel-name #text', '#byline', '.yt-content-metadata-view-model__metadata-text']),
    };
  }

  // ---------- botão flutuante (um só, fora do DOM do YouTube, que reaproveita os cartões) ----------
  let botao = null, cartao = null, dados = null;
  function montarBotao() {
    if (botao) return botao;
    botao = document.createElement('button');
    botao.id = 'tela-fila-botao';
    botao.addEventListener('click', (e) => {
      e.preventDefault(); e.stopPropagation();
      if (!dados) return;
      if (naFila.has(dados.id)) { avisar({ acao: 'filaRemover', id: dados.id }); }
      else { avisar({ acao: 'fila', id: dados.id, titulo: dados.titulo, canal: dados.canal }); }
    }, true);
    botao.addEventListener('mouseleave', (e) => { if (!cartao || !cartao.contains(e.relatedTarget)) esconder(); });
    document.body.appendChild(botao);
    return botao;
  }
  function atualizarBotao() {
    if (!botao || !dados) return;
    const ja = naFila.has(dados.id);
    botao.textContent = ja ? (T.naFila || '✓ Na fila') : (T.adicionar || '+ Fila');
    botao.title = ja ? (T.tirarDica || 'Tirar da fila') : (T.adicionarDica || 'Adicionar à fila');
    if (ja) botao.dataset.naFila = ''; else delete botao.dataset.naFila;
  }
  function posicionar() {
    if (!botao || !cartao || !cartao.isConnected) return esconder();
    const capa = cartao.querySelector(CAPAS) || cartao;
    const r = capa.getBoundingClientRect();
    if (r.width < 80 || r.bottom < 0 || r.top > innerHeight) return esconder();
    botao.style.display = 'flex';
    const w = botao.offsetWidth;
    botao.style.left = Math.round(r.right - w - 8) + 'px';
    botao.style.top = Math.round(r.top + 8) + 'px';
  }
  function esconder() { if (botao) botao.style.display = 'none'; cartao = null; dados = null; }

  document.addEventListener('mouseover', (e) => {
    if (!document.body || (botao && botao.contains(e.target))) return;
    const c = e.target.closest && e.target.closest(CARTOES);
    if (!c) { if (cartao && !cartao.contains(e.target)) esconder(); return; }
    if (c === cartao) return;
    const d = dadosDoCartao(c);
    if (!d) { esconder(); return; }
    montarBotao();
    cartao = c; dados = d;
    atualizarBotao();
    posicionar();
  }, { passive: true, capture: true });
  window.addEventListener('scroll', () => { if (cartao) posicionar(); }, { passive: true, capture: true });
  window.addEventListener('yt-navigate-start', esconder);

  // ---------- aviso rápido ("Adicionado à fila") ----------
  let aviso = null, sumir = null;
  window.telaAviso = (t) => {
    if (!document.body) return;
    if (!aviso) { aviso = document.createElement('div'); aviso.id = 'tela-fila-aviso'; document.body.appendChild(aviso); }
    aviso.textContent = t;
    aviso.dataset.ver = '';
    clearTimeout(sumir);
    sumir = setTimeout(() => { delete aviso.dataset.ver; }, 1800);
  };

  // ---------- fim do vídeo: com fila, o app toca o próximo ----------
  // A escuta é na captura do document, que roda antes do player: com fila, o player nem fica sabendo
  // que acabou (sem tela final e sem o autoplay dele disputar com a fila).
  document.addEventListener('ended', (e) => {
    const v = e.target;
    if (!(v instanceof HTMLVideoElement) || location.pathname !== '/watch') return;
    const p = document.getElementById('movie_player');
    if (!p || !p.contains(v) || p.classList.contains('ad-showing')) return;
    if (naFila.size) e.stopImmediatePropagation();
    avisar({ acao: 'terminou', id: new URLSearchParams(location.search).get('v') || '' });
  }, true);

  // ---------- tocar um vídeo por dentro do site (sem recarregar a página) ----------
  window.telaTocar = (id) => {
    const app = document.querySelector('ytd-app');
    const url = '/watch?v=' + id;
    if (!app) { location.assign(url); return; }
    try {
      app.dispatchEvent(new CustomEvent('yt-navigate', { bubbles: true, composed: true, detail: { endpoint: {
        commandMetadata: { webCommandMetadata: { url, webPageType: 'WEB_PAGE_TYPE_WATCH', rootVe: 3832 } },
        watchEndpoint: { videoId: id },
      } } }));
    } catch (e) { location.assign(url); return; }
    const inicio = Date.now();
    const olhar = setInterval(() => {
      if (new URLSearchParams(location.search).get('v') === id) clearInterval(olhar);
      else if (Date.now() - inicio > 2500) { clearInterval(olhar); location.assign(url); }
    }, 100);
  };

  // vídeo aberto agora (pro botão "adicionar o vídeo atual" do app)
  window.telaVideoAtual = () => {
    if (location.pathname !== '/watch') return null;
    const id = new URLSearchParams(location.search).get('v');
    if (!id) return null;
    const titulo = ((document.querySelector('ytd-watch-metadata h1') || {}).textContent || document.title.replace(/ - YouTube$/, '')).trim();
    const canal = ((document.querySelector('ytd-watch-metadata ytd-channel-name #text') || {}).textContent || '').trim();
    return { id, titulo, canal };
  };
})();
