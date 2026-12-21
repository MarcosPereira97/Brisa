// Textos do app em cada idioma (a mesma tabela do fonte/Textos.swift, com os textos do Windows).
// A chave é o texto em português; sem tradução, volta o próprio português.
using System.Globalization;

namespace Brisa;

public enum Idioma { pt, en, es }

public static class Textos
{
    public static Idioma Atual
    {
        get
        {
            var escolha = Ajustes.Atual.Idioma;
            if (Enum.TryParse<Idioma>(escolha, out var i)) return i;
            var doWindows = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return doWindows switch { "pt" => Idioma.pt, "es" => Idioma.es, _ => Idioma.en };
        }
    }

    public static string Tr(string pt)
    {
        if (Atual == Idioma.pt || !Traducoes.TryGetValue(pt, out var t)) return pt;
        return Atual == Idioma.en ? t.en : t.es;
    }

    static readonly Dictionary<string, (string en, string es)> Traducoes = new()
    {
        ["Inscrições"] = ("Subscriptions", "Suscripciones"),
        ["Assistir mais tarde"] = ("Watch later", "Ver más tarde"),
        ["Indicações"] = ("Recommended", "Recomendados"),
        ["Histórico"] = ("History", "Historial"),
        ["Playlists"] = ("Playlists", "Listas"),
        ["Canais"] = ("Channels", "Canales"),
        ["Música"] = ("Music", "Música"),
        ["Carregando…"] = ("Loading…", "Cargando…"),
        ["Inscrições fica sempre na barra"] = ("Subscriptions always stays in the bar", "Suscripciones siempre queda en la barra"),
        ["Voltar (Alt+←)"] = ("Back (Alt+←)", "Atrás (Alt+←)"),
        ["Avançar (Alt+→)"] = ("Forward (Alt+→)", "Adelante (Alt+→)"),
        ["Buscar no YouTube"] = ("Search YouTube", "Buscar en YouTube"),
        ["Modo cinema: só o vídeo na janela (Ctrl+Shift+C)"] = ("Cinema mode: just the video in the window (Ctrl+Shift+C)", "Modo cine: solo el video en la ventana (Ctrl+Shift+C)"),
        ["Alternar modo claro e escuro"] = ("Switch between light and dark mode", "Cambiar entre modo claro y oscuro"),
        ["Conta e ajustes"] = ("Account and settings", "Cuenta y ajustes"),
        ["Conta do YouTube"] = ("YouTube account", "Cuenta de YouTube"),
        ["Entrar na conta do Google"] = ("Sign in with Google", "Iniciar sesión con Google"),
        ["Trocar de conta"] = ("Switch account", "Cambiar de cuenta"),
        ["Notificações"] = ("Notifications", "Notificaciones"),
        ["Configurações do YouTube"] = ("YouTube settings", "Configuración de YouTube"),
        ["Sair da conta"] = ("Sign out", "Cerrar sesión"),
        ["Ajustes do app"] = ("App settings", "Ajustes de la app"),
        ["Abas na barra"] = ("Tabs in the bar", "Pestañas en la barra"),
        ["Tema"] = ("Theme", "Tema"),
        ["Escuro"] = ("Dark", "Oscuro"),
        ["Claro"] = ("Light", "Claro"),
        ["Recomendações ao lado dos comentários"] = ("Recommendations next to comments", "Recomendaciones junto a los comentarios"),
        ["Tamanho da interface"] = ("Interface size", "Tamaño de la interfaz"),
        ["Aumentar (Ctrl+=)"] = ("Zoom In (Ctrl+=)", "Ampliar (Ctrl+=)"),
        ["Diminuir (Ctrl+-)"] = ("Zoom Out (Ctrl+-)", "Reducir (Ctrl+-)"),
        ["Tamanho normal (Ctrl+0)"] = ("Actual Size (Ctrl+0)", "Tamaño real (Ctrl+0)"),
        ["Idioma"] = ("Language", "Idioma"),
        ["Automático (do Windows)"] = ("Automatic (Windows language)", "Automático (idioma de Windows)"),
    };

    // textos que aparecem dentro da página (modo cinema e "A seguir")
    public static Dictionary<string, string> DaPagina() => Atual switch
    {
        Idioma.en => new()
        {
            ["aSeguir"] = "Up next", ["sair"] = "Exit cinema mode (Esc)", ["voltar"] = "Back 10 seconds (←)",
            ["tocar"] = "Play or pause (space)", ["avancar"] = "Forward 10 seconds (→)",
        },
        Idioma.es => new()
        {
            ["aSeguir"] = "A continuación", ["sair"] = "Salir del modo cine (Esc)", ["voltar"] = "Atrás 10 segundos (←)",
            ["tocar"] = "Reproducir o pausar (espacio)", ["avancar"] = "Adelante 10 segundos (→)",
        },
        _ => new()
        {
            ["aSeguir"] = "A seguir", ["sair"] = "Sair do modo cinema (Esc)", ["voltar"] = "Voltar 10 segundos (←)",
            ["tocar"] = "Tocar ou pausar (espaço)", ["avancar"] = "Avançar 10 segundos (→)",
        },
    };
}
