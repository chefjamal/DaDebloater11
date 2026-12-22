using System.Windows;
using System.Windows.Controls;

namespace DaDebloater11;

// Two columns that each keep their own height. UniformGrid stretches every cell to the tallest one and leaves large gaps.
// Each group goes to the shorter column, so both end at about the same place.
public sealed class ColumnStack : Panel
{
    // Give each group the full line when there is too little room for readable labels.
    static int Columns(double width) => width < 610 ? 1 : 2;
    public double Gap { get; set; }
    static int Shorter(double[] heights, int columns) => columns == 2 && heights[1] < heights[0] ? 1 : 0;
    double Cell(double width, int columns) => (width-Gap*(columns-1))/columns;

    protected override Size MeasureOverride(Size available)
    {
        double[] heights = [0,0];
        int columns = Columns(available.Width);
        var cell = new Size(Cell(available.Width,columns),double.PositiveInfinity);
        for (int i=0;i<InternalChildren.Count;i++)
        {
            InternalChildren[i].Measure(cell);
            heights[Shorter(heights,columns)] += InternalChildren[i].DesiredSize.Height;
        }
        double width = double.IsInfinity(available.Width) ? InternalChildren.Cast<UIElement>().Select(c=>c.DesiredSize.Width).DefaultIfEmpty().Max()*2 : available.Width;
        return new Size(width,heights.Max());
    }

    protected override Size ArrangeOverride(Size final)
    {
        double[] tops = [0,0];
        int columns = Columns(final.Width);
        double cell = Cell(final.Width,columns);
        for (int i=0;i<InternalChildren.Count;i++)
        {
            var child = InternalChildren[i];
            int column = Shorter(tops,columns);
            child.Arrange(new Rect(column*(cell+Gap),tops[column],cell,child.DesiredSize.Height));
            tops[column] += child.DesiredSize.Height;
        }
        return final;
    }
}
