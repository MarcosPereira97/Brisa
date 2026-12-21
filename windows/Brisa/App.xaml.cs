using System.Threading.Tasks;
using System.Windows;

namespace Brisa;

public partial class App : Application
{
    // Qualquer erro não tratado vai pro erros.log. Os da interface não fecham o app: um clique que falhou
    // (por exemplo, o modo cinema numa página que acabou de trocar) não deve derrubar o vídeo que está tocando.
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += (_, a) => { Registro.Erro("interface", a.Exception); a.Handled = true; };
        TaskScheduler.UnobservedTaskException += (_, a) => { Registro.Erro("tarefa", a.Exception); a.SetObserved(); };
        AppDomain.CurrentDomain.UnhandledException += (_, a) => { if (a.ExceptionObject is Exception ex) Registro.Erro("fatal", ex); };
        base.OnStartup(e);
    }
}
