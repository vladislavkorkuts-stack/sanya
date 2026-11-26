using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace GomselmashWarranty.WPF.Views;

public partial class RequestEditView : UserControl
{
    public RequestEditView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is INotifyPropertyChanged oldNpc)
            oldNpc.PropertyChanged -= ViewModel_PropertyChanged;
        if (e.NewValue is INotifyPropertyChanged newNpc)
            newNpc.PropertyChanged += ViewModel_PropertyChanged;

        UpdatePreview();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(RequestEditViewModel.AttachmentPath) or nameof(RequestEditViewModel.AttachmentFileName))
        {
            Dispatcher.Invoke(UpdatePreview);
        }
    }

    private void UpdatePreview()
    {
        try
        {
            AttachmentPreview.Source = null;

            if (DataContext is not RequestEditViewModel vm || string.IsNullOrWhiteSpace(vm.AttachmentPath))
                return;

            var path = vm.AttachmentPath;
            if (!Path.IsPathRooted(path) || !File.Exists(path))
            {
                var fileService = App.Services.GetRequiredService<IFileService>();
                path = fileService.GetFullPath(path);
            }

            if (!File.Exists(path))
                return;

            var ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext is ".jpg" or ".jpeg" or ".png" or ".bmp" or ".gif")
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                AttachmentPreview.Source = bitmap;
            }
        }
        catch
        {
            AttachmentPreview.Source = null;
        }
    }
}
