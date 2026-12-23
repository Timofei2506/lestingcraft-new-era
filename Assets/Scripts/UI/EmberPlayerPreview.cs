using UnityEngine;
using UnityEngine.UI;

namespace LestingCraft.Runtime
{
    /// <summary>
    /// Real 3D player model for the inventory/profile: six textured boxes unwrapped
    /// from the 64×64 skin, an orthographic camera and a RenderTexture shown in uGUI.
    /// Per-face vertex colours bake the concept's shading, so the material stays unlit
    /// and needs no scene lighting, light rig or extra shader pass.
    /// </summary>
    public sealed class EmberPlayerPreview : MonoBehaviour
    {
        const float SkinPixelsToUnits = .05625f;   // 32 px model = 1.8 m
        const int TextureSize = 512;

        public RawImage View { get; private set; }

        Camera cam;
        RenderTexture target;
        Material material;
        Transform yawPivot, headPivot, armLPivot, armRPivot, legLPivot, legRPivot;
        float yaw = -28f, targetYaw = -28f, spin;

        static readonly Vector3 Origin = new Vector3(0f, -4000f, 0f);

        // ---------------------------------------------------------------- build

        public static EmberPlayerPreview Create(Transform parent, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var host = EmberUI.Rect(parent, aMin, aMax, oMin, oMax).gameObject;
            host.name = "PlayerPreview";

            var frame = host.AddComponent<Image>();
            frame.sprite = EmberTheme.Rounded;
            frame.type = Image.Type.Sliced;
            frame.color = EmberTheme.Hex(0x0e0b0c, .92f);
            frame.raycastTarget = true;

            var raw = EmberUI.Rect(host.transform, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -12));
            var image = raw.gameObject.AddComponent<RawImage>();
            image.raycastTarget = true;
            image.color = Color.white;

            var preview = host.AddComponent<EmberPlayerPreview>();
            preview.View = image;
            preview.BuildRig();
            host.AddComponent<EmberPreviewDrag>().preview = preview;
            return preview;
        }

