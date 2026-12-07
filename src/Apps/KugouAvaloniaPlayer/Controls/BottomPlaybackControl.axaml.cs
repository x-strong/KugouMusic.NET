using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using KuGou.Net.Abstractions.Models;
using KugouAvaloniaPlayer.ViewModels;
using Vela.Avalonia.Controls;
using Vela.Avalonia.Tokens;

namespace KugouAvaloniaPlayer.Controls;

public partial class BottomPlaybackControl : UserControl
{
    private static readonly string[] PlaybackSpeedOptions = ["0.5x", "0.75x", "1x", "1.25x", "1.5x", "2x"];
    private static readonly TimeSpan MiniPlayerHideDelay = TimeSpan.FromMilliseconds(220);

    private VelaContextMenu? _speedMenu;
    private VelaContextMenu? _singerMenu;
    private MainWindowViewModel? _mainWindowVm;
    private NowPlayingViewModel? _nowPlayingVm;
    private VelaSurfaceMaterial? _appliedMaterial;
    private CancellationTokenSource? _miniPlayerHideCts;

    public BottomPlaybackControl()
    {
        InitializeComponent();
        AddHandler(InputElement.KeyDownEvent, OnPreviewKeyDown, RoutingStrategies.Tunnel);
        DataContextChanged += OnDataContextChanged;
        SyncMiniPlayerMaterial(VelaSurfaceMaterial.LiquidGlass);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        HookViewModels();
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        HookViewModels();
    }

    private void HookViewModels()
    {
        var nextMain = DataContext as MainWindowViewModel;
        if (!ReferenceEquals(_mainWindowVm, nextMain))
        {
            if (_mainWindowVm is not null)
                _mainWindowVm.PropertyChanged -= OnMainWindowPropertyChanged;

            _mainWindowVm = nextMain;
            if (_mainWindowVm is not null)
                _mainWindowVm.PropertyChanged += OnMainWindowPropertyChanged;
        }

        SyncMiniPlayerMaterial(_mainWindowVm?.BottomPlaybackBarMaterial ?? VelaSurfaceMaterial.LiquidGlass);

        var nextNowPlaying = nextMain?.NowPlaying;
        if (ReferenceEquals(_nowPlayingVm, nextNowPlaying))
        {
            SyncMiniPlayerVisibility(immediate: true);
            return;
        }

        if (_nowPlayingVm is not null)
            _nowPlayingVm.PropertyChanged -= OnNowPlayingPropertyChanged;

        _nowPlayingVm = nextNowPlaying;
        if (_nowPlayingVm is not null)
            _nowPlayingVm.PropertyChanged += OnNowPlayingPropertyChanged;

        SyncMiniPlayerVisibility(immediate: true);
    }

