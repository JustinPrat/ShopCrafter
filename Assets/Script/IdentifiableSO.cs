using UnityEditor;
using UnityEngine;

public abstract class IdentifiableSO : ScriptableObject
{
    [SerializeField, HideInInspector]
    private string guid;
    public string Guid => guid;

#if UNITY_EDITOR
    public void SyncGuid(string newGuid)
    {
        if (guid != newGuid)
        {
            guid = newGuid;
            EditorUtility.SetDirty(this);
        }
    }
#endif
}