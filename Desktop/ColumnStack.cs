using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

// Two columns that each keep their own height. UniformGrid stretches every cell to the tallest one and leaves large gaps.
public sealed class ColumnStack : Panel
{
    // Give each group the full line when there is too little room for readable labels.
    static int Columns(double width) => width < 610 ? 1 : 2;

    protected override Size MeasureOverride(Size available)
    {
        double[] heights = [0,0];
        int columns = Columns(available.Width);
        var cell = new Size(available.Width/columns,double.PositiveInfinity);
        for (int i=0;i<InternalChildren.Count;i++)
        {
            InternalChildren[i].Measure(cell);
            heights[i%columns] += InternalChildren[i].DesiredSize.Height;
        }
        double width = double.IsInfinity(available.Width) ? InternalChildren.Cast<UIElement>().Select(c=>c.DesiredSize.Width).DefaultIfEmpty().Max()*2 : available.Width;
        return new Size(width,heights.Max());
    }

    protected override Size ArrangeOverride(Size final)
    {
        double[] tops = [0,0];
        int columns = Columns(final.Width);
        for (int i=0;i<InternalChildren.Count;i++)
        {
            var child = InternalChildren[i];
            child.Arrange(new Rect(i%columns*final.Width/columns,tops[i%columns],final.Width/columns,child.DesiredSize.Height));
            tops[i%columns] += child.DesiredSize.Height;
        }
        return final;
    }
}
