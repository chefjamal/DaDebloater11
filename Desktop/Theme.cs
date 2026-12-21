using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

// Helpers so code-built elements follow the theme tokens in MainWindow.xaml and switch with the theme.
static class Theme
{
    public static TextBlock Muted(TextBlock text)
    {
        text.SetResourceReference(TextBlock.ForegroundProperty,"Muted");
        return text;
    }
}
