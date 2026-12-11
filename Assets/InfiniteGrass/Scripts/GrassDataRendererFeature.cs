using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

public class GrassDataRendererFeature : ScriptableRendererFeature
{
    [SerializeField] private LayerMask heightMapLayer;
    [SerializeField] private Material heightMapMat;
    [SerializeField] private ComputeShader computeShader;

    private GrassDataPass grassDataPass;
    private Texture2D _pathSplatMap;
    private Vector4 _terrainBounds = new Vector4(-256f, -256f, 512f, 512f);

    public void SetSceneData(Texture2D splatMap, Vector4 bounds)
    {
        _pathSplatMap = splatMap;
        _terrainBounds = bounds;
        grassDataPass?.UpdateSceneData(_pathSplatMap, _terrainBounds);
    }

    public override void Create()
    {
        grassDataPass?.Dispose();
        grassDataPass = new GrassDataPass(heightMapLayer, heightMapMat, computeShader, _pathSplatMap, _terrainBounds);
        grassDataPass.renderPassEvent = RenderPassEvent.AfterRenderingPrePasses;
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
    {
        if (InfiniteGrassRenderer.instance == null || heightMapMat == null || computeShader == null || grassDataPass == null)
            return;

        if (renderingData.cameraData.cameraType != CameraType.Game && renderingData.cameraData.cameraType != CameraType.SceneView)
            return;

        renderer.EnqueuePass(grassDataPass);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            grassDataPass?.Dispose();
            grassDataPass = null;
        }
    }

    private class GrassDataPass : ScriptableRenderPass
    {
        private List<ShaderTagId> shaderTagsList = new List<ShaderTagId>();
        private LayerMask heightMapLayer;
        private Material heightMapMat;
        private ComputeShader computeShader;
        private Texture2D pathSplatMap;
        private Vector4 terrainBounds;
        private ComputeBuffer grassPositionsBuffer;

        private class PassData
        {
            public RendererListHandle heightRendererList;
            public RendererListHandle maskRendererList;
            public RendererListHandle colorRendererList;
            public RendererListHandle slopeRendererList;

            public TextureHandle heightRT;
            public TextureHandle heightDepthRT;
            public TextureHandle maskRT;
            public TextureHandle colorRT;
            public TextureHandle slopeRT;

            public Matrix4x4 viewMatrix;
            public Matrix4x4 projectionMatrix;
            public Matrix4x4 originalViewMatrix;
            public Matrix4x4 originalProjMatrix;

            public ComputeShader computeShader;
            public ComputeBuffer grassPositionsBuffer;
            public Texture2D pathSplatMap;
            public Vector4 terrainBounds;

            public Bounds cameraBounds;
            public Vector2 centerPos;
            public Vector2Int gridSize;
            public Vector2Int gridStartIndex;
            public Matrix4x4 vpMatrix;

            public float fullDensityDistance;
            public Vector3 cameraPosition;
            public float drawDistance;
            public float textureUpdateThreshold;
            public float spacing;
        }

        public GrassDataPass(LayerMask heightMapLayer, Material heightMapMat, ComputeShader computeShader, Texture2D pathSplatMap, Vector4 terrainBounds)
        {
            this.heightMapLayer = heightMapLayer;
            this.computeShader = computeShader;
            this.heightMapMat = heightMapMat;
            this.pathSplatMap = pathSplatMap;
            this.terrainBounds = terrainBounds;

            shaderTagsList.Add(new ShaderTagId("SRPDefaultUnlit"));
            shaderTagsList.Add(new ShaderTagId("UniversalForward"));
            shaderTagsList.Add(new ShaderTagId("UniversalForwardOnly"));
        }

        public void UpdateSceneData(Texture2D pathSplatMap, Vector4 terrainBounds)
        {
            this.pathSplatMap = pathSplatMap;
            this.terrainBounds = terrainBounds;
        }

