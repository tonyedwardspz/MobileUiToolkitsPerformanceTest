#nullable enable

using Microsoft.Maui.Layouts;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

public class LocationGridTest : LocationGridTestBasePage
{
    private const double AvatarSize = 24;
    private const double AvatarInset = 12;
    private const double AvatarSpacing = 12;
    // Where the name text starts in its cell when the avatar is a separate image over the label's padding.
    private const double NameTextInset = AvatarInset + AvatarSize + AvatarSpacing;

    protected override string PageTitle => "Location Grid (MAUI Controls)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate Single Grid", "Generates a single grid that covers all rows and columns", 
            GenerateSingleScheduleGrid, PrepareTestEnvironment),
        new("Generate Grid layout", "Generate a VerticalStackLayout with one grid per data item", 
            GenerateScheduleGridLayout, PrepareTestEnvironment),
        new("Generate AbsoluteLayout", "Generate on AbsoluteLayout for all items", 
            GenerateScheduleAbsoluteLayout, PrepareTestEnvironment),
        new("Generate CollectionView", "Generates a virtualized CollectionView with one item per store; only the visible stores are built",
            GenerateScheduleCollectionView, PrepareTestEnvironment)
    };

    private Task GenerateSingleScheduleGrid()
    {
        CreateAndAddViewToPage(GenerateSingleGrid);
        return Task.CompletedTask;
    }


    private Task GenerateScheduleGridLayout()
    {
        CreateAndAddViewToPage(GenerateGridLayout);
        return Task.CompletedTask;
    }

    private Task GenerateScheduleAbsoluteLayout()
    {
        CreateAndAddViewToPage(GenerateAbsoluteLayout);
        return Task.CompletedTask;
    }

    private Task GenerateScheduleCollectionView()
    {
        CreateAndAddViewToPage(GenerateCollectionView);
        return Task.CompletedTask;
    }

    private View GenerateSingleGrid()
    {
        var grid = CreateGrid();
        grid.RowDefinitions = CreateRowDefinitions(Schedule!.Sum(s => s.EmployeeSchedules.Count), RowHeight);
        var row = 0;
        foreach (var schedule in Schedule!)
        {
            GenerateEmployeeRows(grid, schedule, row, RowHeight);
            row += schedule.EmployeeSchedules.Count;
        }

        return new ScrollView { Content = grid};
    }

    private View GenerateGridLayout()
    {
        var layout = new VerticalStackLayout();
        foreach (var schedule in Schedule!)
        {
            var grid = GenerateScheduleGrid(schedule);
            // Adjacent grids share one border line, as rows do in a single grid.
            if (layout.Children.Count > 0)
                grid.Padding = new Thickness(1, 0, 1, 1);
            layout.Children.Add(grid);
        }

        return new ScrollView { Content = layout };
    }

    private View GenerateAbsoluteLayout()
    {
        var totalWidth = Width > 0 ? Width : 400d;
        var absoluteLayout = new AbsoluteLayout
        {
            WidthRequest = totalWidth,
            BackgroundColor = Colors.LightGray // Match Grid background
        };
        // 1px outer border, like the grid padding.
        var positionY = 1;
        foreach (var schedule in Schedule!)
        {
            var height = AddEmployeeAbsoluteLayoutRow(absoluteLayout,positionY, schedule, RowHeight, totalWidth);
            if (height > 0) 
                positionY += height + 1;
        }

        absoluteLayout.HeightRequest = positionY;

        return new ScrollView { Content = absoluteLayout };
    }

    private View GenerateCollectionView()
    {
        var collectionView = new CollectionView
        {
            ItemsSource = Schedule,
            ItemTemplate = new StoreCellTemplateSelector()
        };

        // The 1px top line. Each cell draws the lines to its left, right and below.
        return new Grid
        {
            Padding = new Thickness(0, 1, 0, 0),
            Background = Brush.LightGray,
            Children = { collectionView }
        };
    }

    // One template per employee count, so a recycled cell always has exactly the rows its next store needs.
    private sealed class StoreCellTemplateSelector : DataTemplateSelector
    {
        private readonly Dictionary<int, DataTemplate> _templates = new();

        protected override DataTemplate OnSelectTemplate(object item, BindableObject container)
        {
            var rowCount = ((LocationsScheduleVm)item).EmployeeSchedules.Count;
            if (!_templates.TryGetValue(rowCount, out var template))
            {
                template = new DataTemplate(() => CreateStoreCell(rowCount));
                _templates[rowCount] = template;
            }

            return template;
        }
    }

    // A store's grid with empty labels. The texts are assigned when the list gives the cell its store, which
    // is cheaper than a binding per label and lets a recycled cell be reused as it is.
    private static Grid CreateStoreCell(int rowCount)
    {
        var grid = CreateGrid();
        grid.Padding = new Thickness(1, 0, 1, 1);
        grid.RowDefinitions = CreateRowDefinitions(rowCount, RowHeight);

        var names = new Label[rowCount];
        var startTimes = new Label[rowCount];
        var endTimes = new Label[rowCount];
        for (var i = 0; i < rowCount; i++)
        {
            names[i] = AddNameCell(grid, string.Empty, i);

            grid.Add(startTimes[i] = CreateLabel(string.Empty), 2, i);
            grid.Add(endTimes[i] = CreateLabel(string.Empty), 3, i);
        }

        var store = CreateStoreLabel(string.Empty);
        grid.AddWithSpan(store, 0, 0, Math.Max(rowCount, 1));

        grid.BindingContextChanged += (_, _) =>
        {
            if (grid.BindingContext is not LocationsScheduleVm schedule)
                return;

            store.Text = schedule.Store;
            for (var i = 0; i < names.Length; i++)
            {
                var employee = schedule.EmployeeSchedules[i];
                names[i].Text = employee.Name;
                startTimes[i].Text = employee.StartTime;
                endTimes[i].Text = employee.EndTime;
            }
        };

        return grid;
    }

    public static Grid GenerateScheduleGrid(LocationsScheduleVm schedule)
    {
        // Clear existing content
        var rowHeight = RowHeight;
        var grid = CreateGrid();
        grid.RowDefinitions = CreateRowDefinitions(schedule.EmployeeSchedules.Count, rowHeight);
        GenerateEmployeeRows(grid, schedule, 0, rowHeight);

        return grid;
    }

    // Built once and assigned: every RowDefinitions.Add makes the grid walk all the definitions added so far.
    private static RowDefinitionCollection CreateRowDefinitions(int count, int rowHeight)
    {
        var height = new GridLength(rowHeight, GridUnitType.Absolute);
        var rows = new RowDefinition[count];
        for (var i = 0; i < count; i++)
            rows[i] = new RowDefinition(height);

        return new RowDefinitionCollection(rows);
    }

    /// <summary>
    /// Adds one store's rows to <paramref name="grid"/>, starting at <paramref name="row"/>.
    /// The grid's row definitions must already cover them.
    /// </summary>
    public static void GenerateEmployeeRows(Grid grid, LocationsScheduleVm schedule, int row, int rowHeight)
    {
        var employeeCount = schedule.EmployeeSchedules.Count;

        var storeNameLabel = CreateStoreLabel(schedule.Store);

        // Create employee rows
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];

            AddNameCell(grid, employee.Name, row + i);

            // Start time
            var startTimeLabel = CreateLabel(employee.StartTime);
            startTimeLabel.HeightRequest = rowHeight;
            grid.Add(startTimeLabel, 2, row + i);

            // End time
            var endTimeLabel = CreateLabel(employee.EndTime);
            endTimeLabel.HeightRequest = rowHeight;
            grid.Add(endTimeLabel, 3, row + i);
        }

        grid.AddWithSpan(storeNameLabel, row, 0, employeeCount);
    }

    // Cells are TableCellLabel, which the implicit Label style does not reach, so each sets its font family.
    private static Label CreateStoreLabel(string text) => new TableCellLabel
    {
        Text = text,
        FontFamily = MauiSkiaExtensions.RegularFontAlias,
        FontSize = 14,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.Black,
        VerticalOptions = LayoutOptions.Fill,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalTextAlignment = TextAlignment.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        BackgroundColor = Colors.White,
        Padding = new Thickness(24, 0, 0, 0)
    };

    private static Label CreateLabel(string text) => new TableCellLabel
    {
        Text = text,
        FontFamily = MauiSkiaExtensions.RegularFontAlias,
        FontSize = 13,
        TextColor = Colors.Black,
        VerticalOptions = LayoutOptions.Fill,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalTextAlignment = TextAlignment.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        BackgroundColor = Colors.White
    };

    // The name cell has no container: this label fills the cell and paints its background. On Android the label
    // draws the avatar itself; elsewhere AddNameCell puts an image over the label's left padding. A long name is
    // cut at the cell edge.
    private static Label CreateNameLabel(string name) => new TableCellLabel
    {
        Text = name,
        FontFamily = MauiSkiaExtensions.RegularFontAlias,
        FontSize = 13,
        FontAttributes = FontAttributes.Bold,
        TextColor = Colors.Black,
        VerticalTextAlignment = TextAlignment.Center,
        LineBreakMode = LineBreakMode.NoWrap,
        BackgroundColor = Colors.White,
        Icon = MauiSkiaExtensions.NoPhotoFileName,
        IconSize = AvatarSize,
        IconSpacing = AvatarSpacing,
        Padding = new Thickness(TableCellLabel.DrawsIcon ? AvatarInset : NameTextInset, 0, 0, 0)
    };

    private static Label AddNameCell(Grid grid, string name, int row)
    {
        var label = CreateNameLabel(name);
        grid.Add(label, 1, row);
        if (!TableCellLabel.DrawsIcon)
        {
            var avatar = MauiSkiaExtensions.CreateMauiAvatarImage(size: AvatarSize);
            avatar.HorizontalOptions = LayoutOptions.Start;
            avatar.Margin = new Thickness(AvatarInset, 0, 0, 0);
            grid.Add(avatar, 1, row);
        }

        return label;
    }

    // Sets the explicit size along with the bounds: with both width and height explicit, a Label is measured
    // once at its final size instead of being measured again when it is arranged.
    private static void AddAtBounds(AbsoluteLayout absoluteLayout, View view, Rect bounds)
    {
        view.WidthRequest = bounds.Width;
        view.HeightRequest = bounds.Height;
        AbsoluteLayout.SetLayoutFlags(view, AbsoluteLayoutFlags.None);
        AbsoluteLayout.SetLayoutBounds(view, bounds);
        absoluteLayout.Children.Add(view);
    }

    public static int AddEmployeeAbsoluteLayoutRow(AbsoluteLayout absoluteLayout,
        int positionY,
        LocationsScheduleVm schedule, int rowHeight,
        double totalWidth)
    {
        var employeeCount = schedule.EmployeeSchedules.Count;
        if (employeeCount == 0)
            return 0;

        var totalHeight = employeeCount * rowHeight + (employeeCount - 1); // Add spacing between rows

        // Column proportions: 2:2:1:1 (total = 6)
        // Account for 1px spacing between columns (3 spacers)
        var availableWidth = totalWidth - 2 - 3; // Subtract 1px border on each side and column spacers
        var col0Width = availableWidth * 2.0 / 6.0; // Store name
        var col1Width = availableWidth * 2.0 / 6.0; // Name and avatar
        var col2Width = availableWidth * 1.0 / 6.0; // Start time
        var col3Width = availableWidth * 1.0 / 6.0; // End time



        // Store name label spanning all rows
        var storeNameLabel = CreateStoreLabel(schedule.Store);
        AddAtBounds(absoluteLayout, storeNameLabel, new Rect(1, positionY, col0Width, totalHeight));

        // Create employee rows
        var col1StartX = 1 + col0Width + 1; // Start after border, store name column and 1px spacer
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            var rowY = positionY+i * (rowHeight + 1); // Account for 1px row spacing

            // Employee name; the avatar is a separate image where the cell does not draw it
            AddAtBounds(absoluteLayout, CreateNameLabel(employee.Name),
                new Rect(col1StartX, rowY, col1Width, rowHeight));
            if (!TableCellLabel.DrawsIcon)
            {
                AddAtBounds(absoluteLayout, MauiSkiaExtensions.CreateMauiAvatarImage(size: AvatarSize),
                    new Rect(col1StartX + AvatarInset, rowY + (rowHeight - AvatarSize) / 2, AvatarSize, AvatarSize));
            }

            // Start time
            var col2StartX = col1StartX + col1Width + 1; // Add 1px column spacer
            AddAtBounds(absoluteLayout, CreateLabel(employee.StartTime),
                new Rect(col2StartX, rowY, col2Width, rowHeight));

            // End time
            var col3StartX = col2StartX + col2Width + 1; // Add 1px column spacer
            AddAtBounds(absoluteLayout, CreateLabel(employee.EndTime),
                new Rect(col3StartX, rowY, col3Width, rowHeight));
        }

        return totalHeight;
    }
}
