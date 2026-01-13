#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[CustomPropertyDrawer(typeof(SwitchAttribute))]
public class SwitchAttributeDrawer : PropertyDrawer
{
    private const float AnimationSpeed = 10f;
    private const float SwitchWidth = 35f;
    private const float SwitchHeight = 18f;

    private float _animPos;
    private double _lastTime;
    private bool _isAnimating;

    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        if (property.propertyType != SerializedPropertyType.Boolean)
        {
            EditorGUI.LabelField(position, label.text, "Use [Switch] with bool only.");
            return;
        }

        SwitchAttribute attr = (SwitchAttribute)attribute;
        
        // 1. Handle Label
        position = EditorGUI.PrefixLabel(position, GUIUtility.GetControlID(FocusType.Passive), label);

        // 2. Calculate Switch Rect based on alignment
        Rect switchRect = new Rect(position.x, position.y, SwitchWidth, SwitchHeight);
        if (attr.Alignment == SwitchAlignment.Right) 
            switchRect.x = position.xMax - SwitchWidth;
        else if (attr.Alignment == SwitchAlignment.Center) 
            switchRect.x = position.x + (position.width - SwitchWidth) / 2;

        // 3. Animation Logic
        HandleAnimation(property.boolValue);

        // 4. Draw Background
        Color bgColor = Color.Lerp(attr.BackgroundColorOff, attr.BackgroundColorOn, _animPos);
        float radius = attr.Rounded ? SwitchHeight / 2f : 0f;
        DrawRect(switchRect, bgColor, radius);

        // 5. Draw Handle (Knob)
        float knobSize = SwitchHeight - 4f;
        float minX = switchRect.x + 2f;
        float maxX = switchRect.xMax - knobSize - 2f;
        float knobX = Mathf.Lerp(minX, maxX, _animPos);
        
        Rect knobRect = new Rect(knobX, switchRect.y + 2f, knobSize, knobSize);
        Color knobColor = Color.Lerp(attr.SwitchColorOff, attr.SwitchColorOn, _animPos);
        DrawRect(knobRect, knobColor, radius > 0 ? knobSize / 2f : 0f);

        // 6. Interaction
        Event evt = Event.current;
        if (evt.type == EventType.MouseDown && switchRect.Contains(evt.mousePosition))
        {
            property.boolValue = !property.boolValue;
            property.serializedObject.ApplyModifiedProperties();
            _isAnimating = true;
            evt.Use();
        }

        // Request repaint if animating
        if (_isAnimating) EditorWindow.focusedWindow?.Repaint();
    }

    private void HandleAnimation(bool targetOn)
    {
        float target = targetOn ? 1f : 0f;
        double deltaTime = EditorApplication.timeSinceStartup - _lastTime;
        _lastTime = EditorApplication.timeSinceStartup;

        if (Mathf.Abs(_animPos - target) > 0.01f)
        {
            _animPos = Mathf.MoveTowards(_animPos, target, (float)deltaTime * AnimationSpeed);
            _isAnimating = true;
        }
        else
        {
            _animPos = target;
            _isAnimating = false;
        }
    }

    private void DrawRect(Rect rect, Color color, float radius)
    {
        // Uses standard Unity GUI texture drawing to simulate rounded rects
        GUI.BeginGroup(rect);
        Rect localRect = new Rect(0, 0, rect.width, rect.height);
        EditorGUI.DrawRect(localRect, color);
        GUI.EndGroup();
        
        // Note: For true rounded corners without Odin, 
        // you would normally use a custom GUIStyle or a small Texture2D.
        // This version uses standard Rect for maximum compatibility.
    }
}
#endif



public enum SwitchAlignment { Left, Right, Center }

public class SwitchAttribute : PropertyAttribute
{
    public Color BackgroundColorOn = new Color(0.8f, 0.8f, 0.9f);
    public Color BackgroundColorOff = new Color(0.3f, 0.3f, 0.3f);
    public Color SwitchColorOn = Color.black;
    public Color SwitchColorOff = Color.white;
    public bool Rounded = true;
    public SwitchAlignment Alignment = SwitchAlignment.Left;

    public SwitchAttribute(SwitchAlignment alignment = SwitchAlignment.Left, bool rounded = true)
    {
        Alignment = alignment;
        Rounded = rounded;
    }
}