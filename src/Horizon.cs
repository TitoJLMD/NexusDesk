using System;
using System.Windows;
using System.Windows.Media;

namespace NexusDesk {
 // Local vector artwork. The same geometry is reused between the desktop and previews.
 internal static class Horizon {
    static readonly string[][] colors={
      new[]{"05132D","163561","427395","8ED4C5","FCDBA2","FFECC2","48748B","285270","153950","0B2439","061629","7CEBCC"},
      new[]{"120C30","382563","825994","F79E8D","FFDF97","FFF5D6","92547C","644576","37345B","211F40","130E2A","FC93BA"},
      new[]{"040E26","122445","173F65","507491","94B4C8","E5FAFF","315370","223E5B","132945","0B1A34","051025","57DED9"}
    };
    static readonly ImageSource[] cache=new ImageSource[3];
    static Color C(string s){return (Color)ColorConverter.ConvertFromString("#"+s);}
    static SolidColorBrush B(string s){var b=new SolidColorBrush(C(s));b.Freeze();return b;}
    static Brush Band(string[] p,int[] stops,double[] offset){
        var brush=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(0,1)};
        for(int i=0;i<stops.Length;i++)brush.GradientStops.Add(new GradientStop(C(p[stops[i]]),offset[i]));
        return brush;
    }
    static Point Pt(double x,double y){return new Point(x,y);}
    static void Ground(DrawingContext dc,Brush b,Point[] pts){
        var g=new StreamGeometry();
        using(var pen=g.Open()){
            pen.BeginFigure(pts[0],true,true);
            for(int k=1;k<pts.Length;k++)pen.LineTo(pts[k],true,false);
        }
        g.Freeze();dc.DrawGeometry(b,null,g);
    }
    static void Pine(StreamGeometryContext pen,double x,double y,double height,double lean){
        pen.BeginFigure(Pt(x+lean,y-height),true,true);
        for(int i=1;i<=5;i++){
            double w=height*(.024*i+.016);
            pen.LineTo(Pt(x-w+lean*(5-i)*.2,y-height*(1-.196*i)),true,false);
            pen.LineTo(Pt(x-w*.4,y-height*(1-.196*i+.045)),true,false);
        }
        pen.LineTo(Pt(x,y+1),true,false);
        for(int i=5;i>=1;i--){
            double w=height*(.024*i+.016);
            pen.LineTo(Pt(x+w*.4,y-height*(1-.196*i+.045)),true,false);
            pen.LineTo(Pt(x+w+lean*(5-i)*.2,y-height*(1-.196*i)),true,false);
        }
    }
    public static Brush View(int id){
        if(id<0 || id>=3)id=0;
        if(cache[id]==null)cache[id]=Paint(id);
        return new ImageBrush(cache[id]){Stretch=Stretch.UniformToFill,AlignmentY=AlignmentY.Center};
    }
    static ImageSource Paint(int id){
        var p=colors[id];var rnd=new Random(7919);var group=new DrawingGroup();
        const int sunX=1000;double sunY=id==2?317:443;
        using(var dc=group.Open()){
            dc.DrawRectangle(Band(p,new[]{0,1,2,3,4},new[]{0,.35,.64,.84,1}),null,new Rect(0,0,1600,646));
            var glow=new RadialGradientBrush(C("89"+p[5]),C("00"+p[5]));
            dc.DrawEllipse(glow,null,Pt(sunX,sunY),400,280);
            var stars=new[]{B("60E2F5FF"),B("9FF5FFFF"),B("DAFFFFFF")};
            for(int i=0;i<460;i++){
                double x=rnd.NextDouble()*1600,y=rnd.NextDouble()*435,s=.3+rnd.NextDouble()*.95;
                dc.DrawEllipse(stars[rnd.Next(3)],null,Pt(x,y),s,s);
                if(i%37==0){dc.DrawEllipse(stars[0],null,Pt(x,y),.55,5);dc.DrawEllipse(stars[0],null,Pt(x,y),4,.55);}
            }
            if(id!=1){
                for(int i=0;i<3;i++){
                    var ribbon=new StreamGeometry();
                    using(var path=ribbon.Open()){
                        path.BeginFigure(Pt(-100,-50),true,true);
                        path.BezierTo(Pt(310,80+50*i),Pt(320,485-90*i),Pt(800,264-40*i),true,false);
                        path.BezierTo(Pt(1030,140),Pt(1370,20+i*90),Pt(1750,155+i*20),true,false);
                        path.LineTo(Pt(1750,-60),true,false);
                    }
                    var fade=new LinearGradientBrush(C("00"+p[11]),C((id==2?"43":"1A")+p[11]),76);
                    fade.GradientStops.Add(new GradientStop(C("00"+p[11]),.45));
                    dc.DrawGeometry(fade,null,ribbon);
                }
            }
            dc.DrawEllipse(glow,null,Pt(sunX,sunY),166,166);
            dc.DrawEllipse(B(p[5]),null,Pt(sunX,sunY),id==2?54:68,id==2?54:68);
            Brush cloud=B("28FFF6D3");
            for(int i=0;i<18;i++){
                double x=rnd.Next(360,1620),y=rnd.Next(403,550);
                Ground(dc,cloud,new[]{Pt(x-118,y),Pt(x,y-rnd.Next(2,8)),Pt(x+120,y+2)});
            }
            // Receding ridges on the far side of the water.
            for(int layer=0;layer<4;layer++){
                var points=new Point[203];double drift=0;
                for(int i=0;i<=200;i++){
                    double x=8*i;drift=.81*drift+(rnd.NextDouble()-.5)*13;
                    double high=Math.Abs(1000-x)*(.26+.02*layer);
                    double y=560+layer*41-high+Math.Sin(x*.014+layer*1.62)*36+18*Math.Sin(x*.031+layer*2.7)+drift;
                    points[i]=Pt(x,Math.Min(642,y));
                }
                points[201]=Pt(1600,645);points[202]=Pt(0,645);
                Ground(dc,B(p[6+layer]),points);
            }
            dc.DrawRectangle(Band(p,new[]{3,2,1,0},new[]{0,.28,.79,1}),null,new Rect(0,642,1600,358));
            var shine=new RadialGradientBrush(C("92"+p[5]),C("00"+p[5]));
            dc.DrawEllipse(shine,null,Pt(sunX,650),215,200);
            var ripples=new[]{B("40"+p[5]),B("95"+p[5]),B("43"+p[2]),B("35"+p[0])};
            for(int i=0;i<1400;i++){
                int y=643+rnd.Next(342),span=20+(y-643)/3;
                double x=i%3==0?sunX+rnd.Next(-span,span):rnd.Next(1600);
                int k=Math.Abs(x-sunX)<span?rnd.Next(2):2+rnd.Next(2);
                dc.DrawRectangle(ripples[k],null,new Rect(x-rnd.Next(15),y,rnd.Next(3,56),rnd.NextDouble()*1.8+.35));
            }
            for(int layer=0;layer<3;layer++){
                for(int side=0;side<2;side++){
                    double edge=(side==0?905:517)-layer*(side==0?164:83);
                    double baseY=685+layer*92+side*20;
                    var pts=new Point[163];var trees=new StreamGeometry();
                    using(var t=trees.Open()){
                        for(int i=0;i<=160;i++){
                            double u=i/160d,x=side==0?edge*u:1600-edge*u;
                            double height=(1-u)*(137+layer*39+40*Math.Sin(x*.018+layer)+16*Math.Sin(x*.05));
                            double y=baseY-height;
                            pts[i]=Pt(x,y);
                            Pine(t,x,y+5,(8+(1-u)*rnd.Next(30,75+layer*49))*Math.Min(1,14*(1-u)),rnd.Next(-2,3));
                        }
                    }
                    pts[161]=Pt(side==0?0:1600,baseY+9);pts[162]=pts[0];
                    var ink=B(p[layer+8]);Ground(dc,ink,pts);dc.DrawGeometry(ink,null,trees);
                }
            }
            Ground(dc,B(p[10]),new[]{Pt(0,764),Pt(280,850),Pt(600,924),Pt(720,952),Pt(1250,922),Pt(1600,837),Pt(1600,1000),Pt(0,1000)});
            var shade=new LinearGradientBrush(C("68020719"),C("00020719"),0);
            shade.GradientStops.Add(new GradientStop(C("00020719"),.47));shade.GradientStops.Add(new GradientStop(C("35020719"),1));
            dc.DrawRectangle(shade,null,new Rect(0,0,1600,1000));
        }
        group.ClipGeometry=new RectangleGeometry(new Rect(0,0,1600,1000));
        var image=new DrawingImage(group);image.Freeze();return image;
    }
 }
}
