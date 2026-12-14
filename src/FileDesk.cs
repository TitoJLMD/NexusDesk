using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace NexusDesk {
 internal sealed partial class Shell {
    internal FileDesk explorer;
    internal void OpenFiles(string folder){
        if(explorer==null){
            explorer=new FileDesk(this);
            OpenFrame("files","Explorador de archivos","\uE8B7",explorer.Root,914,560,682,367);
        }else FocusFrame(frames["files"]);
        explorer.Navigate(folder,true);
    }
    // Local file navigator. It never walks subdirectories in the background.
    internal sealed class FileDesk {
        readonly Shell owner;
        internal readonly DockPanel Root=new DockPanel{Margin=new Thickness(16)};
        readonly Stack<string> history=new Stack<string>();
        readonly StackPanel listing=new StackPanel();
        readonly ScrollViewer viewport;
        readonly Button back,parent,addFolder,native;
        readonly TextBox address,filter;
        readonly TextBlock status;
        readonly List<FileSystemInfo> entries=new List<FileSystemInfo>();
        internal string Current {get;private set;}
        bool ready;
        public FileDesk(Shell host){
            owner=host;
            back=host.IconBtn("Atrás","\uE72B",Back);
            parent=host.IconBtn("Subir un nivel","\uE74A",Up);
            var refresh=host.IconBtn("Actualizar","\uE72C",Reload);
            native=host.IconBtn("Abrir en el Explorador de Windows","\uE8A7",()=>host.Folder(Current));
            addFolder=host.IconBtn("Crear carpeta","\uE8F4",NewFolder,host.accent);
            address=new TextBox{ToolTip="Escribe la ruta de una carpeta local y pulsa Intro",VerticalContentAlignment=VerticalAlignment.Center};
            address.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.Key==Key.Enter){host.Safe(()=>Navigate(address.Text.Trim(),true));e.Handled=true;}
            };
            var tools=Row(address,back,parent,refresh,addFolder,native);tools.Margin=Gap(0,12);
            DockPanel.SetDock(tools,Dock.Top);Root.Children.Add(tools);
            status=T("",12,muted);status.Margin=Gap(12,0);DockPanel.SetDock(status,Dock.Bottom);Root.Children.Add(status);
            var places=new StackPanel{Width=161,Margin=new Thickness(0,0,13,0)};
            var quick=T("UBICACIONES",11,muted,true);quick.Margin=new Thickness(8,5,0,10);places.Children.Add(quick);
            places.Children.Add(host.LineButton("Este equipo","\uE7F4",()=>Navigate(null,true)));
            Place(places,"Escritorio","\uE7F4",Environment.SpecialFolder.DesktopDirectory);
            Place(places,"Documentos","\uE8A5",Environment.SpecialFolder.MyDocuments);
            Place(places,"Imágenes","\uE91B",Environment.SpecialFolder.MyPictures);
            Place(places,"Música","\uE8D6",Environment.SpecialFolder.MyMusic);
            var downloads=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
            if(Directory.Exists(downloads))places.Children.Add(host.LineButton("Descargas","\uE896",()=>Navigate(downloads,true)));
            places.Children.Add(host.LineButton("NexusDesk","\uE8B7",()=>Navigate(host.store.Root,true)));
            var locationScroll=new ScrollViewer{Content=places,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            DockPanel.SetDock(locationScroll,Dock.Left);Root.Children.Add(locationScroll);
            var right=new DockPanel();
            filter=new TextBox{ToolTip="Filtrar por nombre",VerticalContentAlignment=VerticalAlignment.Center,Margin=new Thickness(10,0,0,0)};
            var find=new DockPanel{Margin=Gap(0,9)};
            var label=T("Filtrar",13,muted);DockPanel.SetDock(label,Dock.Left);find.Children.Add(label);find.Children.Add(filter);
            DockPanel.SetDock(find,Dock.Top);right.Children.Add(find);
            viewport=new ScrollViewer{Content=listing,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
            right.Children.Add(viewport);Root.Children.Add(right);
            filter.TextChanged+=delegate{if(ready)Display();};
        }
        void Place(StackPanel target,string name,string glyph,Environment.SpecialFolder type){
            var path=Environment.GetFolderPath(type);
            if(Directory.Exists(path))target.Children.Add(owner.LineButton(name,glyph,()=>Navigate(path,true)));
        }
        internal void Back(){
            if(history.Count==0)return;
            string target=history.Peek();Navigate(target,false);history.Pop();back.IsEnabled=history.Count>0;
        }
        void Up(){
            if(Current==null)return;
            var above=Directory.GetParent(Current);Navigate(above==null?null:above.FullName,true);
        }
        public void Reload(){Navigate(Current,false);}
        internal void Navigate(string folder,bool remember){
            string previous=Current;
            if(folder=="Este equipo" || String.IsNullOrWhiteSpace(folder))folder=null;
            var fresh=new List<FileSystemInfo>();
            if(folder!=null){
                folder=JumpIntoAction.Local(folder);
                if(!Directory.Exists(folder)){address.Text=Current??"Este equipo";throw new DirectoryNotFoundException("La carpeta no existe o no tienes permiso para abrirla.");}
                try{
                    foreach(var e in new DirectoryInfo(folder).EnumerateFileSystemInfos()){
                        if((e.Attributes & (FileAttributes.Hidden|FileAttributes.System))==0)fresh.Add(e);
                        if(fresh.Count>=5001)break;
                    }
                }catch{address.Text=Current??"Este equipo";throw;}
            }
            if(remember && ready && !Store.Same(folder,previous))history.Push(previous);
            ready=false;Current=folder;entries.Clear();
            entries.AddRange(fresh.OrderByDescending(i=>i is DirectoryInfo).ThenBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase));
            address.Text=folder??"Este equipo";filter.Text="";back.IsEnabled=history.Count>0;
            parent.IsEnabled=native.IsEnabled=addFolder.IsEnabled=folder!=null;
            ready=true;Display();
        }
        void Display(){
            listing.Children.Clear();viewport.ScrollToTop();
            string q=filter.Text.Trim();
            if(Current==null){
                foreach(var drive in DriveInfo.GetDrives()){
                    if((drive.DriveType!=DriveType.Fixed && drive.DriveType!=DriveType.Removable) || !drive.IsReady)continue;
                    string label=(drive.DriveType==DriveType.Fixed?"Disco local  ":"Extraíble  ")+drive.Name;
                    if(label.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)<0)continue;
                    var b=owner.Btn(label,()=>Navigate(drive.Name,true));
                    b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Margin=Gap(0,8);b.Padding=new Thickness(14);
                    var line=Lines(label,Health.SystemUsage(drive.Name));b.Content=Row(line,I("\uE76C",14,muted));listing.Children.Add(b);
                }
                status.Text="Unidades locales disponibles";return;
            }
            var visible=entries.Where(i=>i.Name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
            foreach(FileSystemInfo item in visible.Take(300)){
                bool directory=item is DirectoryInfo;
                var b=owner.LineButton(item.Name,directory?"\uE8B7":"\uE8A5",()=>OpenItem(item));
                b.ToolTip=item.FullName;
                bool pinnable=directory || IsApp(item.FullName);
                var pin=owner.IconBtn("Añadir al perfil","\uE718",()=>Pin(item,directory));pin.IsEnabled=pinnable;
                var copy=owner.IconBtn("Copiar a otra ubicación","\uE8C8",()=>Copy(item.FullName));copy.IsEnabled=!directory;
                string type=directory?"Carpeta":item.Extension.TrimStart('.').ToUpperInvariant();
                var meta=T(type,11,muted);meta.Width=68;meta.Margin=new Thickness(5,0,5,0);
                var row=Box(Row(b,meta,pin,copy),listing.Children.Count%2==0?panel:clear,1,8);
                listing.Children.Add(row);
            }
            if(visible.Count==0)listing.Children.Add(T(q.Length==0?"Esta carpeta está vacía.":"Sin coincidencias.",14,muted));
            status.Text=entries.Count>5000?"Se revisan hasta 5001 elementos. Usa el Explorador de Windows para la lista completa.":
                visible.Count>300?"Se muestran 300 de "+visible.Count+". Filtra por nombre para ver otros archivos.":visible.Count+" elementos visibles";
        }
        static bool IsApp(string path){
            return path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) || path.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase);
        }
        void Pin(FileSystemInfo file,bool folder){
            string name=folder?file.Name:Path.GetFileNameWithoutExtension(file.Name);
            string label=owner.Prompt("Añadir al perfil","Nombre del acceso",name.Substring(0,Math.Min(52,name.Length)));
            if(label!=null)owner.Change(()=>owner.profile.Add(label,file.FullName,folder),"Acceso añadido");
        }
        internal static string MakeFolder(string directory,string name){
            name=Store.Title(name);
            if(name=="." || name==".." || name.EndsWith(".") || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new InvalidDataException("Elige un nombre de carpeta válido.");
            string path=Path.Combine(JumpIntoAction.Local(directory),name);
            if(Directory.Exists(path) || File.Exists(path))throw new IOException("Ya hay un elemento con ese nombre.");
            Directory.CreateDirectory(path);return path;
        }
        void NewFolder(){
            string name=owner.Prompt("Nueva carpeta","Nombre en "+Current,"Nueva carpeta");
            if(name==null)return;
            MakeFolder(Current,name);Reload();
        }
        void Copy(string file){
            var target=owner.ChooseFolder("Elige el destino de la copia");
            if(target==null)return;
            string destination=Path.Combine(JumpIntoAction.Local(target),Path.GetFileName(file));
            if(File.Exists(destination))throw new IOException("Ya existe un archivo con ese nombre. No se ha modificado.");
            File.Copy(file,destination,false);status.Text="Copia guardada en "+target;
        }
        void OpenItem(FileSystemInfo file){
            string path=JumpIntoAction.Local(file.FullName);
            if(file is DirectoryInfo){Navigate(path,true);return;}
            if(!File.Exists(path)){Reload();return;}
            if(IsApp(path)){
                if(owner.Confirm("¿Abrir con Windows este programa o acceso de confianza?\n\n"+path))
                    JumpIntoAction.Start(new Entry{Name=file.Name,Target=path});
                return;
            }
            string[] allowed={".txt",".md",".csv",".pdf",".png",".jpg",".jpeg",".bmp",".gif",".webp",".mp4",".mp3",".wav",".docx",".xlsx",".pptx"};
            if(!allowed.Contains(file.Extension,StringComparer.OrdinalIgnoreCase)){
                owner.Warn("Para este tipo de archivo, usa el botón «Abrir en el Explorador de Windows».");return;
            }
            if(owner.store.Data.Ask && !owner.Confirm("¿Abrir este documento con Windows?\n\n"+path))return;
            using(Process launched=Process.Start(new ProcessStartInfo{FileName=path,UseShellExecute=true})){}
        }
    }
    internal TextBox notesEditor;
    internal void OpenNotes(){
        Frame found;
        if(frames.TryGetValue("notes",out found)){FocusFrame(found);return;}
        string file=Path.Combine(store.Root,"Notas.txt");
        var inside=new DockPanel{Margin=new Thickness(16)};
        string saved=File.Exists(file)?File.ReadAllText(file):"";
        var entry=new TextBox{AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Text=saved,MaxLength=1000000,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,FontSize=16,Padding=new Thickness(15)};
        var state=T("Notas locales compartidas entre perfiles",12,muted);
        Action save=()=>{
            if(entry.Text==saved && File.Exists(file))return;
            if(File.Exists(file) && File.ReadAllText(file)!=saved && !Confirm("Otra aplicación cambió la nota. ¿Reemplazarla con esta versión?"))return;
            Store.Atomic(file,System.Text.Encoding.UTF8.GetBytes(entry.Text),null);
            saved=entry.Text;state.Text="Guardado a las "+DateTime.Now.ToString("HH:mm:ss");
        };
        var footer=Row(state,Btn("Guardar",save,"\uE74E",true));footer.Margin=Gap(12,0);
        DockPanel.SetDock(footer,Dock.Bottom);inside.Children.Add(footer);inside.Children.Add(entry);
        entry.TextChanged+=delegate{state.Text=entry.Text==saved?"Sin cambios":"Cambios sin guardar";};
        entry.PreviewKeyDown+=delegate(object o,KeyEventArgs e){
            if(e.Key==Key.S && Keyboard.Modifiers==ModifierKeys.Control){Safe(save);e.Handled=true;}
        };
        var window=OpenFrame("notes","Notas rápidas","\uE70B",inside,525,425,345,238);
        window.OnClose=()=>{
            if(entry.Text==saved)return true;
            var r=MessageBox.Show(Win,"¿Guardar los cambios de la nota antes de cerrar?","NexusDesk",MessageBoxButton.YesNoCancel,MessageBoxImage.Question);
            if(r==MessageBoxResult.Cancel)return false;
            if(r==MessageBoxResult.Yes){Safe(save);return entry.Text==saved;}
            return true;
        };
        notesEditor=entry;entry.Focus();
    }
 }
}
