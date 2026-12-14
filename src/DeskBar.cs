using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Globalization;
using System.Windows.Media.Effects;

namespace NexusDesk {
 internal sealed partial class Shell {
    internal TextBox menuQuery;
    internal StackPanel menuResults;
    static readonly CultureInfo Spanish=CultureInfo.GetCultureInfo("es-VE");
    static DropShadowEffect SoftShadow(){
        return new DropShadowEffect{Color=Colors.Black,Opacity=.54,BlurRadius=10,ShadowDepth=2};
    }
    Border CreateClock(){
        var s=new StackPanel();
        bigClock=T("",56,white);bigClock.FontFamily=new FontFamily("Segoe UI Light");
        bigClock.HorizontalAlignment=HorizontalAlignment.Right;
        bigDate=T("",15,"#E4F0FB",true);bigDate.HorizontalAlignment=HorizontalAlignment.Right;
        s.Children.Add(bigClock);s.Children.Add(bigDate);
        var b=Box(s,clear,0);b.Effect=SoftShadow();b.IsHitTestVisible=false;
        b.HorizontalAlignment=HorizontalAlignment.Right;b.VerticalAlignment=VerticalAlignment.Top;
        b.Margin=new Thickness(0,32,40,0);return b;
    }
    void TickClock(){
        var now=DateTime.Now;
        trayTime.Text=bigClock.Text=now.ToString("HH:mm");
        trayDate.Text=now.ToString("dd/MM/yyyy");
        bigDate.Text=now.ToString("dddd, d 'de' MMMM",Spanish);
        clockCard.Visibility=profile.HideClock?Visibility.Collapsed:Visibility.Visible;
    }
    Button BarKey(string title,string glyph,Action click,string color){
        var b=IconBtn(title,glyph,click,color);
        b.Content=I(glyph,20,color);b.Width=43;b.Height=40;b.Margin=new Thickness(2,0,2,0);
        return b;
    }
    Border Taskbar(){
        var main=new Grid();
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)});
        main.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
        var left=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        startKey=BarKey("Inicio · Ctrl + Espacio","\uE80F",StartMenu,accent);
        var brand=new System.Windows.Shapes.Path {Data=Geometry.Parse("M 0,21 L0,0 6,0 19,14 19,0 25,0 25,21 19,21 6,7 6,21 Z"),Fill=BrushOf(accent)};
        startKey.Content=brand;startKey.Background=BrushOf("#1D3342");left.Children.Add(startKey);
        left.Children.Add(BarKey("Buscar aplicaciones","\uE721",()=>{CloseMenu();StartMenu();},white));
        left.Children.Add(BarKey("Mostrar u ocultar las ventanas · Ctrl + D","\uE7F4",ShowDesktop,muted));
        main.Children.Add(left);
        dock=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center};
        Grid.SetColumn(dock,1);main.Children.Add(dock);
        var right=new StackPanel{Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center};
        profileText=T("",12,white,true);profileText.MaxWidth=81;
        var user=Btn("Perfiles",()=>Go(2),"",false,true);user.Padding=new Thickness(6,6,6,6);
        var profileStack=new StackPanel{Orientation=Orientation.Horizontal};
        profileStack.Children.Add(I("\uE77B",15,muted));profileText.Margin=new Thickness(6,0,0,0);
        profileStack.Children.Add(profileText);user.Content=profileStack;right.Children.Add(user);
        var time=new StackPanel();
        trayTime=T("",13,white,true);trayDate=T("",11,"#BACBDD");
        trayTime.HorizontalAlignment=trayDate.HorizontalAlignment=HorizontalAlignment.Center;
        time.Children.Add(trayTime);time.Children.Add(trayDate);
        var calendar=Btn("Calendario",CalendarPanel,"",false,true);calendar.Content=time;calendar.Padding=new Thickness(6,3,6,3);calendar.ToolTip="Calendario";
        right.Children.Add(calendar);
        right.Children.Add(BarKey("Minimizar NexusDesk","\uE921",()=>Win.WindowState=WindowState.Minimized,muted));
        right.Children.Add(BarKey("Salir de NexusDesk","\uE7E8",()=>Win.Close(),"#F9B7B4"));
        Grid.SetColumn(right,2);main.Children.Add(right);
        var bar=Box(main,"#0D1726",0,0);bar.Padding=new Thickness(12,0,8,0);
        bar.BorderBrush=BrushOf("#344760");bar.BorderThickness=new Thickness(0,1,0,0);return bar;
    }
    void DockButtons(){
        dock.Children.Clear();
        ((System.Windows.Shapes.Path)startKey.Content).Fill=BrushOf(accent);
        AddDock("files","Explorador de archivos","\uE8B7","#FFD07B",()=>OpenFiles(null));
        AddDock("panel","Panel de NexusDesk","\uE71D","#79C6FF",()=>Go(0));
        AddDock("notes","Notas rápidas","\uE70B","#8AE9CC",OpenNotes);
        AddDock("personal","Personalizar","\uE790","#D4ACFF",Customize);
        dock.Children.Add(BarKey("Pantalla completa · F11",fullscreen?"\uE73F":"\uE740",()=>FullScreen(!fullscreen),muted));
    }
    void AddDock(string id,string title,string glyph,string color,Action launch){
        Frame f;frames.TryGetValue(id,out f);
        var b=BarKey(title,glyph,()=>{
           if(f==null){launch();return;}
           if(f==TopFrame())Minimize(f);else FocusFrame(f);
        },color);
        if(f!=null){
            if(f==TopFrame())b.Background=BrushOf("#27384E");
            b.BorderThickness=new Thickness(0,0,0,2);
            b.BorderBrush=BrushOf(f==TopFrame()?accent:"#6F859D");
        }
        dock.Children.Add(b);
    }
    void CloseMenu(){
        if(popup==null)return;
        popup.Visibility=Visibility.Collapsed;popup.Child=null;liveMenu="";
        menuQuery=null;menuResults=null;
    }
    void Pop(string name,UIElement content,double width,bool right=false){
        CloseMenu();
        liveMenu=name;popup.Width=Math.Min(width,Math.Max(200,desk.ActualWidth-24));
        popup.HorizontalAlignment=right?HorizontalAlignment.Right:HorizontalAlignment.Left;
        popup.VerticalAlignment=VerticalAlignment.Bottom;popup.Margin=new Thickness(12,8,12,10);
        popup.MaxHeight=Math.Max(140,desk.ActualHeight-20);
        popup.Child=content;popup.Visibility=Visibility.Visible;
    }
    Button LineButton(string name,string glyph,Action fn,string color=white){
        var b=Btn(name,()=>{CloseMenu();fn();},"",false,true);
        b.Margin=Gap(1,1);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
        b.Padding=new Thickness(9,6,8,6);b.ToolTip=name;
        var row=new DockPanel();
        var icon=I(glyph,16,accent);icon.Margin=new Thickness(1,0,11,0);DockPanel.SetDock(icon,Dock.Left);
        row.Children.Add(icon);row.Children.Add(T(name,14,color));
        b.Content=row;return b;
    }
    void CalendarPanel(){
        if(liveMenu=="calendar"){CloseMenu();return;}
        var now=DateTime.Today;var content=new StackPanel();
        var head=T(now.ToString("MMMM yyyy",Spanish).ToUpper(Spanish),15,white,true);head.Margin=Gap(2,12);content.Children.Add(head);
        var dates=new UniformGrid{Columns=7};
        foreach(string letter in new[]{"L","M","X","J","V","S","D"}){
            var t=T(letter,12,muted,true);t.HorizontalAlignment=HorizontalAlignment.Center;dates.Children.Add(t);
        }
        var first=new DateTime(now.Year,now.Month,1);
        for(int i=0;i<((int)first.DayOfWeek+6)%7;i++)dates.Children.Add(new Border());
        for(int day=1;day<=DateTime.DaysInMonth(now.Year,now.Month);day++){
            var t=T(day.ToString(),13,day==now.Day?dark:white);t.HorizontalAlignment=HorizontalAlignment.Center;
            var card=Box(t,day==now.Day?accent:clear,6,8);card.Margin=new Thickness(2);dates.Children.Add(card);
        }
        content.Children.Add(dates);Pop("calendar",content,310,true);
    }
    internal void StartMenu(){
        if(liveMenu=="start"){CloseMenu();return;}
        var layout=new DockPanel();
        var title=Row(T("NexusDesk",21,white,true),IconBtn("Ajustes","\uE713",()=>{CloseMenu();Go(5);}),IconBtn("Cerrar menú","\uE8BB",CloseMenu));
        title.Margin=Gap(0,9);DockPanel.SetDock(title,Dock.Top);layout.Children.Add(title);
        var input=new TextBox{ToolTip="Busca aplicaciones, carpetas del perfil o ajustes",MaxLength=120,VerticalContentAlignment=VerticalAlignment.Center};
        input.Margin=Gap(0,12);DockPanel.SetDock(input,Dock.Top);layout.Children.Add(input);
        var bottom=Row(LineButton(profile.Name,"\uE77B",()=>Go(2)),IconBtn("Salir de NexusDesk","\uE7E8",()=>Win.Close(),"#FFB4AE"));
        bottom.Margin=Gap(10,0);DockPanel.SetDock(bottom,Dock.Bottom);layout.Children.Add(bottom);
        var results=new StackPanel();
        var scrollbox=new ScrollViewer{Content=results,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,MaxHeight=404};
        layout.Children.Add(scrollbox);Pop("start",layout,425);
        menuQuery=input;menuResults=results;
        Action redraw=()=>{
            var needle=input.Text.Trim();results.Children.Clear();
            Func<string,bool> match=s=>s.IndexOf(needle,StringComparison.CurrentCultureIgnoreCase)>=0;
            Action<string,string,Action> link=(name,glyph,open)=>{
                if(match(name))results.Children.Add(LineButton(name,glyph,open));
            };
            link("Explorador de archivos","\uE8B7",()=>OpenFiles(null));
            link("Aplicaciones","\uE71D",()=>Go(1));
            link("Añadir aplicación","\uE710",()=>Add(false));
            link("Notas rápidas","\uE70B",OpenNotes);
            link("Personalizar escritorio","\uE790",Customize);
            link("Ajustes","\uE713",()=>Go(5));
            if(needle.Length>0){
                link("Copias de seguridad","\uE81C",()=>Go(3));
                link("Diagnóstico","\uE9D9",()=>Go(4));
                link("Perfiles","\uE716",()=>Go(2));
            }
            var entries=profile.Items.Where(e=>match(e.Name+" "+e.Target)).OrderByDescending(e=>e.Star).ThenByDescending(e=>e.Last).ToArray();
            if(entries.Length>0){
                var label=T("MIS ACCESOS",11,muted,true);label.Margin=new Thickness(10,12,0,4);results.Children.Add(label);
                foreach(var e in entries)results.Children.Add(LineButton(e.Name,e.Folder?"\uE8B7":"\uE8A7",()=>Launch(e)));
            }
            if(results.Children.Count==0)results.Children.Add(T("Sin coincidencias",14,muted));
            scrollbox.ScrollToTop();
        };
        input.TextChanged+=delegate{redraw();};
        input.KeyDown+=delegate(object o,KeyEventArgs k){
            if(k.Key==Key.Enter){
                var b=results.Children.OfType<Button>().FirstOrDefault();
                if(b!=null)b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                k.Handled=true;
            }
        };
        redraw();input.Focus();
    }
    void DesktopMenu(Point pos){
        var list=new StackPanel();
        list.Children.Add(LineButton("Añadir aplicación","\uE710",()=>Add(false)));
        list.Children.Add(LineButton("Añadir carpeta","\uE8B7",()=>Add(true)));
        list.Children.Add(LineButton("Ordenar iconos","\uE8B3",()=>Change(()=>profile.ResetDesktop(),"Iconos ordenados")));
        list.Children.Add(LineButton("Actualizar","\uE72C",Refresh));
        list.Children.Add(LineButton("Personalizar","\uE790",Customize));
        list.Children.Add(LineButton(fullscreen?"Volver a ventana":"Pantalla completa","\uE740",()=>FullScreen(!fullscreen)));
        Pop("context",list,246);popup.VerticalAlignment=VerticalAlignment.Top;
        popup.Margin=new Thickness(Math.Max(5,Math.Min(pos.X,desk.ActualWidth-254)),Math.Max(5,Math.Min(pos.Y,desk.ActualHeight-273)),0,0);
    }
 }
}
