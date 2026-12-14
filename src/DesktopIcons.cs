using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NexusDesk {
 internal sealed partial class Shell {
    sealed class Shortcut {
        public string Id,Name,Glyph,Shade,End;
        public Action Open;
        public Entry Item;
    }
    const int slotW=106,slotH=95;
    int rows,cols;
    static readonly string[] scenes={"Lago Esmeralda","Atardecer","Aurora"};
    string lastScene;
    string WallpaperDir{get{return Path.Combine(store.Root,"Fondos");}}
    static ImageSource LoadPhoto(string path,int width){
        using(var file=File.OpenRead(path)){
            if(file.Length>32*1024*1024)throw new InvalidDataException("Elige una imagen de hasta 32 MB.");
            var img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
            img.StreamSource=file;img.DecodePixelWidth=width;img.EndInit();img.Freeze();
            if(img.PixelHeight>8192)throw new InvalidDataException("Elige una imagen horizontal.");
            return img;
        }
    }
    void ApplyScene(){
        string sceneKey=profile.Scene+"/"+profile.Photo;
        if(lastScene==sceneKey)return;
        lastScene=sceneKey;
        if(profile.Scene==3 && !String.IsNullOrEmpty(profile.Photo)){
            try{
                var photo=LoadPhoto(Path.Combine(WallpaperDir,profile.Photo),2560);
                desk.Background=new ImageBrush(photo){Stretch=Stretch.UniformToFill};return;
            }catch(Exception ex){Log.Error(ex);Status("Falta la imagen del perfil. Se muestra el paisaje integrado.");}
        }
        desk.Background=Horizon.View(profile.Scene);
    }
    void ChoosePhoto(){
        string file=ChooseFile("Elegir fondo","Imagen PNG o JPEG|*.png;*.jpg;*.jpeg");
        if(file==null)return;
        var photo=LoadPhoto(JumpIntoAction.Local(file),2560);
        var id=Guid.NewGuid().ToString("N")+".jpg";Directory.CreateDirectory(WallpaperDir);
        var encoder=new JpegBitmapEncoder{QualityLevel=93};
        encoder.Frames.Add(BitmapFrame.Create((BitmapSource)photo));
        using(var output=new FileStream(Path.Combine(WallpaperDir,id),FileMode.CreateNew,FileAccess.Write))encoder.Save(output);
        Change(()=>{profile.Photo=id;profile.Scene=3;},"Fondo guardado en este equipo");
        Customize();
    }
    internal void Customize(){
        Frame previous;
        if(frames.TryGetValue("personal",out previous))CloseFrame(previous);
        var stack=new StackPanel{Margin=new Thickness(22,16,22,20)};
        stack.Children.Add(T("Fondo de pantalla",20,white,true));
        var description=T("Personaliza el perfil "+profile.Name+". El fondo de Windows se conserva.",13,muted);description.Margin=Gap(5,16);stack.Children.Add(description);
        var options=new UniformGrid{Columns=3,Margin=new Thickness(-4,0,-4,14)};
        for(int i=0;i<3;i++){
            int index=i;
            var b=Btn(scenes[i],()=>{Change(()=>profile.Scene=index,"Fondo actualizado");Customize();});
            b.Padding=new Thickness(4);b.Margin=new Thickness(4);b.BorderThickness=new Thickness(2);
            b.Background=BrushOf(panel);b.BorderBrush=BrushOf(profile.Scene==i?accent:clear);
            var content=new StackPanel();
            var tile=Box(null,panel,0,7);tile.Height=83;tile.Background=Horizon.View(i);
            content.Children.Add(tile);var text=T(scenes[i],13,white,true);text.Margin=new Thickness(6,7,2,4);content.Children.Add(text);
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Content=content;options.Children.Add(b);
        }
        stack.Children.Add(options);
        var photo=Row(Lines("Imagen personal","JPG o PNG de hasta 32 MB.",true),Btn("Elegir imagen",ChoosePhoto,"\uE91B",true));
        stack.Children.Add(Box(photo,panel,13));
        var clock=Row(Lines("Reloj en el escritorio","La barra de tareas siempre muestra la hora.",true),
            Btn(profile.HideClock?"Mostrar":"Ocultar",()=>{Change(()=>profile.HideClock=!profile.HideClock,"Reloj actualizado");Customize();}));
        var clockBox=Box(clock,panel,13);clockBox.Margin=Gap(9,0);stack.Children.Add(clockBox);
        OpenFrame("personal","Personalización","\uE790",new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto},640,464,510,354);
    }
    List<Shortcut> Shortcuts(){
        var list=new List<Shortcut>{
            new Shortcut{Id="files",Name="Este equipo",Glyph="\uE7F4",Shade="#5DCBFF",End="#2652BD",Open=()=>OpenFiles(null)},
            new Shortcut{Id="panel",Name="Aplicaciones",Glyph="\uE71D",Shade="#7AE3C7",End="#0B7B78",Open=()=>Go(1)},
            new Shortcut{Id="notes",Name="Notas rápidas",Glyph="\uE70B",Shade="#FFBD6B",End="#CF622E",Open=OpenNotes},
            new Shortcut{Id="settings",Name="Ajustes",Glyph="\uE713",Shade="#9EAFD2",End="#45516E",Open=()=>Go(5)}
        };
        string[] inks={"#71BBFF","#C3A6FF","#FF9B8F","#50D2CA"};
        string[] ends={"#2952C7","#7144C8","#AE426C","#126990"};
        foreach(var e in profile.Items.Where(x=>x.Star)){
            int n=list.Count%inks.Length;
            list.Add(new Shortcut{Id="item-"+e.Target,Name=e.Name,Item=e,Open=()=>Launch(e),
                Glyph=e.Folder?"\uE8B7":e.Target.EndsWith("calc.exe",StringComparison.OrdinalIgnoreCase)?"\uE8EF":e.Target.EndsWith("notepad.exe",StringComparison.OrdinalIgnoreCase)?"\uE70F":"\uECAA",
                Shade=e.Folder?"#FFDA71":inks[n],End=e.Folder?"#D98725":ends[n]});
        }
        return list;
    }
    internal void DrawIcons(){
        if(iconsLayer==null || desk.ActualWidth<1 || desk.ActualHeight<1)return;
        iconsLayer.Children.Clear();
        rows=Math.Max(1,(int)((desk.ActualHeight-16)/slotH));
        cols=Math.Max(1,(int)((desk.ActualWidth-18)/slotW));
        int capacity=Math.Min(176,rows*cols);
        var items=Shortcuts();
        var slots=new Shortcut[capacity];
        var pref=profile.Positions;
        if(pref!=null)for(int i=0;i<Math.Min(capacity,pref.Count);i++){
            var hit=items.FirstOrDefault(s=>Store.Same(s.Id,pref[i]));
            if(hit!=null){slots[i]=hit;items.Remove(hit);}
        }
        for(int i=0;i<slots.Length;i++){
            if(slots[i]==null && items.Count>0){slots[i]=items[0];items.RemoveAt(0);}
            if(slots[i]!=null)DrawShortcut(slots,i);
        }
        if(items.Count>0){
            var more=Btn("Todos los accesos",()=>Go(1),"\uE71D");Canvas.SetRight(more,14);Canvas.SetBottom(more,10);iconsLayer.Children.Add(more);
        }
    }
    static Color ColorOf(string html){return (Color)ColorConverter.ConvertFromString(html);}
    void DrawShortcut(Shortcut[] slots,int index){
        var s=slots[index];
        bool dragging=false;
        var tile=Btn(s.Name,()=>{if(!dragging)s.Open();},"",false,true);tile.ToolTip=s.Item==null?s.Name:s.Item.Target;
        tile.Margin=new Thickness(0);tile.Width=104;tile.Height=91;tile.Padding=new Thickness(2);
        var block=new StackPanel{Width=100};
        var icon=Box(I(s.Glyph,24,white),clear,0,12);
        icon.Background=new LinearGradientBrush(ColorOf(s.Shade),ColorOf(s.End),72);
        icon.BorderBrush=BrushOf("#42FFFFFF");icon.BorderThickness=new Thickness(1);icon.Width=icon.Height=43;
        icon.Effect=SoftShadow();icon.HorizontalAlignment=HorizontalAlignment.Center;
        if(s.Item!=null && s.Item.Target.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)){
            var itemBadge=Badge(s.Item);
            if(itemBadge.Child is Image){var image=itemBadge.Child;itemBadge.Child=null;icon.Child=image;icon.Background=BrushOf("#CB122339");}
        }
        block.Children.Add(icon);var text=T(s.Name,12,white,true);
        text.TextAlignment=TextAlignment.Center;text.Margin=Gap(5,0);text.Effect=SoftShadow();text.TextWrapping=TextWrapping.Wrap;text.MaxHeight=33;
        block.Children.Add(text);tile.Content=block;
        double x=9+(index/rows)*slotW,y=7+(index%rows)*slotH;
        Canvas.SetLeft(tile,x);Canvas.SetTop(tile,y);iconsLayer.Children.Add(tile);
        Point origin=new Point();
        tile.PreviewMouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){CloseMenu();origin=e.GetPosition(iconsLayer);dragging=false;};
        tile.PreviewMouseMove+=delegate(object o,MouseEventArgs e){
            if(e.LeftButton!=MouseButtonState.Pressed || !tile.IsMouseCaptured)return;
            var diff=e.GetPosition(iconsLayer)-origin;
            if(!dragging && diff.Length<7)return;
            dragging=true;Panel.SetZIndex(tile,2);tile.Opacity=.8;
            Canvas.SetLeft(tile,x+diff.X);Canvas.SetTop(tile,y+diff.Y);
        };
        tile.PreviewMouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
            if(!dragging)return;
            var point=e.GetPosition(iconsLayer);e.Handled=true;tile.ReleaseMouseCapture();
            int col=Math.Max(0,Math.Min(cols-1,(int)((point.X-9)/slotW)));
            int row=Math.Max(0,Math.Min(rows-1,(int)((point.Y-7)/slotH)));
            int dest=Math.Min(slots.Length-1,col*rows+row);
            slots[index]=slots[dest];slots[dest]=s;
            var ids=slots.Select(i=>i==null?"":i.Id).ToList();
            while(ids.Count>0 && ids[ids.Count-1]=="")ids.RemoveAt(ids.Count-1);
            Safe(()=>Change(()=>profile.Positions=ids,"Distribución guardada"));
        };
        tile.PreviewKeyDown+=delegate{dragging=false;};
        tile.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
            e.Handled=true;CloseMenu();
            if(s.Item!=null)Safe(()=>Options(s.Item));else DesktopMenu(e.GetPosition(desk));
        };
    }
 }
}
