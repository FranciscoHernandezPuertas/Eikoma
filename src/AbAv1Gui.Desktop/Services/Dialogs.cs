using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using SukiUI.Controls;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Diálogos nativos (ventanas SukiUI), como en Vine Orb.</summary>
public static class Dialogs
{
    /// <summary>Índice del botón pulsado, o -1 si se cierra la ventana.</summary>
    public static async Task<int> ChoiceAsync(Window owner, string title, string message, params string[] options)
    {
        var result = -1;
        var dialog = new SukiWindow
        {
            Title = title, Width = 520, SizeToContent = SizeToContent.Height, CanResize = false,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Spacing = 8 };
        for (var i = 0; i < options.Length; i++)
        {
            var index = i;
            var button = new Button { Content = options[i], MinWidth = 100 };
            if (i == 0) button.Classes.Add("Accent");
            button.Click += (_, _) => { result = index; dialog.Close(); };
            buttons.Children.Add(button);
        }
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20), Spacing = 18,
            Children = { new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap, FontSize = 14 }, buttons },
        };
        await dialog.ShowDialog(owner);
        return result;
    }
}
