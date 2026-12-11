#if UNITY_EDITOR
using UnityEditor;

public class IdentifiableSOPostprocessor : AssetPostprocessor
{
    private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
    {
        foreach (string path in importedAssets)
        {
            if (!path.EndsWith(".asset")) continue;

            IdentifiableSO asset = AssetDatabase.LoadAssetAtPath<IdentifiableSO>(path);
            if (asset != null)
            {
                asset.SyncGuid(AssetDatabase.AssetPathToGUID(path));
            }
        }
    }
}
#endif