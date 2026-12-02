namespace UiPerformanceTestMaui.Utils;

/// <summary>
/// A <see cref="Label"/> for the cells of a dense table. On Android it has its own handler, which applies only
/// the properties a cell uses and measures the text once, at the cell's size. Other platforms use the standard
/// label handler.
/// </summary>
/// <remarks>
/// The app's implicit <see cref="Label"/> style does not apply to this subclass, so set
/// <see cref="Label.FontFamily"/> on it. On Android only plain text, text colour, font, text alignment, padding,
/// line break mode and background are applied; anything else set on the label is ignored.
/// </remarks>
public class TableCellLabel : Label
{
}
