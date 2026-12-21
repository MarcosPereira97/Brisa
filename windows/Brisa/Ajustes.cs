// Ajustes do app, salvos em %LOCALAPPDATA%\Brisa\ajustes.json.
using System.IO;
using System.Text.Json;

namespace Brisa;

public sealed class Ajustes
{
    public bool TemaClaro { get; set; }
    public bool SemRecomendacoes { get; set; }
    public List<string> AbasOcultas { get; set; } = new();
    public double Zoom { get; set; } = 1;
    public string Idioma { get; set; } = "auto";
    public double[]? Janela { get; set; }
    public bool Maximizada { get; set; }

    // Onde ficam ajustes, login e log. Na montagem Debug, BRISA_PASTA troca a pasta (o teste usa uma vazia,
    // sem tocar na sua conta).
    public static readonly string Pasta =
#if DEBUG
        Environment.GetEnvironmentVariable("BRISA_PASTA") is { Length: > 0 } outra ? outra :
#endif
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brisa");
    static readonly string Arquivo = Path.Combine(Pasta, "ajustes.json");
    static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true };

    public static Ajustes Atual { get; } = Carregar();

    static Ajustes Carregar()
    {
        // arquivo ausente ou corrompido: volta aos ajustes padrão (o corrompido fica registrado no log)
        Ajustes a = new();
        try { if (File.Exists(Arquivo)) a = JsonSerializer.Deserialize<Ajustes>(File.ReadAllText(Arquivo)) ?? new(); }
        catch (Exception ex) { Registro.Erro("ler ajustes", ex); }
        // o arquivo é editável à mão: valores fora da faixa não podem impedir o app de abrir
        a.Zoom = double.IsFinite(a.Zoom) ? Math.Round(Math.Clamp(a.Zoom, 0.5, 2.0), 1) : 1;
        if (a.Idioma is not ("auto" or "pt" or "en" or "es")) a.Idioma = "auto";
        a.AbasOcultas ??= new();
        if (a.Janela is { } j && (j.Length != 4 || j.Any(x => !double.IsFinite(x)))) a.Janela = null;
        return a;
    }

    public void Salvar()
    {
        try
        {
            Directory.CreateDirectory(Pasta);
            var tmp = Arquivo + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(this, Opcoes));
            File.Move(tmp, Arquivo, true);
        }
        catch (Exception ex) { Registro.Erro("salvar ajustes", ex); }
    }
}
