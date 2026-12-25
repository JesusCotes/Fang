using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

// Conserva la escala elegida en Game al entrar y salir de Play Mode.
[InitializeOnLoad]
public static class GameViewScaleKeeper
{
    private const string ScaleKey = "Fang.GameViewScaleKeeper.Scale";
    private const string PendingKey = "Fang.GameViewScaleKeeper.Pending";
    private static readonly Type GameViewType = typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
    private static readonly FieldInfo ZoomField = GameViewType?.GetField("m_ZoomArea", BindingFlags.Instance | BindingFlags.NonPublic);
    private static double restoreUntil;
    private static bool clearAfterRestore;

    static GameViewScaleKeeper()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    private static void OnPlayModeChanged(PlayModeStateChange change)
    {
        if (change == PlayModeStateChange.ExitingEditMode)
        {
            EditorWindow view = FindGameView();
            object zoom = GetZoom(view);
            PropertyInfo scale = zoom?.GetType().GetProperty("scale", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (scale == null) return;
            var value = (Vector2)scale.GetValue(zoom, null);
            SessionState.SetFloat(ScaleKey, value.y);
            SessionState.SetBool(PendingKey, true);
        }
        else if (SessionState.GetBool(PendingKey, false) &&
                 (change == PlayModeStateChange.EnteredPlayMode || change == PlayModeStateChange.EnteredEditMode))
        {
            clearAfterRestore = change == PlayModeStateChange.EnteredEditMode;
            restoreUntil = EditorApplication.timeSinceStartup + 1.0;
            EditorApplication.update -= RestoreScale;
            EditorApplication.update += RestoreScale;
        }
    }

    private static void RestoreScale()
    {
        EditorWindow view = FindGameView();
        object zoom = GetZoom(view);
        if (zoom != null)
        {
            Type type = zoom.GetType();
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo translation = type.GetProperty("translation", flags);
            MethodInfo setTransform = type.GetMethod("SetTransform", flags, null, new[] { typeof(Vector2), typeof(Vector2) }, null);
            if (translation != null && setTransform != null)
            {
                float scale = SessionState.GetFloat(ScaleKey, 1f);
                var offset = (Vector2)translation.GetValue(zoom, null);
                setTransform.Invoke(zoom, new object[] { offset, Vector2.one * scale });
                view.Repaint();
            }
        }

        // El editor puede recalcular el área varias veces al cambiar el diseño de ventanas.
        if (EditorApplication.timeSinceStartup < restoreUntil) return;
        EditorApplication.update -= RestoreScale;
        if (clearAfterRestore) SessionState.SetBool(PendingKey, false);
    }

    private static object GetZoom(EditorWindow view) => view != null ? ZoomField?.GetValue(view) : null;

    private static EditorWindow FindGameView()
    {
        if (GameViewType == null) return null;
        if (EditorWindow.focusedWindow != null && GameViewType.IsInstanceOfType(EditorWindow.focusedWindow))
            return EditorWindow.focusedWindow;
        UnityEngine.Object[] views = Resources.FindObjectsOfTypeAll(GameViewType);
        return views.Length > 0 ? views[0] as EditorWindow : null;
    }
}
