using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace AbAv1Gui.Desktop.Services;

/// <summary>Texto traducido en XAML: <c>{l:Tr queue.start}</c>. Se actualiza al cambiar de idioma.</summary>
public sealed class TrExtension : MarkupExtension
{
    public TrExtension() { }
    public TrExtension(string key) => Key = key;

    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider) =>
        new Binding(nameof(LocalizerEntry.Value)) { Source = Localizer.Instance.GetEntry(Key), Mode = BindingMode.OneWay };
}
