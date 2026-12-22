using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

public sealed class StateDot : Border
{
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(string), typeof(StateDot), new PropertyMetadata(null, (sender,args) =>
        {
            var dot=(StateDot)sender;
            var token=args.NewValue switch
            {
                "On" or "Preference on" or "User preference allows access" or "Enabled at sign-in" => "GoodInk",
                "Disabled here" or "Off" or "Preference off" or "User preference denies access" => "ErrorInk",
                _ => null
            };
            if (token==null) dot.Background=Brushes.Gray;
            else dot.SetResourceReference(BackgroundProperty,token);
        }));

    public string? State { get => (string?)GetValue(StateProperty); set => SetValue(StateProperty,value); }

    public StateDot()
    {
        Width=Height=8;
        CornerRadius=new CornerRadius(4);
        Margin=new Thickness(0,0,6,0);
        VerticalAlignment=VerticalAlignment.Center;
        Background=Brushes.Gray;
    }
}
