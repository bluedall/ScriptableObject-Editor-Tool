using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

public class ScriptableObjectTreeBrowser : EditorWindow
{
    private class FolderNode
    {
        public string path;
        public string name;
        public bool expanded = true;
        public List<Object> assets = new List<Object>();
        public List<FolderNode> children = new List<FolderNode>();
    }

    private const string RootKey = "SO_BROWSER_ROOT";

    private string rootFolder;
    private Vector2 scroll;

    [MenuItem("Tools/ScriptableObject Tree Browser")]
    public static void Open()
    {
        GetWindow<ScriptableObjectTreeBrowser>("SO Browser");
    }

    private void OnEnable()
    {
        rootFolder = EditorPrefs.GetString(RootKey, "Assets");
    }

    private FolderNode rootNode;

    // depth colors (semi-transparent)
    private readonly Color[] depthColors = new Color[]
    {
        new Color(0.4f, 0.6f, 1f, 0.18f),   // depth 0 → blue
        new Color(0.5f, 0.9f, 0.5f, 0.18f), // depth 1 → green
        new Color(1f, 0.7f, 0.3f, 0.18f),   // depth 2 → orange
        new Color(0.8f, 0.5f, 1f, 0.18f),   // depth 3 → purple
        new Color(0.85f, 0.85f, 0.85f, 0.12f) // depth 4+ → light gray
    };

    private Color GetDepthColor(int depth)
    {
        if (depth < depthColors.Length) return depthColors[depth];
        return depthColors[depthColors.Length - 1];
    }

    private void OnGUI()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Root Folder", EditorStyles.boldLabel);

        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField(rootFolder, GUILayout.ExpandWidth(true));

        if (GUILayout.Button("Select Root", GUILayout.Width(100)))
        {
            string selected = EditorUtility.OpenFolderPanel("Select SO Root", "Assets", "");
            if (!string.IsNullOrEmpty(selected))
            {
                if (selected.Contains(Application.dataPath))
                {
                    selected = "Assets" + selected.Replace(Application.dataPath, "");
                    rootFolder = selected;
                    EditorPrefs.SetString(RootKey, rootFolder);
                    rootNode = null;
                }
                else
                {
                    Debug.LogWarning("Root must be under Assets/");
                }
            }
        }
        EditorGUILayout.EndHorizontal();

        if (GUILayout.Button("Refresh", GUILayout.Height(25)))
        {
            BuildTree();
        }

        EditorGUILayout.Space();

        if (rootNode == null)
        {
            BuildTree();
        }

        if (rootNode == null)
        {
            EditorGUILayout.HelpBox("No valid root node. Select a root folder under Assets/ and press Refresh.", MessageType.Info);
            return;
        }

        scroll = EditorGUILayout.BeginScrollView(scroll);
        DrawFolder(rootNode, 0);
        EditorGUILayout.EndScrollView();
    }

    private void BuildTree()
    {
        if (string.IsNullOrEmpty(rootFolder)) return;
        if (!Directory.Exists(rootFolder))
        {
            // try fallback if user saved "Assets/..." but working dir differs
            // (original behavior preserved; Directory accepts relative "Assets/..." normally)
            rootNode = null;
            return;
        }

        rootNode = BuildFolderNode(rootFolder);
    }

    private FolderNode BuildFolderNode(string folderPath)
    {
        FolderNode node = new FolderNode();
        node.path = folderPath;
        node.name = Path.GetFileName(folderPath);

        // Load SO assets in this folder
        string[] files = new string[0];
        try
        {
            files = Directory.GetFiles(folderPath, "*", SearchOption.TopDirectoryOnly);
        }
        catch { }

        foreach (string file in files)
        {
            if (file.EndsWith(".meta")) continue;

            string localPath = file.Replace("\\", "/");
            Object obj = AssetDatabase.LoadAssetAtPath<Object>(localPath);

            if (obj is ScriptableObject)
                node.assets.Add(obj);
        }

        // Create child folder nodes
        string[] dirs = new string[0];
        try
        {
            dirs = Directory.GetDirectories(folderPath, "*", SearchOption.TopDirectoryOnly);
        }
        catch { }

        foreach (string dir in dirs)
        {
            FolderNode child = BuildFolderNode(dir.Replace("\\", "/"));
            node.children.Add(child);
        }

        return node;
    }

    // Draw folders recursively — background drawn behind the actual controls (buttons/objectfields)
    private void DrawFolder(FolderNode node, int indent)
    {
        if (node == null) return;

        // foldout row (full width)
        Rect foldoutRect = EditorGUILayout.GetControlRect(false, 20, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(foldoutRect, GetDepthColor(indent)); // draw bg behind foldout

        // draw the foldout inside the rect with indentation
        Rect foldoutInner = new Rect(foldoutRect.x + indent * 18, foldoutRect.y, foldoutRect.width - indent * 18, foldoutRect.height);
        node.expanded = EditorGUI.Foldout(foldoutInner, node.expanded, node.name, true);

        if (!node.expanded) return;

        // draw assets in this folder
        foreach (var so in node.assets)
        {
            Rect rowRect = EditorGUILayout.GetControlRect(false, 20, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rowRect, GetDepthColor(indent + 1)); // background for asset row

            // compute rects
            float paddingLeft = 6f + (indent + 1) * 18f;
            float nameWidth = 180f;
            float objectFieldWidth = 200f;
            float buttonWidth = 20f;
            float gap = 6f;

            Rect nameRect = new Rect(rowRect.x + paddingLeft, rowRect.y + 2, nameWidth, rowRect.height - 4);
            Rect objRect = new Rect(rowRect.xMax - objectFieldWidth - gap, rowRect.y + 2, objectFieldWidth, rowRect.height - 4);
            Rect buttonRect = new Rect(rowRect.x + paddingLeft + nameWidth + 4, rowRect.y + 2, buttonWidth, rowRect.height - 4);

            // name button
            if (GUI.Button(nameRect, so.name))
            {
                Selection.activeObject = so;
                EditorGUIUtility.PingObject(so);
            }

            // object field (readonly)
            EditorGUI.ObjectField(objRect, so, typeof(Object), false);

            // small button to open C# class
            if (GUI.Button(buttonRect, "C#"))
            {
                var soType = so.GetType();
                string[] guids = AssetDatabase.FindAssets(soType.Name + " t:Script");
                if (guids.Length > 0)
                {
                    string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                    UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(path, 1);
                }
                else
                {
                    Debug.LogWarning("C# script for " + soType.Name + " not found.");
                }
            }
        }

        // draw child folders
        foreach (var child in node.children)
        {
            DrawFolder(child, indent + 1);
        }
    }

}
