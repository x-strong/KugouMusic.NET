using System;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;
using KugouAvaloniaPlayer.Converters;
using KugouAvaloniaPlayer.ViewModels;
using Vela.Avalonia.Controls;

namespace KugouAvaloniaPlayer.Behaviors;

/// <summary>
/// 音频播放进度条拖拽提交行为：悬停显示指针位置的时间预览；按下和拖拽期间仅预览时间与滑块位置，松开或失去捕获时才提交真实跳转。
/// </summary>
public sealed class ProgressSeekBehavior
{
    private static readonly ConditionalWeakTable<VelaElasticSlider, DragAttachment> Attachments = new();
    private static readonly SecondsToMinutesSecondsConverter TimeConverter = new();

    public static readonly AttachedProperty<PlayerViewModel?> PlayerProperty =
        AvaloniaProperty.RegisterAttached<ProgressSeekBehavior, VelaElasticSlider, PlayerViewModel?>("Player");

    static ProgressSeekBehavior()
    {
        PlayerProperty.Changed.AddClassHandler<VelaElasticSlider>(OnPlayerChanged);
    }

    private ProgressSeekBehavior()
    {
    }

    public static void SetPlayer(AvaloniaObject element, PlayerViewModel? value)
    {
        element.SetValue(PlayerProperty, value);
    }

    public static PlayerViewModel? GetPlayer(AvaloniaObject element)
    {
        return element.GetValue(PlayerProperty);
    }

    private static void OnPlayerChanged(VelaElasticSlider slider, AvaloniaPropertyChangedEventArgs args)
    {
        if (Attachments.TryGetValue(slider, out var existing))
        {
            existing.Detach();
            Attachments.Remove(slider);
        }

        if (args.NewValue is PlayerViewModel player)
        {
            var attachment = new DragAttachment(slider, player);
            Attachments.Add(slider, attachment);
            attachment.Attach();
        }
    }

    private sealed class DragAttachment(VelaElasticSlider slider, PlayerViewModel player)
    {
        private const double RailInset = 12.0;

        private Control? _hitArea;
        private Border? _hoverBubble;
        private TextBlock? _hoverBubbleText;
        private TranslateTransform? _hoverBubbleTransform;
        private bool _isPointerInside;
        private bool _isDragging;
        private double _lastPointerX;

        public void Attach()
        {
            slider.AddHandler(InputElement.PointerPressedEvent, OnPointerPressed, RoutingStrategies.Tunnel,
                handledEventsToo: true);
            slider.AddHandler(InputElement.PointerReleasedEvent, OnPointerReleased, RoutingStrategies.Bubble,
                handledEventsToo: true);
            // PointerEntered/Exited/CaptureLost 是 Direct 路由，不能用 Tunnel/Bubble 过滤注册。
            slider.AddHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost, RoutingStrategies.Direct,
                handledEventsToo: true);
            slider.LayoutUpdated += OnLayoutUpdated;
            slider.AttachedToVisualTree += OnAttachedToVisualTree;
            slider.DetachedFromVisualTree += OnDetachedFromVisualTree;
            WireHoverElements();
        }

        public void Detach()
        {
            slider.RemoveHandler(InputElement.PointerPressedEvent, OnPointerPressed);
            slider.RemoveHandler(InputElement.PointerReleasedEvent, OnPointerReleased);
            slider.RemoveHandler(InputElement.PointerCaptureLostEvent, OnPointerCaptureLost);
            slider.LayoutUpdated -= OnLayoutUpdated;
            slider.AttachedToVisualTree -= OnAttachedToVisualTree;
            slider.DetachedFromVisualTree -= OnDetachedFromVisualTree;
            DetachHoverElements();

            if (_isDragging)
            {
                _isDragging = false;
                player.CancelProgressDrag();
            }
        }

        private void OnLayoutUpdated(object? sender, EventArgs e)
        {
            WireHoverElements();
        }

