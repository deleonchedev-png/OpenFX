using System.Windows.Input;
using System.Windows.Media;
using System.Windows;
using OpenFX.Core.Entities;
using OpenFX.Presentation.Wpf.ViewModels;

namespace OpenFX.Presentation.Wpf.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private System.Windows.Point _dragStartPoint;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = _viewModel = viewModel;
        Loaded += OnLoaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeCommand.ExecuteAsync(null);
    }

    private void ServiceItemsListBox_OnPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragStartPoint = e.GetPosition(null);
    }

    private void ServiceItemsListBox_OnPreviewMouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        var currentPosition = e.GetPosition(null);
        var diff = _dragStartPoint - currentPosition;
        if (Math.Abs(diff.X) < SystemParameters.MinimumHorizontalDragDistance &&
            Math.Abs(diff.Y) < SystemParameters.MinimumVerticalDragDistance)
        {
            return;
        }

        if (sender is not System.Windows.Controls.ListBox listBox)
        {
            return;
        }

        var listBoxItem = FindAncestor<System.Windows.Controls.ListBoxItem>((DependencyObject)e.OriginalSource);
        if (listBoxItem?.DataContext is ServiceItem item)
        {
            DragDrop.DoDragDrop(listBox, item, System.Windows.DragDropEffects.Move);
        }
    }

    private void ServiceItemsListBox_OnDragOver(object sender, System.Windows.DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(typeof(ServiceItem)) ? System.Windows.DragDropEffects.Move : System.Windows.DragDropEffects.None;
        e.Handled = true;
    }

    private void ServiceItemsListBox_OnDrop(object sender, System.Windows.DragEventArgs e)
    {
        if (!e.Data.GetDataPresent(typeof(ServiceItem)) || sender is not System.Windows.Controls.ListBox listBox)
        {
            return;
        }

        var draggedItem = (ServiceItem)e.Data.GetData(typeof(ServiceItem))!;
        var targetContainer = FindAncestor<System.Windows.Controls.ListBoxItem>((DependencyObject)e.OriginalSource);
        var targetItem = targetContainer?.DataContext as ServiceItem;
        if (targetItem is null)
        {
            return;
        }

        var targetIndex = listBox.Items.IndexOf(targetItem);
        _viewModel.ReorderServiceItem(draggedItem, targetIndex);
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T typed)
            {
                return typed;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
