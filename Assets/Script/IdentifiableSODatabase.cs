using Alchemy.Inspector;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[CreateAssetMenu(fileName = "IdentifiableSODatabase", menuName = "ShopCrafter/Save/IdentifiableSODatabase")]
public class IdentifiableSODatabase : ScriptableObject
{
    [SerializeField]
    private List<IdentifiableSO> assets = new List<IdentifiableSO>();

    private Dictionary<string, IdentifiableSO> lookupCache;

    public IdentifiableSO GetByGuid(string guid)
    {
        if (string.IsNullOrEmpty(guid))
            return null;

        if (lookupCache == null)
        {
            lookupCache = new Dictionary<string, IdentifiableSO>();
            foreach (IdentifiableSO asset in assets)
            {
                if (asset != null && !string.IsNullOrEmpty(asset.Guid))
                {
                    lookupCache[asset.Guid] = asset;
                }
            }
        }

        lookupCache.TryGetValue(guid, out IdentifiableSO result);
        return result;
    }

    public T GetByGuid<T>(string guid) where T : IdentifiableSO
    {
        return GetByGuid(guid) as T;
    }

#if UNITY_EDITOR
    [Button()]
    private void FetchAllAssets()
    {
        assets.Clear();
        lookupCache = null;

        string[] guids = AssetDatabase.FindAssets($"t:{nameof(IdentifiableSO)}");
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            IdentifiableSO asset = AssetDatabase.LoadAssetAtPath<IdentifiableSO>(path);
            if (asset != null)
            {
                asset.SyncGuid(guid);
                assets.Add(asset);
            }
        }

        EditorUtility.SetDirty(this);
        AssetDatabase.SaveAssets();
    }
#endif
}