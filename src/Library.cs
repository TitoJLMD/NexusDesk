using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace NexusDesk {
 internal sealed partial class Shell {
    readonly Dictionary<string,ImageSource> images=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
    FrameworkElement Badge(Entry e,int dim=44) {
        string path=e.Target;string glyph="\uECAA",color="#8DBAFF",fill="#1C3558";
        if(e.Folder){glyph="\uE8B7";color="#FFCD78";fill="#413421";}
        else if(Store.Same(Path.GetFileName(path),"notepad.exe")){glyph="\uE70F";color="#6DE6D0";fill="#143938";}
        else if(Store.Same(Path.GetFileName(path),"calc.exe")){glyph="\uE8EF";color="#B6AEFF";fill="#322D54";}
        else if(path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase) && File.Exists(path)){
            try {
                if(!images.ContainsKey(path)){
                    using(var ico=System.Drawing.Icon.ExtractAssociatedIcon(path)){
                        if(ico!=null){
                            var src=Imaging.CreateBitmapSourceFromHIcon(ico.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                            src.Freeze();images[path]=src;
                        }
                    }
                }
            }catch(Exception){}
        }
        UIElement inner=I(glyph,(int)(dim*.48),color);
        if(images.ContainsKey(path))inner=new Image{Source=images[path],Width=dim*.65,Height=dim*.65};
        var badge=Box(inner,fill,0,11);badge.Width=dim;badge.Height=dim;
        badge.Margin=new Thickness(0,0,12,0);return badge;
    }
    void Home(){
        actions.Children.Add(Btn("Añadir aplicación",()=>Add(false),"\uE710",true));
        var hero=new StackPanel{VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Left};
        hero.Children.Add(T("PERFIL ACTIVO",11,"#AFECDC",true));
        var name=T(profile.Name,32,white,true);name.Margin=Gap(2,3);name.MaxWidth=300;name.ToolTip=profile.Name;hero.Children.Add(name);
        int n=profile.Items.Count;int stars=profile.Items.Count(i=>i.Star);
        hero.Children.Add(T(n+" "+(n==1?"acceso":"accesos")+"   ·   "+stars+" "+(stars==1?"favorito":"favoritos"),14,"#C5D8EB"));
        var edit=Btn("Cambiar perfil",()=>Go(2),"\uE8AB");edit.Background=BrushOf("#AD22374E");edit.Margin=Gap(20,0);
        edit.BorderBrush=BrushOf("#6096B6CA");edit.BorderThickness=new Thickness(1);edit.HorizontalAlignment=HorizontalAlignment.Left;hero.Children.Add(edit);
        var banner=Box(hero,panel,0,18);banner.Padding=new Thickness(25,10,25,10);banner.Height=192;
        banner.SizeChanged+=delegate {banner.Background=Scenery.Sky(store.Data.Purple,banner.ActualWidth/Math.Max(1,banner.ActualHeight));};
        body.Children.Add(banner);
        Heading("Favoritos",Btn("Ver todos  →",()=>{query="";starred=false;Go(1);},"",false,true));
        tiles=new UniformGrid{Columns=(Win.ActualWidth>0?Win.ActualWidth:Win.Width)<970?2:3,Margin=new Thickness(-5,0,-5,0)};
        foreach(var e in profile.Items.Where(i=>i.Star).OrderByDescending(i=>i.Last).Take(6)){
            var tile=Btn(e.Name,()=>Launch(e));tile.Margin=new Thickness(5,0,5,10);tile.Height=101;
            tile.Padding=new Thickness(15,13,15,13);tile.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            tile.Background=BrushOf(panel);tile.ToolTip=e.Target;
            var content=new StackPanel();
            var icon=Badge(e,36);icon.HorizontalAlignment=HorizontalAlignment.Left;
            var top=Row(icon,I("\uE8A7",14,muted));top.Margin=Gap(0,9);
            content.Children.Add(top);content.Children.Add(T(e.Name,15,white,true));tile.Content=content;
            tiles.Children.Add(tile);
        }
        if(stars==0)body.Children.Add(Empty("Aún no hay favoritos","Añade un programa o marca la estrella junto a un acceso.",()=>Go(1),"Ver aplicaciones"));
        else body.Children.Add(tiles);
        Heading("Actividad reciente");
        var recent=profile.Items.Where(i=>i.Last>0).OrderByDescending(i=>i.Last).Take(4).ToArray();
        if(recent.Length==0)body.Children.Add(Empty("Tu historial empieza aquí","Los accesos que abras desde este perfil aparecerán en esta sección.",()=>Add(true),"Añadir carpeta"));
        foreach(var e in recent){
            var label=T(e.Name,14,white,true);label.ToolTip=e.Target;
            var caption=T(new DateTime(e.Last,DateTimeKind.Utc).ToLocalTime().ToString("dd MMM  ·  HH:mm"),12,muted);caption.Margin=new Thickness(5,0,12,0);
            var row=Box(Row(label,caption,IconBtn("Volver a abrir","\uE8A7",()=>Launch(e),accent)),panel,10,10);row.Margin=Gap(0,6);body.Children.Add(row);
        }
    }
    Border Empty(string title,string desc,Action act,string btn){
        var b=Box(Row(Lines(title,desc,true),Btn(btn,act)),panel,18);b.Margin=Gap(0,8);return b;
    }
    void Library(){
        actions.Children.Add(Btn("Carpeta",()=>Add(true),"\uE8B7"));
        actions.Children.Add(Btn("Aplicación",()=>Add(false),"\uE710",true));
        var tip=T("Busca por nombre o ruta. También puedes arrastrar archivos .exe, .lnk y carpetas.",13,muted);tip.Margin=Gap(0,12);body.Children.Add(tip);
        search=new TextBox{Text=query,ToolTip="Buscar (Ctrl + F)",VerticalContentAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(search,"Buscar por nombre o ruta");
        var flag=Btn(starred?"Solo favoritos":"Todos los accesos",()=>{starred=!starred;Refresh();},"\uE734",starred);flag.Height=40;
        var filter=Row(search,flag);filter.Margin=Gap(0,16);body.Children.Add(filter);
        listing=new StackPanel();body.Children.Add(listing);
        search.TextChanged+=delegate{query=search.Text;FillList();};FillList();
    }
    internal void FillList(){
        listing.Children.Clear();
        foreach(var item in profile.Items.Where(i=>(!starred||i.Star) &&
            (i.Name+" "+i.Target).IndexOf(query.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).OrderBy(i=>i.Name)){
            Entry e=item;
            var label=Lines(e.Name+(Store.Same(e.Target,profile.First)?"   ·   Al iniciar":""),e.Target);label.ToolTip=e.Target;
            var badge=Badge(e,37);var details=new DockPanel();DockPanel.SetDock(badge,Dock.Left);details.Children.Add(badge);details.Children.Add(label);
            var fav=IconBtn(e.Star?"Quitar de favoritos":"Marcar como favorito",e.Star?"\uE735":"\uE734",()=>Change(()=>e.Star=!e.Star,"Favoritos actualizados"),e.Star?"#F2C470":muted);
            var more=IconBtn("Más opciones para "+e.Name,"\uE712",()=>Options(e));
            var open=Btn("Abrir",()=>Launch(e));open.Margin=new Thickness(6,0,6,0);
            var row=Box(Row(details,fav,open,more),panel,13);row.Margin=Gap(0,9);listing.Children.Add(row);
        }
        if(listing.Children.Count==0) {
           if(profile.Items.Count==0) listing.Children.Add(Empty("Tu perfil está vacío","Agrega tu primer acceso.",()=>Add(false),"Elegir programa"));
           else listing.Children.Add(Empty("Sin resultados","Prueba con otro nombre o quita los filtros.",()=>{query="";starred=false;Refresh();},"Quitar filtros"));
        }
    }
    void Change(Action fn,string result){store.Change(fn);Status(result);Refresh();}
    internal void Launch(Entry item,bool startup=false){
        if(!JumpIntoAction.Available(item)){Warn("No se encuentra «"+item.Name+"». Puedes corregir la ruta en Aplicaciones → Más opciones.");return;}
        if((store.Data.Ask || startup || item.Target.EndsWith(".lnk",StringComparison.OrdinalIgnoreCase)) &&
             !Confirm((startup?"Acceso elegido al iniciar el perfil.\n\n":"")+"¿Abrir «"+item.Name+"»?\n\n"+item.Target))return;
        if(surface!=null && item.Folder)OpenFiles(item.Target);else JumpIntoAction.Start(item);
        Change(()=>{item.Last=DateTime.UtcNow.Ticks;if(item.Runs<int.MaxValue)item.Runs++;},"Se solicitó abrir "+item.Name);
    }
    string ChooseFolder(string title) {
        using(var picker=new Forms.FolderBrowserDialog{Description=title,ShowNewFolderButton=true}){
            return picker.ShowDialog()==Forms.DialogResult.OK?picker.SelectedPath:null;
        }
    }
    string ChooseFile(string title,string filter){
        var d=new OpenFileDialog{Title=title,Filter=filter,CheckFileExists=true,DereferenceLinks=false};
        return d.ShowDialog(Win)==true?d.FileName:null;
    }
    string Pick(bool folder){return folder?ChooseFolder("Selecciona una carpeta local"):ChooseFile("Selecciona una aplicación o acceso directo","Programas y accesos|*.exe;*.lnk");}
    void Add(bool folder){
        var path=Pick(folder);if(path==null)return;
        var stem=folder?new DirectoryInfo(path).Name:Path.GetFileNameWithoutExtension(path);
        var title=Prompt("Nuevo acceso","Nombre en "+profile.Name,stem.Substring(0,Math.Min(52,stem.Length)));if(title==null)return;
        query="";starred=false;Change(()=>profile.Add(title,path,folder),"Se añadió "+title);Go(1);
    }
    void Dropped(string[] files){
        if(files==null || files.Length==0)return;
        if(files.Length>40)throw new InvalidOperationException("Arrastra hasta 40 destinos a la vez.");
        int count=0;
        store.Change(()=>{
            foreach(string path in files){
                string local=JumpIntoAction.Local(path);
                if(profile.Items.Any(e=>Store.Same(local,e.Target)))continue;
                bool dir=Directory.Exists(local);string title=dir?new DirectoryInfo(local).Name:Path.GetFileNameWithoutExtension(local);
                profile.Add(title.Substring(0,Math.Min(title.Length,52)),local,dir);count++;
            }
        });
        query="";starred=false;Go(1);Status("Accesos añadidos: "+count);
    }
    void Options(Entry e){
        var stack=new StackPanel{Margin=new Thickness(22)};
        var dlg=new Window{Title="Opciones de acceso",Owner=Win,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            Width=450,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,Content=stack,Resources=Win.Resources,Background=BrushOf(dark),ShowInTaskbar=false};
        var intro=Lines(e.Name,e.Target,true);intro.Margin=Gap(0,18);stack.Children.Add(intro);
        bool first=Store.Same(profile.First,e.Target);
        Action<string,string,Action> choice=(label,icon,action)=>{
            var b=Btn(label,()=>{dlg.Close();action();},icon);b.Margin=Gap(0,8);b.Height=39;b.HorizontalContentAlignment=HorizontalAlignment.Left;stack.Children.Add(b);
        };
        choice("Cambiar nombre","\uE70F",()=>{
            string value=Prompt("Cambiar nombre","Nombre del acceso",e.Name);
            if(value!=null)Change(()=>e.Name=Store.Title(value),"Nombre actualizado");
        });
        choice("Cambiar ruta","\uE8B7",()=>{
            var path=Pick(e.Folder);
            if(path!=null)Change(()=>{e.Target=path;if(first)profile.First=path;},"Ruta actualizada");
        });
        choice(first?"Quitar del inicio":"Preguntar al iniciar NexusDesk","\uE768",()=>Change(()=>profile.First=first?null:e.Target,"Inicio actualizado"));
        choice("Quitar del perfil","\uE74D",()=>{
           if(Confirm("¿Quitar «"+e.Name+"» de este perfil? El archivo original se conservará."))Change(()=>profile.Remove(e),"Acceso retirado");
        });
        var close=Btn("Volver",()=>dlg.Close(),"",true);close.IsCancel=true;close.Margin=Gap(10,0);stack.Children.Add(close);
        dlg.ShowDialog();
    }
 }
}