        void BuildRig()
        {
            var rig = new GameObject("EmberPlayerRig");
            rig.transform.SetParent(transform, false);
            rig.transform.position = Origin;

            yawPivot = new GameObject("Yaw").transform;
            yawPivot.SetParent(rig.transform, false);
            yawPivot.localPosition = Vector3.zero;
            yawPivot.localScale = Vector3.one * SkinPixelsToUnits;

            var skin = EmberSkin.Texture;
            material = new Material(FindShader());
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", skin);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", skin);
            material.mainTexture = skin;
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);

            Attach("body", BuildBox(new Vector3(-4, 12, -2), new Vector3(4, 24, 2), 16, 16, 8, 12, 4), Vector3.zero, yawPivot);

            headPivot = Pivot("head", new Vector3(0, 24, 0), yawPivot);
            Attach("headMesh", BuildBox(new Vector3(-4, 0, -4), new Vector3(4, 8, 4), 0, 0, 8, 8, 8), Vector3.zero, headPivot);

            armRPivot = Pivot("armR", new Vector3(-6, 24, 0), yawPivot);
            Attach("armRMesh", BuildBox(new Vector3(-2, -12, -2), new Vector3(2, 0, 2), 40, 16, 4, 12, 4), Vector3.zero, armRPivot);

            armLPivot = Pivot("armL", new Vector3(6, 24, 0), yawPivot);
            Attach("armLMesh", BuildBox(new Vector3(-2, -12, -2), new Vector3(2, 0, 2), 32, 48, 4, 12, 4), Vector3.zero, armLPivot);

            legRPivot = Pivot("legR", new Vector3(-2, 12, 0), yawPivot);
            Attach("legRMesh", BuildBox(new Vector3(-2, -12, -2), new Vector3(2, 0, 2), 0, 16, 4, 12, 4), Vector3.zero, legRPivot);

            legLPivot = Pivot("legL", new Vector3(2, 12, 0), yawPivot);
            Attach("legLMesh", BuildBox(new Vector3(-2, -12, -2), new Vector3(2, 0, 2), 16, 48, 4, 12, 4), Vector3.zero, legLPivot);

            var camGo = new GameObject("EmberPreviewCamera");
            camGo.transform.SetParent(transform, false);
            camGo.transform.position = Origin + new Vector3(0f, 17f, 44f);
            camGo.transform.rotation = Quaternion.Euler(3f, 180f, 0f);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 21f;
            cam.nearClipPlane = .1f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = EmberTheme.Hex(0x0e0b0c);
            cam.allowHDR = false;
            cam.allowMSAA = true;
            cam.depth = -50;

            target = new RenderTexture(TextureSize, TextureSize, 16, RenderTextureFormat.ARGB32);
            target.name = "EmberPreviewRT";
            target.antiAliasing = 2;
            cam.targetTexture = target;
            if (View) View.texture = target;

            yawPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        static Shader FindShader()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Unlit/Texture");
            if (!shader) shader = Shader.Find("UI/Default");
            return shader;
        }

        static Transform Pivot(string pivotName, Vector3 localPosition, Transform parent)
        {
            var t = new GameObject(pivotName).transform;
            t.SetParent(parent, false);
            t.localPosition = localPosition;
            return t;
        }

        void Attach(string objectName, Mesh mesh, Vector3 localPosition, Transform parent)
        {
            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.layer = gameObject.layer;
        }

        // ---------------------------------------------------------- skin geometry

        /// <summary>One box with the classic six-face unwrap of a 64×64 skin.</summary>
        static Mesh BuildBox(Vector3 lo, Vector3 hi, int baseX, int baseY, int w, int h, int d)
        {
            const float inv = 1f / 64f;
            System.Func<int, int, int, int, Rect> R = (x, y, rw, rh) =>
                new Rect(x * inv, 1f - (y + rh) * inv, rw * inv, rh * inv);

            // face order: +X, -X, +Y, -Y, +Z, -Z
            var uvs = new Rect[6];
            uvs[0] = R(baseX + d + w, baseY + d, d, h);
            uvs[1] = R(baseX, baseY + d, d, h);
            uvs[2] = R(baseX + d, baseY, w, d);
            uvs[3] = R(baseX + d + w, baseY, w, d);
            uvs[4] = R(baseX + d, baseY + d, w, h);
            uvs[5] = R(baseX + 2 * d + w, baseY + d, w, h);

            var shade = new float[6];
            shade[0] = .74f; shade[1] = .66f; shade[2] = 1f; shade[3] = .48f; shade[4] = .88f; shade[5] = .58f;

            var verts = new Vector3[24];
            var uv = new Vector2[24];
            var colors = new Color[24];
            var tris = new int[36];
            int v = 0, t = 0;

            for (int f = 0; f < 6; f++)
            {
                Vector3 a, b, c, e;
                switch (f)
                {
                    case 0:
                        a = new Vector3(hi.x, lo.y, hi.z); b = new Vector3(hi.x, lo.y, lo.z);
                        c = new Vector3(hi.x, hi.y, lo.z); e = new Vector3(hi.x, hi.y, hi.z);
                        break;
                    case 1:
                        a = new Vector3(lo.x, lo.y, lo.z); b = new Vector3(lo.x, lo.y, hi.z);
                        c = new Vector3(lo.x, hi.y, hi.z); e = new Vector3(lo.x, hi.y, lo.z);
                        break;
                    case 2:
                        a = new Vector3(lo.x, hi.y, lo.z); b = new Vector3(lo.x, hi.y, hi.z);
                        c = new Vector3(hi.x, hi.y, hi.z); e = new Vector3(hi.x, hi.y, lo.z);
                        break;
                    case 3:
                        a = new Vector3(lo.x, lo.y, hi.z); b = new Vector3(lo.x, lo.y, lo.z);
                        c = new Vector3(hi.x, lo.y, lo.z); e = new Vector3(hi.x, lo.y, hi.z);
                        break;
                    case 4:
                        a = new Vector3(lo.x, lo.y, hi.z); b = new Vector3(hi.x, lo.y, hi.z);
                        c = new Vector3(hi.x, hi.y, hi.z); e = new Vector3(lo.x, hi.y, hi.z);
                        break;
                    default:
                        a = new Vector3(hi.x, lo.y, lo.z); b = new Vector3(lo.x, lo.y, lo.z);
                        c = new Vector3(lo.x, hi.y, lo.z); e = new Vector3(hi.x, hi.y, lo.z);
                        break;
                }

                verts[v + 0] = a; verts[v + 1] = b; verts[v + 2] = c; verts[v + 3] = e;
                var r = uvs[f];
                uv[v + 0] = new Vector2(r.xMin, r.yMin);
                uv[v + 1] = new Vector2(r.xMax, r.yMin);
                uv[v + 2] = new Vector2(r.xMax, r.yMax);
                uv[v + 3] = new Vector2(r.xMin, r.yMax);
                var color = new Color(shade[f], shade[f] * .98f, shade[f] * .95f, 1f);
                colors[v + 0] = color; colors[v + 1] = color; colors[v + 2] = color; colors[v + 3] = color;

                tris[t + 0] = v + 0; tris[t + 1] = v + 1; tris[t + 2] = v + 2;
                tris[t + 3] = v + 0; tris[t + 4] = v + 2; tris[t + 5] = v + 3;
                v += 4; t += 6;
            }

            var mesh = new Mesh();
            mesh.name = "EmberPlayerBox";
            mesh.vertices = verts;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        // ------------------------------------------------------------ interaction

        public void Rotate(float deltaX)
        {
            targetYaw += deltaX * .6f;
            spin = deltaX * 12f;
        }

        void OnDisable() { if (cam) cam.enabled = false; }

        void OnEnable() { if (cam) cam.enabled = true; }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            targetYaw += spin * dt;
            spin = Mathf.Lerp(spin, 0f, 1f - Mathf.Exp(-4f * dt));
            if (Mathf.Abs(spin) < .2f) targetYaw += 9f * dt;    // idle turntable
            yaw = Mathf.Lerp(yaw, targetYaw, 1f - Mathf.Exp(-9f * dt));
            if (yawPivot) yawPivot.localRotation = Quaternion.Euler(0f, yaw, 0f);

            float t = Time.unscaledTime;
            if (armLPivot) armLPivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.6f) * 5f - 3f, 0f, 0f);
            if (armRPivot) armRPivot.localRotation = Quaternion.Euler(-Mathf.Sin(t * 1.6f) * 5f + 3f, 0f, 0f);
            if (legLPivot) legLPivot.localRotation = Quaternion.Euler(-Mathf.Sin(t * 1.6f) * 3.5f, 0f, 0f);
            if (legRPivot) legRPivot.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.6f) * 3.5f, 0f, 0f);
            if (headPivot) headPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(t * .5f) * 6f, 0f);
        }

        void OnDestroy()
        {
            if (target) { target.Release(); Destroy(target); }
            if (material) Destroy(material);
        }
    }

    /// <summary>Drag-to-rotate for the player preview.</summary>
    public sealed class EmberPreviewDrag : MonoBehaviour, UnityEngine.EventSystems.IDragHandler
    {
        public EmberPlayerPreview preview;

        public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
        {
            if (preview) preview.Rotate(e.delta.x);
        }
    }
}
