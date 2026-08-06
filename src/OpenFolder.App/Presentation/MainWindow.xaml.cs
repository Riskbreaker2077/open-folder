using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using OpenFolder.Core.Files;

namespace OpenFolder.App.Presentation;

public partial class MainWindow : Window
{
    private Action? cancelCopy;

    public MainWindow(MainViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        InitializeComponent();
        ViewModel = viewModel;
        DataContext = viewModel;
    }

    public MainViewModel ViewModel { get; }

    public event EventHandler? ServiceToggleRequested;

    public static string[] ExtractDroppedPaths(IDataObject data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return data.GetDataPresent(DataFormats.FileDrop) &&
            data.GetData(DataFormats.FileDrop) is string[] paths
                ? paths.Where(path =>
                    File.Exists(path) || Directory.Exists(path)).ToArray()
                : [];
    }

    public static bool HasNameConflict(
        IEnumerable<string> existingNames,
        string candidateName)
    {
        ArgumentNullException.ThrowIfNull(existingNames);
        ArgumentException.ThrowIfNullOrWhiteSpace(candidateName);
        return existingNames.Contains(candidateName, StringComparer.OrdinalIgnoreCase);
    }

    private async void OnLoaded(object sender, RoutedEventArgs eventArgs)
    {
        await ViewModel.RefreshAsync();
    }

    private void OnToggleService(object sender, RoutedEventArgs eventArgs)
    {
        ServiceToggleRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnShowGuide(object sender, RoutedEventArgs eventArgs)
    {
        var guide = new GuideWindow(notice: null, remainingAutomaticShows: -1)
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
        };
        _ = guide.ShowDialog();
    }

    private void OnCopyAddress(object sender, RoutedEventArgs eventArgs)
    {
        if (sender is Button { Tag: Uri address })
        {
            Clipboard.SetText(address.AbsoluteUri);
        }
    }

    private async void OnSaveAlias(object sender, RoutedEventArgs eventArgs)
    {
        _ = await ViewModel.SaveAliasAsync();
    }

    /// <summary>
    /// Folds the alias to lower case as it is typed. The rewrite happens on
    /// the box itself, not only through the binding, because assigning a
    /// different value to the source would send the caret back to the start.
    /// </summary>
    private void OnAliasTextChanged(object sender, TextChangedEventArgs eventArgs)
    {
        if (sender is not TextBox box)
        {
            return;
        }

        string folded = box.Text.ToLowerInvariant();
        if (folded == box.Text)
        {
            return;
        }

        int caret = box.CaretIndex;
        box.Text = folded;
        box.CaretIndex = caret;
    }

    private async void OnNavigateUp(object sender, RoutedEventArgs eventArgs)
    {
        await ViewModel.NavigateUpAsync();
    }

    private async void OnItemDoubleClick(
        object sender,
        MouseButtonEventArgs eventArgs)
    {
        if (FileList.SelectedItem is FileItem item)
        {
            await ViewModel.NavigateAsync(item);
        }
    }

    private async void OnCreateFolder(object sender, RoutedEventArgs eventArgs)
    {
        string? name = PromptForText(
            "Nueva carpeta",
            "Nombre de la carpeta:",
            "Nueva carpeta");
        if (name is not null)
        {
            await ViewModel.CreateFolderAsync(name);
        }
    }

    private async void OnAddFiles(object sender, RoutedEventArgs eventArgs)
    {
        var dialog = new OpenFileDialog
        {
            Multiselect = true,
            Title = "Agregar archivos a Open Folder",
        };
        if (dialog.ShowDialog(this) == true)
        {
            await CopyPathsAsync(dialog.FileNames);
        }
    }

    private void OnDragOver(object sender, DragEventArgs eventArgs)
    {
        eventArgs.Effects = ExtractDroppedPaths(eventArgs.Data).Length > 0
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        eventArgs.Handled = true;
    }

    private async void OnDrop(object sender, DragEventArgs eventArgs)
    {
        await CopyPathsAsync(ExtractDroppedPaths(eventArgs.Data));
    }

