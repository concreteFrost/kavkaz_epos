using UnityEditor;
using UnityEngine;

/// <summary>
/// Применяет пользовательский лимит кадров при тестировании в редакторе.
/// </summary>
[InitializeOnLoad]
internal static class PlayModeFrameRateLimit
{
    private const string PreferenceKey = "KavkazEpos.PlayModeFrameRateLimit";
    private const int DefaultFrameRate = 60;

    static PlayModeFrameRateLimit()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode) Apply();
        };
        EditorApplication.delayCall += Apply;
    }

    private static void Apply()
    {
        if (EditorApplication.isPlaying)
            Application.targetFrameRate = EditorPrefs.GetInt(PreferenceKey, DefaultFrameRate);
    }

    [SettingsProvider]
    private static SettingsProvider CreateSettings()
    {
        return new SettingsProvider("Preferences/Kavkaz Epos/Play Mode", SettingsScope.User)
        {
            guiHandler = _ =>
            {
                int previous = EditorPrefs.GetInt(PreferenceKey, DefaultFrameRate);
                int requested = EditorGUILayout.IntField(
                    new GUIContent("Лимит FPS", "Частота кадров при тестировании в редакторе. Значение -1 отключает лимит."), previous);
                int value = requested > 0 ? requested : -1;
                if (value == previous) return;
                EditorPrefs.SetInt(PreferenceKey, value);
                Apply();
            }
        };
    }
}