        public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
        {
            UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
            UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
            UniversalLightData lightData = frameData.Get<UniversalLightData>();

            Camera cam = cameraData.camera;
            if (cam == null) return;

            int textureSize = 2048;

            TextureHandle heightRT = renderGraph.CreateTexture(new TextureDesc(textureSize, textureSize)
            {
                colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32_SFloat,
                filterMode = FilterMode.Bilinear,
                clearBuffer = false,
                name = "GrassHeightRT"
            });

            TextureHandle heightDepthRT = renderGraph.CreateTexture(new TextureDesc(textureSize, textureSize)
            {
                depthBufferBits = DepthBits.Depth32,
                clearBuffer = false,
                name = "GrassHeightDepthRT"
            });

            TextureHandle maskRT = renderGraph.CreateTexture(new TextureDesc(textureSize, textureSize)
            {
                colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32_SFloat,
                filterMode = FilterMode.Bilinear,
                clearBuffer = false,
                name = "GrassMaskRT"
            });

            TextureHandle colorRT = renderGraph.CreateTexture(new TextureDesc(textureSize, textureSize)
            {
                colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32B32A32_SFloat,
                filterMode = FilterMode.Bilinear,
                clearBuffer = false,
                name = "GrassColorRT"
            });

            TextureHandle slopeRT = renderGraph.CreateTexture(new TextureDesc(textureSize, textureSize)
            {
                colorFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R32G32B32A32_SFloat,
                filterMode = FilterMode.Bilinear,
                clearBuffer = false,
                name = "GrassSlopeRT"
            });

            float spacing = InfiniteGrassRenderer.instance.spacing;
            float fullDensityDistance = InfiniteGrassRenderer.instance.fullDensityDistance;
            float drawDistance = InfiniteGrassRenderer.instance.drawDistance;
            float maxBufferCount = InfiniteGrassRenderer.instance.maxBufferCount;
            float textureUpdateThreshold = InfiniteGrassRenderer.instance.textureUpdateThreshold;

            Bounds cameraBounds = CalculateCameraBounds(cam, drawDistance);
            Vector2 centerPos = new Vector2(
                Mathf.Floor(cam.transform.position.x / textureUpdateThreshold) * textureUpdateThreshold,
                Mathf.Floor(cam.transform.position.z / textureUpdateThreshold) * textureUpdateThreshold
            );

            Matrix4x4 viewMatrix = Matrix4x4.TRS(new Vector3(centerPos.x, cameraBounds.max.y, centerPos.y), Quaternion.LookRotation(-Vector3.up), new Vector3(1, 1, -1)).inverse;
            Matrix4x4 projectionMatrix = Matrix4x4.Ortho(-(drawDistance + textureUpdateThreshold), drawDistance + textureUpdateThreshold, -(drawDistance + textureUpdateThreshold), drawDistance + textureUpdateThreshold, 0, cameraBounds.size.y);

            heightMapMat.SetVector("_BoundsYMinMax", new Vector2(cameraBounds.min.y, cameraBounds.max.y));

            var heightDrawSettings = RenderingUtils.CreateDrawingSettings(shaderTagsList, renderingData, cameraData, lightData, cameraData.defaultOpaqueSortFlags);
            heightDrawSettings.overrideMaterial = heightMapMat;
            var heightFilter = new FilteringSettings(RenderQueueRange.all, heightMapLayer);
            RendererListHandle heightRL = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, heightDrawSettings, heightFilter));

