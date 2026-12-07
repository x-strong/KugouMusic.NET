using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Threading.Tasks;
using ZLinq;
using System.Windows.Input;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CommunityToolkit.Mvvm.Input;
using KuGou.Net.Abstractions.Models;
using KugouAvaloniaPlayer.Models;
using KugouAvaloniaPlayer.Services;
using KugouAvaloniaPlayer.ViewModels;

namespace KugouAvaloniaPlayer.Controls;

public partial class SongCollectionDetailView : UserControl
{
    private INotifyCollectionChanged? _songsCollectionNotifier;
    private PlayerViewModel? _subscribedPlayer;
    private long _lastLocatedRequestSequence;
    private long _lastScrollToTopRequest;

    private readonly AvaloniaList<SongItem> _filteredSongs = new();
    private Control? _searchClearButton;
    private string? _songFilterKeyword;
    private string _songFilterField = "曲名";
    private bool _hasSongFilter;

    public static readonly StyledProperty<string?> CoverProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string?>(nameof(Cover));

    public static readonly StyledProperty<bool> ShowCoverProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowCover), true);

    public static readonly StyledProperty<bool> ShowSongListProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowSongList), true);

    public static readonly StyledProperty<bool> ShowPlayAllButtonProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowPlayAllButton), true);

    public static readonly StyledProperty<string> HeroBackgroundProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(nameof(HeroBackground), string.Empty);

    public static readonly StyledProperty<string> LightHeroBackgroundProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(
            nameof(LightHeroBackground),
            "avares://KugouAvaloniaPlayer/Assets/light.webp");

    public static readonly StyledProperty<string> NightHeroBackgroundProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(
            nameof(NightHeroBackground),
            "avares://KugouAvaloniaPlayer/Assets/night.webp");

    public static readonly StyledProperty<string> CurrentHeroBackgroundProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(
            nameof(CurrentHeroBackground),
            "avares://KugouAvaloniaPlayer/Assets/light.webp");

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string?>(nameof(Title));

    public static readonly StyledProperty<string?> SubtitleProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string?>(nameof(Subtitle));

    public static readonly StyledProperty<bool> HasSubtitleProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasSubtitle));

    public static readonly StyledProperty<IEnumerable?> SongsProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, IEnumerable?>(nameof(Songs));

    public static readonly StyledProperty<SongLocateRequest?> SongLocateRequestProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, SongLocateRequest?>(nameof(SongLocateRequest));

    public static readonly StyledProperty<long> ScrollToTopRequestProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, long>(nameof(ScrollToTopRequest));

    public static readonly StyledProperty<ICommand?> LoadMoreCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(LoadMoreCommand));

    public static readonly StyledProperty<ICommand?> BackCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(BackCommand));

    public static readonly StyledProperty<bool> ShowBackButtonProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowBackButton), true);

    public static readonly StyledProperty<ICommand?> PlayFirstCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(PlayFirstCommand));

    public static readonly StyledProperty<IPlaybackCommands?> PlaybackCommandsProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, IPlaybackCommands?>(nameof(PlaybackCommands));

    public static readonly StyledProperty<ISongInteractionService?> SongInteractionsProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ISongInteractionService?>(nameof(SongInteractions));

    public static readonly StyledProperty<ICommand?> RemoveSongCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(RemoveSongCommand));

    public static readonly StyledProperty<ICommand?> SetLocalSongCoverCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(SetLocalSongCoverCommand));

    public static readonly StyledProperty<ICommand?> SearchLocalPlaylistsCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(SearchLocalPlaylistsCommand));

    public static readonly StyledProperty<bool> HasPlayFirstCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasPlayFirstCommand));

    public static readonly StyledProperty<bool> ShowAddLoadedSongsToQueueButtonProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowAddLoadedSongsToQueueButton));

    public static readonly StyledProperty<bool> AllowAddToPlaylistActionProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(AllowAddToPlaylistAction), true);

    public static readonly StyledProperty<IEnumerable?> HeroDropdownItemsProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, IEnumerable?>(nameof(HeroDropdownItems));

    public static readonly StyledProperty<object?> HeroDropdownSelectedItemProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, object?>(nameof(HeroDropdownSelectedItem));

    public static readonly StyledProperty<string?> HeroDropdownLabelProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string?>(nameof(HeroDropdownLabel));

    public static readonly StyledProperty<bool> HasHeroDropdownProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasHeroDropdown));

    public static readonly StyledProperty<bool> HasHeroDropdownLabelProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasHeroDropdownLabel));

    public static readonly StyledProperty<bool> IsLoadingMoreProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(IsLoadingMore));

    public static readonly StyledProperty<bool> IsLoadingProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(IsLoading));

    public static readonly StyledProperty<string> LoadingTextProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(nameof(LoadingText), "正在加载...");

    public static readonly StyledProperty<string> LoadingMoreTextProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(nameof(LoadingMoreText), "正在加载歌曲...");

    public static readonly StyledProperty<bool> ShowCenterLoadingProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowCenterLoading));

    public static readonly StyledProperty<bool> ShowBottomLoadingMoreProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(ShowBottomLoadingMore));

    public static readonly StyledProperty<string> ActiveCenterLoadingTextProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string>(nameof(ActiveCenterLoadingText), "正在加载...");

    public static readonly StyledProperty<ICommand?> HeroActionCommandProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, ICommand?>(nameof(HeroActionCommand));

    public static readonly StyledProperty<string?> HeroActionTextProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string?>(nameof(HeroActionText));

    public static readonly StyledProperty<string?> HeroActionSvgPathProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, string?>(nameof(HeroActionSvgPath));

    public static readonly StyledProperty<Geometry?> HeroActionIconDataProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, Geometry?>(nameof(HeroActionIconData));

    public static readonly StyledProperty<bool> HeroActionIsVisibleProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HeroActionIsVisible), true);

    public static readonly StyledProperty<bool> HasHeroActionProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasHeroAction));

    public static readonly StyledProperty<bool> HasHeroActionTextProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasHeroActionText));

    public static readonly StyledProperty<bool> HasHeroActionSvgPathProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasHeroActionSvgPath));

    public static readonly StyledProperty<bool> HasHeroActionIconDataProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, bool>(nameof(HasHeroActionIconData));

    public static readonly StyledProperty<Thickness> HeaderMarginProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, Thickness>(nameof(HeaderMargin), new Thickness(0));

    public static readonly StyledProperty<Thickness> ListMarginProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, Thickness>(nameof(ListMargin), new Thickness(0, 12, 0, 0));

    public static readonly StyledProperty<Thickness> ListPaddingProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, Thickness>(nameof(ListPadding), new Thickness(0, 0, 0, 80));

    public static readonly StyledProperty<double> TitleFontSizeProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, double>(nameof(TitleFontSize), 28);

    public static readonly StyledProperty<double> TitleMaxWidthProperty =
        AvaloniaProperty.Register<SongCollectionDetailView, double>(nameof(TitleMaxWidth), 560);

    public SongCollectionDetailView()
    {
        PlayFirstSongCommand = new RelayCommand(PlayFirstSong);
        OpenBatchActionsCommand = new RelayCommand(OpenBatchActions);
        ScrollToPlayingSongCommand = new RelayCommand(ScrollToPlayingSong);
        PlaySongCommand = new AsyncRelayCommand<SongItem?>(PlaySongAsync);
        AddToNextCommand = new RelayCommand<SongItem?>(AddToNext);
        ShowPlaylistDialogCommand = new AsyncRelayCommand<SongItem?>(ShowPlaylistDialogAsync);
        MatchLocalLyricsCommand = new AsyncRelayCommand<SongItem?>(MatchLocalLyricsAsync);
        ViewSingerCommand = new RelayCommand<SingerLite?>(ViewSinger);
        ApplySongFilterCommand = new RelayCommand(ApplySongFilter);
        ResetSongFilterCommand = new RelayCommand(ResetSongFilter);
        InitializeComponent();
        UpdateCurrentHeroBackground();
        UpdateLoadingIndicators();
    }

    public ICommand PlayFirstSongCommand { get; }
    public ICommand OpenBatchActionsCommand { get; }
    public ICommand ScrollToPlayingSongCommand { get; }
    public ICommand PlaySongCommand { get; }
    public ICommand AddToNextCommand { get; }
    public ICommand ShowPlaylistDialogCommand { get; }
    public ICommand MatchLocalLyricsCommand { get; }
    public ICommand ViewSingerCommand { get; }
    public ICommand ApplySongFilterCommand { get; }
    public ICommand ResetSongFilterCommand { get; }

    public IReadOnlyList<string> SongFilterFields { get; } = ["曲名", "歌手", "专辑"];

    public string SongFilterField
    {
        get => _songFilterField;
        set => _songFilterField = string.IsNullOrWhiteSpace(value) ? "曲名" : value;
    }

    public string SongSearchText { get; set; } = "";

    public AvaloniaList<SongItem> FilteredSongs => _filteredSongs;

    public string? Cover
    {
        get => GetValue(CoverProperty);
        set => SetValue(CoverProperty, value);
    }

    public bool ShowCover
    {
        get => GetValue(ShowCoverProperty);
        set => SetValue(ShowCoverProperty, value);
    }

    public bool ShowSongList
    {
        get => GetValue(ShowSongListProperty);
        set => SetValue(ShowSongListProperty, value);
    }

    public bool ShowPlayAllButton
    {
        get => GetValue(ShowPlayAllButtonProperty);
        set => SetValue(ShowPlayAllButtonProperty, value);
    }

    public string HeroBackground
    {
        get => GetValue(HeroBackgroundProperty);
        set => SetValue(HeroBackgroundProperty, value);
    }

    public string LightHeroBackground
    {
        get => GetValue(LightHeroBackgroundProperty);
        set => SetValue(LightHeroBackgroundProperty, value);
    }

    public string NightHeroBackground
    {
        get => GetValue(NightHeroBackgroundProperty);
        set => SetValue(NightHeroBackgroundProperty, value);
    }

    public string CurrentHeroBackground
    {
        get => GetValue(CurrentHeroBackgroundProperty);
        private set => SetValue(CurrentHeroBackgroundProperty, value);
    }

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public bool HasSubtitle
    {
        get => GetValue(HasSubtitleProperty);
        private set => SetValue(HasSubtitleProperty, value);
    }

    public IEnumerable? Songs
    {
        get => GetValue(SongsProperty);
        set => SetValue(SongsProperty, value);
    }

    public SongLocateRequest? SongLocateRequest
    {
        get => GetValue(SongLocateRequestProperty);
        set => SetValue(SongLocateRequestProperty, value);
    }

    public long ScrollToTopRequest
    {
        get => GetValue(ScrollToTopRequestProperty);
        set => SetValue(ScrollToTopRequestProperty, value);
    }

    public ICommand? LoadMoreCommand
    {
        get => GetValue(LoadMoreCommandProperty);
        set => SetValue(LoadMoreCommandProperty, value);
    }

    public ICommand? BackCommand
    {
        get => GetValue(BackCommandProperty);
        set => SetValue(BackCommandProperty, value);
    }

    public bool ShowBackButton
    {
        get => GetValue(ShowBackButtonProperty);
        set => SetValue(ShowBackButtonProperty, value);
    }

    public ICommand? PlayFirstCommand
    {
        get => GetValue(PlayFirstCommandProperty);
        set => SetValue(PlayFirstCommandProperty, value);
    }

    public IPlaybackCommands? PlaybackCommands
    {
        get => GetValue(PlaybackCommandsProperty);
        set => SetValue(PlaybackCommandsProperty, value);
    }

    public ISongInteractionService? SongInteractions
    {
        get => GetValue(SongInteractionsProperty);
        set => SetValue(SongInteractionsProperty, value);
    }

    public ICommand? RemoveSongCommand
    {
        get => GetValue(RemoveSongCommandProperty);
        set => SetValue(RemoveSongCommandProperty, value);
    }

    public ICommand? SetLocalSongCoverCommand
    {
        get => GetValue(SetLocalSongCoverCommandProperty);
        set => SetValue(SetLocalSongCoverCommandProperty, value);
    }

    public ICommand? SearchLocalPlaylistsCommand
    {
        get => GetValue(SearchLocalPlaylistsCommandProperty);
        set => SetValue(SearchLocalPlaylistsCommandProperty, value);
    }

    public bool HasPlayFirstCommand
    {
        get => GetValue(HasPlayFirstCommandProperty);
        private set => SetValue(HasPlayFirstCommandProperty, value);
    }

    public bool ShowAddLoadedSongsToQueueButton
    {
        get => GetValue(ShowAddLoadedSongsToQueueButtonProperty);
        set => SetValue(ShowAddLoadedSongsToQueueButtonProperty, value);
    }

    public bool AllowAddToPlaylistAction
    {
        get => GetValue(AllowAddToPlaylistActionProperty);
        set => SetValue(AllowAddToPlaylistActionProperty, value);
    }

    public IEnumerable? HeroDropdownItems
    {
        get => GetValue(HeroDropdownItemsProperty);
        set => SetValue(HeroDropdownItemsProperty, value);
    }

    public object? HeroDropdownSelectedItem
    {
        get => GetValue(HeroDropdownSelectedItemProperty);
        set => SetValue(HeroDropdownSelectedItemProperty, value);
    }

    public string? HeroDropdownLabel
    {
        get => GetValue(HeroDropdownLabelProperty);
        set => SetValue(HeroDropdownLabelProperty, value);
    }

    public bool HasHeroDropdown
    {
        get => GetValue(HasHeroDropdownProperty);
        private set => SetValue(HasHeroDropdownProperty, value);
    }

    public bool HasHeroDropdownLabel
    {
        get => GetValue(HasHeroDropdownLabelProperty);
        private set => SetValue(HasHeroDropdownLabelProperty, value);
    }

    public bool IsLoadingMore
    {
        get => GetValue(IsLoadingMoreProperty);
        set => SetValue(IsLoadingMoreProperty, value);
    }

    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public string LoadingText
    {
        get => GetValue(LoadingTextProperty);
        set => SetValue(LoadingTextProperty, value);
    }

    public string LoadingMoreText
    {
        get => GetValue(LoadingMoreTextProperty);
        set => SetValue(LoadingMoreTextProperty, value);
    }

    public bool ShowCenterLoading
    {
        get => GetValue(ShowCenterLoadingProperty);
        private set => SetValue(ShowCenterLoadingProperty, value);
    }

    public bool ShowBottomLoadingMore
    {
        get => GetValue(ShowBottomLoadingMoreProperty);
        private set => SetValue(ShowBottomLoadingMoreProperty, value);
    }

    public string ActiveCenterLoadingText
    {
        get => GetValue(ActiveCenterLoadingTextProperty);
        private set => SetValue(ActiveCenterLoadingTextProperty, value);
    }

    public ICommand? HeroActionCommand
    {
        get => GetValue(HeroActionCommandProperty);
        set => SetValue(HeroActionCommandProperty, value);
    }

    public string? HeroActionText
    {
        get => GetValue(HeroActionTextProperty);
        set => SetValue(HeroActionTextProperty, value);
    }

    public string? HeroActionSvgPath
    {
        get => GetValue(HeroActionSvgPathProperty);
        set => SetValue(HeroActionSvgPathProperty, value);
    }

    public Geometry? HeroActionIconData
    {
        get => GetValue(HeroActionIconDataProperty);
        set => SetValue(HeroActionIconDataProperty, value);
    }

    public bool HeroActionIsVisible
    {
        get => GetValue(HeroActionIsVisibleProperty);
        set => SetValue(HeroActionIsVisibleProperty, value);
    }

    public bool HasHeroAction
    {
        get => GetValue(HasHeroActionProperty);
        private set => SetValue(HasHeroActionProperty, value);
    }

    public bool HasHeroActionText
    {
        get => GetValue(HasHeroActionTextProperty);
        private set => SetValue(HasHeroActionTextProperty, value);
    }

    public bool HasHeroActionSvgPath
    {
        get => GetValue(HasHeroActionSvgPathProperty);
        private set => SetValue(HasHeroActionSvgPathProperty, value);
    }

    public bool HasHeroActionIconData
    {
        get => GetValue(HasHeroActionIconDataProperty);
        private set => SetValue(HasHeroActionIconDataProperty, value);
    }

    public Thickness HeaderMargin
    {
        get => GetValue(HeaderMarginProperty);
        set => SetValue(HeaderMarginProperty, value);
    }

    public Thickness ListMargin
    {
        get => GetValue(ListMarginProperty);
        set => SetValue(ListMarginProperty, value);
    }

    public Thickness ListPadding
    {
        get => GetValue(ListPaddingProperty);
        set => SetValue(ListPaddingProperty, value);
    }

    public double TitleFontSize
    {
        get => GetValue(TitleFontSizeProperty);
        set => SetValue(TitleFontSizeProperty, value);
    }

    public double TitleMaxWidth
    {
        get => GetValue(TitleMaxWidthProperty);
        set => SetValue(TitleMaxWidthProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == SubtitleProperty)
            HasSubtitle = !string.IsNullOrWhiteSpace(change.NewValue as string);

        if (change.Property == HeroActionCommandProperty ||
            change.Property == HeroActionTextProperty ||
            change.Property == HeroActionSvgPathProperty ||
            change.Property == HeroActionIconDataProperty ||
            change.Property == HeroActionIsVisibleProperty)
            UpdateHeroActionState();

        if (change.Property == PlayFirstCommandProperty)
            HasPlayFirstCommand = change.NewValue is not null;

        if (change.Property == HeroDropdownItemsProperty ||
            change.Property == HeroDropdownLabelProperty)
            UpdateHeroDropdownState();

        if (change.Property == HeroBackgroundProperty ||
            change.Property == LightHeroBackgroundProperty ||
            change.Property == NightHeroBackgroundProperty)
            UpdateCurrentHeroBackground();

        if (change.Property == IsLoadingProperty ||
            change.Property == IsLoadingMoreProperty ||
            change.Property == LoadingTextProperty ||
            change.Property == LoadingMoreTextProperty)
            UpdateLoadingIndicators();

        if (change.Property == SongsProperty)
        {
            DetachSongsCollectionChanged(change.OldValue as IEnumerable);
            AttachSongsCollectionChanged(change.NewValue as IEnumerable);
            RefreshFilteredSongs();
            UpdateLoadingIndicators();
            SyncPlayingState();
            ScheduleLocateRequestedSong();
        }

        if (change.Property == SongLocateRequestProperty)
            ScheduleLocateRequestedSong();

        if (change.Property == ScrollToTopRequestProperty &&
            change.NewValue is long request && request != _lastScrollToTopRequest)
        {
            _lastScrollToTopRequest = request;
            ScheduleScrollToTop();
        }
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (Application.Current is { } app)
            app.ActualThemeVariantChanged += OnAppThemeVariantChanged;
        AttachSongsCollectionChanged(Songs);
        RefreshFilteredSongs();
        AttachPlayerPropertyChanged();
        UpdateCurrentHeroBackground();
        UpdateLoadingIndicators();
        SyncPlayingState();
        ScheduleLocateRequestedSong();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        if (Application.Current is { } app)
            app.ActualThemeVariantChanged -= OnAppThemeVariantChanged;
        DetachSongsCollectionChanged(Songs);
        DetachPlayerPropertyChanged();
        if (_searchClearButton is not null)
        {
            _searchClearButton.RemoveHandler(Button.ClickEvent, OnSearchClearButtonClick);
            _searchClearButton = null;
        }
        base.OnDetachedFromVisualTree(e);
    }

    private void PlayFirstSong()
    {
        if (PlayFirstCommand?.CanExecute(null) == true)
        {
            PlayFirstCommand.Execute(null);
            return;
        }

        var visibleSongs = GetVisibleSongs();
        var firstSong = visibleSongs.Count > 0 ? visibleSongs[0] : null;
        if (firstSong != null && PlaySongCommand.CanExecute(firstSong))
            PlaySongCommand.Execute(firstSong);
    }

    private void OpenBatchActions()
    {
        var loadedSongs = GetVisibleSongs();
        if (SongInteractions != null)
            _ = SongInteractions.ShowBatchActionsAsync(loadedSongs, AllowAddToPlaylistAction);
    }

    private async Task PlaySongAsync(SongItem? song)
    {
        if (song is null || PlaybackCommands is null)
            return;

        var context = GetVisibleSongs();
        await PlaybackCommands.PlayAsync(song, context);
    }

    private void AddToNext(SongItem? song)
    {
        if (song != null)
            PlaybackCommands?.AddToNext(song);
    }

    private async Task ShowPlaylistDialogAsync(SongItem? song)
    {
        if (song != null && SongInteractions != null)
            await SongInteractions.ShowAddToPlaylistDialogAsync(song);
    }

    private async Task MatchLocalLyricsAsync(SongItem? song)
    {
        if (song != null && SongInteractions != null)
            await SongInteractions.MatchLocalLyricsAsync(song);
    }

    private void ViewSinger(SingerLite? singer)
    {
        if (singer != null)
            SongInteractions?.NavigateToSinger(singer);
    }

    private void ScrollToPlayingSong()
    {
        var currentSong = ResolveCurrentPlayingSong();
        var visibleSongs = GetVisibleSongs();
        var playingSong = visibleSongs.Find(song => song == currentSong);

        if (playingSong is null)
            playingSong = visibleSongs.Find(song => song.IsPlaying);

        if (playingSong is null)
            return;

        SongList.ScrollIntoView(playingSong);
        Dispatcher.UIThread.Post(() => AdjustScrollPosition(playingSong), DispatcherPriority.Background);
    }

    private SongItem? ResolveCurrentPlayingSong()
    {
        var topLevel = TopLevel.GetTopLevel(this);
        return (topLevel?.DataContext as MainWindowViewModel)?.Player.CurrentPlayingSong;
    }

    private void AttachSongsCollectionChanged(IEnumerable? songs)
    {
        if (ReferenceEquals(_songsCollectionNotifier, songs))
            return;

        DetachSongsCollectionChanged(_songsCollectionNotifier as IEnumerable);
        _songsCollectionNotifier = songs as INotifyCollectionChanged;
        if (_songsCollectionNotifier != null)
            _songsCollectionNotifier.CollectionChanged += OnSongsCollectionChanged;
    }

    private void DetachSongsCollectionChanged(IEnumerable? songs)
    {
        var notifier = songs as INotifyCollectionChanged;
        if (notifier != null)
            notifier.CollectionChanged -= OnSongsCollectionChanged;

        if (ReferenceEquals(_songsCollectionNotifier, notifier))
            _songsCollectionNotifier = null;
    }

    private void AttachPlayerPropertyChanged()
    {
        var player = (TopLevel.GetTopLevel(this)?.DataContext as MainWindowViewModel)?.Player;
        if (ReferenceEquals(_subscribedPlayer, player))
            return;

        DetachPlayerPropertyChanged();
        _subscribedPlayer = player;
        if (_subscribedPlayer != null)
            _subscribedPlayer.PropertyChanged += OnPlayerPropertyChanged;
    }

    private void DetachPlayerPropertyChanged()
    {
        if (_subscribedPlayer != null)
            _subscribedPlayer.PropertyChanged -= OnPlayerPropertyChanged;

        _subscribedPlayer = null;
    }

    private void OnSongsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshFilteredSongs();
        UpdateLoadingIndicators();
        SyncPlayingState();
        ScheduleLocateRequestedSong();
    }

    private void ApplySongFilter()
    {
        var keyword = SongSearchText?.Trim();
        if (string.IsNullOrEmpty(keyword))
            return;

        _songFilterKeyword = keyword;
        _songFilterField = SongFilterField;
        _hasSongFilter = true;
        RefreshFilteredSongs();
    }

    private void ResetSongFilter()
    {
        SongSearchText = "";
        SongFilterField = SongFilterFields[0];
        _songFilterKeyword = null;
        _songFilterField = SongFilterFields[0];
        _hasSongFilter = false;
        RefreshFilteredSongs();
    }

    private void SongSearchBox_OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
    {
        if (_searchClearButton is not null)
            _searchClearButton.RemoveHandler(Button.ClickEvent, OnSearchClearButtonClick);

        _searchClearButton = e.NameScope.Find<Control>("PART_ClearButton");
        if (_searchClearButton is not null)
            _searchClearButton.AddHandler(Button.ClickEvent, OnSearchClearButtonClick);
    }

    private void OnSearchClearButtonClick(object? sender, RoutedEventArgs e)
    {
        ResetSongFilter();
    }

    private void RefreshFilteredSongs()
    {
        _filteredSongs.Clear();
        if (Songs is null)
            return;

        foreach (var song in Songs.AsValueEnumerable().OfType<SongItem>())
        {
            if (_songFilterKeyword is null || MatchesSongFilter(song))
                _filteredSongs.Add(song);
        }
    }

    private bool MatchesSongFilter(SongItem song)
    {
        var value = _songFilterField switch
        {
            "歌手" => song.Singer,
            "专辑" => song.AlbumName,
            _ => song.Name
        };

        return !string.IsNullOrEmpty(value) &&
               value.Contains(_songFilterKeyword!, StringComparison.OrdinalIgnoreCase);
    }

    private List<SongItem> GetVisibleSongs()
    {
        if (_hasSongFilter)
            return new List<SongItem>(_filteredSongs);

        return Songs?.AsValueEnumerable().OfType<SongItem>().ToList() ?? [];
    }

    private void OnPlayerPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(PlayerViewModel.CurrentPlayingSong))
            return;

        SyncPlayingState();
    }

    private void SyncPlayingState()
    {
        void Update()
        {
            var currentSong = ResolveCurrentPlayingSong();
            var songs = Songs?.AsValueEnumerable().OfType<SongItem>().ToList();
            if (songs == null || songs.Count == 0)
                return;

            foreach (var song in songs)
                song.IsPlaying = song == currentSong;
        }

        if (Dispatcher.UIThread.CheckAccess())
            Update();
        else
            Dispatcher.UIThread.Post(Update);
    }

    private void ScheduleScrollToTop()
    {
        Dispatcher.UIThread.Post(() =>
        {
            var scrollViewer = SongList.GetVisualDescendants().AsValueEnumerable().OfType<ScrollViewer>().FirstOrDefault();
            if (scrollViewer is null || scrollViewer.Offset.Y <= 0)
                return;

            scrollViewer.Offset = new Vector(scrollViewer.Offset.X, 0);
        }, DispatcherPriority.Loaded);
    }

    private void ScheduleLocateRequestedSong()
    {
        Dispatcher.UIThread.Post(TryLocateRequestedSong, DispatcherPriority.Loaded);
    }

    private void TryLocateRequestedSong()
    {
        var request = SongLocateRequest;
        if (request is null || request.Sequence == _lastLocatedRequestSequence)
            return;

        var targetSong = Songs?
            .AsValueEnumerable()
            .OfType<SongItem>()
            .FirstOrDefault(song => song.LocalTrackId == request.LocalTrackId);
        if (targetSong is null)
            return;

        _lastLocatedRequestSequence = request.Sequence;
        SongList.SelectedItem = targetSong;
        SongList.ScrollIntoView(targetSong);
        Dispatcher.UIThread.Post(() => AdjustScrollPosition(targetSong), DispatcherPriority.Background);
    }


    private void AdjustScrollPosition(SongItem playingSong)
    {
        var scrollViewer = SongList.GetVisualDescendants().AsValueEnumerable().OfType<ScrollViewer>().FirstOrDefault();
        if (scrollViewer is null)
            return;

        var target = SongList.GetVisualDescendants()
            .AsValueEnumerable()
            .OfType<Control>()
            .FirstOrDefault(control => ReferenceEquals(control.DataContext, playingSong));
        if (target is null)
            return;

        var targetTopLeft = target.TranslatePoint(new Point(0, 0), scrollViewer);
        if (targetTopLeft is null)
            return;

        var currentOffset = scrollViewer.Offset;
        var desiredY = currentOffset.Y + targetTopLeft.Value.Y - (scrollViewer.Viewport.Height * 0.2);
        var maxOffsetY = Math.Max(0, scrollViewer.Extent.Height - scrollViewer.Viewport.Height);
        var clampedY = Math.Clamp(desiredY, 0, maxOffsetY);

        scrollViewer.Offset = new Vector(currentOffset.X, clampedY);
    }

    private void UpdateHeroActionState()
    {
        HasHeroActionText = !string.IsNullOrWhiteSpace(HeroActionText);
        HasHeroActionSvgPath = !string.IsNullOrWhiteSpace(HeroActionSvgPath);
        HasHeroActionIconData = HeroActionIconData is not null;
        HasHeroAction = HeroActionIsVisible &&
                        (HeroActionCommand is not null ||
                         HasHeroActionText ||
                         HasHeroActionSvgPath ||
                         HasHeroActionIconData);
    }

    private void UpdateHeroDropdownState()
    {
        HasHeroDropdown = HeroDropdownItems is not null;
        HasHeroDropdownLabel = !string.IsNullOrWhiteSpace(HeroDropdownLabel);
    }

    private void OnAppThemeVariantChanged(object? sender, EventArgs e)
    {
        UpdateCurrentHeroBackground();
    }

    private void UpdateCurrentHeroBackground()
    {
        if (!string.IsNullOrWhiteSpace(HeroBackground))
        {
            CurrentHeroBackground = HeroBackground;
            return;
        }

        CurrentHeroBackground = ActualThemeVariant == ThemeVariant.Dark
            ? NightHeroBackground
            : LightHeroBackground;
    }

    private void UpdateLoadingIndicators()
    {
        void Update()
        {
            var isLoading = IsLoading;
            var isLoadingMore = IsLoadingMore;
            var hasSongs = HasAnySongs(Songs);

            ShowCenterLoading = isLoading || (isLoadingMore && !hasSongs);
            ShowBottomLoadingMore = !isLoading && isLoadingMore && hasSongs;
            ActiveCenterLoadingText = isLoading ? LoadingText : LoadingMoreText;
        }

        if (Dispatcher.UIThread.CheckAccess())
            Update();
        else
            Dispatcher.UIThread.Post(Update);
    }

    private static bool HasAnySongs(IEnumerable? songs)
    {
        if (songs is ICollection collection)
            return collection.Count > 0;
        if (songs is null)
            return false;

        var enumerator = songs.GetEnumerator();
        try
        {
            return enumerator.MoveNext();
        }
        finally
        {
            (enumerator as IDisposable)?.Dispose();
        }
    }
}
