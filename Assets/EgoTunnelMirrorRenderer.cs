using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR;

namespace EgoTunnelTrackerPrototype
{
    /// <summary>
    /// PC prototype mirror surface. It renders a reflected view into a texture and
    /// displays it on the calibration plane. In XR, the view follows the HMD camera.
    /// Without XR, it uses a fixed viewpoint in front of the mirror for desktop testing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EgoTunnelMirrorRenderer : MonoBehaviour
    {
        [Min(256)] public int textureHeight = 1024;
        [Min(0.2f)] public float pcViewerDistance = 1.0f;
        [Min(0f)] public float pcViewerHeightAboveMirror = 0.5f;

        private const int IgnoreRaycastLayer = 2;
        private Transform mirrorAnchor;
        private Camera viewerCamera;
        private Camera reflectionCamera;
        private Renderer mirrorSurface;
        private Material previousMaterial;
        private Material mirrorMaterial;
        private RenderTexture mirrorTexture;
        private int previousLayer;

        private void Awake()
        {
            mirrorAnchor = transform.parent;
            mirrorSurface = GetComponent<Renderer>();
            viewerCamera = Camera.main;
            if (!mirrorAnchor || !mirrorSurface)
            {
                enabled = false;
                return;
            }

            previousLayer = gameObject.layer;
            previousMaterial = mirrorSurface.sharedMaterial;
            gameObject.layer = IgnoreRaycastLayer;

            float mirrorAspect = Mathf.Abs(transform.lossyScale.x) / Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
            int textureWidth = Mathf.Max(256, Mathf.RoundToInt(textureHeight * mirrorAspect));
            mirrorTexture = new RenderTexture(textureWidth, textureHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "EgoTunnel Mirror Preview",
                useMipMap = false,
                autoGenerateMips = false,
                antiAliasing = 1
            };
            mirrorTexture.Create();

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Unlit/Texture");
            if (!shader)
            {
                enabled = false;
                Debug.LogWarning("No supported unlit shader was found for the mirror preview.", this);
                return;
            }

            mirrorMaterial = new Material(shader) { name = "EgoTunnel Mirror Surface (Runtime)" };
            if (mirrorMaterial.HasProperty("_BaseMap")) mirrorMaterial.SetTexture("_BaseMap", mirrorTexture);
            else if (mirrorMaterial.HasProperty("_MainTex")) mirrorMaterial.SetTexture("_MainTex", mirrorTexture);
            if (mirrorMaterial.HasProperty("_BaseColor")) mirrorMaterial.SetColor("_BaseColor", Color.white);
            if (mirrorMaterial.HasProperty("_Color")) mirrorMaterial.SetColor("_Color", Color.white);
            mirrorSurface.sharedMaterial = mirrorMaterial;

            var cameraObject = new GameObject("Mirror Reflection Camera");
            cameraObject.transform.SetParent(mirrorAnchor, false);
            reflectionCamera = cameraObject.AddComponent<Camera>();
            reflectionCamera.targetTexture = mirrorTexture;
            reflectionCamera.cullingMask = ~(1 << IgnoreRaycastLayer);
            reflectionCamera.useOcclusionCulling = false;
            reflectionCamera.clearFlags = RenderSettings.skybox ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
            reflectionCamera.backgroundColor = new Color(0.02f, 0.02f, 0.025f, 1f);
            var cameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            cameraData.renderType = CameraRenderType.Base;
            cameraData.renderPostProcessing = false;
            cameraData.allowXRRendering = false;
            if (viewerCamera)
            {
                reflectionCamera.fieldOfView = viewerCamera.fieldOfView;
                reflectionCamera.nearClipPlane = viewerCamera.nearClipPlane;
                reflectionCamera.farClipPlane = viewerCamera.farClipPlane;
            }
        }

        private void LateUpdate()
        {
            if (!reflectionCamera || !mirrorAnchor) return;

            Vector3 normal = mirrorAnchor.forward.normalized;
            Vector3 viewerPosition;
            Vector3 viewerForward;
            Vector3 viewerUp;
            if (XRSettings.isDeviceActive && viewerCamera)
            {
                viewerPosition = viewerCamera.transform.position;
                viewerForward = viewerCamera.transform.forward;
                viewerUp = viewerCamera.transform.up;
            }
            else
            {
                viewerPosition = mirrorAnchor.position - normal * pcViewerDistance + mirrorAnchor.up * pcViewerHeightAboveMirror;
                viewerForward = normal;
                viewerUp = mirrorAnchor.up;
            }

            Vector3 reflectedPosition = ReflectPoint(viewerPosition, mirrorAnchor.position, normal);
            Vector3 reflectedForward = Vector3.Reflect(viewerForward, normal).normalized;
            Vector3 reflectedUp = Vector3.Reflect(viewerUp, normal).normalized;
            reflectionCamera.transform.SetPositionAndRotation(
                reflectedPosition,
                Quaternion.LookRotation(reflectedForward, reflectedUp));

            if (viewerCamera)
            {
                reflectionCamera.fieldOfView = viewerCamera.fieldOfView;
                reflectionCamera.nearClipPlane = viewerCamera.nearClipPlane;
                reflectionCamera.farClipPlane = viewerCamera.farClipPlane;
            }
        }

        private static Vector3 ReflectPoint(Vector3 point, Vector3 planePoint, Vector3 planeNormal)
        {
            float distance = Vector3.Dot(point - planePoint, planeNormal);
            return point - 2f * distance * planeNormal;
        }

        private void OnDestroy()
        {
            if (mirrorSurface && mirrorMaterial && mirrorSurface.sharedMaterial == mirrorMaterial)
                mirrorSurface.sharedMaterial = previousMaterial;
            if (mirrorSurface) mirrorSurface.gameObject.layer = previousLayer;
            if (reflectionCamera) DestroyOwned(reflectionCamera.gameObject);
            if (mirrorTexture)
            {
                mirrorTexture.Release();
                DestroyOwned(mirrorTexture);
            }
            if (mirrorMaterial) DestroyOwned(mirrorMaterial);
        }

        private static void DestroyOwned(Object ownedObject)
        {
            if (Application.isPlaying) Destroy(ownedObject);
            else DestroyImmediate(ownedObject);
        }
    }
}
