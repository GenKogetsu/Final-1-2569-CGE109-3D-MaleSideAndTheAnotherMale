using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kogetsu.Library.Editor;

internal static class ProjectFileNames
{
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Type _browserType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.ProjectBrowser");
    private static readonly Dictionary<(Type, string), MemberInfo> _members = new();
    private static readonly Dictionary<object, (string Original, string Display)> _changed = new();
    private static readonly HashSet<object> _live = new();
    private static readonly Dictionary<IMGUIContainer, (Action Original, Action Wrapper)> _hooks = new();
    internal static string Error { get; private set; }

    internal static void Apply(bool enabled)
    {
        if (!enabled) { Uninstall(); return; }
        if (_browserType == null) { Error = "This Unity version has no supported ProjectBrowser."; return; }
        foreach (EditorWindow browser in Resources.FindObjectsOfTypeAll(_browserType))
        {
            var container = browser.rootVisualElement.parent?.Q<IMGUIContainer>();
            if (container == null || _hooks.ContainsKey(container) || container.onGUIHandler == null) continue;
            var original = container.onGUIHandler;
            Action wrapper = () =>
            {
                // Only Repaint sees extended labels. Input, F2 and delayed Rename always see Unity's original stem.
                try
                {
                    if (Event.current.type == EventType.Repaint) PaintNames();
                    original();
                }
                finally { RestoreLabels(); }
            };
            _hooks.Add(container, (original, wrapper));
            container.onGUIHandler = wrapper;
        }
    }

    private static void PaintNames()
    {
        _live.Clear();
        try
        {
            foreach (var browser in Resources.FindObjectsOfTypeAll(_browserType))
            {
                var area = Get(browser, "m_ListArea");
                var local = Get(area, "m_LocalAssets");
                var hierarchy = Get(local, "m_FilteredHierarchy");
                if (Get(hierarchy, "results") is IEnumerable results)
                    foreach (var item in results)
                    {
                        if (Get(item, "isFolder") is true || Get(item, "isMainRepresentation") is false) continue;
                        SetFileName(item, "name", Get(item, "entityId") ?? Get(item, "instanceID"));
                    }
                var tree = Get(browser, "m_AssetTree");
                var data = Get(tree, "data");
                if (data?.GetType().GetMethod("GetRows", Flags)?.Invoke(data, null) is IEnumerable rows)
                    foreach (var item in rows) SetFileName(item, "displayName", Get(item, "id"));
            }
            // Release old search results rather than retaining every folder ever visited.
            var stale = new List<object>();
            foreach (var pair in _changed) if (!_live.Contains(pair.Key)) stale.Add(pair.Key);
            foreach (var item in stale) { RestoreItem(item); _changed.Remove(item); }
            Error = null;
        }
        catch (Exception exception)
        {
            Error = "File extension display is unavailable: " + exception.GetBaseException().Message;
            Restore();
        }
    }

    private static void SetFileName(object item, string member, object identity)
    {
        if (identity == null) return;
        var original = Get(item, member) as string;
        if (original == null) return;
        if (_changed.TryGetValue(item, out var cached) && original == cached.Original)
        {
            _live.Add(item);
            Set(item, member, cached.Display);
            return;
        }
        string path;
        bool main;
        if (identity is EntityId id)
        {
            path = AssetDatabase.GetAssetPath(id);
            main = AssetDatabase.IsMainAsset(id);
        }
        else return;
        if (!main || string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
        _live.Add(item);
        var display = Path.GetFileName(path);
        if (_changed.TryGetValue(item, out var previous))
        {
            if (original == previous.Display && display == previous.Display) return;
            if (original == previous.Display) original = Path.GetFileNameWithoutExtension(path);
        }
        if (display == original) return;
        _changed[item] = (original, display);
        Set(item, member, display);
    }

    internal static void Restore()
    {
        RestoreLabels();
        _changed.Clear();
    }

    private static void RestoreLabels()
    {
        foreach (var pair in _changed) RestoreItem(pair.Key);
    }

    internal static void Uninstall()
    {
        foreach (var pair in _hooks)
            if (pair.Key.onGUIHandler == pair.Value.Wrapper) pair.Key.onGUIHandler = pair.Value.Original;
        _hooks.Clear();
        Restore();
    }

    private static void RestoreItem(object item)
    {
        if (!_changed.TryGetValue(item, out var pair)) return;
        var member = Find(item.GetType(), "name") != null ? "name" : "displayName";
        if (Equals(Get(item, member), pair.Display)) Set(item, member, pair.Original);
    }

    private static MemberInfo Find(Type type, string name)
    {
        var key = (type, name);
        if (_members.TryGetValue(key, out var member)) return member;
        for (var current = type; current != null; current = current.BaseType)
        {
            member = (MemberInfo)current.GetField(name, Flags) ?? current.GetProperty(name, Flags);
            if (member != null) break;
        }
        _members[key] = member;
        return member;
    }

    private static object Get(object target, string name) => target == null ? null : Find(target.GetType(), name) switch
    {
        FieldInfo field => field.GetValue(target), PropertyInfo property => property.GetValue(target), _ => null
    };

    private static void Set(object target, string name, string value)
    {
        switch (Find(target.GetType(), name))
        {
            case FieldInfo field: field.SetValue(target, value); break;
            case PropertyInfo property when property.CanWrite: property.SetValue(target, value); break;
        }
    }
}
