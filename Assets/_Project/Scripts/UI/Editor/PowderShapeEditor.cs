using Sirenix.OdinInspector.Editor;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Shows the points of a shape of the mist in the scene, to move them like the ones of a polygon collider.
/// </summary>
[CustomEditor(typeof(PowderShape))]
public class PowderShapeEditor : Editor
{
    private const float HandleSize = 0.06f;

    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        DrawPropertiesExcluding(serializedObject, "m_Script", "m_Material", "m_Color", "m_RaycastPadding");
        serializedObject.ApplyModifiedProperties();
    }

    private void OnSceneGUI()
    {
        RectTransform shape = ((PowderShape)target).rectTransform;
        Rect rect = shape.rect;
        SerializedProperty points = serializedObject.FindProperty("_points");
        serializedObject.Update();
        for (int i = 0; i < points.arraySize; i++)
        {
            Vector3 place = GetWorld(points.GetArrayElementAtIndex(i).vector2Value);
            Handles.DrawLine(place, GetWorld(points.GetArrayElementAtIndex((i + 1) % points.arraySize).vector2Value), 2f);
            EditorGUI.BeginChangeCheck();
            Vector3 moved = Handles.FreeMoveHandle(place, HandleUtility.GetHandleSize(place) * HandleSize, Vector3.zero, Handles.DotHandleCap);
            if (EditorGUI.EndChangeCheck()) points.GetArrayElementAtIndex(i).vector2Value = ((Vector2)shape.InverseTransformPoint(moved) - rect.min) / rect.size;
        }
        serializedObject.ApplyModifiedProperties();

        Vector3 GetWorld(Vector2 point) => shape.TransformPoint(rect.min + rect.size * point);
    }

    /// <summary>
    /// The sliders of the mist, in a window that can stay beside the game.
    /// </summary>
    [MenuItem("Tools/Out Of Nothing/Mist And Smoke")]
    private static void OpenLook()
    {
        string path = AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:PowderLook")[0]);
        OdinEditorWindow.InspectObject(AssetDatabase.LoadAssetAtPath<PowderLook>(path)).titleContent = new GUIContent("Mist and smoke");
    }
}
