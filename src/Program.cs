// NexusDesk. Portions adapted from SalsaNOW/Program.cs and Core/SalsaLogger.cs.
// See LICENSE and CREDITOS.md for provenance.
using System;
using System.Reflection;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
[assembly:AssemblyTitle("NexusDesk")]
[assembly:AssemblyProduct("NexusDesk")]
[assembly:AssemblyDescription("Escritorio portátil de Windows con ventanas y explorador")]
[assembly:AssemblyVersion("0.3.0.0")]
[assembly:AssemblyFileVersion("0.3.0.0")]
[assembly:AssemblyInformationalVersion("0.3.0-beta")]
namespace NexusDesk {
 internal static class Program {
    public const string Version = "0.3.0";
    private const string InstanceMutexName = @"Local\NexusDesk.SingleInstance";
    private static Mutex instanceMutex;
    static bool TryAcquireSingleInstance() {
        try {
            instanceMutex = new Mutex(false, InstanceMutexName);
            return instanceMutex.WaitOne(0);
        } catch (AbandonedMutexException) { return true; }
    }
    [STAThread] public static int Main(string[] args) {
        try {
            var root=AppDomain.CurrentDomain.BaseDirectory;
            if(args.Length==1 && args[0]=="--comprobar") return Health.SelfCheck(root);
            if(!TryAcquireSingleInstance()) {
                MessageBox.Show("NexusDesk ya tiene una ventana abierta.","NexusDesk"); return 0;
            }
            var app=new Application();
            app.DispatcherUnhandledException+=delegate(object sender,DispatcherUnhandledExceptionEventArgs e) {
                Log.Error(e.Exception);
                MessageBox.Show("No se pudo completar la operación.\n"+e.Exception.Message,"NexusDesk",MessageBoxButton.OK,MessageBoxImage.Warning);
                e.Handled=true;
            };
            var store=new Store(Path.Combine(root,"Datos"));
            Log.Initialize(store.Root);
            store.Load();
            var ui=new Shell(store);
            ui.StartDesktop(true);
            return app.Run(ui.Win);
        } catch(Exception ex) {
            Log.Error(ex);
            if(args.Length==1 && args[0]=="--comprobar") return 2;
            MessageBox.Show("No se pudo abrir NexusDesk.\n"+ex.Message+
              "\n\nGuarda el ejecutable en una carpeta donde tengas permiso de escritura.","NexusDesk",MessageBoxButton.OK,MessageBoxImage.Error);
            return 1;
        } finally {if(instanceMutex!=null) instanceMutex.Dispose();}
    }
 }
 internal static class Log {
    static string logFile;
    public static string FilePath {get {return logFile;}}
    public static void Initialize(string globalDirectory) {
        logFile = Path.Combine(globalDirectory,"NexusDesk.log");
        if(File.Exists(logFile) && new FileInfo(logFile).Length>512*1024) {
            File.Copy(logFile,logFile+".1",true);
            File.WriteAllText(logFile,"");
        }
        Info("Inicio de NexusDesk "+Program.Version);
    }
    public static void Info(string message){Write("INFO",message);}
    public static void Error(Exception error){Write("ERROR",error.GetType().Name+" · "+error.Message);}
    static void Write(string prefix,string message) {
        if(string.IsNullOrEmpty(logFile)) return;
        try {File.AppendAllText(logFile,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"  "+prefix+"  "+message.Replace("\r"," ").Replace("\n"," ")+Environment.NewLine);}
        catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
 }
}
