// Registro de erros em %LOCALAPPDATA%\Brisa\erros.log, pra dar pra entender o que aconteceu quando algo falha.
// Só o tipo e a mensagem do erro, com data: nada da conta, de cookies ou do que você assiste.
using System.IO;

namespace Brisa;

public static class Registro
{
    static readonly object trava = new();
    const long LIMITE = 512 * 1024;   // passou de 512 KB, recomeça (guarda o anterior em erros.old.log)

    public static void Erro(string onde, Exception ex)
    {
        try
        {
            lock (trava)
            {
                var pasta = Ajustes.Pasta;
                Directory.CreateDirectory(pasta);
                var arq = Path.Combine(pasta, "erros.log");
                if (File.Exists(arq) && new FileInfo(arq).Length > LIMITE) File.Move(arq, Path.Combine(pasta, "erros.old.log"), true);
                File.AppendAllText(arq, $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{onde}] {ex.GetType().Name}: {ex.Message}{Environment.NewLine}{ex.StackTrace}{Environment.NewLine}{Environment.NewLine}");
            }
        }
        catch { /* sem disco ou sem permissão: o registro não pode derrubar o app */ }
    }
}
