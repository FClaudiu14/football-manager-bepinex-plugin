using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Fm27LeagueTeamReports;

internal sealed class ScoutRow
{
    public ScoutRow(string name, string jca, string jpa)
    {
        Name = name;
        Jca = jca;
        Jpa = jpa;
    }

    public string Name { get; }
    public string Jca { get; }
    public string Jpa { get; }
}

internal sealed class UiNode
{
    public VisualElement Element { get; init; } = null!;
    public string Text { get; init; } = "";
    public string Name { get; init; } = "";
    public Rect Bound { get; init; }
    public IPanel? Panel { get; init; }
    public bool OnScreen { get; init; }
}

internal static class UiScan
{
    private static readonly List<UIDocument> KnownDocuments = new();
    private static int _lastLoggedCount = -1;
    private static int _refreshCountdown;
    private static int _cacheFrame = -1;
    private static List<UiNode>? _cachedNodes;
    private static int _lastVisited;
    private static int _lastTextCount;

    private static bool _loggedMissingInstance;

    public static void NoteMissingInstance()
    {
        if (_loggedMissingInstance)
        {
            return;
        }

        _loggedMissingInstance = true;
        Plugin.Log.LogWarning("UIDocument update ran without an instance.");
    }

    public static void Remember(UIDocument? document)
    {
        if (document == null)
        {
            return;
        }

        for (var i = 0; i < KnownDocuments.Count; i++)
        {
            if (ReferenceEquals(KnownDocuments[i], document))
            {
                return;
            }
        }

        KnownDocuments.Add(document);
    }

    public static List<UIDocument> FindDocuments()
    {
        var result = new List<UIDocument>();
        for (var i = KnownDocuments.Count - 1; i >= 0; i--)
        {
            var known = KnownDocuments[i];
            if (known == null)
            {
                KnownDocuments.RemoveAt(i);
                continue;
            }

            result.Add(known);
        }

        var frame = Time.frameCount;
        if (result.Count == 0 || frame - _refreshCountdown >= 120 || _refreshCountdown == 0)
        {
            _refreshCountdown = frame == 0 ? 1 : frame;
            foreach (var found in FindDocumentsByReflection())
            {
                Remember(found);
                if (!result.Contains(found))
                {
                    result.Add(found);
                }
            }
        }

        if (_lastLoggedCount != result.Count)
        {
            _lastLoggedCount = result.Count;
            Plugin.Log.LogInfo($"UI scan found {result.Count} documents.");
        }

        return result;
    }

    private static bool _loggedSearchMethods;

    private static List<UIDocument> FindDocumentsByReflection()
    {
        var result = new List<UIDocument>();
        try
        {
            LogSearchMethodsOnce();
            foreach (var type in new[] { typeof(Resources), typeof(UnityEngine.Object) })
            {
                foreach (var method in SafeMethods(type))
                {
                    if (method.Name is not ("FindObjectsOfTypeAll" or "FindObjectsOfType" or "FindObjectsByType"))
                    {
                        continue;
                    }

                    var raw = InvokeSearch(method);
                    foreach (var item in Enumerate(raw))
                    {
                        var document = AsDocument(item as UnityEngine.Object);
                        if (document != null && !result.Contains(document))
                        {
                            result.Add(document);
                        }
                    }

                    if (result.Count > 0)
                    {
                        return result;
                    }
                }
            }

            Plugin.Log.LogWarning("No UI document search method returned any documents.");
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning("UI document search failed: " + ex.Message);
        }

        return result;
    }

    private static object? InvokeSearch(System.Reflection.MethodInfo method)
    {
        try
        {
            if (method.IsGenericMethodDefinition)
            {
                var parameters = method.GetParameters();
                if (parameters.Length != 0)
                {
                    return null;
                }

                return method.MakeGenericMethod(typeof(UIDocument)).Invoke(null, null);
            }

            var args = method.GetParameters();
            if (args.Length == 0 || !args[0].ParameterType.Name.Contains("Type"))
            {
                return null;
            }

            object typeArg = typeof(UIDocument);
            if (args[0].ParameterType != typeof(Type))
            {
                var of = typeof(Il2CppInterop.Runtime.Il2CppType).GetMethod("Of");
                if (of == null)
                {
                    return null;
                }

                typeArg = of.MakeGenericMethod(typeof(UIDocument)).Invoke(null, null)!;
            }

            var callArgs = new object?[args.Length];
            callArgs[0] = typeArg;
            for (var i = 1; i < args.Length; i++)
            {
                if (args[i].HasDefaultValue)
                {
                    callArgs[i] = args[i].DefaultValue;
                }
                else if (args[i].ParameterType == typeof(bool))
                {
                    callArgs[i] = true;
                }
                else
                {
                    return null;
                }
            }

            return method.Invoke(null, callArgs);
        }
        catch (Exception ex)
        {
            var message = ex.InnerException?.Message ?? ex.Message;
            if (message.IndexOf("Ambiguous", StringComparison.OrdinalIgnoreCase) < 0)
            {
                Plugin.Log.LogWarning($"UI search {method.Name} failed: {message}");
            }

            return null;
        }
    }

