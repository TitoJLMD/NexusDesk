using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace NexusDesk {
 internal sealed partial class Shell {
    void PanelRow(string title,string note,params UIElement[] buttons) {
        var row=Box(Row(Lines(title,note,true),buttons));row.Margin=Gap(0,10);body.Children.Add(row);
    }
    void Hint(string message){
        var text=T(message,13,muted);text.TextWrapping=TextWrapping.Wrap;text.Margin=Gap(0,16);body.Children.Add(text);
    }
    void NewProfile(bool copy){
        string name=Prompt("Nuevo perfil",copy?"Copia de "+profile.Name:"¿Cómo quieres llamar al perfil?");
        if(name==null)return;
        query="";starred=false;Change(()=>store.Data.NewProfile(name,copy),"Perfil creado");
    }
    void Profiles(){
        actions.Children.Add(Btn("Nuevo perfil",()=>NewProfile(false),"\uE710",true));
        Hint("Cada perfil tiene sus propios accesos, favoritos e historial. Puedes duplicarlo para probar otra configuración.");
        for(int i=0;i<store.Data.Profiles.Count;i++){
            int k=i;var p=store.Data.Profiles[k];bool active=k==store.Data.Active;
            var select=Btn(active?"Activo":"Usar perfil",()=>{query="";starred=false;Change(()=>store.Data.Active=k,"Perfil activo · "+p.Name);},active?"\uE73E":"",active);select.IsEnabled=!active;
            var edit=IconBtn("Cambiar nombre","\uE70F",()=>{
                string name=Prompt("Editar perfil","Nombre del perfil",p.Name);
                if(name!=null)Change(()=>p.Name=Store.Title(name),"Perfil actualizado");
            });
            string note=String.Format("{0} accesos   ·   {1} favoritos",p.Items.Count,p.Items.Count(x=>x.Star));
            PanelRow(p.Name,note,edit,select);
        }
        Heading("Perfil activo");
        var remove=Btn("Eliminar",()=>{
            if(Confirm("¿Eliminar el perfil «"+profile.Name+"» y sus accesos? Los archivos originales se conservarán."))
              Change(()=>store.Data.DeleteCurrent(),"Perfil eliminado");
        }); remove.IsEnabled=store.Data.Profiles.Count>1;remove.Foreground=BrushOf("#FFAEAE");
        PanelRow(profile.Name,"La copia incluye los accesos y favoritos.",Btn("Duplicar",()=>NewProfile(true)),remove);
    }
    void Backups(){
        actions.Children.Add(Btn("Crear copia",()=>{store.Snapshot();Refresh();Status("Copia creada en Datos\\Copias");},"\uE710",true));
        Hint("Las copias guardan perfiles y ajustes. Los programas, documentos y partidas permanecen en sus ubicaciones originales.");
        PanelRow("Transferir configuración","Usa un archivo JSON para mover tus perfiles entre equipos.",Btn("Importar",Import),Btn("Exportar",Export));
        Heading("Copias guardadas",Btn("Abrir carpeta",()=>Folder(store.Backups),"\uE8B7",false,true));
        var backups=store.ListBackups().ToList();
        if(backups.Count==0)Hint("Al guardar tus primeros cambios aparecerá una copia de la configuración anterior.");
        foreach(string path in backups){
            var file=new FileInfo(path);bool manual=path.EndsWith("-manual.json");
            var title=file.LastWriteTime.ToString("dd MMM yyyy   ·   HH:mm:ss");
            DateTime stamp;
            if(DateTime.TryParseExact(file.Name.Substring(0,Math.Min(15,file.Name.Length)),"yyyyMMdd-HHmmss",null,System.Globalization.DateTimeStyles.None,out stamp))
                title=stamp.ToString("dd MMM yyyy   ·   HH:mm:ss");
            PanelRow(title,manual?"Copia manual":"Copia automática",Btn("Restaurar",()=>Restore(path,false)));
        }
    }
    void Export(){
        var dlg=new SaveFileDialog{Title="Exportar configuración",FileName="NexusDesk-perfiles.json",Filter="Configuración|*.json"};
        if(dlg.ShowDialog(Win)!=true)return;
        store.Export(dlg.FileName);Status("Copia exportada");
    }
    void Import(){
        string path=ChooseFile("Importar perfiles","Configuración|*.json");
        if(path!=null)Restore(path,true);
    }
    void Restore(string path,bool external){
        var s=Store.Read(path);
        if(!Confirm("¿Restaurar "+s.Profiles.Count+" perfil(es) y "+s.Profiles.Sum(x=>x.Items.Count)+" accesos?\n\nSe guardará una copia de la configuración actual."+
           (external?"\n\nUsa solo archivos de confianza. Se desactivará la propuesta de inicio y se te pedirá confirmar cada apertura.":"")))return;
        store.Restore(path,external);query="";starred=false;Go(0);Status("Configuración restaurada");
    }
    void Folder(string folder){JumpIntoAction.Start(new Entry{Name="Carpeta",Target=folder,Folder=true});}
    TextBox TextArea(string value,int height) {
        var field=new TextBox{Text=value,IsReadOnly=true,Height=height,TextWrapping=TextWrapping.Wrap,FontFamily=new FontFamily("Consolas"),
          FontSize=13,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Padding=new Thickness(15)};
        return field;
    }
    void Diagnostics(){
        actions.Children.Add(Btn("Volver a comprobar",Refresh,"\uE72C",true));
        string report=Health.Report(store);
        Hint("Comprueba los requisitos de Windows, el espacio y las rutas de los accesos. Las comprobaciones se realizan en este equipo.");
        body.Children.Add(TextArea(report,228));
        Heading("Registro local",Btn("Guardar informe",()=>{
           var dlg=new SaveFileDialog{Title="Guardar diagnóstico",FileName="NexusDesk-diagnostico.txt",Filter="Texto|*.txt"};
           if(dlg.ShowDialog(Win)==true){File.WriteAllText(dlg.FileName,report,System.Text.Encoding.UTF8);Status("Diagnóstico guardado");}
        },"\uE74E",false,true));
        string history=File.Exists(Log.FilePath)?String.Join("\n",File.ReadLines(Log.FilePath).Reverse().Take(80)):"Sin actividad.";
        body.Children.Add(TextArea(history,158));
        var info=T("El informe contiene los nombres de los perfiles y accesos. Revisa el registro antes de compartirlo.",12,muted);info.TextWrapping=TextWrapping.Wrap;info.Margin=Gap(12,6);body.Children.Add(info);
    }
    void Settings(){
        actions.Children.Add(Btn("Abrir datos",()=>Folder(store.Root),"\uE8B7"));
        if(surface!=null)PanelRow("Escritorio","Cambia el paisaje, añade una foto o ajusta el reloj.",Btn("Personalizar",Customize));
        PanelRow("Color de la interfaz","Elige un acento para todos los perfiles.",
            Btn("Menta",()=>Change(()=>store.Data.Purple=false,"Acento menta"),"",!store.Data.Purple),
            Btn("Lavanda",()=>Change(()=>store.Data.Purple=true,"Acento lavanda"),"",store.Data.Purple));
        PanelRow("Confirmar antes de abrir","Los accesos .lnk y la propuesta de inicio siempre piden confirmación.",
            Btn(store.Data.Ask?"Activado":"Desactivado",()=>Change(()=>store.Data.Ask=!store.Data.Ask,"Preferencia guardada"),"",store.Data.Ask));
        PanelRow("Actividad reciente","Borra el historial de aperturas del perfil activo. Las copias se mantienen.",
            Btn("Limpiar",()=>{
              if(Confirm("¿Borrar la actividad reciente de «"+profile.Name+"»?"))Change(()=>{foreach(var e in profile.Items){e.Last=0;e.Runs=0;}},"Historial borrado");
            }));
        Heading("Actualizaciones");
        PanelRow("Instalar en otra carpeta","Elige un ZIP más reciente y confirma su SHA-256 obtenido de una fuente de confianza. Se conservará esta instalación.",Btn("Verificar ZIP",Update));
        Heading("Acerca de");
        PanelRow("NexusDesk  "+Program.Version+" beta   ·   x64","Derivado de SalsaNOW para uso no comercial. Consulta la guía y la licencia incluidas.",Btn("Guía y licencia",()=>{
            var text=TextArea(Embedded("LEEME.txt")+"\n\n"+Embedded("CREDITOS.md")+"\n\n"+Embedded("LICENSE"),400);text.Margin=new Thickness(14);
            new Window{Owner=Win,Title="NexusDesk · Guía, créditos y licencia",Background=BrushOf(dark),Width=625,Height=470,Content=text,WindowStartupLocation=WindowStartupLocation.CenterOwner,Resources=Win.Resources}.ShowDialog();
        }));
    }
    void Update(){
        var zip=ChooseFile("Selecciona el paquete de NexusDesk","Paquetes de NexusDesk|*.zip");
        if(zip==null)return;
        var digest=Prompt("Verificar versión","Pega el SHA-256 publicado por el responsable de la versión. Elige solo paquetes de confianza.","",96);
        if(digest==null)return;
        var parent=ChooseFolder("Elige dónde guardar el nuevo NexusDesk");
        if(parent==null)return;
        string folder=Upgrade.Stage(zip,digest,parent,store,new Version(Program.Version));
        Status("Versión preparada");Warn("Se verificó la integridad y se copiaron los perfiles.\n\nCierra esta ventana y abre la nueva versión desde:\n"+folder);
        Folder(folder);
    }
 }
}