        private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            WireHoverElements();
        }

        private void WireHoverElements()
        {
            var hitArea = slider.GetVisualDescendants().OfType<Control>()
                .FirstOrDefault(control => control.Name == "PART_HitArea");
            if (ReferenceEquals(hitArea, _hitArea) && hitArea is not null)
                return;

            DetachHoverElements();
            _hitArea = hitArea;
            _hoverBubble = slider.GetVisualDescendants().OfType<Border>()
                .FirstOrDefault(control => control.Name == "PART_HoverBubble");
            _hoverBubbleText = slider.GetVisualDescendants().OfType<TextBlock>()
                .FirstOrDefault(control => control.Name == "PART_HoverBubbleText");

            if (_hoverBubble is not null)
            {
                _hoverBubbleTransform = _hoverBubble.RenderTransform as TranslateTransform;
                if (_hoverBubbleTransform is null)
                {
                    _hoverBubbleTransform = new TranslateTransform();
                    _hoverBubble.RenderTransform = _hoverBubbleTransform;
                }
            }

            if (_hitArea is null)
                return;

            _hitArea.AddHandler(InputElement.PointerEnteredEvent, OnHitPointerEntered, RoutingStrategies.Direct,
                handledEventsToo: true);
            _hitArea.AddHandler(InputElement.PointerMovedEvent, OnHitPointerMoved, RoutingStrategies.Tunnel,
                handledEventsToo: true);
            _hitArea.AddHandler(InputElement.PointerExitedEvent, OnHitPointerExited, RoutingStrategies.Direct,
                handledEventsToo: true);
        }

        private void DetachHoverElements()
        {
            if (_hitArea is not null)
            {
                _hitArea.RemoveHandler(InputElement.PointerEnteredEvent, OnHitPointerEntered);
                _hitArea.RemoveHandler(InputElement.PointerMovedEvent, OnHitPointerMoved);
                _hitArea.RemoveHandler(InputElement.PointerExitedEvent, OnHitPointerExited);
                _hitArea = null;
            }

            _hoverBubble = null;
            _hoverBubbleText = null;
            _hoverBubbleTransform = null;
            _isPointerInside = false;
        }

        private void OnHitPointerEntered(object? sender, PointerEventArgs e)
        {
            if (_hitArea is null || !slider.IsEffectivelyEnabled)
                return;

            _isPointerInside = true;
            _lastPointerX = e.GetPosition(_hitArea).X;
            if (_isDragging)
            {
                HideHoverBubble();
                return;
            }

            ShowHoverBubble(_lastPointerX);
        }

        private void OnHitPointerMoved(object? sender, PointerEventArgs e)
        {
            if (_hitArea is null || !slider.IsEffectivelyEnabled)
                return;

            _isPointerInside = true;
            _lastPointerX = e.GetPosition(_hitArea).X;
            if (_isDragging)
            {
                HideHoverBubble();
                return;
            }

            ShowHoverBubble(_lastPointerX);
        }

        private void OnHitPointerExited(object? sender, PointerEventArgs e)
        {
            _isPointerInside = false;
            HideHoverBubble();
        }

        private void ShowHoverBubble(double pointerX)
        {
            if (_hoverBubble is null || _hoverBubbleText is null || _hoverBubbleTransform is null)
                return;

            var hostWidth = _hitArea?.Bounds.Width ?? slider.Bounds.Width;
            var railWidth = Math.Max(1.0, hostWidth - RailInset * 2);
            var railX = Math.Clamp(pointerX - RailInset, 0.0, railWidth);
            var minimum = slider.Minimum;
            var maximum = slider.Maximum;
            var seconds = minimum + railX / railWidth * (maximum - minimum);
            var step = slider.Step > 0.0 ? slider.Step : 1.0;
            seconds = Math.Clamp(Math.Round(minimum + Math.Round((seconds - minimum) / step) * step, 6), minimum, maximum);

            _hoverBubbleText.Text = (string)TimeConverter.Convert(seconds, typeof(string), null,
                CultureInfo.InvariantCulture);

            var bubbleWidth = _hoverBubble.Bounds.Width > 0.0 ? _hoverBubble.Bounds.Width : 44.0;
            var translateX = Math.Clamp(railX + RailInset - bubbleWidth / 2.0, 0.0,
                Math.Max(0.0, railWidth + RailInset * 2 - bubbleWidth));
            if (Math.Abs(_hoverBubbleTransform.X - translateX) > 0.001)
                _hoverBubbleTransform.X = translateX;

            if (!_hoverBubble.IsVisible)
                _hoverBubble.IsVisible = true;
        }

        private void HideHoverBubble()
        {
            if (_hoverBubble is not null && _hoverBubble.IsVisible)
                _hoverBubble.IsVisible = false;
        }

        private void OnPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (!slider.IsEffectivelyEnabled || !e.GetCurrentPoint(slider).Properties.IsLeftButtonPressed)
                return;

            if (_hitArea is not null)
                _lastPointerX = e.GetPosition(_hitArea).X;
            _isDragging = true;
            HideHoverBubble();
            player.BeginProgressDrag();
        }

        private void OnPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            CommitIfDragging();
        }

        private void OnPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            CommitIfDragging();
        }

        private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
        {
            HideHoverBubble();
            DetachHoverElements();

            if (!_isDragging)
                return;

            _isDragging = false;
            player.CancelProgressDrag();
        }

        private bool IsPointerWithinHitArea()
        {
            return _isPointerInside && _hitArea is not null && _lastPointerX >= 0.0 &&
                   _lastPointerX <= _hitArea.Bounds.Width;
        }

        private void CommitIfDragging()
        {
            if (!_isDragging)
                return;

            _isDragging = false;
            player.CommitProgressDrag(slider.Value);

            if (IsPointerWithinHitArea() && slider.IsEffectivelyEnabled)
                ShowHoverBubble(_lastPointerX);
            else
                HideHoverBubble();
        }
    }
}