    private async void OnFileListKeyDown(object sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key == Key.Delete)
        {
            eventArgs.Handled = true;
            await DeleteSelectedAsync();
        }
        else if (eventArgs.Key == Key.F2)
        {
            eventArgs.Handled = true;
            await RenameSelectedAsync();
        }
    }

    /// <summary>
    /// Selects the row under the pointer before the context menu opens.
    /// Without this, right-clicking an unselected row would act on whatever
    /// was selected before.
    /// </summary>
    private void OnItemRightButtonDown(
        object sender,
        MouseButtonEventArgs eventArgs)
    {
        if (sender is ListViewItem row)
        {
            row.IsSelected = true;
            row.Focus();
        }
    }

    private async void OnOpenSelected(object sender, RoutedEventArgs eventArgs)
    {
        if (FileList.SelectedItem is FileItem item)
        {
            await ViewModel.NavigateAsync(item);
        }
    }

    private async void OnRenameSelected(object sender, RoutedEventArgs eventArgs)
    {
        await RenameSelectedAsync();
    }

    private async void OnDeleteSelected(object sender, RoutedEventArgs eventArgs)
    {
        await DeleteSelectedAsync();
    }

    private async Task RenameSelectedAsync()
    {
        if (FileList.SelectedItem is not FileItem item)
        {
            return;
        }

        string? name = PromptForText("Cambiar nombre", "Nuevo nombre:", item.Name);
        if (name is not null)
        {
            await ViewModel.RenameAsync(item, name);
        }
    }

    private async Task DeleteSelectedAsync()
    {
        if (FileList.SelectedItem is not FileItem item)
        {
            return;
        }

        string subject = item.Kind == FileItemKind.Directory
            ? $"la carpeta “{item.Name}” y todo su contenido"
            : $"“{item.Name}”";
        MessageBoxResult confirmation = MessageBox.Show(
            this,
            $"¿Enviar {subject} a la Papelera de Windows?",
            "Eliminar elemento",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        await ViewModel.DeleteAsync(item, confirmation == MessageBoxResult.Yes);
    }

    private void OnClosing(object? sender, CancelEventArgs eventArgs)
    {
        if (!ViewModel.IsCopying)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            this,
            "Hay una copia en curso. ¿Quieres cancelarla y cerrar?",
            "Copia en curso",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
        {
            eventArgs.Cancel = true;
            return;
        }

        cancelCopy?.Invoke();
    }

    private async Task CopyPathsAsync(IEnumerable<string> paths)
    {
        string[] accepted = paths.ToArray();
        if (accepted.Length == 0 || ViewModel.IsCopying)
        {
            return;
        }

        using var copyCancellation = new CancellationTokenSource();
        cancelCopy = copyCancellation.Cancel;
        try
        {
            foreach (string path in accepted)
            {
                string name = Path.GetFileName(
                    Path.TrimEndingDirectorySeparator(path));
                bool conflict = HasNameConflict(
                    ViewModel.Items.Select(item => item.Name),
                    name);
                CopyConflictPolicy policy = conflict
                    ? PromptForConflictPolicy(name)
                    : CopyConflictPolicy.Cancel;
                await ViewModel.CopyAsync(
                    path,
                    policy,
                    copyCancellation.Token);
            }
        }
        finally
        {
            cancelCopy = null;
        }
    }

    private CopyConflictPolicy PromptForConflictPolicy(string itemName)
    {
        CopyConflictPolicy policy = CopyConflictPolicy.Cancel;
        var dialog = new Window
        {
            Title = "Elemento existente",
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Children =
                {
                    new TextBlock
                    {
                        Text = $"“{itemName}” ya existe en esta carpeta. " +
                            "¿Qué deseas hacer?",
                        TextWrapping = TextWrapping.Wrap,
                        MaxWidth = 320,
                        Margin = new Thickness(0, 0, 0, 16),
                    },
                },
            },
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var cancel = new Button
        {
            Content = "Cancelar",
            IsCancel = true,
            IsDefault = true,
        };
        var keepBoth = new Button
        {
            Content = "Conservar ambos",
            Margin = new Thickness(8, 0, 0, 0),
        };
        var replace = new Button
        {
            Content = "Reemplazar",
            Margin = new Thickness(8, 0, 0, 0),
        };
        cancel.Click += (_, _) =>
        {
            policy = CopyConflictPolicy.Cancel;
            dialog.DialogResult = true;
        };
        keepBoth.Click += (_, _) =>
        {
            policy = CopyConflictPolicy.KeepBoth;
            dialog.DialogResult = true;
        };
        replace.Click += (_, _) =>
        {
            policy = CopyConflictPolicy.Replace;
            dialog.DialogResult = true;
        };
        buttons.Children.Add(cancel);
        buttons.Children.Add(keepBoth);
        buttons.Children.Add(replace);
        ((StackPanel)dialog.Content).Children.Add(buttons);
        dialog.ShowDialog();
        return policy;
    }

    private string? PromptForText(
        string title,
        string instruction,
        string initialValue)
    {
        var input = new TextBox
        {
            Text = initialValue,
            MinWidth = 280,
            Margin = new Thickness(0, 8, 0, 16),
        };
        var dialog = new Window
        {
            Title = title,
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            SizeToContent = SizeToContent.WidthAndHeight,
            ResizeMode = ResizeMode.NoResize,
            Content = new StackPanel
            {
                Margin = new Thickness(20),
                Children =
                {
                    new TextBlock { Text = instruction },
                    input,
                },
            },
        };
        var buttons = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right,
        };
        var cancel = new Button { Content = "Cancelar", IsCancel = true };
        var accept = new Button
        {
            Content = "Aceptar",
            IsDefault = true,
            Margin = new Thickness(8, 0, 0, 0),
        };
        accept.Click += (_, _) => dialog.DialogResult = true;
        buttons.Children.Add(cancel);
        buttons.Children.Add(accept);
        ((StackPanel)dialog.Content).Children.Add(buttons);
        input.SelectAll();
        input.Focus();
        return dialog.ShowDialog() == true
            ? input.Text.Trim()
            : null;
    }
}
