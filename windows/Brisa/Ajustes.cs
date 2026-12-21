// Ajustes do app e a fila, salvos em %LOCALAPPDATA%\Brisa\ajustes.json.
using System.IO;
using System.Text.Json;

namespace Brisa;

public sealed class ItemDaFila
{
    public string Id { get; set; } = "";
    public string Titulo { get; set; } = "";
    public string Canal { get; set; } = "";
    public string Capa => $"https://i.ytimg.com/vi/{Id}/mqdefault.jpg";
}

public sealed class Ajustes
{
    public bool TemaClaro { get; set; }
    public bool SemRecomendacoes { get; set; }
    public List<string> AbasOcultas { get; set; } = new();
    public double Zoom { get; set; } = 1;
    public string Idioma { get; set; } = "auto";
    public bool FilaAberta { get; set; } = true;
    public List<ItemDaFila> Fila { get; set; } = new();
    public double[]? Janela { get; set; }
    public bool Maximizada { get; set; }

    public static readonly string Pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Brisa");
    static readonly string Arquivo = Path.Combine(Pasta, "ajustes.json");
    static readonly JsonSerializerOptions Opcoes = new() { WriteIndented = true };

    public static Ajustes Atual { get; } = Carregar();

    static Ajustes Carregar()
    {
        try { if (File.Exists(Arquivo)) return JsonSerializer.Deserialize<Ajustes>(File.ReadAllText(Arquivo)) ?? new(); }
        catch { }
        return new();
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
        catch { }
    }
}
