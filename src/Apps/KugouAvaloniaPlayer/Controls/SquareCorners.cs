using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;

namespace KugouAvaloniaPlayer.Controls;

/// <summary>
/// Forces square corners on every control, including elements created by SukiUI control
/// themes. Theme templates bind CornerRadius with a higher priority than application styles,
/// so the only reliable override is a local value applied at runtime.
/// </summary>
public static class SquareCorners
{
    private static readonly Dictionary<Type, AvaloniaProperty[]> PropertyCache = new();
    private static readonly HashSet<Control> HookedRoots = new();
    private static long _lastApplyTicks;

    /// <summary>Hooks a window (or any control tree) so all corners stay square.</summary>
    public static void Attach(Control root)
    {
        if (!HookedRoots.Add(root))
            return;

        Apply(root);
        root.AttachedToVisualTree += (_, _) => Apply(root);
        root.LayoutUpdated += (_, _) =>
        {
            var now = DateTime.UtcNow.Ticks;
            if (now - _lastApplyTicks < TimeSpan.TicksPerMillisecond * 100)
                return;
            _lastApplyTicks = now;
            Apply(root);
        };
    }

    /// <summary>Hooks a flyout (including dynamically created MenuFlyout) so its popup stays square.</summary>
    public static void HookFlyout(FlyoutBase flyout)
    {
        if (flyout == null)
            return;
        flyout.Opened -= OnFlyoutOpened;
        flyout.Opened += OnFlyoutOpened;
    }

    /// <summary>Applies the local-value override to the element and its whole tree.</summary>
    public static void Apply(Visual root)
    {
        if (root is AvaloniaObject rootObject)
            ZeroCornerRadius(rootObject);
        if (root is Control rootControl)
            HookOverlay(rootControl);

        foreach (var visual in root.GetVisualDescendants())
        {
            if (visual is AvaloniaObject visualObject)
                ZeroCornerRadius(visualObject);
            if (visual is Control control)
                HookOverlay(control);
        }

        foreach (var logical in root.GetLogicalDescendants())
            if (logical is Control logicalControl)
                HookOverlay(logicalControl);
    }

    private static void HookOverlay(Control control)
    {
        if (control is ContextMenu contextMenu)
        {
            contextMenu.Opened -= OnContextMenuOpened;
            contextMenu.Opened += OnContextMenuOpened;
        }
        else if (control is Popup popup)
        {
            popup.Opened -= OnPopupOpened;
            popup.Opened += OnPopupOpened;
        }

        if (control.ContextFlyout is { } flyout)
        {
            flyout.Opened -= OnFlyoutOpened;
            flyout.Opened += OnFlyoutOpened;
        }

        if (control is Button { Flyout: { } buttonFlyout })
        {
            buttonFlyout.Opened -= OnFlyoutOpened;
            buttonFlyout.Opened += OnFlyoutOpened;
        }
    }

    private static void OnContextMenuOpened(object? sender, EventArgs e)
    {
        if (sender is ContextMenu contextMenu)
            Apply(contextMenu);
    }

    private static void OnPopupOpened(object? sender, EventArgs e)
    {
        if (sender is Popup popup)
        {
            ZeroCornerRadius(popup);
            if (popup.Child is Visual child)
                Apply(child);
        }
    }

    private static void OnFlyoutOpened(object? sender, EventArgs e)
    {
        if (sender is PopupFlyoutBase { Popup: { } popup })
        {
            ZeroCornerRadius(popup);
            if (popup.Child is Visual child)
                Apply(child);
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2072", Justification = "All CornerRadius properties are registered reflective Avalonia properties.")]
    private static void ZeroCornerRadius(AvaloniaObject target)
    {
        foreach (var property in GetCornerRadiusProperties(target.GetType()))
        {
            if (property.PropertyType == typeof(CornerRadius))
                target.SetValue(property, new CornerRadius(0), BindingPriority.LocalValue);
            else if (property.PropertyType == typeof(double))
                target.SetValue(property, 0.0, BindingPriority.LocalValue);
        }
    }

    [UnconditionalSuppressMessage("Trimming", "IL2070", Justification = "All CornerRadius properties are registered reflective Avalonia properties.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "All CornerRadius properties are registered reflective Avalonia properties.")]
    private static AvaloniaProperty[] GetCornerRadiusProperties([DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicFields)] Type type)
    {
        if (PropertyCache.TryGetValue(type, out var cached))
            return cached;

        var properties = new List<AvaloniaProperty>();
        for (var current = type; current != null && current != typeof(object); current = current.BaseType)
        {
            foreach (var field in current.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (!field.Name.EndsWith("CornerRadiusProperty", StringComparison.Ordinal) ||
                    !typeof(AvaloniaProperty).IsAssignableFrom(field.FieldType) ||
                    field.GetValue(null) is not AvaloniaProperty property)
                    continue;
                if (property.PropertyType == typeof(CornerRadius) || property.PropertyType == typeof(double))
                    properties.Add(property);
            }
        }

        return PropertyCache[type] = properties.ToArray();
    }
}
