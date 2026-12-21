using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DaDebloater11;

public sealed class StateDot : Border
{
    static readonly Brush Active = new SolidColorBrush(Color.FromRgb(32,196,108));
    static readonly Brush Inactive = new SolidColorBrush(Color.FromRgb(244,68,82));
    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State), typeof(string), typeof(StateDot), new PropertyMetadata(null,
            (sender,args) => ((StateDot)sender).Background = args.NewValue switch
            {
                "On" or "Preference on" or "User preference allows access" or "Enabled at sign-in" => Active,
                "Disabled here" or "Off" or "Preference off" or "User preference denies access" => Inactive,
                _ => Brushes.Gray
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
