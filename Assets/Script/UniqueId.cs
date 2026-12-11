using Alchemy.Inspector;
using System;
using UnityEditor;
using UnityEngine;

public class UniqueId : MonoBehaviour
{
    [SerializeField, HideInInspector]
    private string id;

    [ShowInInspector]
    public string Id => id;

    [SerializeField, HideInInspector]
    private string unityObjectId;

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            return;

        if (!gameObject.scene.IsValid() ||
            UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage() != null ||
            PrefabUtility.IsPartOfPrefabAsset(this))
        {
            if (!string.IsNullOrEmpty(id) || !string.IsNullOrEmpty(unityObjectId))
            {
                id = string.Empty;
                unityObjectId = string.Empty;
                SaveChanges();
            }
            return;
        }

        GlobalObjectId globalId = GlobalObjectId.GetGlobalObjectIdSlow(this);
        if (globalId.identifierType == 0)
            return;

        string currentUnityId = globalId.ToString();

        if (string.IsNullOrEmpty(id) || unityObjectId != currentUnityId)
        {
            id = Guid.NewGuid().ToString();
            unityObjectId = currentUnityId;
            SaveChanges();
        }
    }

    private void SaveChanges()
    {
        EditorUtility.SetDirty(this);
        if (PrefabUtility.IsPartOfPrefabInstance(this))
        {
            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
        }
    }

    [ContextMenu("Force Regenerate ID")]
    private void ForceRegenerateId()
    {
        id = Guid.NewGuid().ToString();
        unityObjectId = GlobalObjectId.GetGlobalObjectIdSlow(this).ToString();
        SaveChanges();
    }
#endif
}