    private static System.Reflection.MethodInfo[] SafeMethods(Type type)
    {
        try
        {
            return type.GetMethods();
        }
        catch (Exception ex)
        {
            Plugin.Log.LogWarning($"Could not list methods on {type.Name}: {ex.Message}");
            return Array.Empty<System.Reflection.MethodInfo>();
        }
    }

    private static void LogSearchMethodsOnce()
    {
        if (_loggedSearchMethods)
        {
            return;
        }

        _loggedSearchMethods = true;
        foreach (var type in new[] { typeof(Resources), typeof(UnityEngine.Object) })
        {
            foreach (var method in SafeMethods(type))
            {
                if (method.Name.Contains("FindObjects"))
                {
                    Plugin.Log.LogInfo("Search method: " + type.Name + "." + method);
                }
            }
        }
    }

    private static List<object> Enumerate(object? raw)
    {
        var items = new List<object>();
        if (raw == null)
        {
            return items;
        }

        if (raw is System.Collections.IEnumerable enumerable)
        {
            foreach (var item in enumerable)
            {
                if (item != null)
                {
                    items.Add(item);
                }
            }

            return items;
        }

        var lengthProperty = raw.GetType().GetProperty("Length") ?? raw.GetType().GetProperty("Count");
        var indexer = raw.GetType().GetProperty("Item");
        if (lengthProperty == null || indexer == null)
        {
            return items;
        }

        var length = Convert.ToInt32(lengthProperty.GetValue(raw));
        for (var i = 0; i < length; i++)
        {
            var item = indexer.GetValue(raw, new object[] { i });
            if (item != null)
            {
                items.Add(item);
            }
        }

        return items;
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
        var frame = Time.frameCount;
        if (_cachedNodes != null && _cacheFrame == frame)
        {
            return _cachedNodes;
        }

        var nodes = new List<UiNode>();
        _lastVisited = 0;
        foreach (var root in FindRoots())
        {
            Walk(root, nodes, 0);
        }

        _lastTextCount = nodes.Count;
        _cacheFrame = frame;
        _cachedNodes = nodes;
        return nodes;
    }

    public static string Describe()
    {
        CollectTextNodes();
        var builder = new System.Text.StringBuilder();
        builder.AppendLine($"Documents: {FindDocuments().Count}");
        builder.AppendLine($"Walked elements: {_lastVisited}");
        builder.AppendLine($"Text nodes: {_lastTextCount}");
        builder.AppendLine("Roots:");
        foreach (var root in FindRoots())
        {
            var visible = "?";
            try
            {
                visible = root.visible ? "yes" : "no";
            }
            catch (Exception)
            {
                visible = "unreadable";
            }

            builder.AppendLine($"  {SafeName(root)} children={ChildrenOf(root).Count} visible={visible}");
        }

        return builder.ToString();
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

            if (!node.OnScreen)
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

    public static UiNode? FindVisibleText(string text, float maxY = 80f)
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.y > maxY || !TextRules.SameName(node.Text, text))
            {
                continue;
            }

            if (best == null || node.Bound.y < best.Bound.y)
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
            if (!node.OnScreen || !TextRules.IsLikelyClubName(node.Text) || LooksLikeSquadLabel(node.Text))
            {
                continue;
            }

            // The club name sits beside the logo, below the squad tabs.
            if (node.Bound.y < 90f || node.Bound.y > 190f || node.Bound.x > 560f || node.Bound.height < 18f || SquadMenu.IsHeaderSquadTab(node.Text))
            {
                continue;
            }

