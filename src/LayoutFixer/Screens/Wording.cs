using System.Windows;
using System.Windows.Markup;
using BusyGarden.Wpf;

namespace LayoutFixer.Screens;

/// <summary>The markup extension w:Text for windows that are made in code: the text changes together with the language.</summary>
internal static class Wording
{
    internal static T Say<T>(this T element, DependencyProperty property, string key) where T : DependencyObject
    {
        element.SetValue(property, new TextExtension(key).ProvideValue(new Place(element, property)));
        return element;
    }

    private sealed record Place(object TargetObject, object TargetProperty) : IServiceProvider, IProvideValueTarget
    {
        public object? GetService(Type service) => service == typeof(IProvideValueTarget) ? this : null;
    }
}
