// Ventanas internas de NexusDesk. El lienzo pertenece a la aplicación, nunca al shell del sistema.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace NexusDesk {
 internal sealed partial class Shell {
    internal sealed class Frame {
        internal string Id,Title,Glyph;
        internal Border View;
        internal Button MaxButton;
        internal Thumb Grip;
        internal double X,Y,W,H,MinW,MinH;
        internal bool Full;
        internal Func<bool> OnClose;
        internal bool Visible {get{return View.Visibility==Visibility.Visible;}}
    }
    internal readonly Dictionary<string,Frame> frames=new Dictionary<string,Frame>();
    internal Grid surface;
    Grid panelGrid,desk;
    Canvas stage,iconsLayer;
    Border popup;
    Button startKey;
    StackPanel dock;
    TextBlock trayTime,trayDate,profileText,bigClock,bigDate;
    Border clockCard;
    DispatcherTimer clockTimer;
    bool fullscreen;
    int z;
    string liveMenu="";
    readonly HashSet<string> hiddenSet=new HashSet<string>();
    static string Embedded(string file) {
        using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file)){
            if(stream==null)throw new FileNotFoundException("Recurso integrado ausente.",file);
            using(var reader=new StreamReader(stream))return reader.ReadToEnd();
        }
    }
    internal void StartDesktop(bool full){
        if(surface!=null)return;
        Win.Title="NexusDesk Desktop";
        panelGrid=(Grid)Win.Content;
        Win.Content=null;
        panelGrid.SizeChanged+=delegate{Layout();};
        surface=new Grid{Background=BrushOf(dark),ClipToBounds=true};
        surface.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        surface.RowDefinitions.Add(new RowDefinition{Height=new GridLength(62)});
        desk=new Grid{ClipToBounds=true};
        surface.Children.Add(desk);
        clockCard=CreateClock();desk.Children.Add(clockCard);
        iconsLayer=new Canvas{Background=Brushes.Transparent,ClipToBounds=true};
        desk.Children.Add(iconsLayer);
        stage=new Canvas{ClipToBounds=true};desk.Children.Add(stage);
        popup=Box(null,"#FA101A2B",15,19);
        popup.BorderBrush=BrushOf("#4C9FB5CB");popup.BorderThickness=new Thickness(1);
        popup.VerticalAlignment=VerticalAlignment.Bottom;popup.Visibility=Visibility.Collapsed;
        desk.Children.Add(popup);
        var bar=Taskbar();Grid.SetRow(bar,1);surface.Children.Add(bar);
        Win.Content=surface;
        iconsLayer.MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
            if(e.OriginalSource==iconsLayer){CloseMenu();Keyboard.ClearFocus();Win.Focus();}
        };
        iconsLayer.MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
            if(e.OriginalSource==iconsLayer){DesktopMenu(e.GetPosition(desk));e.Handled=true;}
        };
        desk.SizeChanged+=delegate{
            foreach(Frame w in frames.Values)Place(w);
            DrawIcons();if(popup.Visibility==Visibility.Visible)CloseMenu();
        };
        Win.Deactivated+=delegate{CloseMenu();};
        Win.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs e){
            foreach(var f in frames.Values.ToArray()){
                if(f.OnClose!=null && !f.OnClose()){e.Cancel=true;return;}
            }
        };
        Win.Closed+=delegate{clockTimer.Stop();};
        clockTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
        clockTimer.Tick+=delegate{TickClock();};clockTimer.Start();
        RefreshDesktop();
        if(full)FullScreen(true);
        Win.ContentRendered+=delegate{DrawIcons();};
    }
    internal void FullScreen(bool turnOn){
        fullscreen=turnOn;
        Win.WindowState=WindowState.Normal;
        Win.WindowStyle=turnOn?WindowStyle.None:WindowStyle.SingleBorderWindow;
        Win.ResizeMode=turnOn?ResizeMode.NoResize:ResizeMode.CanResize;
        if(turnOn)Win.WindowState=WindowState.Maximized;
        if(surface!=null)DockButtons();
    }
    Frame TopFrame(){return frames.Values.Where(f=>f.Visible).OrderByDescending(f=>Panel.GetZIndex(f.View)).FirstOrDefault();}
    void FocusFrame(Frame f){
        CloseMenu();
        f.View.Visibility=Visibility.Visible;
        if(TopFrame()!=f || Panel.GetZIndex(f.View)<=0)Panel.SetZIndex(f.View,++z);
        foreach(var w in frames.Values)w.View.BorderBrush=BrushOf(w==f?"#779EBCCD":"#343F516B");
        Place(f);DockButtons();
    }
    void Place(Frame f){
        double width=stage.ActualWidth,height=stage.ActualHeight;
        if(width<1 || height<1)return;
        double w=f.Full?width:Math.Min(width,Math.Max(f.W,f.MinW));
        double h=f.Full?height:Math.Min(height,Math.Max(f.H,f.MinH));
        f.View.Width=w;f.View.Height=h;
        Canvas.SetLeft(f.View,f.Full?0:Math.Max(0,Math.Min(f.X,width-w)));
        Canvas.SetTop(f.View,f.Full?0:Math.Max(0,Math.Min(f.Y,height-h)));
        f.View.CornerRadius=new CornerRadius(f.Full?0:12);
        f.Grip.Visibility=f.Full?Visibility.Collapsed:Visibility.Visible;
        f.MaxButton.Content=I(f.Full?"\uE923":"\uE922",12,white);
        f.MaxButton.ToolTip=f.Full?"Restaurar":"Maximizar";
    }
    internal void Maximize(Frame f){f.Full=!f.Full;FocusFrame(f);}
    internal void Minimize(Frame f){f.View.Visibility=Visibility.Collapsed;CloseMenu();DockButtons();}
    internal void CloseFrame(Frame f){
        if(f.OnClose!=null && !f.OnClose())return;
        frames.Remove(f.Id);stage.Children.Remove(f.View);hiddenSet.Remove(f.Id);
        // The panel is reused. Release its previous logical parent before reopening it.
        if(f.Id=="panel")((Grid)f.View.Child).Children.Remove(panelGrid);
        if(f.Id=="files")explorer=null;
        var remaining=TopFrame();
        if(remaining!=null)FocusFrame(remaining);else DockButtons();
    }
    internal void ShowDesktop(){
        CloseMenu();
        if(TopFrame()!=null){
            hiddenSet.Clear();
            foreach(var w in frames.Values.Where(w=>w.Visible)){hiddenSet.Add(w.Id);w.View.Visibility=Visibility.Collapsed;}
        }else{
            foreach(string id in hiddenSet)if(frames.ContainsKey(id))frames[id].View.Visibility=Visibility.Visible;
            hiddenSet.Clear();
        }
        DockButtons();
    }
    internal Frame OpenFrame(string key,string title,string icon,FrameworkElement content,double width,double height,double minWidth,double minHeight){
        Frame f;
        if(frames.TryGetValue(key,out f)){FocusFrame(f);return f;}
        var grid=new Grid{ClipToBounds=true};
        grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(42)});
        grid.RowDefinitions.Add(new RowDefinition{Height=new GridLength(1,GridUnitType.Star)});
        f=new Frame{Id=key,Title=title,Glyph=icon,View=Box(grid,dark,0,12),MinW=minWidth,MinH=minHeight,
          W=width,H=height,X=Math.Max(0,(stage.ActualWidth-width)*.5+(frames.Count%3)*19),
          Y=Math.Max(0,(stage.ActualHeight-height)*.45+(frames.Count%3)*17)};
        f.View.BorderThickness=new Thickness(1);
        var stripe=new DockPanel{Background=Brushes.Transparent,Cursor=Cursors.SizeAll,LastChildFill=true};
        var logo=I(icon,17,accent);logo.Margin=new Thickness(14,0,11,0);DockPanel.SetDock(logo,Dock.Left);
        stripe.Children.Add(logo);stripe.Children.Add(T(title,13,white,true));
        stripe.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            if(e.ClickCount==2){stripe.ReleaseMouseCapture();Maximize(f);e.Handled=true;}
        };
        Point anchor=new Point();
        stripe.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
            if(!f.Full && e.ClickCount==1){anchor=e.GetPosition(f.View);stripe.CaptureMouse();}
        };
        stripe.MouseMove+=delegate(object sender,MouseEventArgs e){
            if(!stripe.IsMouseCaptured || f.Full)return;
            if(e.LeftButton!=MouseButtonState.Pressed){stripe.ReleaseMouseCapture();return;}
            var pos=e.GetPosition(stage);f.X=pos.X-anchor.X;f.Y=pos.Y-anchor.Y;Place(f);
        };
        stripe.MouseLeftButtonUp+=delegate{stripe.ReleaseMouseCapture();};
        var mini=IconBtn("Minimizar","\uE921",()=>Minimize(f));
        f.MaxButton=IconBtn("Maximizar o restaurar","\uE922",()=>Maximize(f));
        var exit=IconBtn("Cerrar ventana","\uE8BB",()=>CloseFrame(f),"#FFB7AC");
        foreach(var btn in new[]{mini,f.MaxButton,exit}){btn.Width=38;btn.Height=32;}
        var top=Row(stripe,mini,f.MaxButton,exit);top.Background=BrushOf("#172337");top.Height=40;
        grid.Children.Add(top);
        Grid.SetRow(content,1);grid.Children.Add(content);
        f.Grip=new Thumb{Cursor=Cursors.SizeNWSE,Width=20,Height=20,Opacity=0,
            HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Bottom};
        var gripIcon=I("\uE784",12,muted);gripIcon.IsHitTestVisible=false;
        gripIcon.HorizontalAlignment=HorizontalAlignment.Right;gripIcon.VerticalAlignment=VerticalAlignment.Bottom;
        gripIcon.Margin=new Thickness(0,0,3,3);Grid.SetRow(gripIcon,1);grid.Children.Add(gripIcon);
        f.Grip.DragDelta+=delegate(object o,DragDeltaEventArgs e){
            f.X=Canvas.GetLeft(f.View);f.Y=Canvas.GetTop(f.View);
            f.W=Math.Max(f.MinW,Math.Min(stage.ActualWidth-f.X,f.View.ActualWidth+e.HorizontalChange));
            f.H=Math.Max(f.MinH,Math.Min(stage.ActualHeight-f.Y,f.View.ActualHeight+e.VerticalChange));
            Place(f);
        };
        Grid.SetRow(f.Grip,1);grid.Children.Add(f.Grip);
        f.View.PreviewMouseDown+=delegate{if(TopFrame()!=f)FocusFrame(f);else CloseMenu();};
        stage.Children.Add(f.View);frames.Add(key,f);FocusFrame(f);return f;
    }
    internal void ShowPanel(){
        OpenFrame("panel","Panel de NexusDesk","\uE71D",panelGrid,1060,704,788,462);
    }
    bool DesktopKey(KeyEventArgs e){
        bool ctrl=Keyboard.Modifiers==ModifierKeys.Control;
        if(e.Key==Key.F11){FullScreen(!fullscreen);return true;}
        if(ctrl && e.Key==Key.Space){StartMenu();return true;}
        if(ctrl && e.Key==Key.E){OpenFiles(null);return true;}
        if(ctrl && e.Key==Key.D){ShowDesktop();return true;}
        if(e.Key==Key.F5){Refresh();if(explorer!=null)explorer.Reload();return true;}
        var w=TopFrame();
        if(ctrl && e.Key==Key.W && w!=null){CloseFrame(w);return true;}
        if(e.Key==Key.Escape){
            if(popup.Visibility==Visibility.Visible)CloseMenu();
            else if(w!=null)Minimize(w);
            else if(fullscreen)FullScreen(false);
            return true;
        }
        if(ctrl && (e.Key==Key.N || e.Key==Key.F))CloseMenu();
        return false;
    }
    void RefreshDesktop(){
        ApplyScene();TickClock();DrawIcons();DockButtons();
        profileText.Text=profile.Name;profileText.ToolTip="Perfiles · "+profile.Name;
        if(liveMenu!="")CloseMenu();
    }
 }
}
