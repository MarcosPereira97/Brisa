// Brisa para Windows: a mesma ideia do app de Mac (fonte/main.swift), com WPF + WebView2.
// O youtube.com roda por baixo, restilizado pelo web/estilo.css e com as regras do web/tela.js,
// os mesmos arquivos do app de Mac. Exclusivo do Windows: o modo fila (web/fila.js + painel ao lado).
// Não é afiliado ao YouTube nem ao Google.
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace Brisa;

public partial class MainWindow : Window
{
    const string SITE = "https://www.youtube.com";
    const string ABA_INICIAL = "/feed/subscriptions";
    const string ABA_MUSICA = "https://music.youtube.com/";

    record Secao(string Nome, string Caminho);
    static readonly Secao[] SECOES =
    {
        new("Inscrições", "/feed/subscriptions"),
        new("Assistir mais tarde", "/playlist?list=WL"),
        new("Indicações", "/"),
        new("Histórico", "/feed/history"),
        new("Playlists", "/feed/playlists"),
        new("Canais", "/feed/channels"),
        new("Música", ABA_MUSICA),
    };

    // hosts que abrem dentro do app; o resto vai pro navegador padrão
    static readonly string[] DENTRO = { "youtube.com", "google.com", "google.com.br", "gstatic.com", "googleusercontent.com",
        "youtube-nocookie.com", "ytimg.com", "googlevideo.com", "gg.google.com" };
    static bool HostDeDentro(string? host)
    {
        if (string.IsNullOrEmpty(host)) return false;
        var h = host.ToLowerInvariant();
        return DENTRO.Any(d => h == d || h.EndsWith("." + d));
    }
    static Uri EnderecoDaAba(string caminho) => new(caminho.StartsWith("https://") ? caminho : SITE + caminho);

    // link que sai do app: só web e e-mail (a mesma proteção da 1.0.1 do Mac)
    static void AbrirForaDoApp(Uri u)
    {
        if (u.Scheme is not ("http" or "https" or "mailto")) return;
        try { Process.Start(new ProcessStartInfo(u.AbsoluteUri) { UseShellExecute = true }); } catch { }
    }

    readonly Ajustes aj = Ajustes.Atual;
    CoreWebView2Environment? ambiente;
    readonly Dictionary<string, WebView2> paginas = new();
    readonly Dictionary<WebView2, string> scripts = new();
    WebView2? web;              // página da aba à vista
    string abaAtual = ABA_INICIAL;
    bool cinema, telaCheia;
    WindowState estadoAntes;
    readonly ObservableCollection<ItemDaFila> fila;
    ItemDaFila? tocando;
    string ultimoAviso = "";

    static string Recurso(string nome)
    {
        var p = Path.Combine(AppContext.BaseDirectory, "web", nome);
        return File.Exists(p) ? File.ReadAllText(p) : "";
    }
    static string Js(object o) => JsonSerializer.Serialize(o);

    public MainWindow()
    {
        InitializeComponent();
        fila = new ObservableCollection<ItemDaFila>(aj.Fila);
        ListaFila.ItemsSource = fila;
        fila.CollectionChanged += (_, _) => FilaMudou();

        if (aj.Janela is { Length: 4 } r && r[2] > 400 && r[3] > 300)
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = r[0]; Top = r[1]; Width = r[2]; Height = r[3];
        }
        else WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (aj.Maximizada) WindowState = WindowState.Maximized;

        AplicarTema();
        AplicarTextos();
        MontarAbas();
        PainelFila.Visibility = aj.FilaAberta ? Visibility.Visible : Visibility.Collapsed;
        FilaMudou();

