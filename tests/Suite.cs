using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace NexusDesk {
 internal static class Suite {
    static int count;
    static string bin=AppDomain.CurrentDomain.BaseDirectory;
    static void Check(bool ok,string name){
        if(!ok)throw new Exception(name);count++;Console.WriteLine("OK {0:00}  {1}",count,name);
    }
    static void Reject(Action a,string name){
        try{a();}catch(Exception){Check(true,name);return;}throw new Exception("Accepted: "+name);
    }
    static void Pump(Window w){
        w.UpdateLayout();
        w.Dispatcher.Invoke(new Action(delegate{}),DispatcherPriority.ApplicationIdle);
    }
    static void Capture(Window w,string name){
        Pump(w);
        var root=(FrameworkElement)w.Content;
        int width=(int)root.ActualWidth,height=(int)root.ActualHeight;
        if(width<320 || height<300)throw new Exception("Invalid layout "+width+" x "+height);
        var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);image.Render(root);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
        using(var file=File.Create(Path.Combine(bin,name+".png")))encoder.Save(file);
    }
    static string Zip(string root,string name,bool extra){
        string path=Path.Combine(root,name);
        using(var z=ZipFile.Open(path,ZipArchiveMode.Create)){
            foreach(string file in Upgrade.Allowed)z.CreateEntryFromFile(Path.Combine(bin,file),file);
            if(extra)z.CreateEntry("../test.txt");
        }
        return path;
    }
    static string Hash(string file){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(file))).Replace("-","");}
    static void DesktopCases(string root) {
        var store=new Store(Path.Combine(root,"Escritorio aislado"));
        store.Load();Log.Initialize(store.Root);
        var shell=new Shell(store);var win=shell.Win;
        shell.StartDesktop(false);
        win.ShowActivated=false;win.ShowInTaskbar=false;win.WindowStartupLocation=WindowStartupLocation.Manual;
        win.Left=-3500;win.Top=0;win.Show();Pump(win);
        Check(win.Content==shell.surface && shell.frames.Count==0,"Inicio directo en el escritorio");
        Capture(win,"desktop");
        shell.StartMenu();Pump(win);
        Check(shell.menuResults.Children.Count>=6,"Menu Inicio");
        shell.menuQuery.Text="Notas rápidas";
        Check(shell.menuResults.Children.Count==1,"Busqueda en Inicio");
        Capture(win,"start");
        ((Button)shell.menuResults.Children[0]).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump(win);Check(shell.frames.ContainsKey("notes") && shell.notesEditor!=null,"Abrir notas desde Inicio");
        var notes=shell.frames["notes"];
        shell.notesEditor.Text="Nota de prueba";
        var content=(DockPanel)((Grid)notes.View.Child).Children[1];
        var save=((DockPanel)content.Children[0]).Children.OfType<Button>().Single();
        save.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(File.ReadAllText(Path.Combine(store.Root,"Notas.txt"))=="Nota de prueba","Guardar nota");
        shell.Minimize(notes);Check(!notes.Visible,"Minimizar ventana");
        shell.OpenNotes();Check(notes.Visible && shell.frames.Count==1,"Reactivar sin duplicar");
        shell.Maximize(notes);Pump(win);Check(notes.Full && notes.View.ActualWidth>500,"Maximizar ventana");
        shell.Maximize(notes);Check(!notes.Full,"Restaurar ventana");
        shell.OpenFiles(store.Root);Pump(win);
        var folder=Shell.FileDesk.MakeFolder(store.Root,"Carpeta de prueba");
        Check(Directory.Exists(folder),"Crear carpeta");
        Reject(()=>Shell.FileDesk.MakeFolder(store.Root,".."),"Rechazar directorio superior como nombre");
        Reject(()=>Shell.FileDesk.MakeFolder(store.Root,@"salida\otra"),"Rechazar nombre compuesto");
        shell.explorer.Navigate(folder,true);shell.explorer.Back();
        Check(Store.Same(shell.explorer.Current,store.Root),"Volver a la carpeta previa");
        shell.ShowDesktop();Check(shell.frames.Values.All(f=>!f.Visible),"Mostrar escritorio");
        shell.ShowDesktop();Check(shell.frames.Values.All(f=>f.Visible),"Recuperar las ventanas");
        shell.Go(1);Pump(win);Check(shell.frames.ContainsKey("panel"),"Abrir panel desde el escritorio");
        shell.CloseFrame(shell.frames["panel"]);shell.Go(5);Pump(win);
        Check(shell.frames["panel"].Visible,"Cerrar y reabrir el panel");
        shell.Customize();Pump(win);Capture(win,"windows");
        Check(shell.frames.Count==4,"Cuatro ventanas internas");
        store.Change(()=>{store.Data.Current.Scene=2;store.Data.Current.HideClock=true;
            store.Data.Current.Positions=new System.Collections.Generic.List<string>{"notes","files"};});
        shell.Refresh();var read=Store.Read(store.Config);
        Check(read.Current.Scene==2 && read.Current.HideClock && read.Current.Positions[0]=="notes","Persistencia de personalizacion");
        foreach(var f in shell.frames.Values.ToArray())shell.CloseFrame(f);
        Check(shell.frames.Count==0,"Cerrar todas las ventanas");
        win.Close();
    }
    [STAThread] static int Main(){
        string root=Path.Combine(bin,"Pruebas "+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try{
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Check(Environment.Is64BitProcess && Health.FrameworkOk(),"Windows x64 y .NET Framework");
            Check(Health.SelfCheck(bin)==0,"Recursos y escritura");
            var store=new Store(Path.Combine(root,"Prueba de datos"));Log.Initialize(store.Root);store.Load();
            Check(store.Data.Current.Name=="Principal" && File.Exists(store.Config),"Primer inicio");
            var shell=new Shell(store);var win=shell.Win;
            win.ShowActivated=false;win.ShowInTaskbar=false;win.Left=-3500;win.Top=0;win.WindowStartupLocation=WindowStartupLocation.Manual;
            win.Show();Pump(win);Capture(win,"home");
            Check(win.IsLoaded && ((StackPanel)win.FindName("Body")).Children.Count>=4,"Ventana principal y favoritos");
            var nav=(StackPanel)win.FindName("Nav");
            for(int i=0;i<6;i++){
                var b=nav.Children.OfType<Button>().ElementAt(i);
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Pump(win);
                Check(((TextBlock)win.FindName("TitleText")).Text==new[]{"Inicio","Aplicaciones","Perfiles","Copias","Diagnóstico","Ajustes"}[i],"Navegacion "+i);
            }
            var sample=Path.Combine(bin,"Example.exe");
            var marker=Path.Combine(root,"started.txt");Environment.SetEnvironmentVariable("NEXUSDESK_TEST_MARKER",marker);
            var item=store.Data.Current.Add("Prueba local",sample,false);
            store.Save();shell.Go(1);
            var content=(StackPanel)win.FindName("Body");
            var filter=((DockPanel)content.Children[1]).Children.OfType<TextBox>().Single();
            filter.Text="Prueba local";var listing=(StackPanel)content.Children[2];
            Check(listing.Children.Count==1,"Filtro por nombre");
            var row=(DockPanel)((Border)listing.Children[0]).Child;
            var open=row.Children.OfType<Button>().Single(b=>b.Content as string=="Abrir");
            open.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(win);
            for(int i=0;i<80 && !File.Exists(marker);i++)Thread.Sleep(50);
            Thread.Sleep(80);
            Check(File.Exists(marker) && Store.Same(File.ReadAllText(marker).TrimEnd('\\'),bin.TrimEnd('\\')),"Boton Abrir y directorio de trabajo real");
            Check(Store.Read(store.Config).Current.Items.Any(x=>x.Runs==1 && x.Last>0),"Historial persistente");
            Reject(()=>store.Data.Current.Add("Repetido",sample,false),"Rechaza duplicado");
            Reject(()=>JumpIntoAction.Resolve(new Entry{Target=Path.Combine(root,"ejemplo.bat")}),"Rechaza extension no admitida");
            Reject(()=>JumpIntoAction.Resolve(new Entry{Target=@"\\servidor\prueba.exe"}),"Rechaza ruta UNC");
            Check(!JumpIntoAction.Available(new Entry{Target=Path.Combine(root,"noexiste.exe")}),"Detecta archivo ausente");
            store.Change(()=>store.Data.NewProfile("Trabajo",true));
            Check(store.Data.Current.Items.Count>0 && store.Data.Current.Items.All(e=>e.Runs==0),"Perfil duplicado sin historial");
            var tmp=store.Data.Current.Items.First();
            store.Change(()=>store.Data.Current.Remove(tmp));
            Check(store.Data.Profiles[0].Items.Count==store.Data.Current.Items.Count+1 && File.Exists(sample),"Quitar acceso respeta original y otros perfiles");
            var manual=store.Snapshot();
            store.Change(()=>store.Data.DeleteCurrent());
            Check(store.Data.Profiles.Count==1,"Eliminar perfil");
            Reject(()=>store.Change(()=>store.Data.DeleteCurrent()),"Mantiene un perfil");
            store.Restore(manual,false);Check(store.Data.Profiles.Count==2 && store.Data.Active==1,"Restaurar copia manual");
            store.Restore(manual,true);Check(store.Data.Ask && store.Data.Profiles.All(p=>p.First==null),"Importacion con confirmacion y sin inicio");
            var bad=Path.Combine(root,"bad.json");File.WriteAllText(bad,"{\"Schema\":33}");
            string before=Hash(store.Config);
            Reject(()=>store.Restore(bad,true),"Rechaza JSON incompatible");
            Check(Hash(store.Config)==before,"Archivo anterior intacto");
            for(int i=0;i<13;i++)store.Change(()=>store.Data.Purple=!store.Data.Purple);
            Check(store.ListBackups().Count()==11 && File.Exists(manual),"Diez copias automaticas y una manual");
            shell.Go(2);Capture(win,"profiles");
            win.Width=805;win.Height=550;Pump(win);
            for(int i=0;i<6;i++){shell.Go(i);Pump(win);}
            shell.Go(0);Capture(win,"small");
            Check(win.IsLoaded,"Navegacion en ventana compacta");
            Check(nav.ActualHeight<=((FrameworkElement)nav.Parent).ActualHeight+1,"Todas las secciones visibles a 805 x 550");
            shell.Go(2);
            var create=((StackPanel)win.FindName("Actions")).Children.OfType<Button>().Single();
            win.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
                var dialog=app.Windows.OfType<Window>().Single(w=>w!=win);
                var prompt=(StackPanel)dialog.Content;
                prompt.Children.OfType<TextBox>().Single().Text="Perfil de prueba";
                dialog.DialogResult=true;
            }));
            create.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(store.Data.Current.Name=="Perfil de prueba","Crear perfil desde el dialogo");
            store.Change(()=>store.Data.DeleteCurrent());
            store.Change(()=>store.Data.Active=1);
            shell.Go(4);Capture(win,"diagnostics");win.Close();
            File.WriteAllText(store.Config,"{malformado");
            var recovered=new Store(store.Root);recovered.Load();
            Check(recovered.Notice!="" && recovered.Data.Profiles.Count==2 && Directory.GetFiles(store.Root,"perfil-danado*").Length==1,"Recuperacion de perfil danado");
            string zip=Zip(root,"ok.zip",false),hash=Hash(zip),evil=Zip(root,"invalido.zip",true);
            var old=new Version("0.1.0");
            Reject(()=>Upgrade.Stage(zip,new string('1',64),root,store,old),"Descarta SHA-256 incorrecto");
            Reject(()=>Upgrade.Stage(evil,Hash(evil),root,store,old),"Rechaza rutas adicionales del ZIP");
            Reject(()=>Upgrade.Stage(zip,hash,root,store,new Version(Program.Version)),"Rechaza version igual o anterior");
            var dir=Upgrade.Stage(zip,hash,root,store,old);
            Check(File.Exists(Path.Combine(dir,"NexusDesk.exe")) && Store.Read(Path.Combine(dir,@"Datos\perfiles.json")).Profiles.Count==2,"Actualizacion paralela con perfiles");
            Check(Health.Report(recovered).Contains("Prueba local") && File.Exists(Log.FilePath),"Informe y registro");
            DesktopCases(root);
            Console.WriteLine("PASS: "+count);app.Shutdown();return 0;
        }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{
            if(Path.GetDirectoryName(root).TrimEnd('\\')==bin.TrimEnd('\\') && Path.GetFileName(root).StartsWith("Pruebas "))
                Directory.Delete(root,true);
        }
    }
 }
}
