using System.Windows;
using System.Windows.Controls;

namespace Inventory.Desktop.Views.Components;

/// <summary>Keeps the selected item of a list in view, so a record opened from a task is not hidden below the fold.</summary>
public static class ScrollToSelected
{
    public static readonly DependencyProperty EnabledProperty =
        DependencyProperty.RegisterAttached("Enabled", typeof(bool), typeof(ScrollToSelected), new PropertyMetadata(false, OnChanged));

    public static bool GetEnabled(DependencyObject d) => (bool)d.GetValue(EnabledProperty);

    public static void SetEnabled(DependencyObject d, bool value) => d.SetValue(EnabledProperty, value);

    private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ListBox list)
        {
            return;
        }

        list.SelectionChanged -= OnSelectionChanged;
        if (e.NewValue is true)
        {
            list.SelectionChanged += OnSelectionChanged;
        }
    }

    private static void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { SelectedItem: { } item } list)
        {
            list.Dispatcher.BeginInvoke(() => list.ScrollIntoView(item), System.Windows.Threading.DispatcherPriority.Background);
        }
    }
}
