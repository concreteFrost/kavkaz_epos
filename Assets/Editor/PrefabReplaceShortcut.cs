using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.ShortcutManagement;
using UnityEngine;

internal static class PrefabReplaceShortcut
{
    private delegate void FindTargets(
        GameObject context,
        out List<GameObject> plainObjects,
        out List<GameObject> prefabInstances);

    private const BindingFlags StaticMethods = BindingFlags.Static | BindingFlags.NonPublic;

    private static readonly Type ReplaceUtility =
        typeof(EditorWindow).Assembly.GetType("UnityEditor.PrefabReplaceUtility");

    private static readonly FindTargets FindGameObjectsToReplace =
        (FindTargets)ReplaceUtility?.GetMethod("FindGameObjectsToReplace", StaticMethods)
            ?.CreateDelegate(typeof(FindTargets));

    private static readonly Action<object> OpenPrefabPicker =
        (Action<object>)ReplaceUtility?.GetMethod("ReplaceCurrentSelectionWithPrefabUsingObjectPicker", StaticMethods)
            ?.CreateDelegate(typeof(Action<object>));

    [Shortcut("Prefab/Replace Selected", KeyCode.R, ShortcutModifiers.Action | ShortcutModifiers.Alt)]
    private static void ReplaceSelected()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorGUIUtility.editingTextField)
            return;

        if (FindGameObjectsToReplace == null || OpenPrefabPicker == null)
        {
            Debug.LogWarning("Шорткат замены префаба недоступен в этой версии Unity.");
            return;
        }

        GameObject context = Selection.activeGameObject;
        FindGameObjectsToReplace(context, out var plainObjects, out var prefabInstances);
        if (plainObjects.Count == 0 && prefabInstances.Count == 0)
            return;

        // Штатная команда Replace… сбрасывает переопределения, если они есть у экземпляров.
        bool clearOverrides = prefabInstances.Exists(instance => PrefabUtility.HasPrefabInstanceAnyOverrides(instance, false));
        var options = clearOverrides
            ? PrefabOverridesOptions.ClearAllNonDefaultOverrides
            : PrefabOverridesOptions.KeepAllPossibleOverrides;

        OpenPrefabPicker((context, options, clearOverrides));
    }
}
