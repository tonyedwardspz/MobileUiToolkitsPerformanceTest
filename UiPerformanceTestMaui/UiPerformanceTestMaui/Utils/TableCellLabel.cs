namespace UiPerformanceTestMaui.Utils;

/// <summary>
/// A <see cref="Label"/> for the cells of a dense table. On Android it has its own handler, which applies only
/// the properties a cell uses and measures the text once, at the cell's size. Other platforms use the standard
/// label handler.
/// </summary>
/// <remarks>
/// The app's implicit <see cref="Label"/> style does not apply to this subclass, so set
/// <see cref="Label.FontFamily"/> on it. On Android only plain text, text colour, font, text alignment, padding,
/// line break mode, background and <see cref="Icon"/> are applied; anything else set on the label is ignored.
/// </remarks>
public class TableCellLabel : Label
{
    /// <summary>
    /// Whether this platform's handler draws <see cref="Icon"/> inside the label's own native view. Where it
    /// does not, show the image with a separate <see cref="Image"/>.
    /// </summary>
    public static bool DrawsIcon { get; } = OperatingSystem.IsAndroid();

    /// <summary>Image file name of an icon drawn before the text, vertically centred. Read once.</summary>
    public string? Icon { get; init; }

    /// <summary>Width and height of <see cref="Icon"/>.</summary>
    public double IconSize { get; init; } = 24;

    /// <summary>Space between <see cref="Icon"/> and the text.</summary>
    public double IconSpacing { get; init; }
}
