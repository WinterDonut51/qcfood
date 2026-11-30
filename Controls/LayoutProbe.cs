using System.Reflection;
using System.Text;

namespace QCFood.Controls;

/// <summary>
/// Debug-only. Walks the visual tree and writes, for every element, the bounds it was
/// declared with beside the rectangle it actually rendered into.
///
/// Note on CollectionView: its header and footer are not in Children, so they are
/// followed explicitly. Realised item templates still cannot be reached this way.
/// </summary>
public static class LayoutProbe
{
#if DEBUG
    private static int _seq;

    public static void Capture(ContentPage page, int delayMs = 1200)
    {
        page.Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(delayMs), () => Write(page));
    }

    public static void Dump(ContentPage page) => Write(page);

    private static void Write(ContentPage page)
    {
        try
        {
            var names = new Dictionary<VisualElement, string>();
            foreach (var f in page.GetType().GetFields(
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public))
            {
                if (typeof(VisualElement).IsAssignableFrom(f.FieldType)
                    && f.GetValue(page) is VisualElement ve)
                {
                    names[ve] = f.Name;
                }
            }

            var sb = new StringBuilder();
            var d = DeviceDisplay.Current.MainDisplayInfo;

            sb.AppendLine($"# probe {DateTime.Now:yyyy-MM-dd HH:mm:ss} {page.GetType().Name}");
            sb.AppendLine($"# DISPLAY {d.Width}x{d.Height}px density {d.Density:0.###} = {d.Width / d.Density:0.##}x{d.Height / d.Density:0.##} dip");
            sb.AppendLine($"# {"id",-24}{"what",-22}{"declared",-20}{"actual",-20}parent");

            _seq = 0;
            if (page.Content is IView root) Walk(root, names, sb, 1);

            File.WriteAllText(Path.Combine(FileSystem.AppDataDirectory, "layout.txt"), sb.ToString());
        }
        catch
        {
            // tracing must never take the page down
        }
    }

    private static void Walk(IView view, Dictionary<VisualElement, string> names, StringBuilder sb, int depth)
    {
        if (view is VisualElement v)
        {
            _seq++;

            var id = names.TryGetValue(v, out var n) ? n : $"{v.GetType().Name}{_seq}";

            var what = v switch
            {
                Label l        => Clip(l.Text),
                Button b       => Clip(b.Text),
                Entry e        => Clip(e.Text),
                Image i        => Clip(i.Source?.ToString()),
                GraphicsView   => "graphics",
                _              => ""
            };

            var declared = v.Parent is AbsoluteLayout
                ? Fmt(AbsoluteLayout.GetLayoutBounds(v))
                : "-";

            var actual = v.IsVisible
                ? Fmt(new Rect(v.X, v.Y, v.Width, v.Height))
                : "hidden";

            sb.AppendLine($"{id,-24}{what,-22}{declared,-20}{actual,-20}{v.Parent?.GetType().Name ?? "-"}");
        }

        switch (view)
        {
            case Border bd when bd.Content is IView c:
                Walk(c, names, sb, depth + 1); break;

            case ContentView cv when cv.Content is IView c:
                Walk(c, names, sb, depth + 1); break;

            case ScrollView sv when sv.Content is IView c:
                Walk(c, names, sb, depth + 1); break;

            // the header and footer are not Children, so follow them explicitly
            case StructuredItemsView siv:
                if (siv.Header is IView h)
                {
                    sb.AppendLine($"# --- header of {view.GetType().Name} ---");
                    Walk(h, names, sb, depth + 1);
                }
                if (siv.Footer is IView ftr)
                {
                    sb.AppendLine($"# --- footer of {view.GetType().Name} ---");
                    Walk(ftr, names, sb, depth + 1);
                }
                break;

            case Layout lay:
                foreach (var child in lay.Children)
                    if (child is IView c) Walk(c, names, sb, depth + 1);
                break;
        }
    }

    private static string Clip(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return "";
        s = s.Replace("\r", " ").Replace("\n", " ").Trim();
        return s.Length > 20 ? s.Substring(0, 20) : s;
    }

    private static string Fmt(Rect r) => $"{r.X:0.#},{r.Y:0.#},{r.Width:0.#},{r.Height:0.#}";
#else
    public static void Capture(ContentPage page, int delayMs = 1200) { }
    public static void Dump(ContentPage page) { }
#endif
}