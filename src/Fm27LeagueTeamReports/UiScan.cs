using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

internal sealed class UiNode
{
    public VisualElement Element { get; init; } = null!;
    public string Text { get; init; } = "";
    public string Name { get; init; } = "";
    public Rect Bound { get; init; }
    public IPanel? Panel { get; init; }
}

internal static class UiScan
{
    public static List<UIDocument> FindDocuments()
    {
        var result = new List<UIDocument>();
        UnityEngine.Object[] found;
        try
        {
            found = Resources.FindObjectsOfTypeAll(typeof(UIDocument));
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Could not scan UI documents: {ex.Message}");
            return result;
        }

        if (found == null)
        {
            return result;
        }

        for (var i = 0; i < found.Length; i++)
        {
            var document = AsDocument(found[i]);
            if (document != null)
            {
                result.Add(document);
            }
        }

        return result;
    }

    public static List<VisualElement> FindRoots()
    {
        var roots = new List<VisualElement>();
        foreach (var document in FindDocuments())
        {
            try
            {
                var root = document.rootVisualElement;
                if (root != null)
                {
                    roots.Add(root);
                }
            }
            catch (Exception)
            {
                // A document can disappear while the screen changes.
            }
        }

        return roots;
    }

    public static List<UiNode> CollectTextNodes()
    {
        var nodes = new List<UiNode>();
        foreach (var root in FindRoots())
        {
            Walk(root, nodes, 0);
        }

        return nodes;
    }

    public static UiNode? FindByText(string text, bool exact = true)
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            var match = exact ? TextRules.SameName(node.Text, text) : TextRules.ContainsName(node.Text, text);
            if (!match)
            {
                continue;
            }

