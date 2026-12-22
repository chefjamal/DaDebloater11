using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace DaDebloater11;

public enum LookScene { Shell, Apps, Scrollbar, Center, Search, TaskView, Recommended, Battery, Snap, Extensions, Hidden, Pointer, Sticky, NumLock, Game, History, Outlook, LongPath, Blur, Verbose }

// A small drawing of what a setting does. It shows the state Windows is in now, so it changes with the switch.
public sealed class LookPicture : FrameworkElement
{
    const double W=104,H=62;
    static DependencyProperty Brushed(string name)=>DependencyProperty.Register(name,typeof(Brush),typeof(LookPicture),new FrameworkPropertyMetadata(null,FrameworkPropertyMetadataOptions.AffectsRender));
    // Follow the theme of the window.
    static readonly DependencyProperty Back=Brushed("Back"),Part=Brushed("Part"),Line=Brushed("Line"),Mark=Brushed("Mark"),Soft=Brushed("Soft"),Text=Brushed("Text");
    readonly LookScene scene;
    readonly bool on;

    public LookPicture(LookScene scene,bool on)
    {
        this.scene=scene;
        this.on=on;
        Width=W;
        Height=H;
        SnapsToDevicePixels=true;
        foreach(var (part,key) in new[]{(Back,"Canvas"),(Part,"Hover"),(Line,"Muted"),(Mark,"Accent"),(Soft,"AccentSoft"),(Text,"Ink")}) SetResourceReference(part,key);
    }

    static readonly Brush Night=Frozen(0x20,0x22,0x28),Day=Frozen(0xF4,0xF6,0xF9),Sky=Frozen(0x3E,0x6E,0xB8),Sun=Frozen(0xF2,0xB8,0x4B);
    static SolidColorBrush Frozen(byte r,byte g,byte b) { var brush=new SolidColorBrush(Color.FromRgb(r,g,b)); brush.Freeze(); return brush; }

