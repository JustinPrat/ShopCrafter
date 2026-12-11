using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "ColorRegistery", menuName = "ScriptableObjects/ColorRegistery")]
public class ColorRegistery : ScriptableObject
{
    [SerializeField]
    public Dictionary<ColorType, Color> ColorMap = new Dictionary<ColorType, Color>();

#if UNITY_EDITOR
    private void OnValidate()
    {
        ColorMap ??= new Dictionary<ColorType, Color>();

        bool isDirty = false;

        foreach (ColorType type in Enum.GetValues(typeof(ColorType)))
        {
            if (!ColorMap.ContainsKey(type))
            {
                ColorMap.Add(type, Color.white);
                isDirty = true;
            }
        }

        if (isDirty)
        {
            UnityEditor.EditorUtility.SetDirty(this);
        }
    }
#endif
}

[Serializable]
public enum ColorType
{
    BlackText,
    WhiteText
}