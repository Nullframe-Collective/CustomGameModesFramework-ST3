using System.Reflection;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using HarmonyLib;
using Il2Cpp;
using Il2CppFishNet.Transporting.Relay;
using UnityEngine;

namespace CustomGameModesFramework;

internal static class LobbyHostHint
{
    private static readonly Regex Tags = new("<[^>]*>", RegexOptions.Compiled);
    private static readonly Dictionary<string, string> Hosts = [];
    private static readonly Dictionary<string, string> Names = new(StringComparer.Ordinal);
    private static readonly List<(Rect Row, Rect View, string Host)> Rows = [];
    private static readonly Stack<Rect> Views = new();
    private static bool _capturing;
    private static GUIStyle _style;

    internal static void Begin()
    {
        _capturing = false;
        Rows.Clear();
        Views.Clear();

        if (Event.current == null || Event.current.type != EventType.Repaint)
        {
            return;
        }

        Names.Clear();

        try
        {
            var rooms = NetBootstrap.KDJGMPKBLCC?.HHDJGDLMMFE;

            if (rooms == null)
            {
                return;
            }

            int count = rooms.Cast<Il2CppSystem.Collections.Generic.IReadOnlyCollection<RelayRoomInfo>>().Count;

            for (int i = 0; i < count; i++)
            {
                RelayRoomInfo room = rooms[i];
                string name = room?.Name?.Trim();
                string host = room == null ? null : Host(room.RoomData);

                if (!string.IsNullOrEmpty(name) && !string.IsNullOrEmpty(host) && !Names.ContainsKey(name))
                {
                    Names[name] = host;
                }
            }
        }
        catch
        {
            Names.Clear();
        }

        _capturing = Names.Count > 0;
    }

    internal static void OpenView(Rect position)
    {
        if (_capturing)
        {
            Views.Push(Screen(position));
        }
    }

    internal static void CloseView()
    {
        if (_capturing && Views.Count > 0)
        {
            Views.Pop();
        }
    }

    internal static void Label(Rect position, string text)
    {
        if (!_capturing || string.IsNullOrEmpty(text))
        {
            return;
        }

        string name = Tags.Replace(text, string.Empty).Trim();

        if (Names.TryGetValue(name, out string host))
        {
            Rows.Add((Screen(position), Views.Count > 0 ? Views.Peek() : default, host));
        }
    }

    internal static void End()
    {
        if (!_capturing)
        {
            return;
        }

        _capturing = false;
        Vector2 mouse = GUIUtility.GUIToScreenPoint(Event.current.mousePosition);

        foreach ((Rect row, Rect view, string host) in Rows)
        {
            float right = view.width > 0f ? view.xMax : UnityEngine.Screen.width - row.x;
            var band = new Rect(row.x, row.y, Mathf.Max(row.width, right - row.x), row.height);

            if (band.Contains(mouse) && (view.width <= 0f || view.Contains(mouse)))
            {
                Draw(GUIUtility.ScreenToGUIPoint(mouse), host);

                break;
            }
        }

        Rows.Clear();
        Views.Clear();
    }

    private static void Draw(Vector2 mouse, string host)
    {
        _style ??= new GUIStyle(GUI.skin.box)
        {
            alignment = TextAnchor.MiddleLeft,
            richText = false,
            wordWrap = false
        };

        _style.fontSize = Mathf.Max(12, Mathf.RoundToInt(UnityEngine.Screen.height * 0.022f));
        _style.padding = new RectOffset(_style.fontSize / 2, _style.fontSize / 2, _style.fontSize / 4, _style.fontSize / 4);
        var content = new GUIContent("Host: " + host);
        Vector2 size = _style.CalcSize(content);
        float x = Mathf.Min(mouse.x + 18f, UnityEngine.Screen.width - size.x - 4f);
        float y = Mathf.Min(mouse.y + 18f, UnityEngine.Screen.height - size.y - 4f);
        Color color = GUI.color;
        GUI.color = Color.white;
        GUI.Box(new Rect(x, y, size.x, size.y), content, _style);
        GUI.color = color;
    }

    private static Rect Screen(Rect position) =>
        new(GUIUtility.GUIToScreenPoint(position.position), position.size);

    private static string Host(string data)
    {
        if (string.IsNullOrEmpty(data))
        {
            return null;
        }

        if (Hosts.TryGetValue(data, out string host))
        {
            return host;
        }

        try
        {
            host = (ModeRoomData.Parse(data)["HostName"]?.GetValue<string>())?.Trim();
        }
        catch
        {
            host = null;
        }

        if (Hosts.Count >= 512)
        {
            Hosts.Clear();
        }

        Hosts[data] = host;

        return host;
    }
}

[HarmonyPatch]
internal static class LobbyHostLabelPatch
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(GUI), nameof(GUI.Label), [typeof(Rect), typeof(string), typeof(GUIStyle)]);
        yield return AccessTools.Method(typeof(GUI), nameof(GUI.Label), [typeof(Rect), typeof(string)]);
    }

    [HarmonyPrefix]
    private static void Prefix(Rect position, string text) => LobbyHostHint.Label(position, text);
}

[HarmonyPatch(typeof(GUI), nameof(GUI.BeginScrollView), [typeof(Rect), typeof(Vector2), typeof(Rect)])]
internal static class LobbyHostScrollPatch
{
    [HarmonyPrefix, HarmonyPriority(Priority.Last)]
    private static void Prefix(Rect position) => LobbyHostHint.OpenView(position);
}

[HarmonyPatch(typeof(GUI), nameof(GUI.EndScrollView), [])]
internal static class LobbyHostEndScrollPatch
{
    [HarmonyPrefix]
    private static void Prefix() => LobbyHostHint.CloseView();
}
