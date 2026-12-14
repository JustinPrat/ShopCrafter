using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

[ExecuteAlways]
public class UniqueId : MonoBehaviour
{
    [SerializeField] private string id;
    public string Id => id;

#if UNITY_EDITOR
    private static readonly Dictionary<string, UniqueId> sceneIds = new Dictionary<string, UniqueId>();

    private void Awake()
    {
        if (!Application.isPlaying)
            EnsureUniqueId();
    }

    private void OnValidate()
    {
        if (!Application.isPlaying)
            EnsureUniqueId();
    }

    [ContextMenu("Regenerate ID")]
    private void ForceRegenerateId()
    {
        Undo.RecordObject(this, "Regenerate Unique ID");
        id = Guid.NewGuid().ToString("N");
        EditorUtility.SetDirty(this);
        if (!string.IsNullOrEmpty(gameObject.scene.path))
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
    }

    private void EnsureUniqueId()
    {
        if (PrefabUtility.IsPartOfPrefabAsset(this) || string.IsNullOrEmpty(gameObject.scene.path))
        {
            if (!string.IsNullOrEmpty(id))
            {
                id = string.Empty;
                EditorUtility.SetDirty(this);
            }
            return;
        }

        if (string.IsNullOrEmpty(id) || IsIdAlreadyUsed())
        {
            id = Guid.NewGuid().ToString("N");
            EditorUtility.SetDirty(this);
            EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }

        sceneIds[id] = this;
    }

    private bool IsIdAlreadyUsed()
    {
        if (sceneIds.TryGetValue(id, out UniqueId existing) && existing != null && existing != this)
            return true;

        UniqueId[] all = FindObjectsByType<UniqueId>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (UniqueId other in all)
        {
            if (other != this && other.id == id)
                return true;
        }

        return false;
    }

    private void OnDestroy()
    {
        if (!string.IsNullOrEmpty(id) && sceneIds.TryGetValue(id, out UniqueId existing) && existing == this)
            sceneIds.Remove(id);
    }
#endif
}