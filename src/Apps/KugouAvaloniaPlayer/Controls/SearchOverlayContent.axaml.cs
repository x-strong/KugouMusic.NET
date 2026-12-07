using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using KugouAvaloniaPlayer.ViewModels;

namespace KugouAvaloniaPlayer.Controls;

public partial class SearchOverlayContent : UserControl
{
    private SearchViewModel? _viewModel;

    public SearchOverlayContent()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        AttachViewModel(DataContext as SearchViewModel);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        AttachViewModel(null);
        base.OnDetachedFromVisualTree(e);
    }

    private void AttachViewModel(SearchViewModel? viewModel)
    {
        if (ReferenceEquals(_viewModel, viewModel))
            return;

        if (_viewModel != null)
            _viewModel.ResultsResetRequested -= OnResultsResetRequested;

        _viewModel = viewModel;

        if (_viewModel != null)
            _viewModel.ResultsResetRequested += OnResultsResetRequested;
    }

    private void OnResultsResetRequested(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(ResetResultScrollPosition);
    }

    private void ResetResultScrollPosition()
    {
        ResetScrollViewer(SongResultsList);
        ResetScrollViewer(PlaylistResultsScrollViewer);
        ResetScrollViewer(AlbumResultsScrollViewer);
        ResetScrollViewer(SingerResultsScrollViewer);
    }

    private static void ResetScrollViewer(Visual? root)
    {
        if (root is null)
            return;

        if (root is ScrollViewer viewer)
            ResetViewerOffset(viewer);

        foreach (var child in root.GetVisualChildren())
            ResetScrollViewer(child);
    }

    private static void ResetViewerOffset(ScrollViewer viewer)
    {
        if (viewer.Offset.Y <= 0)
            return;

        viewer.Offset = new Vector(viewer.Offset.X, 0);
    }
}
