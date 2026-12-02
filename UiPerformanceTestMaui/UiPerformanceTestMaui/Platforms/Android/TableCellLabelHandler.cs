using Android.Views;
using AndroidX.AppCompat.Widget;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using LayoutAlignment = Microsoft.Maui.Primitives.LayoutAlignment;

namespace UiPerformanceTestMaui.Utils;

/// <summary>
/// Android handler for <see cref="TableCellLabel"/>: a plain <see cref="AppCompatTextView"/> with a short
/// property mapper that is not chained to the view-level one.
/// </summary>
public class TableCellLabelHandler : LabelHandler
{
    private static readonly IPropertyMapper<ILabel, ILabelHandler> CellMapper =
        new PropertyMapper<ILabel, ILabelHandler>
        {
            [nameof(ILabel.Text)] = MapText,
            [nameof(ITextStyle.TextColor)] = MapTextColor,
            [nameof(ITextStyle.Font)] = MapFont,
            [nameof(ITextAlignment.HorizontalTextAlignment)] = MapHorizontalTextAlignment,
            [nameof(ITextAlignment.VerticalTextAlignment)] = MapVerticalTextAlignment,
            [nameof(ILabel.Padding)] = MapPadding,
            [nameof(Label.LineBreakMode)] = static (handler, label) => Label.MapLineBreakMode(handler, (Label)label),
            [nameof(ILabel.Background)] = static (handler, label) => handler.PlatformView.UpdateBackground(label.Background),
        };

    // Pixel size of the last exact measure, or -1 when the last measure was not exact.
    private int _exactWidth = -1;
    private int _exactHeight = -1;

    public TableCellLabelHandler() : base(CellMapper)
    {
    }

    // Not MauiTextView: that reports every layout back to managed code, which a cell has no use for.
    protected override AppCompatTextView CreatePlatformView() => new(Context);

    public override Size GetDesiredSize(double widthConstraint, double heightConstraint)
    {
        var cell = VirtualView;
        var width = cell.Width >= 0 ? cell.Width : widthConstraint;
        var height = cell.Height >= 0 ? cell.Height : heightConstraint;

        if (cell.HorizontalLayoutAlignment != LayoutAlignment.Fill
            || cell.VerticalLayoutAlignment != LayoutAlignment.Fill
            || !double.IsFinite(width)
            || !double.IsFinite(height))
        {
            _exactWidth = _exactHeight = -1;
            return base.GetDesiredSize(widthConstraint, heightConstraint);
        }

        // The cell fills the space it is offered, so measure the text at that size straight away. A TextView
        // places its text using its measured size, which is why the standard handler measures a second time
        // when it arranges.
        _exactWidth = (int)Context.ToPixels(width);
        _exactHeight = (int)Context.ToPixels(height);
        PlatformView.Measure(_exactWidth | (int)MeasureSpecMode.Exactly, _exactHeight | (int)MeasureSpecMode.Exactly);
        return new Size(width, height);
    }

    public override void PlatformArrange(Rect frame)
    {
        // Anything other than "already measured at exactly this size, left to right" takes the standard path,
        // which measures again and mirrors for right-to-left.
        if (frame.Width < 0
            || frame.Height < 0
            || (int)Context.ToPixels(frame.Width) != _exactWidth
            || (int)Context.ToPixels(frame.Height) != _exactHeight
            || VirtualView.FlowDirection == FlowDirection.RightToLeft)
        {
            base.PlatformArrange(frame);
            return;
        }

        var (left, top, right, bottom) = Context.ToPixels(frame);
        PlatformView.Layout(left, top, right, bottom);
        Invoke(nameof(IView.Frame), frame);
    }
}
