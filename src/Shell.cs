using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Globalization;
using Microsoft.Win32;

namespace NexusDesk {
 internal sealed partial class Shell {
    internal readonly Window Win;
    readonly Store store;
    readonly StackPanel body,nav,actions;
    readonly ScrollViewer scroll;
    readonly string[] labels={"Inicio","Aplicaciones","Perfiles","Copias","Diagnóstico","Ajustes"};
    readonly string[] icons={"\uE80F","\uE71D","\uE716","\uE81C","\uE9D9","\uE713"};
    const string muted="#9AADC7", white="#F0F5FE", dark="#0C1320", soft="#1F2B3F", panel="#131E2D",clear="Transparent";
    string accent {get{return store.Data.Purple?"#C2AAFF":"#66E5C2";}}
    string tint {get{return store.Data.Purple?"#32284E":"#153836";}}
    Profile profile {get{return store.Data.Current;}}
    int page;
    TextBox search;
    StackPanel listing;
    string query="";
    bool starred;
    UniformGrid tiles;
    void Layout() {
        bool small=Win.ActualHeight<635 || (surface!=null && (panelGrid.ActualHeight<600 || panelGrid.ActualWidth<850));
        Get<StackPanel>("Brand").Margin=new Thickness(9,0,0,small?14:36);
        Get<DockPanel>("Sidebar").Margin=new Thickness(15,small?15:24,15,small?11:18);
        Get<TextBlock>("Foot").Visibility=small?Visibility.Collapsed:Visibility.Visible;
        foreach(var h in nav.Children.OfType<TextBlock>())h.Visibility=small?Visibility.Collapsed:Visibility.Visible;
        foreach(var b in nav.Children.OfType<Button>())b.Height=small?40:44;
        if(tiles!=null){
            tiles.Columns=(surface==null?Win.ActualWidth:panelGrid.ActualWidth)<970?2:3;
            ((Border)body.Children[0]).Height=Win.ActualHeight<700?169:192;
        }
    }
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int val,int size);
    T Get<T>(string name) where T:class{return (T)Win.FindName(name);}
    static Brush BrushOf(string hex){return (Brush)new BrushConverter().ConvertFromString(hex);}
    static Thickness Gap(double top, double bottom){return new Thickness(0,top,0,bottom);}
    static TextBlock T(string text,double size=14,string color=white,bool bold=false) {
        return new TextBlock{Text=text,FontSize=size,Foreground=BrushOf(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,
          TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center};
    }
    static TextBlock I(string glyph,int size,string color) {
        var t=T(glyph,size,color);t.FontFamily=new FontFamily("Segoe MDL2 Assets");t.HorizontalAlignment=HorizontalAlignment.Center;return t;
    }
    static Border Box(UIElement child,string bg=panel,int padding=16,int radius=13){
        return new Border{Background=BrushOf(bg),CornerRadius=new CornerRadius(radius),Padding=new Thickness(padding),Child=child};
    }
    static DockPanel Row(UIElement first,params UIElement[] buttons){
        var row=new DockPanel{VerticalAlignment=VerticalAlignment.Center};
        for(int i=buttons.Length-1;i>=0;i--){DockPanel.SetDock(buttons[i],Dock.Right);row.Children.Add(buttons[i]);}
        row.Children.Add(first);return row;
    }
    static StackPanel Lines(string title,string note,bool wrap=false){
        var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
        stack.Children.Add(T(title,15,white,true));
        var text=T(note,13,muted);text.Margin=Gap(4,0);text.ToolTip=note;
        if(wrap)text.TextWrapping=TextWrapping.Wrap;
        stack.Children.Add(text);return stack;
    }
    void Safe(Action action){
        try{action();}catch(Exception ex){Log.Error(ex);Status("Operación cancelada");Warn(ex.Message);Refresh();}
    }
    Button Btn(string label,Action act,string icon="",bool primary=false,bool subtle=false){
        var b=new Button{Background=BrushOf(primary?accent:subtle?clear:soft),Foreground=BrushOf(primary?dark:white),Margin=new Thickness(6,0,0,0)};
        AutomationProperties.SetName(b,label);
        if(icon=="") b.Content=label;
        else {
            var stack=new StackPanel{Orientation=Orientation.Horizontal};
            var symbol=I(icon,15,primary?dark:muted);symbol.Margin=new Thickness(0,0,8,0);
            stack.Children.Add(symbol);stack.Children.Add(T(label,14,primary?dark:white,true));b.Content=stack;
        }
        b.Click+=delegate{Safe(act);};return b;
    }
    Button IconBtn(string label,string icon,Action act,string color=muted){
        var b=Btn(label,act,"",false,true);b.Content=I(icon,16,color);b.Padding=new Thickness(7);
        b.ToolTip=label;b.Margin=new Thickness(1,0,0,0);b.MinWidth=32;return b;
    }
    void Heading(string title,Button extra=null){
        var t=T(title,18,white,true);
        var r=extra==null?Row(t):Row(t,extra);r.Margin=Gap(18,11);body.Children.Add(r);
    }
    void Status(string text){
        var t=Get<TextBlock>("Status");t.Text=text;t.ToolTip=text;
    }
    void Warn(string msg){MessageBox.Show(Win,msg,"NexusDesk",MessageBoxButton.OK,MessageBoxImage.Information);}
    bool Confirm(string msg){return MessageBox.Show(Win,msg,"NexusDesk",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)==MessageBoxResult.Yes;}
    string Prompt(string title,string label,string value="",int limit=52){
        var p=new StackPanel{Margin=new Thickness(24)};
        var dlg=new Window{Owner=Win,Title=title,Background=BrushOf(dark),WindowStartupLocation=WindowStartupLocation.CenterOwner,
            ResizeMode=ResizeMode.NoResize,Width=470,SizeToContent=SizeToContent.Height,Content=p,ShowInTaskbar=false,
            FontFamily=Win.FontFamily,FontSize=14,Resources=Win.Resources};
        var description=T(label,15,white,true);description.TextWrapping=TextWrapping.Wrap;p.Children.Add(description);
        var field=new TextBox{Text=value,MaxLength=limit,Margin=Gap(14,22)};p.Children.Add(field);
        var ok=Btn("Aceptar",()=>dlg.DialogResult=true,"",true);ok.IsDefault=true;
        var cancel=Btn("Cancelar",()=>dlg.DialogResult=false);cancel.IsCancel=true;
        p.Children.Add(Row(new Border(),cancel,ok));
        dlg.Loaded+=delegate{field.Focus();field.SelectAll();};
        return dlg.ShowDialog()==true?field.Text.Trim():null;
    }
    internal Shell(Store state){
        store=state;
        using(var xml=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))
            Win=(Window)XamlReader.Load(xml);
        var area=SystemParameters.WorkArea;
        Win.MinHeight=Math.Min(540,area.Height);Win.MinWidth=Math.Min(790,area.Width);
        Win.Height=Math.Min(760,area.Height);Win.Width=Math.Min(1120,area.Width);
        Win.SourceInitialized+=delegate{
          try{int on=1;DwmSetWindowAttribute(new WindowInteropHelper(Win).Handle,20,ref on,4);}catch(Exception){}
        };
        using(var ico=Assembly.GetExecutingAssembly().GetManifestResourceStream("NexusDesk.ico"))
            Win.Icon=BitmapFrame.Create(ico,BitmapCreateOptions.None,BitmapCacheOption.OnLoad);
        nav=Get<StackPanel>("Nav");body=Get<StackPanel>("Body");actions=Get<StackPanel>("Actions");scroll=Get<ScrollViewer>("Scroll");
        Get<Button>("User").Click+=delegate{Go(2);};
        Win.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(surface!=null && DesktopKey(e)){e.Handled=true;return;}
            if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.F){Go(1);search.Focus();search.SelectAll();e.Handled=true;}
            else if(Keyboard.Modifiers==ModifierKeys.Control && e.Key==Key.N){Safe(()=>Add(false));e.Handled=true;}
            else if(e.Key==Key.F5){Refresh();e.Handled=true;}
            else if(e.Key==Key.Escape && page!=0){Go(0);e.Handled=true;}
        };
        Win.DragOver+=delegate(object sender,DragEventArgs e){e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        Win.Drop+=delegate(object sender,DragEventArgs e){
            if(e.Data.GetDataPresent(DataFormats.FileDrop))Safe(()=>Dropped((string[])e.Data.GetData(DataFormats.FileDrop)));
        };
        Win.SizeChanged+=delegate{Layout();};
        Win.ContentRendered+=FirstShown;
        Go(0);Status(store.Notice==""?"Listo para abrir tus aplicaciones":store.Notice);
    }
    void FirstShown(object s,EventArgs e){
        Win.ContentRendered-=FirstShown;
        var first=profile.Items.FirstOrDefault(i=>Store.Same(i.Target,profile.First));
        if(first!=null)Safe(()=>Launch(first,true));
    }
    internal void Go(int index){
        page=index;Refresh();scroll.ScrollToTop();
        if(surface!=null)ShowPanel();
    }
    internal void Refresh(){
        nav.Children.Clear();actions.Children.Clear();body.Children.Clear();tiles=null;
        Get<TextBlock>("Username").Text=profile.Name;
        var letter=Get<TextBlock>("Initial");letter.Text=StringInfo.GetNextTextElement(profile.Name).ToUpperInvariant();
        letter.Foreground=BrushOf(accent);Get<Border>("Avatar").Background=BrushOf(tint);
        Get<System.Windows.Shapes.Path>("Logo").Fill=BrushOf(accent);Get<System.Windows.Shapes.Ellipse>("Dot").Fill=BrushOf(accent);
        Get<TextBlock>("Disk").Text=Health.SystemUsage(store.Root);
        Get<TextBlock>("TitleText").Text=labels[page];
        for(int i=0;i<labels.Length;i++){
            int k=i;
            if(i==0 || i==3){
                var section=T(i==0?"MI ESPACIO":"HERRAMIENTAS",11,"#8197B5",true);
                section.Margin=new Thickness(13,i==0?0:25,0,12);nav.Children.Add(section);
            }
            bool selected=page==i;
            var b=Btn(labels[i],()=>Go(k),icons[i],false,true);
            b.Margin=Gap(0,4);b.Height=44;b.HorizontalContentAlignment=HorizontalAlignment.Left;
            foreach(TextBlock t in ((StackPanel)b.Content).Children)t.Foreground=BrushOf(selected?accent:"#BBCBE1");
            ((StackPanel)b.Content).Children[0].SetValue(FrameworkElement.MarginProperty,new Thickness(0,0,13,0));
            if(selected)b.Background=BrushOf(tint);nav.Children.Add(b);
        }
        switch(page){case 0:Home();break;case 1:Library();break;case 2:Profiles();break;case 3:Backups();break;case 4:Diagnostics();break;case 5:Settings();break;}
        Layout();
        if(surface!=null)RefreshDesktop();
    }
 }
}
