using UnityEngine;
using UnityEngine.Rendering.Universal;

public class SceneGrassConfig : MonoBehaviour
{
    [SerializeField] private UniversalRendererData rendererData;
    [SerializeField] private Texture2D pathSplatMap;
    [SerializeField] private Transform strataTerrainRoot;

    private void OnEnable()
    {
        UpdateRendererFeature(true);
    }

    private void OnDisable()
    {
        UpdateRendererFeature(false);
    }

    private void UpdateRendererFeature(bool active)
    {
        if (rendererData == null) return;

        foreach (var feature in rendererData.rendererFeatures)
        {
            if (feature is GrassDataRendererFeature grassFeature)
            {
                grassFeature.SetActive(active);
                if (active)
                {
                    Vector4 boundsVec = CalculateStrataBounds();
                    grassFeature.SetSceneData(pathSplatMap, boundsVec);
                }
                break;
            }
        }
    }

    private Vector4 CalculateStrataBounds()
    {
        Transform target = strataTerrainRoot != null ? strataTerrainRoot : transform;
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();

        if (renderers.Length == 0)
            return new Vector4(-256f, -256f, 512f, 512f);

        Bounds combinedBounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            combinedBounds.Encapsulate(renderers[i].bounds);
        }

        return new Vector4(
            combinedBounds.min.x,
            combinedBounds.min.z,
            combinedBounds.size.x,
            combinedBounds.size.z
        );
    }
}