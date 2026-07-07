using TerraRun.Services;

namespace TerraRun.Pages;

public class CrashPage : ContentPage
{
    public CrashPage(string crashText)
    {
        Title = "Ошибка запуска";
        BackgroundColor = Colors.White;

        var title = new Label
        {
            Text = "Приложение упало при прошлом запуске",
            FontSize = 20,
            FontAttributes = FontAttributes.Bold,
            TextColor = Colors.Black
        };

        var errorLabel = new Label
        {
            Text = crashText,
            FontFamily = "monospace",
            FontSize = 12,
            TextColor = Colors.Black
        };

        var scrollView = new ScrollView
        {
            Content = errorLabel
        };

        var clearButton = new Button
        {
            Text = "Очистить ошибку и открыть вход",
            BackgroundColor = Colors.Orange,
            TextColor = Colors.White
        };

        clearButton.Clicked += (_, _) =>
        {
            CrashLogService.Clear();
            Application.Current?.OpenWindow(new Window(new AppShell()));
            Application.Current?.CloseWindow(Window);
        };

        var grid = new Grid
        {
            Padding = 20,
            RowDefinitions =
            {
                new RowDefinition(GridLength.Auto),
                new RowDefinition(GridLength.Star),
                new RowDefinition(GridLength.Auto)
            }
        };

        Grid.SetRow(title, 0);
        Grid.SetRow(scrollView, 1);
        Grid.SetRow(clearButton, 2);

        grid.Children.Add(title);
        grid.Children.Add(scrollView);
        grid.Children.Add(clearButton);

        Content = grid;
    }
}
