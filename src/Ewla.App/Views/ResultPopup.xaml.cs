using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Ewla.Core.Providers;

namespace Ewla.App.Views;

public partial class ResultPopup : Window
{
    private readonly ResponseModel _response;
    private readonly string _originalText;

    public ResultPopup(ResponseModel response, string originalText)
    {
        InitializeComponent();
        _response = response;
        _originalText = originalText;

        TitleText.Text = response.Title;
        BodyText.Text = response.Body;

        foreach (var action in response.Actions)
        {
            switch (action.Kind)
            {
                case ActionKind.ExpandDetail:
                    DetailExpander.Visibility = Visibility.Visible;
                    DetailText.Text = action.Payload;
                    break;
                case ActionKind.Copy:
                    var copyBtn = new Button
                    {
                        Content = action.Label,
                        Style = (Style)FindResource("ActionBtn"),
                        Tag = action.Payload ?? response.Body,
                    };
                    copyBtn.Click += CopyButton_Click;
                    ButtonPanel.Children.Add(copyBtn);
                    break;
                case ActionKind.OpenUrl:
                    var searchBtn = new Button
                    {
                        Content = action.Label,
                        Style = (Style)FindResource("ActionBtn"),
                        Tag = action.Payload,
                    };
                    searchBtn.Click += SearchButton_Click;
                    ButtonPanel.Children.Add(searchBtn);
                    break;
            }
        }

        var dismissBtn = new Button
        {
            Content = "Dismiss",
            Style = (Style)FindResource("ActionBtn"),
        };
        dismissBtn.Click += (_, _) => Close();
        ButtonPanel.Children.Add(dismissBtn);
    }

    public void ShowNearCursor(double screenX, double screenY)
    {
        var screenWidth = SystemParameters.PrimaryScreenWidth;
        var screenHeight = SystemParameters.PrimaryScreenHeight;

        Left = screenX + Width + 20 > screenWidth
            ? screenX - Width - 10
            : screenX + 10;

        Top = screenY + 300 > screenHeight
            ? screenY - 300
            : screenY + 10;

        Show();
        Activate();
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string text)
        {
            Clipboard.SetText(text);
        }
    }

    private void SearchButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is string url)
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
    }
}