            var maskDrawSettings = RenderingUtils.CreateDrawingSettings(new ShaderTagId("GrassMask"), renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
            RendererListHandle maskRL = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, maskDrawSettings, new FilteringSettings(RenderQueueRange.all)));

            var colorDrawSettings = RenderingUtils.CreateDrawingSettings(new ShaderTagId("GrassColor"), renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
            RendererListHandle colorRL = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, colorDrawSettings, new FilteringSettings(RenderQueueRange.all)));

            var slopeDrawSettings = RenderingUtils.CreateDrawingSettings(new ShaderTagId("GrassSlope"), renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
            RendererListHandle slopeRL = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, slopeDrawSettings, new FilteringSettings(RenderQueueRange.all)));

            int targetBufferSize = (int)(1000000 * maxBufferCount);
            if (grassPositionsBuffer == null || !grassPositionsBuffer.IsValid() || grassPositionsBuffer.count != targetBufferSize)
            {
                grassPositionsBuffer?.Release();
                grassPositionsBuffer = new ComputeBuffer(targetBufferSize, sizeof(float) * 3, ComputeBufferType.Append);
            }

            Vector2Int gridSize = new Vector2Int(Mathf.CeilToInt(cameraBounds.size.x / spacing), Mathf.CeilToInt(cameraBounds.size.z / spacing));
            Vector2Int gridStartIndex = new Vector2Int(Mathf.FloorToInt(cameraBounds.min.x / spacing), Mathf.FloorToInt(cameraBounds.min.z / spacing));

            using (var builder = renderGraph.AddUnsafePass<PassData>("Grass Data Generation Pass", out var passData))
            {
                passData.heightRendererList = heightRL;
                passData.maskRendererList = maskRL;
                passData.colorRendererList = colorRL;
                passData.slopeRendererList = slopeRL;

                passData.heightRT = heightRT;
                passData.heightDepthRT = heightDepthRT;
                passData.maskRT = maskRT;
                passData.colorRT = colorRT;
                passData.slopeRT = slopeRT;

                passData.viewMatrix = viewMatrix;
                passData.projectionMatrix = projectionMatrix;
                passData.originalViewMatrix = cam.worldToCameraMatrix;
                passData.originalProjMatrix = cam.projectionMatrix;

                passData.computeShader = computeShader;
                passData.grassPositionsBuffer = grassPositionsBuffer;
                passData.pathSplatMap = pathSplatMap != null ? pathSplatMap : Texture2D.blackTexture;
                passData.terrainBounds = terrainBounds;

                passData.cameraBounds = cameraBounds;
                passData.centerPos = centerPos;
                passData.gridSize = gridSize;
                passData.gridStartIndex = gridStartIndex;
                passData.vpMatrix = cam.projectionMatrix * cam.worldToCameraMatrix;

                passData.fullDensityDistance = fullDensityDistance;
                passData.cameraPosition = cam.transform.position;
                passData.drawDistance = drawDistance;
                passData.textureUpdateThreshold = textureUpdateThreshold;
                passData.spacing = spacing;

                builder.UseRendererList(heightRL);
                builder.UseRendererList(maskRL);
                builder.UseRendererList(colorRL);
                builder.UseRendererList(slopeRL);

                builder.UseTexture(heightRT, AccessFlags.ReadWrite);
                builder.UseTexture(heightDepthRT, AccessFlags.ReadWrite);
                builder.UseTexture(maskRT, AccessFlags.ReadWrite);
                builder.UseTexture(colorRT, AccessFlags.ReadWrite);
                builder.UseTexture(slopeRT, AccessFlags.ReadWrite);

                builder.AllowPassCulling(false);

                builder.SetRenderFunc((PassData data, UnsafeGraphContext context) =>
                {
                    CommandBuffer cmd = CommandBufferHelpers.GetNativeCommandBuffer(context.cmd);

                    cmd.SetViewProjectionMatrices(data.viewMatrix, data.projectionMatrix);

                    cmd.SetRenderTarget(data.heightRT, data.heightDepthRT);
                    cmd.ClearRenderTarget(true, true, Color.black);
                    cmd.DrawRendererList(data.heightRendererList);

                    cmd.SetRenderTarget(data.maskRT);
                    cmd.ClearRenderTarget(true, false, Color.clear);
                    cmd.DrawRendererList(data.maskRendererList);

                    cmd.SetRenderTarget(data.colorRT);
                    cmd.ClearRenderTarget(true, false, Color.clear);
                    cmd.DrawRendererList(data.colorRendererList);

                    cmd.SetRenderTarget(data.slopeRT);
                    cmd.ClearRenderTarget(true, false, Color.clear);
                    cmd.DrawRendererList(data.slopeRendererList);

                    cmd.SetGlobalTexture("_GrassColorRT", data.colorRT);
                    cmd.SetGlobalTexture("_GrassSlopeRT", data.slopeRT);

                    cmd.SetViewProjectionMatrices(data.originalViewMatrix, data.originalProjMatrix);

                    data.grassPositionsBuffer.SetCounterValue(0);

                    cmd.SetComputeMatrixParam(data.computeShader, "_VPMatrix", data.vpMatrix);
                    cmd.SetComputeFloatParam(data.computeShader, "_FullDensityDistance", data.fullDensityDistance);
                    cmd.SetComputeVectorParam(data.computeShader, "_BoundsMin", data.cameraBounds.min);
                    cmd.SetComputeVectorParam(data.computeShader, "_BoundsMax", data.cameraBounds.max);
                    cmd.SetComputeVectorParam(data.computeShader, "_CameraPosition", data.cameraPosition);
                    cmd.SetComputeVectorParam(data.computeShader, "_CenterPos", data.centerPos);
                    cmd.SetComputeFloatParam(data.computeShader, "_DrawDistance", data.drawDistance);
                    cmd.SetComputeFloatParam(data.computeShader, "_TextureUpdateThreshold", data.textureUpdateThreshold);
                    cmd.SetComputeFloatParam(data.computeShader, "_Spacing", data.spacing);
                    cmd.SetComputeVectorParam(data.computeShader, "_GridStartIndex", (Vector2)data.gridStartIndex);
                    cmd.SetComputeVectorParam(data.computeShader, "_GridSize", (Vector2)data.gridSize);

                    cmd.SetComputeVectorParam(data.computeShader, "_TerrainBounds", data.terrainBounds);
                    cmd.SetComputeTextureParam(data.computeShader, 0, "_PathSplatMap", data.pathSplatMap);

                    cmd.SetComputeBufferParam(data.computeShader, 0, "_GrassPositions", data.grassPositionsBuffer);
                    cmd.SetComputeTextureParam(data.computeShader, 0, "_GrassHeightMapRT", data.heightRT);
                    cmd.SetComputeTextureParam(data.computeShader, 0, "_GrassMaskMapRT", data.maskRT);

                    cmd.DispatchCompute(data.computeShader, 0, Mathf.CeilToInt((float)data.gridSize.x / 8f), Mathf.CeilToInt((float)data.gridSize.y / 8f), 1);

                    cmd.SetGlobalBuffer("_GrassPositions", data.grassPositionsBuffer);
                    cmd.CopyCounterValue(data.grassPositionsBuffer, InfiniteGrassRenderer.instance.argsBuffer, 4);

                    if (InfiniteGrassRenderer.instance.previewVisibleGrassCount)
                    {
                        cmd.CopyCounterValue(data.grassPositionsBuffer, InfiniteGrassRenderer.instance.tBuffer, 0);
                    }
                });
            }
        }

        private Bounds CalculateCameraBounds(Camera camera, float drawDistance)
        {
            Vector3 ntopLeft = camera.ViewportToWorldPoint(new Vector3(0, 1, camera.nearClipPlane));
            Vector3 ntopRight = camera.ViewportToWorldPoint(new Vector3(1, 1, camera.nearClipPlane));
            Vector3 nbottomLeft = camera.ViewportToWorldPoint(new Vector3(0, 0, camera.nearClipPlane));
            Vector3 nbottomRight = camera.ViewportToWorldPoint(new Vector3(1, 0, camera.nearClipPlane));

            Vector3 ftopLeft = camera.ViewportToWorldPoint(new Vector3(0, 1, drawDistance));
            Vector3 ftopRight = camera.ViewportToWorldPoint(new Vector3(1, 1, drawDistance));
            Vector3 fbottomLeft = camera.ViewportToWorldPoint(new Vector3(0, 0, drawDistance));
            Vector3 fbottomRight = camera.ViewportToWorldPoint(new Vector3(1, 0, drawDistance));

            float[] xValues = new float[] { ftopLeft.x, ftopRight.x, ntopLeft.x, ntopRight.x, fbottomLeft.x, fbottomRight.x, nbottomLeft.x, nbottomRight.x };
            float startX = xValues.Max();
            float endX = xValues.Min();

            float[] yValues = new float[] { ftopLeft.y, ftopRight.y, ntopLeft.y, ntopRight.y, fbottomLeft.y, fbottomRight.y, nbottomLeft.y, nbottomRight.y };
            float startY = yValues.Max();
            float endY = yValues.Min();

            float[] zValues = new float[] { ftopLeft.z, ftopRight.z, ntopLeft.z, ntopRight.z, fbottomLeft.z, fbottomRight.z, nbottomLeft.z, nbottomRight.z };
            float startZ = zValues.Max();
            float endZ = zValues.Min();

            Vector3 center = new Vector3((startX + endX) / 2, (startY + endY) / 2, (startZ + endZ) / 2);
            Vector3 size = new Vector3(Mathf.Abs(startX - endX), Mathf.Abs(startY - endY), Mathf.Abs(startZ - endZ));

            Bounds bounds = new Bounds(center, size);
            bounds.Expand(1);
            return bounds;
        }

        public void Dispose()
        {
            grassPositionsBuffer?.Release();
        }
    }
}