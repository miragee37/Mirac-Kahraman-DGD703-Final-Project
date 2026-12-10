// Bekçi Dolabı canlı 3B önizleme: sahnenin çok altında küçük bir "fotoğraf stüdyosu" kurar (bekçi modeli + şapkalar + ışık + kamera),
// RenderTexture'ı kimlik kartındaki fotoğrafa basar. Sürükleyerek döndürülür.
using Fener.Player;
using Fener.Visual;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Fener.UI
{
    public class WardrobePreview : MonoBehaviour, IDragHandler, IPointerEnterHandler
    {
        [Tooltip("Bekçi görsel prefab'ı (Player_Visual)")] public GameObject keeperPrefab;
        [Tooltip("Şapka prefab'ları (PlayerModelInfo.HatKeys sırası)")] public GameObject[] hatPrefabs = new GameObject[8];
        [Tooltip("Fotoğrafın basılacağı RawImage")] public RawImage target;
        [Tooltip("Doku boyutu")] public int textureSize = 512;
        [Tooltip("Stüdyonun dünya konumu (sahneden uzak)")] public Vector3 stageOrigin = new Vector3(0f, -2000f, 0f);
        [Tooltip("Fotoğraf zemini")] public Color background = new Color(0.47f, 0.44f, 0.40f, 1f);

        Transform m_Stage, m_Keeper, m_HatAnchor, m_Head, m_Mouth;
        GameObject[] m_Hats;
        Renderer m_Body;
        Camera m_Cam;
        RenderTexture m_RT;
        float m_Yaw = 18f, m_YawVel, m_Time;
        int m_Color = -1, m_Hat = -2;
        bool m_Built;
        MaterialPropertyBlock m_Mpb;

        public Camera StageCamera => m_Cam;

        public void Build()
        {
            if (m_Built) return;
            m_Built = true;
            m_Stage = new GameObject("WardrobeStage").transform;
            m_Stage.position = stageOrigin;
            if (Application.isPlaying) m_Stage.gameObject.hideFlags = HideFlags.DontSave;
            var camGo = new GameObject("WardrobeCam");
            camGo.transform.SetParent(m_Stage, false);
            camGo.transform.localPosition = new Vector3(0f, 1.15f, 3.3f);
            camGo.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
            m_Cam = camGo.AddComponent<Camera>();
            m_Cam.clearFlags = CameraClearFlags.SolidColor; m_Cam.backgroundColor = background;
            m_Cam.fieldOfView = 30f; m_Cam.nearClipPlane = 0.1f; m_Cam.farClipPlane = 12f;
            m_Cam.allowHDR = false;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            m_RT = new RenderTexture(textureSize, textureSize, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4, name = "WardrobeRT" };
            m_Cam.targetTexture = m_RT;
            if (target != null) target.texture = m_RT;

            AddLight("Key", LightType.Spot, new Vector3(1.6f, 2.6f, 2.4f), new Color(1f, 0.9f, 0.74f), 18f, 40f);
            AddLight("Fill", LightType.Point, new Vector3(-2.2f, 1.4f, 1.6f), new Color(0.6f, 0.68f, 0.95f), 3.5f, 0f);
            AddLight("Rim", LightType.Point, new Vector3(0.2f, 2.2f, -1.6f), new Color(1f, 0.8f, 0.55f), 4f, 0f);

            if (keeperPrefab != null)
            {
                var k = Instantiate(keeperPrefab, m_Stage);
                k.name = "Keeper";
                m_Keeper = k.transform; m_Keeper.localPosition = Vector3.zero; m_Keeper.localRotation = Quaternion.Euler(0, m_Yaw, 0);
                var body = m_Keeper.Find("Body"); if (body != null) m_Body = body.GetComponent<Renderer>();
                m_Head = m_Keeper.Find("Head");
                if (m_Head != null) { m_HatAnchor = m_Head.Find("HatAnchor"); m_Mouth = m_Head.Find("Mouth"); }
                foreach (var l in k.GetComponentsInChildren<Light>(true)) l.enabled = false;
            }
            m_Hats = new GameObject[hatPrefabs != null ? hatPrefabs.Length : 0];
            for (int i = 0; i < m_Hats.Length; i++)
            {
                if (hatPrefabs[i] == null || m_HatAnchor == null) continue;
                var h = Instantiate(hatPrefabs[i], m_HatAnchor);
                h.transform.localPosition = Vector3.zero; h.transform.localRotation = Quaternion.identity;
                h.SetActive(false);
                m_Hats[i] = h;
            }
        }

        void AddLight(string n, LightType t, Vector3 pos, Color c, float intensity, float spot)
        {
            var go = new GameObject(n);
            go.transform.SetParent(m_Stage, false);
            go.transform.localPosition = pos;
            go.transform.LookAt(m_Stage.position + Vector3.up * 1f);
            var l = go.AddComponent<Light>();
            l.type = t; l.color = c; l.intensity = intensity; l.range = 8f;
            if (t == LightType.Spot) { l.spotAngle = spot; l.shadows = LightShadows.Soft; }
        }

        public void SetLook(int colorIndex, int hatIndex)
        {
            Build();
            if (colorIndex != m_Color && m_Body != null)
            {
                m_Color = colorIndex;
                if (m_Mpb == null) m_Mpb = new MaterialPropertyBlock();
                m_Mpb.Clear();
                m_Mpb.SetColor("_BaseColor", PlayerCosmetics.GetColor(colorIndex));
                m_Body.SetPropertyBlock(m_Mpb, PlayerModelInfo.BodyOverallsSubmesh);
            }
            if (hatIndex != m_Hat)
            {
                m_Hat = hatIndex;
                if (m_Hats != null) for (int i = 0; i < m_Hats.Length; i++) if (m_Hats[i] != null) m_Hats[i].SetActive(i == hatIndex);
            }
        }

        public void SetActiveRendering(bool on) { if (m_Cam != null) m_Cam.enabled = on; }

        void Update()
        {
            if (!m_Built) return;
            float dt = Time.unscaledDeltaTime;
            m_Time += dt;
            m_YawVel = Mathf.Lerp(m_YawVel, 0f, 1f - Mathf.Exp(-3f * dt));
            m_Yaw += m_YawVel * dt + Mathf.Sin(m_Time * 0.6f) * 6f * dt;
            Pose(m_Time);
        }

        /// <summary>Hafif nefes alma / kafa sallama pozu.</summary>
        public void Pose(float t)
        {
            if (m_Keeper == null) return;
            m_Keeper.localRotation = Quaternion.Euler(0f, m_Yaw, 0f);
            if (m_Head != null) m_Head.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 3f + 4f, Mathf.Sin(t * 0.7f) * 6f, Mathf.Sin(t * 0.9f) * 2f);
            if (m_Mouth != null) m_Mouth.localScale = new Vector3(1f, PlayerModelInfo.MouthClosedScaleY + Mathf.Max(0f, Mathf.Sin(t * 0.5f)) * 0.15f, 1f);
        }

        /// <summary>Önizleme: elle render al.</summary>
        public RenderTexture Texture => m_RT;

        public void OnDrag(PointerEventData e) { m_YawVel = -e.delta.x * 22f; m_Yaw -= e.delta.x * 0.6f; }
        public void OnPointerEnter(PointerEventData e) { }

        void OnDestroy()
        {
            if (m_Stage != null) Destroy(m_Stage.gameObject);
            if (m_RT != null) { m_RT.Release(); Destroy(m_RT); }
        }
    }
}
