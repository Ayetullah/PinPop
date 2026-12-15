# IMGUI Templates

Use these as syntax examples, not project-ready implementations. Confirm APIs against the target Unity version. Match existing namespaces, menu paths, and base editors before using a template. Place editor scripts inside the target's Editor-only folder/assembly. For mutations, follow the skill's Undo, prefab override, and persistence rules.

## EditorWindow

```csharp
using UnityEditor;
using UnityEngine;

public class MyToolWindow : EditorWindow
{
    [MenuItem("Tools/My Tool")]
    public static void ShowWindow()
    {
        GetWindow<MyToolWindow>("My Tool");
    }

    private void OnGUI()
    {
        GUILayout.Label("My Tool", EditorStyles.boldLabel);

        // Your GUI here
    }
}
```

## Custom Inspector

This plain Unity Editor example applies only when the target has no existing custom inspector/framework owner. Adapt the component and property names. When Odin or another inspector framework owns the target, derive from its established project base and preserve its rendering lifecycle instead; do not paste this class over it or install that framework for the example.

```csharp
using UnityEditor;

[CustomEditor(typeof(MyComponent))]
public sealed class MyComponentEditor : Editor
{
    private SerializedProperty _value;

    private void OnEnable()
    {
        _value = serializedObject.FindProperty("value");
    }

    public override void OnInspectorGUI()
    {
        serializedObject.UpdateIfRequiredOrScript();
        EditorGUILayout.PropertyField(_value);
        serializedObject.ApplyModifiedProperties();
    }
}
```

Do not draw the same fields again over a framework's property tree. Keep explicit actions outside routine layout/repaint mutations and add Undo, prefab override recording and persistence where required.

## PropertyDrawer

```csharp
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(MyData))]
public class MyDataDrawer : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);

        position = EditorGUI.PrefixLabel(position, label);

        var fieldProp = property.FindPropertyRelative("field");
        EditorGUI.PropertyField(position, fieldProp, GUIContent.none);

        EditorGUI.EndProperty();
    }
}
```

## ScriptableWizard

```csharp
using UnityEditor;
using UnityEngine;

public class MyWizard : ScriptableWizard
{
    public string objectName = "New Object";
    public int count = 1;

    [MenuItem("Tools/My Wizard")]
    static void CreateWizard()
    {
        DisplayWizard<MyWizard>("Create Objects", "Create", "Cancel");
    }

    void OnWizardCreate()
    {
        // Execute when "Create" clicked
    }

    void OnWizardUpdate()
    {
        // Validate input
        isValid = !string.IsNullOrEmpty(objectName) && count > 0;
    }
}
```
