using System;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace KugouAvaloniaPlayer.Behaviors;

public static class ImePlaceholderBehavior
{
    private sealed class State
    {
        public string OriginalPlaceholder { get; set; } = string.Empty;
        public bool IsHidden { get; set; }
    }

    private static readonly ConditionalWeakTable<TextBox, State> States = new();

    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("IsEnabled", typeof(ImePlaceholderBehavior));

    static ImePlaceholderBehavior()
    {
        IsEnabledProperty.Changed.AddClassHandler<TextBox>((box, e) =>
        {
            if (e.NewValue is true)
                Attach(box);
            else
                Detach(box);
        });
    }

    public static bool GetIsEnabled(TextBox control) => control.GetValue(IsEnabledProperty);

    public static void SetIsEnabled(TextBox control, bool value) => control.SetValue(IsEnabledProperty, value);

    private static void Attach(TextBox box)
    {
        if (States.TryGetValue(box, out _))
            return;

        States.Add(box, new State { OriginalPlaceholder = box.PlaceholderText ?? string.Empty });
        box.KeyDown += OnKeyDown;
        box.TextInput += OnTextInput;
        box.LostFocus += OnLostFocus;
        box.PropertyChanged += OnBoxPropertyChanged;
    }

    private static void Detach(TextBox box)
    {
        if (!States.TryGetValue(box, out var state))
            return;

        if (state.IsHidden)
            box.PlaceholderText = state.OriginalPlaceholder;

        box.KeyDown -= OnKeyDown;
        box.TextInput -= OnTextInput;
        box.LostFocus -= OnLostFocus;
        box.PropertyChanged -= OnBoxPropertyChanged;
        States.Remove(box);
    }

    private static void OnKeyDown(object? sender, KeyEventArgs e) => HidePlaceholder(sender as TextBox);

    private static void OnTextInput(object? sender, TextInputEventArgs e) => HidePlaceholder(sender as TextBox);

    private static void OnLostFocus(object? sender, RoutedEventArgs e) => RestorePlaceholder(sender as TextBox);

    private static void OnBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == TextBox.TextProperty)
            RestorePlaceholder(sender as TextBox);
    }

    private static void HidePlaceholder(TextBox? box)
    {
        if (box is null || !States.TryGetValue(box, out var state) || state.IsHidden)
            return;

        state.IsHidden = true;
        box.PlaceholderText = string.Empty;
    }

    private static void RestorePlaceholder(TextBox? box)
    {
        if (box is null || !States.TryGetValue(box, out var state) || !state.IsHidden)
            return;

        state.IsHidden = false;
        box.PlaceholderText = state.OriginalPlaceholder;
    }
}
