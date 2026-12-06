using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.LogicalTree;
using Avalonia.VisualTree;
using Vela.Avalonia.Controls;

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
    private static readonly HashSet<Control> HookedGlassMenus = new();
    private static readonly HashSet<Control> HookedToastHosts = new();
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

    /// <summary>Hooks a Vela context menu so its popup surface stays square on every open.</summary>
    public static void AttachVelaMenu(VelaContextMenu menu)
    {
        if (menu == null)
            return;
        menu.Opened -= OnVelaMenuOpened;
        menu.Opened += OnVelaMenuOpened;
        ApplyVelaMenuVisual(menu);
    }

    private static void OnVelaMenuOpened(object? sender, EventArgs e)
    {
        if (sender is VelaContextMenu menu)
            ApplyVelaMenuVisual(menu);
    }

    private static void ApplyVelaMenuVisual(VelaContextMenu menu)
    {
        var type = typeof(VelaContextMenu);
        if (type.GetField("_surface", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(menu) is Visual surface)
        {
            Apply(surface);
            return;
        }

        if (type.GetField("_popup", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(menu) is Popup popup &&
            popup.Child is Visual child)
            Apply(child);
    }

    /// <summary>Hooks a Vela glass menu so its trigger and expanded rows stay square.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "Vela's SpringRunner is a pinned dependency with a private tick callback.")]
    public static void AttachVelaGlassMenu(VelaGlassMenu menu)
    {
        if (menu == null || !HookedGlassMenus.Add(menu))
            return;
        Attach(menu);
        menu.Opened -= OnGlassMenuOpened;
        menu.Opened += OnGlassMenuOpened;

        var runner = typeof(VelaGlassMenu)
            .GetField("_runner", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(menu);
        var onTick = runner?.GetType()
            .GetField("_onTick", BindingFlags.Instance | BindingFlags.NonPublic);
        if (onTick?.GetValue(runner) is not Func<double, bool> originalTick)
            return;

        onTick.SetValue(runner, new Func<double, bool>(dt =>
        {
            var active = originalTick(dt);
            Apply(menu);
            return active;
        }));
    }

    private static void OnGlassMenuOpened(object? sender, EventArgs e)
    {
        if (sender is VelaGlassMenu menu)
            Apply(menu);
    }

    /// <summary>Hooks a Vela tray icon so its custom flyout stays square on Windows/macOS.</summary>
    public static void AttachVelaTrayIcon(VelaTrayIcon tray)
    {
        if (tray == null)
            return;
        tray.FlyoutOpened -= OnTrayFlyoutOpened;
        tray.FlyoutOpened += OnTrayFlyoutOpened;
    }

    private static void OnTrayFlyoutOpened(object? sender, EventArgs e)
    {
        if (sender is not VelaTrayIcon tray)
            return;
        var flyout = typeof(VelaTrayIcon)
            .GetField("_flyoutWindow", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(tray) as Visual;
        if (flyout is not null)
            Apply(flyout);
    }

    /// <summary>Hooks a Vela toast host so newly created toast cards stay square.</summary>
    [UnconditionalSuppressMessage("Trimming", "IL2075", Justification = "VelaToastHost is a pinned dependency with a private stack field.")]
    public static void AttachVelaToastHost(VelaToastHost host)
    {
        if (host == null || !HookedToastHosts.Add(host))
            return;
        Attach(host);

        var stack = typeof(VelaToastHost)
            .GetField("_stack", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.GetValue(host) as Panel;
        if (stack == null)
            return;

        stack.Children.CollectionChanged -= OnToastChildrenChanged;
        stack.Children.CollectionChanged += OnToastChildrenChanged;
    }

    private static void OnToastChildrenChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems == null)
            return;
        foreach (var item in e.NewItems)
            if (item is Visual visual)
                Apply(visual);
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