            if (best == null || node.Bound.height > best.Bound.height + 1f || (Math.Abs(node.Bound.height - best.Bound.height) < 2f && node.Bound.y < best.Bound.y))
            {
                best = node;
            }
        }

        if (best != null)
        {
            return best;
        }

        if (expectedClub == null)
        {
            return null;
        }

        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || LooksLikeSquadLabel(node.Text))
            {
                continue;
            }

            if (!TextRules.ClubNamesMatch(node.Text, expectedClub))
            {
                continue;
            }

            if (node.Bound.y > 190f || node.Bound.x > 560f)
            {
                continue;
            }

            if (best == null || node.Bound.height > best.Bound.height)
            {
                best = node;
            }
        }

        return best;
    }

    private static bool LooksLikeSquadLabel(string text)
    {
        var folded = TextRules.Fold(text);
        return folded.Contains("u21") || folded.Contains("u18") || folded.Contains("u23") ||
               folded.Contains("under ") || folded.Contains("reserve") || folded.EndsWith(" squad", StringComparison.Ordinal);
    }

    public static UiNode? FindRecruitmentTableAnchor()
    {
        UiNode? job = null;
        foreach (var node in CollectTextNodes())
        {
            if (node.OnScreen && (TextRules.SameName(node.Text, "Scout") || TextRules.SameName(node.Text, "Chief Scout")))
            {
                job = node;
                break;
            }
        }

        if (job != null)
        {
            foreach (var node in CollectTextNodes())
            {
                if (!node.OnScreen || Math.Abs(node.Bound.y - job.Bound.y) > 10f || node.Bound.x >= job.Bound.x)
                {
                    continue;
                }

                if (TextRules.IsLikelyScoutName(node.Text) && (node.Text.Contains(' ') || node.Text.Contains('\'')))
                {
                    return node;
                }
            }

            return job;
        }

        return FindByText("Recruitment Team");
    }

    public static UiNode? FindTopBarSearch()
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.y > 42f || node.Bound.x < 900f)
            {
                continue;
            }

            if (!TextRules.SameName(node.Text, "Search") && !TextRules.SameName(node.Name, "Search"))
            {
                continue;
            }

            if (best == null || node.Bound.x > best.Bound.x)
            {
                best = node;
            }
        }

        return best;
    }

    public static bool LooksLikeClubPage()
    {
        var texts = OnScreenTexts();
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

    public static UiNode? FindClubLeagueLink()
    {
        var title = FindClubTitle();
        if (title == null)
        {
            return null;
        }

        UiNode? afterDot = null;
        UiNode? underClub = null;
        var sawDot = false;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen)
            {
                continue;
            }

            if (node.Bound.y < title.Bound.y + title.Bound.height - 6f || node.Bound.y > title.Bound.y + title.Bound.height + 28f)
            {
                continue;
            }

            if (node.Bound.x + 4f < title.Bound.x || node.Bound.x > title.Bound.x + title.Bound.width + 80f)
            {
                continue;
            }

            if (TextRules.SameName(node.Text, "·") || TextRules.SameName(node.Text, "-"))
            {
                sawDot = true;
                continue;
            }

            if (sawDot && (afterDot == null || node.Bound.x < afterDot.Bound.x))
            {
                afterDot = node;
            }

            if (underClub == null || node.Bound.x > underClub.Bound.x)
            {
                underClub = node;
            }
        }

        return afterDot ?? underClub;
    }

    public static bool LooksLikeLeagueScreen()
    {
        if (LooksLikeClubPage())
        {
            LogDetection(false, "club page");
            return false;
        }

        var competition = CompetitionName(CollectTextNodes());
        var tabs = CountCompetitionTabs(OnScreenTextsNearTop());
        var clubs = CollectLeagueClubs();
        if (TextRules.IsLeagueMenuPage(competition, tabs) && clubs.Count >= 2)
        {
            LogDetection(true, competition + ", tabs " + tabs + ", clubs " + clubs.Count);
            return true;
        }

        LogDetection(false, $"competition={competition ?? "none"} tabs={tabs} clubs={clubs.Count}");
        return false;
    }

    public static bool LooksLikeLeagueMenu()
    {
        if (LooksLikeClubPage())
        {
            return false;
        }

        var competition = CompetitionName(CollectTextNodes());
        var tabs = CountCompetitionTabs(OnScreenTextsNearTop());
        if (TextRules.IsLeagueMenuPage(competition, tabs))
        {
            LogDetection(true, competition + ", tabs " + tabs);
            return true;
        }

        LogDetection(false, $"competition={competition ?? "none"} tabs={tabs}");
        return false;
    }

    public static List<string> OnScreenTexts()
    {
        var texts = new List<string>();
        foreach (var node in CollectTextNodes())
        {
            if (node.OnScreen)
            {
                texts.Add(node.Text);
            }
        }

        return texts;
    }

    public static List<string> CollectLeagueClubs()
    {
        var names = new List<string>();
        foreach (var node in CollectLeagueClubNodes())
        {
            names.Add(node.Text);
        }

        return names;
    }

    public static List<UiNode> CollectLeagueClubNodes()
    {
        var nodes = CollectTextNodes();
        var cells = new List<TableCell>();
        foreach (var node in nodes)
        {
            if (!node.OnScreen)
            {
                continue;
            }

            cells.Add(new TableCell(node.Text, node.Name, node.Bound.x, node.Bound.y, node.Bound.width, node.Bound.height));
        }

        var picked = LeagueTable.ClubsForCompetition(cells, CompetitionName(nodes));
        var result = new List<UiNode>();
        foreach (var cell in picked)
        {
            foreach (var node in nodes)
            {
                if (node.OnScreen &&
                    TextRules.SameName(node.Text, cell.Text) &&
                    Math.Abs(node.Bound.x - cell.X) < 1f &&
                    Math.Abs(node.Bound.y - cell.Y) < 1f)
                {
                    result.Add(node);
                    break;
                }
            }
        }

        return result;
    }

    public static string? FindManagedClub()
    {
        return HumanClub.Read(CollectLeagueClubs());
    }

    public static bool MenuLooksLikeOwnClub(string clubName)
    {
        if (FindByText("Get Team Report") != null)
        {
            return false;
        }

        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen)
            {
                continue;
            }

            if (TextRules.SameName(node.Text, "Hold Team Meeting"))
            {
                return true;
            }

            if (TextRules.SameName(node.Text, clubName + " Overview") || TextRules.SameName(node.Text, clubName + " Squad"))
            {
                return true;
            }
        }

        return false;
    }

    public static bool ClubMenuOpen(string clubName)
    {
        if (FindByText("Get Team Report") != null || FindByText("Hold Team Meeting") != null)
        {
            return true;
        }

        var editor = FindByText("In-Game Editor");
        var news = FindByText("News");
        return editor != null &&
               news != null &&
               editor.Bound.y > 100f &&
               Math.Abs(editor.Bound.y - news.Bound.y) < 80f;
    }

    public static List<ScoutRow> CollectRecruitmentScouts()
    {
        var rows = new List<ScoutRow>();
        var nodes = CollectTextNodes();
        float? jcaX = null;
        float? jpaX = null;
        foreach (var node in nodes)
        {
            if (!node.OnScreen)
            {
                continue;
            }

            if (TextRules.SameName(node.Text, "JCA") || TextRules.SameName(node.Text, "Judging Player Ability"))
            {
                jcaX = node.Bound.x;
            }

            if (TextRules.SameName(node.Text, "JPA") || TextRules.SameName(node.Text, "Judging Player Potential"))
            {
                jpaX = node.Bound.x;
            }
        }

        foreach (var job in nodes)
        {
            if (!job.OnScreen || (!TextRules.SameName(job.Text, "Scout") && !TextRules.SameName(job.Text, "Chief Scout")))
            {
                continue;
            }

            UiNode? person = null;
            foreach (var node in nodes)
            {
                if (!node.OnScreen || Math.Abs(node.Bound.y - job.Bound.y) > 10f || node.Bound.x >= job.Bound.x)
                {
                    continue;
                }

                if (!TextRules.IsLikelyScoutName(node.Text) || (!node.Text.Contains(' ') && !node.Text.Contains('\'')))
                {
                    continue;
                }

                if (person == null || node.Bound.x < person.Bound.x)
                {
                    person = node;
                }
            }

            if (person == null)
            {
                continue;
            }

            var numbers = new List<UiNode>();
            foreach (var node in nodes)
            {
                if (!node.OnScreen || Math.Abs(node.Bound.y - job.Bound.y) > 10f || node.Bound.x <= job.Bound.x)
                {
                    continue;
                }

                if (int.TryParse(node.Text, out var value) && value >= 1 && value <= 20)
                {
                    numbers.Add(node);
                }
            }

            numbers.Sort((left, right) => left.Bound.x.CompareTo(right.Bound.x));
            var jca = PickAttribute(numbers, jcaX, 0);
            var jpa = PickAttribute(numbers, jpaX, 1);
            if (jca == null || jpa == null)
            {
                continue;
            }

            var exists = false;
            foreach (var row in rows)
            {
                if (TextRules.SameName(row.Name, person.Text))
                {
                    exists = true;
                    break;
                }
            }

            if (!exists && TextRules.IsLikelyScoutName(person.Text))
            {
                rows.Add(new ScoutRow(person.Text, jca, jpa));
            }
        }

        return rows;
    }

    private static string? PickAttribute(List<UiNode> numbers, float? columnX, int fallbackIndex)
    {
        if (columnX != null)
        {
            UiNode? best = null;
            foreach (var node in numbers)
            {
                if (best == null || Math.Abs(node.Bound.x - columnX.Value) < Math.Abs(best.Bound.x - columnX.Value))
                {
                    best = node;
                }
            }

            if (best != null && Math.Abs(best.Bound.x - columnX.Value) < 80f)
            {
                return best.Text;
            }
        }

        return fallbackIndex < numbers.Count ? numbers[fallbackIndex].Text : null;
    }

    public static List<UiNode> CollectTeamReportSquadNodes(UiNode report, string clubName)
    {
        var items = new List<UiNode>();
        var clubTitle = FindClubTitle(clubName)?.Text;
        foreach (var node in FindMenuItems())
        {
            if (!SquadMenu.IsSubmenuSquad(node.Text, node.Bound.x, node.Bound.y, node.Bound.width, report.Bound.x, report.Bound.y, report.Bound.width, clubName, clubTitle))
            {
                continue;
            }

            items.Add(node);
        }

        items.Sort((left, right) =>
        {
            var y = left.Bound.y.CompareTo(right.Bound.y);
            return y != 0 ? y : left.Bound.x.CompareTo(right.Bound.x);
        });
        return items;
    }

    public static UiNode? FindSquadMenuItem(string squadName, UiNode? report, string clubName)
    {
        if (report == null)
        {
            return null;
        }

        UiNode? best = null;
        foreach (var node in CollectTeamReportSquadNodes(report, clubName))
        {
            if (!TextRules.SameName(node.Text, squadName))
            {
                continue;
            }

            if (best == null || node.Bound.y < best.Bound.y)
            {
                best = node;
            }
        }

        return best;
    }

    public static bool ConfirmPopupOpen()
    {
        var yes = false;
        var no = false;
        var scoutTeam = false;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen)
            {
                continue;
            }

            if (TextRules.SameName(node.Text, "Yes"))
            {
                yes = true;
            }

            if (TextRules.SameName(node.Text, "No"))
            {
                no = true;
            }

            if (TextRules.ContainsName(node.Text, "Scout Team") ||
                TextRules.ContainsName(node.Text, "Do not show this message again") ||
                TextRules.ContainsName(node.Text, "compile a team report"))
            {
                scoutTeam = true;
            }
        }

        return scoutTeam || (yes && no);
    }

    public static UiNode? FindPopupYes()
    {
        return FindByText("Yes");
    }

    public static UiNode? FindHidePopupAgain()
    {
        foreach (var node in CollectTextNodes())
        {
            if (node.OnScreen && TextRules.ContainsName(node.Text, "Do not show this message again"))
            {
                return node;
            }
        }

        return null;
    }

    public static UiNode? FindScoutPickerItem(string scoutName, UiNode? squad)
    {
        UiNode? best = null;
        foreach (var node in FindMenuItems())
        {
            if (!node.OnScreen || !TextRules.SameName(node.Text, scoutName))
            {
                continue;
            }

            if (squad != null && node.Bound.x + 8f < squad.Bound.x)
            {
                continue;
            }

            if (node.Bound.y <= SquadMenu.HeaderTabMaxY)
            {
                continue;
            }

            if (best == null || (squad != null && Math.Abs(node.Bound.y - squad.Bound.y) < Math.Abs(best.Bound.y - squad.Bound.y)))
            {
                best = node;
            }
        }

        return best;
    }

    public static List<string> CollectTeamScouts()
    {
        var nodes = CollectTextNodes();
        var names = new List<string>();
        foreach (var role in nodes)
        {
            if (!role.OnScreen || !TextRules.IsScoutRole(role.Text))
            {
                continue;
            }

            UiNode? person = null;
            foreach (var node in nodes)
            {
                if (!node.OnScreen || Math.Abs(node.Bound.y - role.Bound.y) > 12f)
                {
                    continue;
                }

                if (node.Bound.x >= role.Bound.x - 4f)
                {
                    continue;
                }

                if (!TextRules.IsLikelyScoutName(node.Text) || !node.Text.Contains(' '))
                {
                    continue;
                }

                if (person == null || node.Bound.x > person.Bound.x)
                {
                    person = node;
                }
            }

            if (person != null)
            {
                var exists = false;
                foreach (var seen in names)
                {
                    if (TextRules.SameName(seen, person.Text))
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    names.Add(person.Text);
                }
            }
        }

        return names;
    }

    public static UiNode? FindLeagueClub(string clubName)
    {
        foreach (var node in CollectLeagueClubNodes())
        {
            if (TextRules.SameName(node.Text, clubName))
            {
                return node;
            }
        }

        return null;
    }

    public static UiNode? FindCompetitionTab(string tabName)
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || !TextRules.SameName(node.Text, tabName))
            {
                continue;
            }

            if (node.Bound.y < 36f || node.Bound.y > 110f)
            {
                continue;
            }

            if (best == null || node.Bound.x < best.Bound.x)
            {
                best = node;
            }
        }

        return best;
    }

    public static UiNode? FindStagesMenuItem()
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || !TextRules.SameName(node.Text, "Stages"))
            {
                continue;
            }

            if (node.Bound.y < 80f || node.Bound.y > 220f || node.Bound.x > 900f)
            {
                continue;
            }

            if (best == null || node.Bound.y < best.Bound.y)
            {
                best = node;
            }
        }

        return best;
    }

    public static bool OnStagesPage()
    {
        return FindStageMenu() != null && FindStagesMenuItem() == null;
    }

    public static UiNode? FindStageMenu()
    {
        var nodes = CollectTextNodes();
        var cells = new List<TableCell>();
        foreach (var node in nodes)
        {
            if (!node.OnScreen)
            {
                continue;
            }

            cells.Add(new TableCell(node.Text, node.Name, node.Bound.x, node.Bound.y, node.Bound.width, node.Bound.height));
        }

        var picked = StageMenu.SecondDropdown(cells);
        if (picked == null)
        {
            return null;
        }

        foreach (var node in nodes)
        {
            if (node.OnScreen &&
                TextRules.SameName(node.Text, picked.Value.Text) &&
                Math.Abs(node.Bound.x - picked.Value.X) < 1f &&
                Math.Abs(node.Bound.y - picked.Value.Y) < 1f)
            {
                return node;
            }
        }

        return null;
    }

    public static bool StageMenuOpen()
    {
        var menu = FindStageMenu();
        if (menu == null)
        {
            return false;
        }

        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || !IsOpenStageMenuItem(menu, node))
            {
                continue;
            }

            if (StageChoice.IsTableMenu(node.Text) || IsStageSubmenuItem(node))
            {
                return true;
            }
        }

        return false;
    }

    public static UiNode? FindStageChoice(string choice)
    {
        var menu = FindStageMenu();
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || !TextRules.SameName(node.Text, choice))
            {
                continue;
            }

            if (menu != null && !IsOpenStageMenuItem(menu, node) && !IsStageSubmenuItem(node))
            {
                continue;
            }

            if (best == null || node.Bound.y > best.Bound.y)
            {
                best = node;
            }
        }

        return best;
    }

    public static List<string> StageMenuChoiceLabels()
    {
        var labels = new List<string>();
        var menu = FindStageMenu();
        if (menu == null)
        {
            return labels;
        }

        foreach (var node in CollectTextNodes())
        {
            if (node.OnScreen && (IsOpenStageMenuItem(menu, node) || IsStageSubmenuItem(node)))
            {
                labels.Add(node.Text);
            }
        }

        return labels;
    }

    private static bool IsStageSubmenuItem(UiNode node)
    {
        UiNode? leagueTable = null;
        var menu = FindStageMenu();
        foreach (var candidate in CollectTextNodes())
        {
            if (!candidate.OnScreen || !TextRules.SameName(candidate.Text, "League Table"))
            {
                continue;
            }

            if (menu != null && !IsOpenStageMenuItem(menu, candidate))
            {
                continue;
            }

            leagueTable = candidate;
            break;
        }

        if (leagueTable == null)
        {
            return false;
        }

        return StageMenu.IsSubmenuItem(
            new TableCell(leagueTable.Text, leagueTable.Name, leagueTable.Bound.x, leagueTable.Bound.y, leagueTable.Bound.width, leagueTable.Bound.height),
            new TableCell(node.Text, node.Name, node.Bound.x, node.Bound.y, node.Bound.width, node.Bound.height));
    }

    private static bool IsOpenStageMenuItem(UiNode menu, UiNode node)
    {
        return StageMenu.IsOpenMenuItem(
            new TableCell(menu.Text, menu.Name, menu.Bound.x, menu.Bound.y, menu.Bound.width, menu.Bound.height),
            new TableCell(node.Text, node.Name, node.Bound.x, node.Bound.y, node.Bound.width, node.Bound.height));
    }

    public static bool StageTableReady()
    {
        if (LooksLikeGroupTables())
        {
            return false;
        }

        return CollectMainLeagueClubs().Count >= 2;
    }

    public static bool LooksLikeGroupTables()
    {
        foreach (var node in CollectTextNodes())
        {
            if (node.OnScreen && StageChoice.IsGroupTable(node.Text))
            {
                return true;
            }
        }

        return false;
    }

    public static UiNode? FindLeagueTableMenuItem()
    {
        return FindStageChoice("League Table");
    }

    public static List<string> CollectMainLeagueClubs()
    {
        var names = new List<string>();
        if (!HasMainLeagueTable())
        {
            return names;
        }

        foreach (var node in CollectLeagueClubNodes())
        {
            names.Add(node.Text);
        }

        return names;
    }

    public static bool HasMainLeagueTable()
    {
        var nodes = CollectTextNodes();
        var cells = new List<TableCell>();
        foreach (var node in nodes)
        {
            if (!node.OnScreen)
            {
                continue;
            }

            cells.Add(new TableCell(node.Text, node.Name, node.Bound.x, node.Bound.y, node.Bound.width, node.Bound.height));
        }

        return LeagueTable.HasMainTable(cells, CompetitionName(nodes));
    }

    public static UiNode? FindStageTableAnchor()
    {
        UiNode? best = null;
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.x > 900f)
            {
                continue;
            }

            if (!TextRules.SameName(node.Text, "Pos") && !TextRules.SameName(node.Text, "Team"))
            {
                continue;
            }

            if (best == null || node.Bound.x < best.Bound.x)
            {
                best = node;
            }
        }

        if (best != null)
        {
            return best;
        }

        return FindStageMenu();
    }

    private static string? CompetitionName(List<UiNode> nodes)
    {
        foreach (var node in nodes)
        {
            if (node.OnScreen && string.Equals(node.Name, "CompName", StringComparison.OrdinalIgnoreCase) && node.Bound.y < 100f)
            {
                return node.Text;
            }
        }

        return null;
    }

    private static List<string> OnScreenTextsNearTop()
    {
        var texts = new List<string>();
        foreach (var node in CollectTextNodes())
        {
            if (node.OnScreen && node.Bound.y >= 36f && node.Bound.y <= 100f)
            {
                texts.Add(node.Text);
            }
        }

        return texts;
    }

    public static List<string> VisibleTexts()
    {
        return AllTexts();
    }

    public static List<string> AllTexts()
    {
        var texts = new List<string>();
        foreach (var node in CollectTextNodes())
        {
            texts.Add(node.Text);
        }

        return texts;
    }

    private static int CountCompetitionTabs(List<string> labels)
    {
        var found = new HashSet<string>(StringComparer.Ordinal);
        foreach (var label in labels)
        {
            var folded = TextRules.Fold(label);
            if (folded is "overview" or "stages" or "fixtures" or "news" or "stats" or "statistics" or "ins and outs" or "about" or "teams" or "table")
            {
                found.Add(folded);
            }
        }

        if (!found.Contains("overview"))
        {
            return 0;
        }

        if (!found.Contains("stages") && !found.Contains("fixtures") && !found.Contains("table"))
        {
            return 0;
        }

        return found.Count;
    }

    private static string _lastDetection = "";

    private static void LogDetection(bool league, string detail)
    {
        var line = (league ? "League page detected: " : "League page not detected: ") + detail;
        if (line == _lastDetection)
        {
            return;
        }

        _lastDetection = line;
        Plugin.Log.LogInfo(line);
    }

    private static bool IsOnScreen(VisualElement element, Rect bound)
    {
        if (bound.width <= 1f || bound.height <= 1f)
        {
            return false;
        }

        return bound.y > -20f && bound.x > -40f;
    }

    private static int ReadChildCount(VisualElement element)
    {
        try
        {
            var property = element.GetType().GetProperty("childCount");
            if (property?.GetValue(element) is int count)
            {
                return count;
            }
        }
        catch (Exception)
        {
            // Fall through.
        }

        return 0;
    }

    public static List<UiNode> FindMenuItems()
    {
        var items = new List<UiNode>();
        foreach (var node in CollectTextNodes())
        {
            if (!node.OnScreen || node.Bound.height < 10f || node.Bound.height > 42f || node.Bound.width < 40f)
            {
                continue;
            }

            if (node.Text.Length == 0 || string.Equals(node.Name, "desc", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            items.Add(node);
        }

        return items;
    }

    private static void Walk(VisualElement element, List<UiNode> nodes, int depth)
    {
        if (element == null || depth > 90)
        {
            return;
        }

        _lastVisited++;

        var text = string.Equals(SafeName(element), "desc", StringComparison.OrdinalIgnoreCase) ? "" : ReadText(element);
        if (!string.IsNullOrWhiteSpace(text))
        {
            Rect bound;
            try
            {
                bound = element.worldBound;
            }
            catch (Exception)
            {
                try
                {
                    bound = element.layout;
                }
                catch (Exception)
                {
                    bound = default;
                }
            }

            nodes.Add(new UiNode
            {
                Element = element,
                Text = TextRules.Normalize(text),
                Name = SafeName(element),
                Bound = bound,
                Panel = SafePanel(element),
                OnScreen = IsOnScreen(element, bound)
            });
        }

        List<VisualElement> children;
        try
        {
            children = ChildrenOf(element);
        }
        catch (Exception)
        {
            return;
        }

        foreach (var child in children)
        {
            Walk(child, nodes, depth + 1);
        }
    }

    internal static List<VisualElement> ChildrenOf(VisualElement element)
    {
        var children = new List<VisualElement>();
        var count = 0;
        try
        {
            count = element.childCount;
        }
        catch (Exception)
        {
            count = 0;
        }

        if (count <= 0)
        {
            count = ReadChildCount(element);
        }

        if (count <= 0)
        {
            return children;
        }

        for (var i = 0; i < count; i++)
        {
            try
            {
                children.Add(element.ElementAt(i));
            }
            catch (Exception)
            {
                // Skip a child the skin replaced mid-walk.
            }
        }

        return children;
    }

    private static string ReadText(VisualElement element)
    {
        try
        {
            var textElement = TryCastElement<TextElement>(element);
            if (textElement != null)
            {
                foreach (var candidate in new[] { textElement.text, textElement.renderedTextString, textElement.originalText })
                {
                    if (!string.IsNullOrWhiteSpace(candidate))
                    {
                        return candidate;
                    }
                }
            }
        }
        catch (Exception)
        {
            // Fall through to reflection.
        }

        foreach (var propertyName in new[] { "text", "renderedTextString", "originalText", "value" })
        {
            try
            {
                var property = element.GetType().GetProperty(propertyName);
                if (property == null || property.PropertyType != typeof(string))
                {
                    continue;
                }

                var value = property.GetValue(element) as string;
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
            catch (Exception)
            {
                // Try the next text field.
            }
        }

        return string.Empty;
    }

    internal static T? TryCastElement<T>(object? element) where T : class
    {
        if (element == null)
        {
            return null;
        }

        if (element is T direct)
        {
            return direct;
        }

        try
        {
            var method = element.GetType().GetMethod("TryCast");
            if (method == null)
            {
                return null;
            }

            return method.MakeGenericMethod(typeof(T)).Invoke(element, null) as T;
        }
        catch (Exception)
        {
            return null;
        }
    }

    private static IPanel? SafePanel(VisualElement element)
    {
        try
        {
            return element.panel;
        }
        catch (Exception)
        {
            return null;
        }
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
