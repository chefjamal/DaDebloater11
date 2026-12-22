using System.Windows;
using System.Windows.Media;

namespace DaDebloater11;

// The last minute as a line over a soft area. It fills from the right, one step for each reading.
public sealed class TrendChart : FrameworkElement
{
    const int Steps=30;
    static DependencyProperty Color(string name)=>DependencyProperty.Register(name,typeof(Brush),typeof(TrendChart),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender));
    public static readonly DependencyProperty LineProperty=Color(nameof(Line)),AreaProperty=Color(nameof(Area)),RuleProperty=Color(nameof(Rule));
    public Brush? Line { get=>(Brush?)GetValue(LineProperty); set=>SetValue(LineProperty,value); }
    public Brush? Area { get=>(Brush?)GetValue(AreaProperty); set=>SetValue(AreaProperty,value); }
    public Brush? Rule { get=>(Brush?)GetValue(RuleProperty); set=>SetValue(RuleProperty,value); }
    double[] values=[];
    double low,high=1;

    public void Show(double[] readings,double from,double to)
    {
        (values,low,high)=(readings,from,Math.Max(to,from+1));
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext draw)
    {
        double width=ActualWidth,height=ActualHeight;
        if(width<=0 || height<=4) return;
        var rule=new Pen(Rule,1);
        for(int i=0;i<=3;i++) { double y=Math.Round((height-1)*i/3)+.5; draw.DrawLine(rule,new Point(0,y),new Point(width,y)); }
        if(values.Length<2) return;
        double step=width/(Steps-1),left=width-step*(values.Length-1);
        var points=values.Select((v,i)=>new Point(left+i*step,2+(height-4)*(1-Math.Clamp((v-low)/(high-low),0,1)))).ToArray();
        StreamGeometry Shape(bool closed)
        {
            var shape=new StreamGeometry();
            using(var pen=shape.Open())
            {
                pen.BeginFigure(closed ? new Point(left,height) : points[0],closed,closed);
                pen.PolyLineTo(closed ? [..points,new Point(width,height)] : points[1..],!closed,true);
            }
            shape.Freeze();
            return shape;
        }
        draw.DrawGeometry(Area,null,Shape(true));
        draw.DrawGeometry(null,new Pen(Line,2) { LineJoin=PenLineJoin.Round },Shape(false));
    }
}