    protected override void OnRender(DrawingContext d)
    {
        Brush back=(Brush)GetValue(Back),part=(Brush)GetValue(Part),line=(Brush)GetValue(Line),mark=(Brush)GetValue(Mark),soft=(Brush)GetValue(Soft),ink=(Brush)GetValue(Text);
        void Box(double x,double y,double w,double h,Brush? fill,double round=2,Brush? edge=null)=>d.DrawRoundedRectangle(fill,edge==null ? null : new Pen(edge,1),new Rect(x,y,w,h),round,round);
        void Say(string text,double x,double y,double size,Brush color,bool icon=false)
        {
            var words=new FormattedText(text,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(icon ? "Segoe Fluent Icons" : "Segoe UI Semibold"),size,color,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(words,new Point(x,y));
        }
        void Pointer(double x,double y,double opacity)
        {
            var shape=new StreamGeometry();
            using(var g=shape.Open()) { g.BeginFigure(new(x,y),true,true); g.PolyLineTo([new(x,y+13),new(x+3.4,y+10),new(x+5.6,y+14.6),new(x+7.8,y+13.6),new(x+5.7,y+9.2),new(x+9.6,y+9)],true,true); }
            d.PushOpacity(opacity);
            d.DrawGeometry(ink,new Pen(back,.8),shape);
            d.Pop();
        }
        void Window(double x,double y,double w,double h,Brush fill,Brush detail)
        {
            Box(x,y,w,h,fill,3,line);
            Box(x+5,y+4.5,w*.3,2.5,detail,1);
            for(double at=y+13;at<y+h-5;at+=6) Box(x+5,at,w*(at%12<6 ? .62 : .45),2.5,detail,1);
        }
        // Taskbar with the icons in the middle, unless told otherwise.
        double Taskbar(bool center,int icons,Brush bar,Brush icon)
        {
            Box(1,H-15,W-2,14,bar,3);
            double start=center ? W/2-icons*5 : 7;
            for(int i=0;i<icons;i++) Box(start+i*10,H-11.5,7,7,i==0 ? mark : icon,2);
            return start;
        }

        d.PushClip(new RectangleGeometry(new Rect(0,0,W,H),9,9));
        d.DrawRectangle(back,null,new Rect(0,0,W,H));
        switch(scene)
        {
            case LookScene.Shell:
                d.DrawRectangle(Sky,null,new Rect(0,0,W,H));
                Box(30,8,44,34,on ? Night : Day,4);
                for(int i=0;i<8;i++) Box(36+i%4*9,14+i/4*10,6,6,i%3==0 ? mark : line,2);
                Taskbar(true,4,on ? Night : Day,line);
                break;
            case LookScene.Apps:
                d.DrawRectangle(Sky,null,new Rect(0,0,W,H));
                Window(16,8,72,46,on ? Night : Day,line);
                break;
            case LookScene.Scrollbar:
                Window(12,7,80,48,part,line);
                if(on) { Box(84,14,5,36,back,2); Box(84,17,5,15,mark,2); } else Box(88,18,1.5,13,line,1);
                break;
            case LookScene.Center:
                Window(24,7,56,32,part,line);
                Taskbar(on,4,part,line);
                break;
            case LookScene.Search:
                Taskbar(true,4,part,line);
                if(on) { Box(39,8,26,26,soft,8,mark); Say(Icons.Search,45,13.5,14,mark,true); } else Say(Icons.Search,45,13.5,14,part,true);
                break;
            case LookScene.TaskView:
                Taskbar(true,4,part,line);
                foreach(var (x,y) in new[]{(26d,6d),(55,6),(26,24),(55,24)}) Box(x,y,23,14,on ? soft : null,2,on ? mark : part);
                break;
            case LookScene.Recommended:
                Box(22,4,60,54,part,5,line);
                for(int i=0;i<10;i++) Box(29+i%5*9.8,10+i/5*9,6,6,line,2);
                if(on) for(int i=0;i<4;i++) { Box(29+i%2*24,33+i/2*10,6,6,mark,2); Box(37+i%2*24,35+i/2*10,13,2.5,mark,1); }
                break;
            case LookScene.Battery:
                Box(18,22,30,17,null,4,ink); Box(49,27,3,7,ink,1); Box(20.5,24.5,20,12,mark,2);
                if(on) Say("80%",59,22,13,ink);
                break;
            case LookScene.Snap:
                if(on) { Window(4,5,47,52,part,line); Window(53,5,47,52,part,line); Box(4,5,47,52,null,3,mark); }
                else { Window(10,6,50,34,part,line); Window(40,20,54,36,part,line); }
                break;
            case LookScene.Extensions:
                Box(12,17,22,28,part,3,line); Box(16,24,14,2.5,mark,1); Box(16,30,14,2.5,line,1); Box(16,36,9,2.5,line,1);
                Say("photo",41,22,12.5,ink);
                if(on) Say(".jpg",74,22,12.5,mark);
                break;
            case LookScene.Hidden:
                foreach(int i in new[]{0,1,2})
                {
                    if(i==1 && !on) continue;
                    d.PushOpacity(i==1 ? .45 : 1);
                    Box(11+i*29,18,11,6,Sun,2); Box(11+i*29,21,24,18,Sun,2);
                    d.Pop();
                    Box(14+i*29,45,18,2.5,i==1 ? mark : line,1);
                }
                break;
            case LookScene.Pointer:
                // Even steps without acceleration, growing steps with it.
                var stops=on ? new[]{12d,20,33,54,80} : [12,29,46,63,80];
                for(int i=0;i<stops.Length;i++) Pointer(stops[i],24,i==stops.Length-1 ? 1 : .22+i*.12);
                d.DrawLine(new Pen(on ? mark : line,1.5) { DashStyle=DashStyles.Dot },new(12,48),new(90,48));
                break;
            case LookScene.Sticky:
                Box(12,19,34,24,on ? soft : part,5,on ? mark : line); Say("Shift",16.5,23.5,11,on ? mark : ink);
                Say(on ? Icons.Right : "+",on ? 50 : 50.5,on ? 26 : 21,on ? 9 : 13,line,on);
                Box(64,19,26,24,part,5,line); Say("A",73,22.5,12,ink);
                break;
            case LookScene.NumLock:
                for(int i=0;i<9;i++) { Box(14+i%3*15,8+i/3*16,13,14,part,3,line); if(on) Say((7+i%3-i/3*3).ToString(CultureInfo.InvariantCulture),18+i%3*15,8.5+i/3*16,10,ink); }
                d.DrawEllipse(on ? mark : part,new Pen(line,1),new(75,19),4,4); Say("Num",67,27,11.5,on ? ink : line);
                break;
            case LookScene.Game:
                Box(30,9,44,44,on ? soft : part,12,on ? mark : line); Say(Icons.Game,40,19,24,on ? mark : line,true);
                break;
            case LookScene.History:
                Box(12,8,80,14,part,7,line); Say(Icons.Search,18,10,10,line,true);
                if(on) for(int i=0;i<3;i++) { Say(Icons.History,17,27+i*10,8,mark,true); Box(29,30+i*10,46-i*9,2.5,line,1); }
                break;
            case LookScene.Outlook:
                Window(12,7,80,48,part,line);
                if(!on) { Box(62,11,24,9,soft,4.5,mark); d.DrawEllipse(mark,null,new(80.5,15.5),2.8,2.8); }
                break;
            case LookScene.LongPath:
                for(int i=0;i<4;i++) { Box(10+i*8,8+i*12,9,4,Sun,1); Box(10+i*8,10+i*12,14,8,Sun,1); Box(28+i*8,13+i*12,34,2.5,i==3 ? mark : line,1); }
                break;
            case LookScene.Blur:
                d.DrawRectangle(Sky,null,new Rect(0,0,W,H));
                d.DrawEllipse(Sun,null,new(82,14),7,7);
                var hill=Geometry.Parse("M0,50 L26,28 L46,46 L70,24 L104,52 L104,62 L0,62 Z");
                d.DrawGeometry(Night,null,hill);
                d.DrawEllipse(Day,null,new(52,26),8,8); Box(34,40,36,8,Day,4);
                break;
            default:
                Say(Icons.Sync,14,22,16,mark,true);
                Box(40,17,48,2.5,ink,1); Box(40,25,38,2.5,line,1); Box(40,33,44,2.5,line,1); Box(40,41,28,2.5,line,1);
                break;
        }
        d.Pop();
        d.DrawRoundedRectangle(null,new Pen(part,1),new Rect(.5,.5,W-1,H-1),9,9);
    }
}
