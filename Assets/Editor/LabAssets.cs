using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ImpossibleSpaces.EditorTools
{
    /// <summary>Creates (or refreshes) every generated material, mesh, texture and the post-processing profile.</summary>
    public static class LabAssets
    {
        public const string Root = "Assets/Art";

        public static Material Material(string name, string shader)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                material = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find(shader);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static Material Panel(string name, Color color, Vector2 size, float smoothness, float metallic,
            Color accent, float accentHeight = 0.14f, float bolts = 1f)
        {
            Material m = Material(name, "ImpossibleSpaces/LabPanel");
            m.SetColor("_BaseColor", color);
            m.SetColor("_SeamColor", color * 0.18f + new Color(0.01f, 0.012f, 0.016f));
            m.SetVector("_PanelSize", size);
            m.SetFloat("_Smoothness", smoothness);
            m.SetFloat("_Metallic", metallic);
            m.SetColor("_AccentColor", accent);
            m.SetFloat("_AccentHeight", accentHeight);
            m.SetFloat("_Bolts", bolts);
            m.enableInstancing = true;
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return m;
        }

        public static Material Floor => Panel("M_Lab_Floor", new Color(0.34f, 0.36f, 0.4f), new Vector2(2f, 2f), 0.82f, 0.2f, Color.black, -100f, 0f);
        public static Material Ceiling => Panel("M_Lab_Ceiling", new Color(0.46f, 0.48f, 0.52f), new Vector2(1f, 1f), 0.35f, 0f, Color.black, -100f);
        public static Material Trim => Panel("M_Lab_Trim", new Color(0.17f, 0.18f, 0.21f), new Vector2(0.6f, 0.6f), 0.7f, 0.8f, Color.black, -100f, 0f);

        /// <summary>URP Lit emitter; HDR colour drives bloom and the light bake.</summary>
        public static Material Emissive(string name, Color emission)
        {
            Material m = Material(name, "Universal Render Pipeline/Lit");
            m.SetColor("_BaseColor", Color.black);
            m.SetColor("_EmissionColor", emission);
            m.SetFloat("_Smoothness", 0.2f);
            m.EnableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return m;
        }

        public static Material Rim(string name, Color color, Vector2 opening)
        {
            Material m = Material(name, "ImpossibleSpaces/PortalRim");
            m.SetColor("_Color", color);
            m.SetVector("_Opening", opening);
            return m;
        }

        public static Material Hologram(string name, Color color, float dash = 0f)
        {
            Material m = Material(name, "ImpossibleSpaces/Hologram");
            m.SetColor("_Color", color);
            m.SetFloat("_Dash", dash);
            return m;
        }

        public static Material Shaft(string name, Color color, float intensity)
        {
            Material m = Material(name, "ImpossibleSpaces/LightShaft");
            m.SetColor("_Color", color);
            m.SetFloat("_Intensity", intensity);
            return m;
        }

        public static Material Glass(string name, Color tint, Color rim)
        {
            Material m = Material(name, "ImpossibleSpaces/Glass");
            m.SetColor("_BaseColor", tint);
            m.SetColor("_RimColor", rim);
            return m;
        }

        public static Material Slice(string name, Color color, Color glow)
        {
            Material m = Material(name, "ImpossibleSpaces/PortalSlice");
            m.SetColor("_BaseColor", color);
            m.SetColor("_GlowColor", glow);
            return m;
        }

        /// <summary>Additive soft-dot particle material.</summary>
        public static Material Particle(string name, Color color)
        {
            Material m = Material(name, "Universal Render Pipeline/Particles/Unlit");
            m.SetTexture("_BaseMap", SoftDot());
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            return m;
        }

        private static Texture2D SoftDot()
        {
            const string path = Root + "/SoftDot.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
                return existing;

            Directory.CreateDirectory(Root);
            var texture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                    float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2f);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>A flat chevron arrow pointing along -Y.</summary>
        public static Mesh Arrow()
        {
            const string path = Root + "/Arrow.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh != null)
                return mesh;

            mesh = new Mesh { name = "Arrow" };
            mesh.vertices = new[]
            {
                new Vector3(-0.09f, 0.5f), new Vector3(0.09f, 0.5f), new Vector3(0.09f, -0.1f), new Vector3(-0.09f, -0.1f),
                new Vector3(-0.28f, -0.1f), new Vector3(0.28f, -0.1f), new Vector3(0f, -0.5f)
            };
            mesh.uv = new Vector2[7];
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 5, 6 };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Directory.CreateDirectory(Root);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        public static VolumeProfile PostProfile()
        {
            const string path = Root + "/Post/VP_Lab.asset";
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile != null)
            {
                if (!profile.Has<MotionBlur>())
                    AddMotionBlur(profile);
                return profile;
            }

            Directory.CreateDirectory(Root + "/Post");
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);

            var tonemapping = Add<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.ACES);

            var bloom = Add<Bloom>(profile);
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.65f);
            bloom.scatter.Override(0.66f);
            bloom.highQualityFiltering.Override(true);

            var color = Add<ColorAdjustments>(profile);
            color.postExposure.Override(0.45f);
            color.contrast.Override(10f);
            color.saturation.Override(6f);

            var balance = Add<WhiteBalance>(profile);
            balance.temperature.Override(-5f);

            var vignette = Add<Vignette>(profile);
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.45f);

            var aberration = Add<ChromaticAberration>(profile);
            aberration.intensity.Override(0.06f);

            AddMotionBlur(profile);

            var grain = Add<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.16f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        // Camera motion only. The player script drives the intensity and mutes it across portal transfers.
        private static void AddMotionBlur(VolumeProfile profile)
        {
            var blur = Add<MotionBlur>(profile);
            blur.mode.Override(MotionBlurMode.CameraOnly);
            blur.quality.Override(MotionBlurQuality.Medium);
            blur.intensity.Override(0.22f);
            blur.clamp.Override(0.04f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
        }

        private static T Add<T>(VolumeProfile profile) where T : VolumeComponent
        {
            T component = profile.Add<T>();
            component.name = typeof(T).Name;
            component.hideFlags = HideFlags.HideInHierarchy | HideFlags.HideInInspector;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        /// <summary>An HDR portal target, so emissive things seen through a doorway still bloom.</summary>
        public static RenderTexture PortalTarget(string path, int width = 1280, int height = 720)
        {
            var target = AssetDatabase.LoadAssetAtPath<RenderTexture>(path);
            bool create = target == null;
            if (create)
                target = new RenderTexture(width, height, 24);

            target.Release();
            target.width = width;
            target.height = height;
            target.graphicsFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.R16G16B16A16_SFloat;
            target.depthStencilFormat = UnityEngine.Experimental.Rendering.GraphicsFormat.D32_SFloat_S8_UInt;
            target.antiAliasing = 1;
            target.useMipMap = false;
            target.wrapMode = TextureWrapMode.Clamp;
            if (create)
                AssetDatabase.CreateAsset(target, path);
            EditorUtility.SetDirty(target);
            return target;
        }
    }
}