        SourceInitialized += (_, _) => { BarraDeTituloEscura(); EncaixarNoMonitor(); };
        Loaded += async (_, _) => await Comecar();
        Closing += (_, _) => GuardarJanela();
        SizeChanged += (_, _) => AvisarColunas();
        PreviewKeyDown += Teclas;
    }

    async Task Comecar()
    {
        var pasta = Path.Combine(Ajustes.Pasta, "Perfil");
        ambiente = await CoreWebView2Environment.CreateAsync(null, pasta,
            new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required"));
        await AvisarIdiomaAoYouTube();
        await IrParaAba(ABA_INICIAL);
        LigarDepuracao();
    }

    // ---------- scripts da página ----------
    string MontarScript()
    {
        // por cima do estilo do Mac: fonte do Windows e sem espaço pra barra de vidro (aqui a página fica abaixo da barra)
        var css = Recurso("estilo.css") + "\n:root{--tela-topo:0px !important;" +
                  "--tela-fonte:\"Segoe UI Variable Text\",\"Segoe UI\",system-ui,sans-serif !important;" +
                  "--tela-fonte-titulo:\"Segoe UI Variable Display\",\"Segoe UI\",system-ui,sans-serif !important}";
        // No WebView2 o script do início do documento roda antes de existir o <html> (no WebKit do Mac ele já existe):
        // espera o <html> aparecer pra rodar tudo
        return "(() => { const rodar = () => {\n" + Corpo(css) + "\n};\n" +
               "if (document.documentElement) rodar(); else new MutationObserver((m, o) => {" +
               " if (document.documentElement) { o.disconnect(); rodar(); } }).observe(document, { childList: true }); })();";
    }

    string Corpo(string css)
    {
        return "if (/(^|\\.)youtube\\.com$/.test(location.hostname) && location.hostname !== 'music.youtube.com') {\n" +
               $"const TELA_CLARO = {(aj.TemaClaro ? "true" : "false")};\n" +
               $"const TELA_SEM_REC = {(aj.SemRecomendacoes ? "true" : "false")};\n" +
               $"const TELA_TEXTOS = {Js(Textos.DaPagina())};\n" +
               $"const FILA_TEXTOS = {Js(Textos.DaFila())};\n" +
               $"const TELA_CSS = {Js(css)};\n" +
               // cada parte no seu try: um erro numa não derruba a outra (e fica em __telaErros pro modo de teste)
               "window.__telaErros = [];\n" +
               "try {\n" + Recurso("tela.js") + "\n} catch (e) { window.__telaErros.push('tela: ' + e.message); }\n" +
               "try {\n" + Recurso("fila.js") + "\n} catch (e) { window.__telaErros.push('fila: ' + e.message); }\n}\n" +
               // no YouTube Music o estilo do Brisa não entra: só some a barra de rolagem
               "if (location.hostname === 'music.youtube.com') { const s = document.createElement('style');" +
               "s.textContent = 'html, body, * { scrollbar-width: none !important; } ::-webkit-scrollbar { display: none !important; }';" +
               "(document.head || document.documentElement).appendChild(s); }";
    }

    async Task PorScript(WebView2 v)
    {
        var c = v.CoreWebView2;
        if (scripts.TryGetValue(v, out var antigo)) c.RemoveScriptToExecuteOnDocumentCreated(antigo);
        scripts[v] = await c.AddScriptToExecuteOnDocumentCreatedAsync(MontarScript());
    }
    async Task RefazerScripts() { foreach (var v in paginas.Values) await PorScript(v); }

    // ---------- páginas por aba ----------
    async Task<WebView2> CriarPagina(string caminho)
    {
        var v = new WebView2 { Visibility = Visibility.Hidden, DefaultBackgroundColor = CorDeFundo() };
        paginas[caminho] = v;
        Paginas.Children.Add(v);
        await v.EnsureCoreWebView2Async(ambiente);
        var c = v.CoreWebView2;
        c.Settings.IsStatusBarEnabled = false;
        c.Settings.AreDefaultContextMenusEnabled = true;
#if !DEBUG
        c.Settings.AreDevToolsEnabled = false;
#endif
        v.ZoomFactor = aj.Zoom;
        await PorScript(v);

        c.NavigationStarting += (_, e) => DecidirNavegacao(v, e);
        c.NewWindowRequested += (_, e) =>
        {
            e.Handled = true;
            if (Uri.TryCreate(e.Uri, UriKind.Absolute, out var u))
            {
                if (HostDeDentro(u.Host)) v.CoreWebView2.Navigate(u.AbsoluteUri); else AbrirForaDoApp(u);
            }
        };
        c.WebMessageReceived += (_, e) => Recebeu(v, e.WebMessageAsJson);
        c.HistoryChanged += (_, _) => { if (v == web) AtualizarBotoes(); };
        c.SourceChanged += (_, _) => { if (v == web) AtualizarBotoes(); };
        c.NavigationCompleted += (_, _) => { AvisarColunas(true, v); MandarFila(v); };
        c.ContainsFullScreenElementChanged += (_, _) => { if (v == web) TelaCheia(c.ContainsFullScreenElement); };
        c.ProcessFailed += (_, e) => { if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited && v == web) c.Reload(); };

        c.Navigate(EnderecoDaAba(caminho).AbsoluteUri);
        return v;
    }

    void DecidirNavegacao(WebView2 v, CoreWebView2NavigationStartingEventArgs e)
    {
        if (!Uri.TryCreate(e.Uri, UriKind.Absolute, out var u)) return;
        if (u.Scheme is "about" or "blob" or "data") return;
        // link de fora que passa pelo /redirect do YouTube: abre o destino direto no navegador
        if (HostDeDentro(u.Host) && u.AbsolutePath == "/redirect")
        {
            var q = System.Web.HttpUtility.ParseQueryString(u.Query)["q"];
            if (q != null && Uri.TryCreate(q, UriKind.Absolute, out var fora)) AbrirForaDoApp(fora);
            e.Cancel = true; return;
        }
        // Shorts abre como vídeo normal
        if (HostDeDentro(u.Host) && u.AbsolutePath.StartsWith("/shorts/"))
        {
            var id = u.AbsolutePath["/shorts/".Length..].Split('/')[0];
            var valido = id.Length > 0 && id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_');
            e.Cancel = true;
            v.CoreWebView2.Navigate(SITE + (valido ? "/watch?v=" + id : ABA_INICIAL));
            return;
        }
        if (!HostDeDentro(u.Host) && u.Scheme is "http" or "https") { AbrirForaDoApp(u); e.Cancel = true; }
    }

    async Task IrParaAba(string caminho)
    {
        if (ambiente == null) return;
        if (cinema) SairCinema();
        if (caminho == abaAtual && web != null) { await VoltarAoInicioDaAba(web, caminho); return; }
        if (web != null && abaAtual != ABA_MUSICA) _ = web.ExecuteScriptAsync(
            "(function(){var p=document.getElementById('movie_player');if(p&&p.pauseVideo)p.pauseVideo();})()");
        var v = paginas.TryGetValue(caminho, out var ja) ? ja : await CriarPagina(caminho);
        abaAtual = caminho;
        web = v;
        foreach (var p in paginas.Values) p.Visibility = p == v ? Visibility.Visible : Visibility.Hidden;
        MarcarAba();
        AtualizarBotoes();
        AvisarColunas(true, v);
        v.Focus();
    }

    async Task VoltarAoInicioDaAba(WebView2 v, string caminho)
    {
        var host = v.Source?.Host ?? "";
        if (caminho == ABA_MUSICA || !(host == "youtube.com" || host.EndsWith(".youtube.com")))
        {
            v.CoreWebView2.Navigate(EnderecoDaAba(caminho).AbsoluteUri); return;
        }
        // telaNavegar devolve uma Promise: espera o resultado pela ponte
        var r = await v.ExecuteScriptAsync($"window.telaNavegar ? (window.telaNavegar({Js(caminho)}).then(ok => {{ if (!ok) location.assign({Js(caminho)}); }}), true) : false");
        if (r != "true") v.CoreWebView2.Navigate(EnderecoDaAba(caminho).AbsoluteUri);
    }

    // ---------- abas na barra ----------
    IEnumerable<Secao> AbasVisiveis => SECOES.Where(s => s.Caminho == ABA_INICIAL || !aj.AbasOcultas.Contains(s.Caminho));
    void MontarAbas()
    {
        Abas.Children.Clear();
        foreach (var s in AbasVisiveis)
        {
            var b = new RadioButton { Content = Textos.Tr(s.Nome), Tag = s.Caminho, Style = (Style)FindResource("Aba"), GroupName = "abas" };
            b.Click += async (_, _) => await IrParaAba(s.Caminho);
            Abas.Children.Add(b);
        }
        MarcarAba();
    }
    void MarcarAba()
    {
        foreach (RadioButton b in Abas.Children) b.IsChecked = (string)b.Tag == abaAtual;
    }

    void AtualizarBotoes()
    {
        var c = web?.CoreWebView2;
        BotaoVoltar.IsEnabled = c?.CanGoBack ?? false;
        BotaoAvancar.IsEnabled = c?.CanGoForward ?? false;
        BotaoCinema.IsEnabled = NaPaginaDeVideo;
        BotaoAdicionarAtual.IsEnabled = NaPaginaDeVideo;
        if (cinema && !NaPaginaDeVideo) SairCinema();
    }
    bool NaPaginaDeVideo => web?.Source is { } u && HostDeDentro(u.Host) && u.Host != "music.youtube.com" && u.AbsolutePath == "/watch";

    // colunas da grade pela largura da página (cartão de pelo menos 380 px), como no Mac
    void AvisarColunas(bool forcar = false, WebView2? so = null)
    {
        var alvo = so ?? web;
        if (alvo == null) return;
        var z = Math.Max(0.3, alvo.ZoomFactor);
        var largura = Paginas.ActualWidth / z;
        var colunas = Math.Min(6, Math.Max(1, (int)((largura - 112 + 40) / (380 + 40))));
        var aviso = colunas.ToString();
        if (!forcar && aviso == ultimoAviso) return;
        if (so == null) ultimoAviso = aviso;
        var js = "(function(){var s=document.getElementById('tela-topo');if(!s){s=document.createElement('style');s.id='tela-topo';(document.head||document.documentElement).appendChild(s);}" +
                 $"s.textContent=':root{{--tela-topo:0px !important;--tela-colunas:{colunas} !important}}';}})()";
        foreach (var v in so != null ? new[] { so } : paginas.Values.ToArray())
            if (v.CoreWebView2 != null) _ = v.ExecuteScriptAsync(js);
    }

    // ---------- avisos da página ----------
    void Recebeu(WebView2 origem, string json)
    {
        JsonElement d;
        try { d = JsonDocument.Parse(json).RootElement; } catch { return; }
        if (d.ValueKind != JsonValueKind.Object || !d.TryGetProperty("acao", out var a)) return;
        string S(string k) => d.TryGetProperty(k, out var x) && x.ValueKind == JsonValueKind.String ? x.GetString() ?? "" : "";
        switch (a.GetString())
        {
            case "sairCinema": if (cinema && origem == web) SairCinema(); break;
            case "telaCheia": if (origem == web) TelaCheia(!telaCheia); break;
            case "fila": Enfileirar(new ItemDaFila { Id = S("id"), Titulo = S("titulo"), Canal = S("canal") }, origem); break;
            case "filaRemover": RemoverDaFila(S("id"), origem); break;
            case "terminou":
                if (origem == web && fila.Count > 0) Tocar(fila[0]);
                else if (tocando?.Id == S("id")) { tocando = null; FilaMudou(); }
                break;
        }
    }

    // ---------- fila ----------
    static bool IdValido(string id) => id.Length == 11 && id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '-' or '_');

    void Enfileirar(ItemDaFila item, WebView2? origem)
    {
        if (!IdValido(item.Id)) return;
        if (fila.Any(f => f.Id == item.Id)) { Aviso(origem, Textos.Tr("Já está na fila")); return; }
        if (string.IsNullOrWhiteSpace(item.Titulo)) item.Titulo = item.Id;
        fila.Add(item);
        Aviso(origem, string.Format(Textos.Tr("Adicionado à fila ({0})"), fila.Count));
    }
    void RemoverDaFila(string id, WebView2? origem)
    {
        var item = fila.FirstOrDefault(f => f.Id == id);
        if (item == null) return;
        fila.Remove(item);
        Aviso(origem, Textos.Tr("Tirado da fila"));
    }
    void Aviso(WebView2? v, string texto)
    {
        if (v?.CoreWebView2 != null) _ = v.ExecuteScriptAsync($"window.telaAviso && window.telaAviso({Js(texto)})");
    }

    // toca um item: sai da fila e vira o "tocando agora". Toca na aba à vista (ou nas Inscrições, se a vista for a Música).
    async void Tocar(ItemDaFila item)
    {
        fila.Remove(item);
        tocando = item;
        FilaMudou();
        if (web == null || abaAtual == ABA_MUSICA) await IrParaAba(ABA_INICIAL);
        var v = web!;
        var host = v.Source?.Host ?? "";
        if (host == "www.youtube.com" || host == "youtube.com")
            await v.ExecuteScriptAsync($"window.telaTocar ? window.telaTocar({Js(item.Id)}) : location.assign('/watch?v={item.Id}')");
        else v.CoreWebView2.Navigate(SITE + "/watch?v=" + item.Id);
    }

    void FilaMudou()
    {
        aj.Fila = fila.ToList();
        aj.Salvar();
        ContadorFila.Visibility = fila.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        ContadorFilaTexto.Text = fila.Count.ToString();
        FilaVazia.Visibility = fila.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        BotaoTocarFila.IsEnabled = BotaoLimpar.IsEnabled = BotaoProximo.IsEnabled = fila.Count > 0;
        CaixaTocando.Visibility = tocando != null ? Visibility.Visible : Visibility.Collapsed;
        TituloTocando.Text = tocando?.Titulo ?? "";
        foreach (var v in paginas.Values) MandarFila(v);
    }
    void MandarFila(WebView2 v)
    {
        if (v.CoreWebView2 != null) _ = v.ExecuteScriptAsync($"window.telaFilaIds && window.telaFilaIds({Js(fila.Select(f => f.Id))})");
    }

    void AlternarFila_Click(object s, RoutedEventArgs e) => AlternarFila();
    void AlternarFila()
    {
        aj.FilaAberta = PainelFila.Visibility != Visibility.Visible;
        PainelFila.Visibility = aj.FilaAberta && !cinema ? Visibility.Visible : Visibility.Collapsed;
        aj.Salvar();
        AvisarColunas(true);
    }
    void Proximo_Click(object s, RoutedEventArgs e) { if (fila.Count > 0) Tocar(fila[0]); }
    void TocarFila_Click(object s, RoutedEventArgs e) { if (fila.Count > 0) Tocar(fila[0]); }
    void Limpar_Click(object s, RoutedEventArgs e) { fila.Clear(); }
    async void AdicionarAtual_Click(object s, RoutedEventArgs e)
    {
        if (web?.CoreWebView2 == null) return;
        var r = await web.ExecuteScriptAsync("window.telaVideoAtual ? window.telaVideoAtual() : null");
        try
        {
            var d = JsonDocument.Parse(r).RootElement;
            if (d.ValueKind != JsonValueKind.Object) return;
            Enfileirar(new ItemDaFila
            {
                Id = d.GetProperty("id").GetString() ?? "",
                Titulo = d.GetProperty("titulo").GetString() ?? "",
                Canal = d.GetProperty("canal").GetString() ?? "",
            }, web);
        }
        catch { }
    }
    static ItemDaFila? ItemDe(object s) => (s as FrameworkElement)?.Tag as ItemDaFila;
    void ItemTocar_Click(object s, RoutedEventArgs e) { if (ItemDe(s) is { } i) Tocar(i); }
    void ItemRemover_Click(object s, RoutedEventArgs e) { if (ItemDe(s) is { } i) fila.Remove(i); }
    void ItemSubir_Click(object s, RoutedEventArgs e) => Mover(ItemDe(s), -1);
    void ItemDescer_Click(object s, RoutedEventArgs e) => Mover(ItemDe(s), +1);
    void Mover(ItemDaFila? i, int passo)
    {
        if (i == null) return;
        var de = fila.IndexOf(i);
        var para = Math.Clamp(de + passo, 0, fila.Count - 1);
        if (de >= 0 && de != para) fila.Move(de, para);
    }
    void ListaFila_DoubleClick(object s, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is DependencyObject o && ItemsControl.ContainerFromElement(ListaFila, o) is ListBoxItem li && li.DataContext is ItemDaFila i) Tocar(i);
    }

    // arrastar pra reordenar
    Point inicioArraste;
    ItemDaFila? arrastado;
    void ListaFila_MouseDown(object s, MouseButtonEventArgs e)
    {
        inicioArraste = e.GetPosition(ListaFila);
        arrastado = e.OriginalSource is DependencyObject o && o is not ButtonBase && ItemsControl.ContainerFromElement(ListaFila, o) is ListBoxItem li
            ? li.DataContext as ItemDaFila : null;
    }
    void ListaFila_MouseMove(object s, MouseEventArgs e)
    {
        if (arrastado == null || e.LeftButton != MouseButtonState.Pressed) return;
        var d = e.GetPosition(ListaFila) - inicioArraste;
        if (Math.Abs(d.Y) < SystemParameters.MinimumVerticalDragDistance) return;
        var item = arrastado; arrastado = null;
        DragDrop.DoDragDrop(ListaFila, item, DragDropEffects.Move);
    }
    void ListaFila_Drop(object s, DragEventArgs e)
    {
        if (e.Data.GetData(typeof(ItemDaFila)) is not ItemDaFila item) return;
        var alvo = e.OriginalSource is DependencyObject o && ItemsControl.ContainerFromElement(ListaFila, o) is ListBoxItem li ? li.DataContext as ItemDaFila : null;
        var de = fila.IndexOf(item);
        var para = alvo != null ? fila.IndexOf(alvo) : fila.Count - 1;
        if (de >= 0 && para >= 0 && de != para) fila.Move(de, para);
    }

    // ---------- modo cinema e tela cheia ----------
    void Cinema_Click(object s, RoutedEventArgs e) => AlternarCinema();
    void AlternarCinema() { if (cinema) SairCinema(); else EntrarCinema(); }
    async void EntrarCinema()
    {
        if (!NaPaginaDeVideo || web == null) return;
        var pagina = web;
        var r = await pagina.ExecuteScriptAsync("window.telaCinema ? window.telaCinema(true) : false");
        if (r != "true") return;
        if (pagina != web) { _ = pagina.ExecuteScriptAsync("window.telaCinema && window.telaCinema(false)"); return; }
        cinema = true;
        Barra.Visibility = Visibility.Collapsed;
        PainelFila.Visibility = Visibility.Collapsed;
        pagina.Focus();
    }
    void SairCinema()
    {
        cinema = false;
        if (!telaCheia) Barra.Visibility = Visibility.Visible;
        PainelFila.Visibility = aj.FilaAberta && !telaCheia ? Visibility.Visible : Visibility.Collapsed;
        if (web?.CoreWebView2 != null) _ = web.ExecuteScriptAsync("window.telaCinema && window.telaCinema(false)");
    }
    void TelaCheia(bool ligar)
    {
        if (ligar == telaCheia) return;
        telaCheia = ligar;
        if (ligar)
        {
            estadoAntes = WindowState;
            WindowState = WindowState.Normal;   // sem isso o maximizado não cobre a barra de tarefas
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            Barra.Visibility = Visibility.Collapsed;
            PainelFila.Visibility = Visibility.Collapsed;
        }
        else
        {
            WindowStyle = WindowStyle.SingleBorderWindow;
            ResizeMode = ResizeMode.CanResize;
            WindowState = estadoAntes;
            if (!cinema) { Barra.Visibility = Visibility.Visible; PainelFila.Visibility = aj.FilaAberta ? Visibility.Visible : Visibility.Collapsed; }
            // saiu pelo F11/Esc do app com o vídeo em tela cheia: avisa a página também
            if (web?.CoreWebView2?.ContainsFullScreenElement == true) _ = web.ExecuteScriptAsync("document.exitFullscreen && document.exitFullscreen()");
        }
    }

    // ---------- barra: navegar, buscar, tema, conta ----------
    void Voltar_Click(object s, RoutedEventArgs e) { if (web?.CoreWebView2?.CanGoBack == true) web.CoreWebView2.GoBack(); }
    void Avancar_Click(object s, RoutedEventArgs e) { if (web?.CoreWebView2?.CanGoForward == true) web.CoreWebView2.GoForward(); }
    void Recarregar_Click(object s, RoutedEventArgs e) => web?.CoreWebView2?.Reload();

    void Busca_TextChanged(object s, TextChangedEventArgs e) => BuscaDica.Visibility = Busca.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
    void Busca_KeyDown(object s, KeyEventArgs e)
    {
        if (e.Key == Key.Escape) { Busca.Clear(); web?.Focus(); return; }
        if (e.Key != Key.Enter) return;
        var t = Busca.Text.Trim();
        if (t.Length == 0 || web?.CoreWebView2 == null) return;
        var q = Uri.EscapeDataString(t);
        web.CoreWebView2.Navigate(abaAtual == ABA_MUSICA ? ABA_MUSICA + "search?q=" + q : SITE + "/results?search_query=" + q);
        web.Focus();
    }

    void Tema_Click(object s, RoutedEventArgs e) => _ = AlternarTema();
    async Task AlternarTema()
    {
        aj.TemaClaro = !aj.TemaClaro; aj.Salvar();
        AplicarTema();
        await RefazerScripts();
        foreach (var v in paginas.Values) { v.DefaultBackgroundColor = CorDeFundo(); _ = v.ExecuteScriptAsync($"window.telaTema && window.telaTema({(aj.TemaClaro ? "true" : "false")})"); }
    }
    System.Drawing.Color CorDeFundo() => aj.TemaClaro ? System.Drawing.Color.FromArgb(245, 245, 247) : System.Drawing.Color.FromArgb(10, 10, 13);

    void AplicarTema()
    {
        var c = aj.TemaClaro;
        void Cor(string k, string hex) => Resources[k] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        Cor("Fundo", c ? "#F5F5F7" : "#0A0A0D");
        Cor("BarraFundo", c ? "#FBFBFD" : "#131318");
        Cor("Texto", c ? "#1D1D1F" : "#F5F5F7");
        Cor("Texto2", c ? "#8A8A8E" : "#9A9AA2");
        Cor("Campo", c ? "#E8E8ED" : "#22222A");
        Cor("AbaMarcada", c ? "#FFFFFF" : "#3A3A44");
        Cor("Hover", c ? "#14000000" : "#1FFFFFFF");
        Cor("Linha", c ? "#14000000" : "#14FFFFFF");
        Cor("Realce", "#0A84FF");
        BotaoTema.Content = c ? "\uE708" : "\uE706";   // lua no claro (vai pro escuro), sol no escuro
        BarraDeTituloEscura();
    }

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    void BarraDeTituloEscura()
    {
        var h = new WindowInteropHelper(this).Handle;
        if (h == IntPtr.Zero) return;
        int escuro = aj.TemaClaro ? 0 : 1;
        DwmSetWindowAttribute(h, 20, ref escuro, sizeof(int));   // DWMWA_USE_IMMERSIVE_DARK_MODE
        int borda = aj.TemaClaro ? 0x00FDFBFB : 0x0018130F;    // COLORREF (BGR) igual ao fundo da barra
        DwmSetWindowAttribute(h, 35, ref borda, sizeof(int));     // DWMWA_CAPTION_COLOR (Windows 11)
    }

    // nunca maior que o monitor onde a janela abriu (com dois monitores ou escala de 125%/150%,
    // 1440x900 passava da borda e os botões de minimizar, maximizar e fechar ficavam fora da tela)
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
    [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    void EncaixarNoMonitor()
    {
        var h = new WindowInteropHelper(this).Handle;
        var src = PresentationSource.FromVisual(this);
        if (h == IntPtr.Zero || src?.CompositionTarget == null) return;
        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfo(MonitorFromWindow(h, 2 /* MONITOR_DEFAULTTONEAREST */), ref mi)) return;
        var m = src.CompositionTarget.TransformFromDevice;
        var a = m.Transform(new Point(mi.rcWork.L, mi.rcWork.T));
        var b = m.Transform(new Point(mi.rcWork.R, mi.rcWork.B));
        var area = new Rect(a, b);
        if (Width <= area.Width && Height <= area.Height && Left >= area.Left && Top >= area.Top && Left + Width <= area.Right && Top + Height <= area.Bottom) return;
        Width = Math.Min(Width, area.Width - 40);
        Height = Math.Min(Height, area.Height - 40);
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }

    void AplicarTextos()
    {
        BotaoVoltar.ToolTip = Textos.Tr("Voltar (Alt+←)");
        BotaoAvancar.ToolTip = Textos.Tr("Avançar (Alt+→)");
        BotaoCinema.ToolTip = Textos.Tr("Modo cinema: só o vídeo na janela (Ctrl+Shift+C)");
        BotaoTema.ToolTip = Textos.Tr("Alternar modo claro e escuro");
        BotaoConta.ToolTip = Textos.Tr("Conta e ajustes");
        BotaoFila.ToolTip = Textos.Tr("Fila (Ctrl+Shift+Q)");
        BotaoProximo.ToolTip = Textos.Tr("Próximo da fila (Ctrl+Shift+N)");
        BuscaDica.Text = Textos.Tr("Buscar no YouTube");
        TituloFila.Text = Textos.Tr("Fila");
        BotaoTocarFila.Content = "\u25B6  " + Textos.Tr("Tocar a fila");
        BotaoLimpar.Content = Textos.Tr("Limpar");
        BotaoLimpar.ToolTip = Textos.Tr("Limpar a fila");
        BotaoAdicionarAtual.Content = "+  " + Textos.Tr("Adicionar o vídeo aberto");
        RotuloTocando.Text = Textos.Tr("Tocando agora").ToUpperInvariant();
        FilaVazia.Text = Textos.Tr("A fila está vazia. Passe o mouse num vídeo e clique em \"+ Fila\".");
    }

    void Conta_Click(object s, RoutedEventArgs e)
    {
        var m = new ContextMenu { PlacementTarget = BotaoConta, Placement = PlacementMode.Bottom };
        MenuItem Item(string t, Action a, bool marcado = false, bool ativo = true)
        {
            var i = new MenuItem { Header = t, IsChecked = marcado, IsEnabled = ativo };
            i.Click += (_, _) => a();
            return i;
        }
        MenuItem Titulo(string t) => new() { Header = t, IsEnabled = false, FontWeight = FontWeights.Bold };

        m.Items.Add(Titulo(Textos.Tr("Conta do YouTube")));
        m.Items.Add(Item(Textos.Tr("Entrar na conta do Google"), () => Abrir("https://accounts.google.com/ServiceLogin?service=youtube&continue=" +
            Uri.EscapeDataString("https://www.youtube.com/signin?action_handle_signin=true&next=%2Ffeed%2Fsubscriptions"))));
        m.Items.Add(Item(Textos.Tr("Trocar de conta"), () => Abrir(SITE + "/channel_switcher")));
        m.Items.Add(Item(Textos.Tr("Notificações"), () => _ = web?.ExecuteScriptAsync("document.querySelector('ytd-notification-topbar-button-renderer button, #notification-button button')?.click()")));
        m.Items.Add(Item(Textos.Tr("Configurações do YouTube"), () => Abrir(SITE + "/account")));
        m.Items.Add(Item(Textos.Tr("Sair da conta"), () => Abrir(SITE + "/logout")));
        m.Items.Add(new Separator());
        m.Items.Add(Titulo(Textos.Tr("Ajustes do app")));

        var abas = new MenuItem { Header = Textos.Tr("Abas na barra") };
        foreach (var sec in SECOES)
        {
            var fixa = sec.Caminho == ABA_INICIAL;
            var i = Item(Textos.Tr(sec.Nome), () => AlternarAba(sec.Caminho), fixa || !aj.AbasOcultas.Contains(sec.Caminho), !fixa);
            if (fixa) i.ToolTip = Textos.Tr("Inscrições fica sempre na barra");
            abas.Items.Add(i);
        }
        m.Items.Add(abas);

        var tema = new MenuItem { Header = Textos.Tr("Tema") };
        tema.Items.Add(Item(Textos.Tr("Escuro"), () => { if (aj.TemaClaro) _ = AlternarTema(); }, !aj.TemaClaro));
        tema.Items.Add(Item(Textos.Tr("Claro"), () => { if (!aj.TemaClaro) _ = AlternarTema(); }, aj.TemaClaro));
        m.Items.Add(tema);

        var idioma = new MenuItem { Header = Textos.Tr("Idioma") };
        idioma.Items.Add(Item(Textos.Tr("Automático (do Windows)"), () => _ = EscolherIdioma("auto"), aj.Idioma == "auto"));
        idioma.Items.Add(new Separator());
        foreach (var (cod, nome) in new[] { ("pt", "Português"), ("en", "English"), ("es", "Español") })
            idioma.Items.Add(Item(nome, () => _ = EscolherIdioma(cod), aj.Idioma == cod));
        m.Items.Add(idioma);

        m.Items.Add(Item(Textos.Tr("Recomendações ao lado dos comentários"), () => _ = AlternarRecomendacoes(), !aj.SemRecomendacoes));

        var zoom = new MenuItem { Header = $"{Textos.Tr("Tamanho da interface")} ({Math.Round(aj.Zoom * 100)}%)" };
        zoom.Items.Add(Item(Textos.Tr("Aumentar (Ctrl+=)"), () => MudarZoom(aj.Zoom + 0.1)));
        zoom.Items.Add(Item(Textos.Tr("Diminuir (Ctrl+-)"), () => MudarZoom(aj.Zoom - 0.1)));
        zoom.Items.Add(Item(Textos.Tr("Tamanho normal (Ctrl+0)"), () => MudarZoom(1)));
        m.Items.Add(zoom);

        m.IsOpen = true;
    }
    void Abrir(string endereco) => web?.CoreWebView2?.Navigate(endereco);

    void AlternarAba(string caminho)
    {
        if (!aj.AbasOcultas.Remove(caminho)) aj.AbasOcultas.Add(caminho);
        aj.Salvar();
        if (aj.AbasOcultas.Contains(abaAtual)) _ = IrParaAba(ABA_INICIAL);
        MontarAbas();
    }

    async Task AlternarRecomendacoes()
    {
        aj.SemRecomendacoes = !aj.SemRecomendacoes; aj.Salvar();
        await RefazerScripts();
        foreach (var v in paginas.Values) _ = v.ExecuteScriptAsync($"window.telaRecomendacoes && window.telaRecomendacoes({(aj.SemRecomendacoes ? "false" : "true")})");
    }

    void MudarZoom(double z)
    {
        aj.Zoom = Math.Round(Math.Clamp(z, 0.5, 2.0), 1); aj.Salvar();
        foreach (var v in paginas.Values) v.ZoomFactor = aj.Zoom;
        AvisarColunas(true);
    }

    // ---------- idioma ----------
    async Task EscolherIdioma(string escolha)
    {
        if (escolha == aj.Idioma) return;
        aj.Idioma = escolha; aj.Salvar();
        AplicarTextos();
        MontarAbas();
        await RefazerScripts();
        await AvisarIdiomaAoYouTube();
        // a aba Música só recarrega se estiver à vista, pra não cortar a música tocando por trás
        foreach (var (c, v) in paginas) if (c != ABA_MUSICA || v == web) v.CoreWebView2.Reload();
    }
    // o YouTube guarda o idioma no cookie PREF (hl=...): com idioma escolhido, o app grava o mesmo ali
    async Task AvisarIdiomaAoYouTube()
    {
        if (ambiente == null) return;
        // o gerenciador de cookies vem de uma página; usa a primeira que existir ou uma temporária
        var v = paginas.Values.FirstOrDefault();
        WebView2? temp = null;
        if (v == null) { temp = new WebView2 { Visibility = Visibility.Collapsed }; Paginas.Children.Add(temp); await temp.EnsureCoreWebView2Async(ambiente); v = temp; }
        try
        {
            var loja = v.CoreWebView2.CookieManager;
            var cookies = await loja.GetCookiesAsync(SITE);
            var atual = cookies.FirstOrDefault(c => c.Name == "PREF");
            var partes = (atual?.Value ?? "").Split('&').Where(p => p.Length > 0 && !p.StartsWith("hl=")).ToList();
            string? hl = aj.Idioma switch { "pt" => "pt", "en" => "en", "es" => "es-419", _ => null };
            if (hl != null) partes.Add("hl=" + hl);
            var valor = string.Join("&", partes);
            if ((atual?.Value ?? "") != valor)
            {
                var novo = loja.CreateCookie("PREF", valor, ".youtube.com", "/");
                novo.IsSecure = true;
                novo.Expires = DateTime.Now.AddYears(2);
                loja.AddOrUpdateCookie(novo);
            }
        }
        catch { }
        finally { if (temp != null) { Paginas.Children.Remove(temp); temp.Dispose(); } }
    }

    // ---------- atalhos ----------
    void Teclas(object s, KeyEventArgs e)
    {
        var k = e.Key == Key.System ? e.SystemKey : e.Key;
        var ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        var shift = Keyboard.Modifiers.HasFlag(ModifierKeys.Shift);
        var alt = Keyboard.Modifiers.HasFlag(ModifierKeys.Alt);
        var feito = true;
        if (ctrl && !shift && k >= Key.D1 && k <= Key.D7) { var i = k - Key.D1; _ = IrParaAba(SECOES[i].Caminho); }
        else if (ctrl && !shift && (k == Key.F || k == Key.L)) { Busca.Focus(); Busca.SelectAll(); }
        else if (alt && k == Key.Left) Voltar_Click(s, e);
        else if (alt && k == Key.Right) Avancar_Click(s, e);
        else if (k == Key.F5 || (ctrl && !shift && k == Key.R)) Recarregar_Click(s, e);
        else if (ctrl && shift && k == Key.C) AlternarCinema();
        else if (ctrl && shift && k == Key.Q) AlternarFila();
        else if (ctrl && shift && k == Key.N) Proximo_Click(s, e);
        else if (ctrl && (k == Key.OemPlus || k == Key.Add)) MudarZoom(aj.Zoom + 0.1);
        else if (ctrl && (k == Key.OemMinus || k == Key.Subtract)) MudarZoom(aj.Zoom - 0.1);
        else if (ctrl && (k == Key.D0 || k == Key.NumPad0)) MudarZoom(1);
        else if (k == Key.F11) TelaCheia(!telaCheia);
        else if (k == Key.Escape && telaCheia && web?.CoreWebView2?.ContainsFullScreenElement != true) TelaCheia(false);
        else feito = false;
        if (feito) e.Handled = true;
    }

    // ---------- modo de teste: só liga com BRISA_DEPURAR=<pasta> no ambiente (como o YT_DEPURAR do Mac) ----------
    // comando.js roda na página e a resposta vai pra resultado.txt; foto (arquivo vazio) vira foto.png;
    // ir.txt abre o endereço; aba.txt troca de aba; tocar.txt toca o próximo da fila.
    System.Windows.Threading.DispatcherTimer? relogioDepurar;
    void LigarDepuracao()
    {
        var p = Environment.GetEnvironmentVariable("BRISA_DEPURAR");
        if (string.IsNullOrEmpty(p) || !Directory.Exists(p)) return;
        string Pegar(string n) { var f = Path.Combine(p, n); if (!File.Exists(f)) return ""; var t = File.ReadAllText(f).Trim(); File.Delete(f); return t.Length == 0 ? " " : t; }
        relogioDepurar = new() { Interval = TimeSpan.FromSeconds(1) };
        relogioDepurar.Tick += async (_, _) =>
        {
            if (web?.CoreWebView2 == null) return;
            if (Pegar("ir.txt") is { Length: > 1 } ir) web.CoreWebView2.Navigate(ir);
            if (Pegar("aba.txt") is { Length: > 1 } aba) await IrParaAba(aba);
            if (Pegar("tocar.txt").Length > 0) Proximo_Click(this, new RoutedEventArgs());
            if (Pegar("comando.js") is { Length: > 1 } js)
            {
                string r;
                try { r = await web.ExecuteScriptAsync(js); } catch (Exception ex) { r = "ERRO: " + ex.Message; }
                File.WriteAllText(Path.Combine(p, "resultado.txt"), r);
            }
            if (Pegar("foto").Length > 0)
            {
                using var f = File.Create(Path.Combine(p, "foto.png"));
                await web.CoreWebView2.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f);
            }
        };
        relogioDepurar.Start();
    }

    void GuardarJanela()
    {
        aj.Maximizada = WindowState == WindowState.Maximized && !telaCheia;
        var r = WindowState == WindowState.Normal ? new Rect(Left, Top, Width, Height) : RestoreBounds;
        if (!telaCheia) aj.Janela = new[] { r.Left, r.Top, r.Width, r.Height };
        aj.Fila = fila.ToList();
        aj.Salvar();
    }
}
