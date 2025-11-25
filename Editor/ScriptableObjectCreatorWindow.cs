using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using System.Reflection;

public class ScriptableObjectCreatorWindow : EditorWindow
{
    private Type selectedType;
    private string[] scriptableObjectTypes;
    private int selectedIndex = 0;

    [MenuItem("Assets/Create/ScriptableObject/Create From Type", false, 1)]
    private static void OpenWindow()
    {
        GetWindow<ScriptableObjectCreatorWindow>("SO Creator");
    }

    private void OnEnable()
    {
        scriptableObjectTypes = Assembly.GetAssembly(typeof(ScriptableObject))
            .GetTypes()
            .Where(t => t.IsClass && !t.IsAbstract && t.IsSubclassOf(typeof(ScriptableObject)))
            .Select(t => t.FullName)
            .ToArray();
    }

    private void OnGUI()
    {
        if (scriptableObjectTypes == null || scriptableObjectTypes.Length == 0)
        {
            GUILayout.Label("No ScriptableObject classes found.");
            return;
        }

        GUILayout.Label("Select ScriptableObject Type: ", EditorStyles.boldLabel);

        selectedIndex = EditorGUILayout.Popup(selectedIndex, scriptableObjectTypes);
        selectedType = Type.GetType(scriptableObjectTypes[selectedIndex]);

        if (selectedType == null)
        {
            GUILayout.Label("Invalid type selected.");
            return;
        }

        if (GUILayout.Button("Create Asset"))
        {
            CreateAsset();
        }
    }

    private void CreateAsset()
    {
        var instance = ScriptableObject.CreateInstance(selectedType);

        string path = AssetDatabase.GetAssetPath(Selection.activeObject);

        if (string.IsNullOrEmpty(path))
            path = "Assets";

        if (!System.IO.Directory.Exists(path))
            path = System.IO.Path.GetDirectoryName(path);

        string assetPath = AssetDatabase.GenerateUniqueAssetPath(path + $"/{selectedType.Name}.asset");

        AssetDatabase.CreateAsset(instance, assetPath);
        AssetDatabase.SaveAssets();

        EditorUtility.FocusProjectWindow();
        Selection.activeObject = instance;
    }
}