    private void OnMainWindowPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainWindowViewModel.BottomPlaybackBarMaterial) && _mainWindowVm is not null)
            SyncMiniPlayerMaterial(_mainWindowVm.BottomPlaybackBarMaterial);
    }

    private void SyncMiniPlayerMaterial(VelaSurfaceMaterial material)
    {
        if (_appliedMaterial == material)
            return;

        _appliedMaterial = material;

        switch (material)
        {
            case VelaSurfaceMaterial.LiquidGlass:
                LiquidGlassSurface.Classes.Set("frosted", false);
                LiquidGlassSurface.IsVisible = true;
                LiquidGlassSurface.BlurRadius = 12.0;
                GlassCardSurface.BlurBackground = false;
                GlassCardSurface.IsVisible = false;
                SolidSurface.IsVisible = false;
                break;

            case VelaSurfaceMaterial.Frosted:
                LiquidGlassSurface.Classes.Set("frosted", true);
                LiquidGlassSurface.IsVisible = true;
                LiquidGlassSurface.BlurRadius = 18.0;
                GlassCardSurface.BlurBackground = false;
                GlassCardSurface.IsVisible = false;
                SolidSurface.IsVisible = false;
                break;

            case VelaSurfaceMaterial.GlassCard:
                LiquidGlassSurface.BlurRadius = 0.0;
                LiquidGlassSurface.IsVisible = false;
                GlassCardSurface.IsVisible = true;
                GlassCardSurface.BlurBackground = true;
                SolidSurface.IsVisible = false;
                break;

            default:
                LiquidGlassSurface.BlurRadius = 0.0;
                LiquidGlassSurface.IsVisible = false;
                GlassCardSurface.BlurBackground = false;
                GlassCardSurface.IsVisible = false;
                SolidSurface.IsVisible = true;
                break;
        }
    }

    private void OnNowPlayingPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NowPlayingViewModel.IsOpen))
            SyncMiniPlayerVisibility(immediate: false);
    }

    private void SyncMiniPlayerVisibility(bool immediate)
    {
        CancelMiniPlayerHide();

        var isOpen = _nowPlayingVm?.IsOpen == true;
        if (!isOpen)
        {
            MiniPlayer.IsVisible = true;
            return;
        }

        VolumeButton.Collapse(immediate);

        if (immediate)
        {
            MiniPlayer.IsVisible = false;
            return;
        }

        var cts = new CancellationTokenSource();
        _miniPlayerHideCts = cts;
        _ = HideMiniPlayerAfterFadeAsync(cts);
    }

    private async Task HideMiniPlayerAfterFadeAsync(CancellationTokenSource cts)
    {
        try
        {
            await Task.Delay(MiniPlayerHideDelay, cts.Token);
            if (cts.IsCancellationRequested)
                return;

            await Dispatcher.UIThread.InvokeAsync(() =>
            {
                if (ReferenceEquals(_miniPlayerHideCts, cts) && _nowPlayingVm?.IsOpen == true)
                    MiniPlayer.IsVisible = false;
            });
        }
        catch (OperationCanceledException)
        {
        }
        finally
        {
            if (ReferenceEquals(_miniPlayerHideCts, cts))
                _miniPlayerHideCts = null;
            cts.Dispose();
        }
    }

    private void CancelMiniPlayerHide()
    {
        var cts = _miniPlayerHideCts;
        _miniPlayerHideCts = null;
        cts?.Cancel();
    }

    private void MiniPlayer_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Source is not Control source)
            return;

        for (Control? current = source; current is not null && !ReferenceEquals(current, MiniPlayer);
             current = current.GetVisualParent<Control>())
        {
            if (current.Focusable)
                return;
        }

        MiniPlayer.Focus();
    }

    private void OnPreviewKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || e.KeyModifiers != KeyModifiers.None ||
            DataContext is not MainWindowViewModel vm ||
            e.Key is not (Key.Left or Key.Right))
            return;

        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox or ComboBox)
            return;

        vm.Player.SeekBy(e.Key == Key.Left
            ? -PlayerViewModel.ArrowSeekSeconds
            : PlayerViewModel.ArrowSeekSeconds);
        e.Handled = true;
    }

    private void BottomSingerText_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            e.Handled = true;
    }

    private void BottomSingerText_OnPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        if (e.InitialPressMouseButton != MouseButton.Left)
            return;

        e.Handled = true;
        _singerMenu?.Close();
        _singerMenu = null;

        var song = _mainWindowVm?.Player.DisplayedPlayingSong;
        if (song is null)
            return;

        if (song.Singers.Count == 1)
        {
            ViewSinger(song.Singers[0]);
            return;
        }

        if (song.Singers.Count > 1)
        {
            if (sender is not Control anchor)
                return;

            var command = new RelayCommand<SingerLite?>(ViewSinger);
            var menu = new VelaContextMenu { MenuMinWidth = 196 };
            _singerMenu = menu;
            SquareCorners.AttachVelaMenu(menu);

            foreach (var singer in song.Singers)
            {
                menu.Items.Add(new VelaMenuItem
                {
                    Header = string.IsNullOrWhiteSpace(singer.Name) ? "未知歌手" : singer.Name,
                    Icon = KugouIcons.Singer,
                    Command = command,
                    CommandParameter = singer
                });
            }

            menu.ShowAt(anchor, showAtPointer: false);
            return;
        }

        if (!string.IsNullOrWhiteSpace(song.Singer))
            ViewSinger(new SingerLite { Id = -1, Name = song.Singer });
    }

    private void ViewSinger(SingerLite? singer)
    {
        if (singer is null)
            return;

        this.FindAncestorOfType<VelaDrawerHost>()?.Close();
        _mainWindowVm?.SongInteractions.NavigateToSinger(singer);
    }

    private void QueueButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;

        var drawerHost = this.FindAncestorOfType<VelaDrawerHost>();
        if (drawerHost is null)
            return;

        if (drawerHost.IsDrawerOpen)
        {
            drawerHost.Close();
            return;
        }

        var queueControl = new PlaybackQueueControl
        {
            DataContext = vm
        };

        _ = drawerHost.ShowAsync(queueControl, new VelaDrawerOptions
        {
            Title = "播放列表",
            Side = VelaDrawerSide.Right,
            Width = 380,
            Material = VelaSurfaceMaterial.GlassCard,
            ShowHeader = true,
            WrapInScrollViewer = false,
            BodyPadding = new Thickness(0),
            CloseOnBackdropClick = true
        });
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        CancelMiniPlayerHide();
        if (_mainWindowVm is not null)
        {
            _mainWindowVm.PropertyChanged -= OnMainWindowPropertyChanged;
            _mainWindowVm = null;
        }
        if (_nowPlayingVm is not null)
        {
            _nowPlayingVm.PropertyChanged -= OnNowPlayingPropertyChanged;
            _nowPlayingVm = null;
        }
        _speedMenu?.Close();
        _speedMenu = null;
        _singerMenu?.Close();
        _singerMenu = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void PlaybackSpeedButton_OnClick(object? sender, RoutedEventArgs e)
    {
        if (sender is not Control button || DataContext is not MainWindowViewModel vm)
            return;

        _speedMenu?.Close();
        var speedMenu = new VelaContextMenu
        {
            Placement = PlacementMode.Top,
            VerticalOffset = -8,
            MenuMinWidth = 124
        };
        _speedMenu = speedMenu;
        SquareCorners.AttachVelaMenu(speedMenu);

        var currentSpeed = vm.Player.PlaybackSpeedSelection;
        foreach (var option in PlaybackSpeedOptions)
        {
            speedMenu.Items.Add(new VelaMenuItem
            {
                Header = option,
                IsChecked = string.Equals(currentSpeed, option, StringComparison.OrdinalIgnoreCase),
                Command = vm.Player.SetPlaybackSpeedOptionCommand,
                CommandParameter = option
            });
        }

        speedMenu.ShowAt(button, showAtPointer: false);
    }

    private void VolumeButton_OnMuteToggled(object? sender, EventArgs e)
    {
        if (DataContext is not MainWindowViewModel vm)
            return;
        vm.Player.ToggleMute();
    }
}
