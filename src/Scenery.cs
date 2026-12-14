using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace NexusDesk {
 // A resolution-independent landscape drawn locally, including stars, hills and pines.
 internal static class Scenery {
    static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
    static Brush B(string s){return new SolidColorBrush(C(s));}
    static DrawingVisual paint;
    static void Shape(DrawingContext dc,Brush fill,params Point[] vertices) {
       var g=new StreamGeometry();
       using(var v=g.Open()) {v.BeginFigure(vertices[0],true,true);for(int i=1;i<vertices.Length;i++) v.LineTo(vertices[i],true,false);}
       g.Freeze();dc.DrawGeometry(fill,null,g);
    }
    static Point P(double x,double y){return new Point(x,y);}
    static readonly ImageSource[] cache=new ImageSource[2];
    static readonly double[] widths=new double[2];
    public static Brush Sky(bool violet,double ratio){
      int id=violet?1:0;
      double xscale=Math.Round(900d/230/Math.Max(1.5,ratio),1);
      if(cache[id]==null || widths[id]!=xscale) {
       widths[id]=xscale;
       paint=new DrawingVisual();
       var r=new Random(84);
       using(var dc=paint.RenderOpen()) {
        dc.PushClip(new RectangleGeometry(new Rect(0,0,900,230)));
        var sky=new LinearGradientBrush(C(violet?"312355":"10324F"),C(violet?"FFAD9F":"8BF2CF"),90);
        sky.GradientStops.Add(new GradientStop(C(violet?"8A70BC":"247F94"),0.48));
        dc.DrawRectangle(sky,null,new Rect(0,0,900,230));
        for(int i=0;i<112;i++){
            double x=r.Next(280,899),y=r.Next(1,113),s=r.NextDouble()*.94;
            dc.DrawEllipse(B("ACFFFFFF"),null,P(x,y),s,s);
        }
        var halo=new RadialGradientBrush(C("70FFFBB2"),C("00FFF9DA"));
        dc.DrawEllipse(halo,null,P(667,78),108*xscale,108);
        dc.DrawEllipse(B(violet?"FFEDDB":"E6FFF0"),null,P(667,78),35*xscale,35);
        for(int i=0;i<5;i++){
            double x=r.Next(440,880),y=r.Next(75,111);
            Shape(dc,B("47F7FFFF"),P(x-70,y),P(x,y-2),P(x+60,y));
        }
        Shape(dc,B(violet?"84669E":"589EAA"),P(200,165),P(455,79),P(482,86),P(521,62),P(584,94),P(609,89),P(657,125),P(732,88),P(755,96),P(830,61),P(900,88),P(900,230),P(200,230));
        Shape(dc,B(violet?"5F507F":"34768B"),P(200,99),P(321,65),P(480,116),P(510,111),P(585,139),P(626,124),P(713,149),P(825,80),P(900,102),P(900,235),P(200,235));
        Shape(dc,B(violet?"443E74":"205370"),P(200,90),P(439,78),P(532,130),P(552,125),P(622,161),P(722,128),P(744,129),P(845,72),P(900,68),P(900,230),P(200,230));
        dc.DrawRectangle(new LinearGradientBrush(C(violet?"CB86A3":"7AD4C9"),C(violet?"544572":"21516E"),90),null,new Rect(0,158,900,72));
        for(int i=0;i<100;i++){
            double y=r.Next(159,228),x=665+(r.NextDouble()-.5)*((y-155)*2+18);
            dc.DrawRectangle(B("62FFFACD"),null,new Rect(x,y,r.Next(2,23),.8));
        }
        for(int layer=0;layer<3;layer++){
          Brush ink=B((violet?new[]{"3F355D","292749","191B32"}:new[]{"194861","103148","0B2032"})[layer]);
          for(int x=0;x<930;x+=4){
            double d=Math.Abs(x-660);
            double y=183+layer*48-d*(.15+layer*.09)+5*Math.Sin(x*.042+layer);
            if(y<265 && d>22+layer*30){
              double edge=Math.Min(1,(d-22-layer*30)/68);
              double shore=170+layer*29+Math.Sin(x*.065)*1.6;
              y=Math.Min(y,shore);
              dc.DrawRectangle(ink,null,new Rect(x,y,4.2,Math.Max(0,shore-y+1.9)));
              double h=(5+r.NextDouble()*16)*(1+layer*(.17+d/340))*edge;
              if(layer==2 && (x==820 || x==848 || x==452))h*=1.55;
              for(int j=0;j<4;j++){
                double w=h*(.09+.045*j),t=y-h+j*h*.19;
                Shape(dc,ink,P(x,t),P(x-w,t+h*.47),P(x+w,t+h*.47));
              }
            }
          }
        }
        var shade=new LinearGradientBrush(C(violet?"221C39":"102133"),C("00112233"),0);
        shade.GradientStops.Add(new GradientStop(C(violet?"ED2A2244":"EB132B3F"),.29));
        shade.GradientStops.Add(new GradientStop(C("00112233"),.67));
        dc.DrawRectangle(shade,null,new Rect(0,0,900,230));
        dc.Pop();
       }
       var group=new DrawingGroup();using(var ctx=group.Open())ctx.DrawDrawing(paint.Drawing);
       group.ClipGeometry=new RectangleGeometry(new Rect(0,0,900,230));
       var picture=new DrawingImage(group);picture.Freeze();cache[id]=picture;paint=null;
      }
      return new ImageBrush(cache[id]){Stretch=Stretch.Fill};
    }
 }
}
