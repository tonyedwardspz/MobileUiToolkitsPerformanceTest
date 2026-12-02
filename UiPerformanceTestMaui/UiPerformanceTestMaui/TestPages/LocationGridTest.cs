#nullable enable

using Microsoft.Maui.Layouts;
using UiPerformanceTestMaui.Utils;

namespace UiPerformanceTestMaui.TestPages;

public class LocationGridTest : LocationGridTestBasePage
{
    protected override string PageTitle => "Location Grid (MAUI Controls)";

    protected override ICollection<TestSpec> Tests => new List<TestSpec>
    {
        new("Generate Single Grid", "Generates a single grid that covers all rows and columns", 
            GenerateSingleScheduleGrid, PrepareTestEnvironment),
        new("Generate Grid layout", "Generate a VerticalStackLayout with one grid per data item", 
            GenerateScheduleGridLayout, PrepareTestEnvironment),
        new("Generate AbsoluteLayout", "Generate on AbsoluteLayout for all items", 
            GenerateScheduleAbsoluteLayout, PrepareTestEnvironment)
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

        // Store name label
        var storeNameLabel = new Label
        {
            Text = schedule.Store,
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

        // Create employee rows
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];

            // Avatar and name container
            var nameContainer = new HorizontalStackLayout
            {
                HeightRequest = rowHeight,
                Spacing = 12,
                Padding = new Thickness(12, 0, 4, 0),
                VerticalOptions = LayoutOptions.Fill,
                BackgroundColor = Colors.White
            };

            nameContainer.Children.Add(MauiSkiaExtensions.CreateMauiAvatarImage());

            // Employee name
            var nameLabel = new Label
            {
                Text = employee.Name,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black,
                VerticalOptions = LayoutOptions.Center,
                // Not Fill in either direction, so the label is not measured again when it is arranged.
                // A horizontal stack ignores the horizontal option when placing it.
                HorizontalOptions = LayoutOptions.Start,
                LineBreakMode = LineBreakMode.TailTruncation
            };
            nameContainer.Children.Add(nameLabel);
            grid.Add(nameContainer, 1, row + i);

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

    private static Label CreateLabel(string text) => new()
    {
        Text = text,
        FontSize = 13,
        TextColor = Colors.Black,
        VerticalOptions = LayoutOptions.Fill,
        HorizontalOptions = LayoutOptions.Fill,
        VerticalTextAlignment = TextAlignment.Center,
        HorizontalTextAlignment = TextAlignment.Center,
        BackgroundColor = Colors.White
    };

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
        var col1Width = availableWidth * 2.0 / 6.0; // Name container
        var col2Width = availableWidth * 1.0 / 6.0; // Start time
        var col3Width = availableWidth * 1.0 / 6.0; // End time



        // Store name label spanning all rows
        var storeNameLabel = new Label
        {
            Text = schedule.Store,
            FontSize = 14,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Black,
            VerticalTextAlignment = TextAlignment.Center,
            HorizontalTextAlignment = TextAlignment.Center,
            BackgroundColor = Colors.White,
            Padding = new Thickness(24, 0, 0, 0)
        };
        AddAtBounds(absoluteLayout, storeNameLabel, new Rect(1, positionY, col0Width, totalHeight));

        // Create employee rows
        var col1StartX = 1 + col0Width + 1; // Start after border, store name column and 1px spacer
        for (var i = 0; i < employeeCount; i++)
        {
            var employee = schedule.EmployeeSchedules[i];
            var rowY = positionY+i * (rowHeight + 1); // Account for 1px row spacing

            // Avatar and name container
            var nameContainer = new HorizontalStackLayout
            {
                HeightRequest = rowHeight,
                Spacing = 12,
                Padding = new Thickness(12, 0, 4, 0),
                VerticalOptions = LayoutOptions.Fill,
                BackgroundColor = Colors.White
            };

            nameContainer.Children.Add(MauiSkiaExtensions.CreateMauiAvatarImage());

            // Employee name
            var nameLabel = new Label
            {
                Text = employee.Name,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                TextColor = Colors.Black,
                VerticalOptions = LayoutOptions.Center,
                HorizontalOptions = LayoutOptions.Start,
                LineBreakMode = LineBreakMode.TailTruncation
            };
            nameContainer.Children.Add(nameLabel);

            AddAtBounds(absoluteLayout, nameContainer, new Rect(col1StartX, rowY, col1Width, rowHeight));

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
