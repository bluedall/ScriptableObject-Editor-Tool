using UnityEngine;
using UnityEditor;
/// <summary>
///  this class should be in Editor folder.
/// </summary>
[CustomPropertyDrawer(typeof(InlineScriptableObjectAttribute))]
public class InlineScriptableObjectDrawer : PropertyDrawer
{
    private static readonly Color foldoutBackgroundColor = new Color(0.9f, 0.9f, 1f, 0.15f);
    private static readonly Color fieldBackgroundColor = new Color(1f, 1f, 1f, 0.05f);

    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        if (property.objectReferenceValue == null)
            return EditorGUIUtility.singleLineHeight;

        if (!property.isExpanded)
            return EditorGUIUtility.singleLineHeight;

        SerializedObject so = new SerializedObject(property.objectReferenceValue);
        SerializedProperty prop = so.GetIterator();
        prop.NextVisible(true); // skip script

        float height = EditorGUIUtility.singleLineHeight + 4; // foldout height

        while (prop.NextVisible(false))
        {
            height += EditorGUI.GetPropertyHeight(prop) + 2;
        }

        return height + 4; // bottom padding
    }

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        float lineHeight = EditorGUIUtility.singleLineHeight;
        float padding = 16f;

        // Foldout row
        Rect foldoutRect = new Rect(position.x, position.y, position.width, lineHeight);
        EditorGUI.DrawRect(foldoutRect, foldoutBackgroundColor);

        property.isExpanded = EditorGUI.Foldout(
            new Rect(foldoutRect.x + 2, foldoutRect.y, 200, lineHeight),
            property.isExpanded,
            property.displayName,
            true
        );

        // ObjectField کنار Foldout با فاصله مناسب
        Rect objectFieldRect = new Rect(foldoutRect.x + 180, foldoutRect.y, position.width - 220 - padding, lineHeight);
        EditorGUI.ObjectField(objectFieldRect, property, GUIContent.none);

        if (property.objectReferenceValue == null || !property.isExpanded)
        {
            EditorGUI.EndProperty();
            return;
        }

        // Expand شده
        SerializedObject so = new SerializedObject(property.objectReferenceValue);
        SerializedProperty prop = so.GetIterator();
        prop.NextVisible(true); // skip script

        float yOffset = lineHeight + 4;

        while (prop.NextVisible(false))
        {
            float propHeight = EditorGUI.GetPropertyHeight(prop);
            Rect propRect = new Rect(position.x + padding, position.y + yOffset, position.width - padding * 2, propHeight);
            EditorGUI.DrawRect(propRect, fieldBackgroundColor);
            EditorGUI.PropertyField(propRect, prop, true);
            yOffset += propHeight + 2;
        }

        EditorGUI.EndProperty();
    }


}