            if (best == null || Area(node.Bound) < Area(best.Bound))
            {
                best = node;
            }
        }

        return best;
    }

    public static UiNode? FindClubTitle(string? expectedClub = null)
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!TextRules.IsLikelyClubName(node.Text))
            {
                continue;
            }

            if (expectedClub != null && !TextRules.SameName(node.Text, expectedClub) && !TextRules.ContainsName(node.Text, expectedClub))
            {
                continue;
            }

            // Club titles sit in the upper-left of the club page.
            if (node.Bound.y > 180f || node.Bound.x > 520f)
            {
                continue;
            }

            if (best == null || node.Bound.y < best.Bound.y || (Math.Abs(node.Bound.y - best.Bound.y) < 4f && node.Bound.height > best.Bound.height))
            {
                best = node;
            }
        }

        return best;
    }

    public static bool LooksLikeClubPage()
    {
        var texts = VisibleTexts();
        var hasOverview = false;
        var hasTeamReport = false;
        foreach (var text in texts)
        {
            if (TextRules.SameName(text, "Overview"))
            {
                hasOverview = true;
            }

            if (TextRules.SameName(text, "Team Report") || TextRules.SameName(text, "Main Stadium"))
            {
                hasTeamReport = true;
            }
        }

        return hasOverview && hasTeamReport && FindClubTitle() != null;
    }

    public static bool LooksLikeLeagueScreen()
    {
        if (LooksLikeClubPage())
        {
            return false;
        }

        var labels = VisibleTexts();
        var clubs = CollectLeagueClubs();
        if (TextRules.LooksLikeLeagueTableHeader(labels) && clubs.Count >= 8)
        {
            return true;
        }

        foreach (var label in labels)
        {
            if (TextRules.ContainsName(label, "Premier League") || TextRules.ContainsName(label, "League Table"))
            {
                return clubs.Count >= 8;
            }
        }

        foreach (var root in FindRoots())
        {
            if (NameLooksLikeLeague(root) && clubs.Count >= 8)
            {
                return true;
            }
        }

        return clubs.Count >= 12;
    }

    public static List<string> CollectLeagueClubs()
    {
        var clubs = new List<(string Name, float Y, float X)>();
        foreach (var node in CollectTextNodes())
        {
            if (!TextRules.IsLikelyClubName(node.Text))
            {
                continue;
            }

            if (node.Bound.width < 28f || node.Bound.height < 6f || node.Bound.height > 56f)
            {
                continue;
            }

            // League tables sit in the main content area, below the top bar.
            if (node.Bound.y < 48f)
            {
                continue;
            }

            // On the Heffem league overview the table sits on the left.
            if (node.Bound.x > 520f)
            {
                continue;
            }

            clubs.Add((TextRules.Normalize(node.Text), node.Bound.y, node.Bound.x));
        }

        clubs.Sort((a, b) =>
        {
            var byY = a.Y.CompareTo(b.Y);
            return byY != 0 ? byY : a.X.CompareTo(b.X);
        });

        var unique = new List<string>();
        foreach (var club in clubs)
        {
            var exists = false;
            foreach (var seen in unique)
            {
                if (TextRules.SameName(seen, club.Name))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists)
            {
                unique.Add(club.Name);
            }
        }

        return unique;
    }

    public static List<string> VisibleTexts()
    {
        var texts = new List<string>();
        foreach (var node in CollectTextNodes())
        {
            texts.Add(node.Text);
        }

        return texts;
    }

    public static List<UiNode> FindMenuItems()
    {
        var items = new List<UiNode>();
        foreach (var node in CollectTextNodes())
        {
            if (node.Bound.height < 10f || node.Bound.height > 42f || node.Bound.width < 40f)
            {
                continue;
            }

            if (node.Text.Length == 0)
            {
                continue;
            }

            items.Add(node);
        }

        return items;
    }

    private static void Walk(VisualElement element, List<UiNode> nodes, int depth)
    {
        if (element == null || depth > 40)
        {
            return;
        }

        try
        {
            if (!element.visible)
            {
                return;
            }
        }
        catch (Exception)
        {
            return;
        }

        var text = ReadText(element);
        if (!string.IsNullOrWhiteSpace(text))
        {
            Rect bound;
            try
            {
                bound = element.worldBound;
            }
            catch (Exception)
            {
                bound = element.layout;
            }

            if (bound.width > 1f && bound.height > 1f)
            {
                nodes.Add(new UiNode
                {
                    Element = element,
                    Text = TextRules.Normalize(text),
                    Name = SafeName(element),
                    Bound = bound,
                    Panel = element.panel
                });
            }
        }

        int count;
        try
        {
            count = element.childCount;
        }
        catch (Exception)
        {
            return;
        }

        for (var i = 0; i < count; i++)
        {
            VisualElement child;
            try
            {
                child = element.ElementAt(i);
            }
            catch (Exception)
            {
                continue;
            }

            Walk(child, nodes, depth + 1);
        }
    }

    private static string ReadText(VisualElement element)
    {
        try
        {
            var textProperty = element.GetType().GetProperty("text");
            if (textProperty != null)
            {
                var value = textProperty.GetValue(element) as string;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
        }
        catch (Exception)
        {
            // Fall through to the tooltip.
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(element.tooltip))
            {
                return element.tooltip;
            }
        }
        catch (Exception)
        {
            // Ignore unreadable tooltips.
        }

        return string.Empty;
    }

    private static string SafeName(VisualElement element)
    {
        try
        {
            return element.name ?? string.Empty;
        }
        catch (Exception)
        {
            return string.Empty;
        }
    }

    private static bool NameLooksLikeLeague(VisualElement element, int depth = 0)
    {
        if (element == null || depth > 12)
        {
            return false;
        }

        var name = SafeName(element);
        if (name.IndexOf("LeagueTable", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("CompetitionOverview", StringComparison.OrdinalIgnoreCase) >= 0 ||
            name.IndexOf("LeagueOverview", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            return true;
        }

        int count;
        try
        {
            count = element.childCount;
        }
        catch (Exception)
        {
            return false;
        }

        for (var i = 0; i < count; i++)
        {
            try
            {
                if (NameLooksLikeLeague(element.ElementAt(i), depth + 1))
                {
                    return true;
                }
            }
            catch (Exception)
            {
                // Keep scanning siblings.
            }
        }

        return false;
    }

    private static float Area(Rect rect) => Math.Max(1f, rect.width) * Math.Max(1f, rect.height);

    private static UIDocument? AsDocument(UnityEngine.Object? value)
    {
        if (value == null)
        {
            return null;
        }

        try
        {
            if (value is UIDocument document)
            {
                return document;
            }
        }
        catch (Exception)
        {
            // IL2CPP objects sometimes reject the managed cast.
        }

        try
        {
            if (value.GetType().Name == "UIDocument")
            {
                return (UIDocument)value;
            }
        }
        catch (Exception)
        {
            return null;
        }

        return null;
    }
}
