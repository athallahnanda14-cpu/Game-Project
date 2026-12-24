using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace Lumenfall.EditorTools
{
    /// <summary>Membuat material karakter dan lingkungan dari deskripsi JSON hasil ekspor Blender.</summary>
    internal static class MaterialFactory
    {
        private const string FoliageProfile = "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipelineResources/FoliageDiffusionProfile.asset";

        private static readonly string[] ManagedPasses =
        {
            "MotionVectors", "DistortionVectors", "TransparentDepthPrepass", "TransparentDepthPostpass", "TransparentBackface", "RayTracingPrepass"
        };

        [Serializable]
        internal sealed class ToonMaterial
        {
            public string name;
            public string type;
            public string color;
            public float[] shade1;
            public float[] shade2;
            public float spec;
            public float rim;
            public float emission;
            public string texture;
            public string emissionTexture;
            public string glow;
            public bool cutout;
            public bool doubleSided;
        }

        [Serializable]
        internal sealed class ToonChain
        {
            public string name;
            public string parent;
            public string[] bones;
        }

        [Serializable]
        internal sealed class ToonFile
        {
            public string name;
            public ToonMaterial[] materials = Array.Empty<ToonMaterial>();
            public ToonChain[] chains = Array.Empty<ToonChain>();
        }

        [Serializable]
        internal sealed class WorldMaterial
        {
            public string name;
            public string texture;
            public string color;
            public float smoothness;
            public float metallic;
            public string emission;
            public float emissionNits;
            public string kind;
        }

        /// <summary>Pasangan material badan dan garis tepi yang memakai nama yang sama dengan Blender.</summary>
        internal sealed class ToonSet
        {
            public readonly Dictionary<string, Material> body = new Dictionary<string, Material>();
            public readonly Dictionary<string, Material> outline = new Dictionary<string, Material>();
        }

        // ------------------------------------------------------------------ karakter

        public static ToonFile ReadToon(string jsonPath)
        {
            return JsonUtility.FromJson<ToonFile>(File.ReadAllText(jsonPath));
        }

        public static ToonSet BuildToon(ToonFile file, string textureFolder)
        {
            Shader body = Shader.Find("Lumenfall/ToonCharacter");
            Shader outline = Shader.Find("Lumenfall/ToonOutline");
            if (body == null || outline == null) throw new InvalidOperationException("Shader karakter tidak ditemukan di folder Shaders.");
            ToonSet set = new ToonSet();
            string folder = ProjectPaths.Materials + "Karakter/" + file.name + "/";
            foreach (ToonMaterial data in file.materials)
            {
                set.body[data.name] = ProjectPaths.Save(CreateToon(body, data, textureFolder, false), folder + data.name + ".mat");
                set.outline[data.name] = ProjectPaths.Save(CreateToon(outline, data, textureFolder, true), folder + data.name + "_Garis.mat");
            }
            return set;
        }

        private static Material CreateToon(Shader shader, ToonMaterial data, string textureFolder, bool outline)
        {
            Material material = new Material(shader) { enableInstancing = false };
            Color color = ParseColor(data.color, Color.white);
            Texture2D texture = LoadTexture(textureFolder, data.texture);
            material.SetTexture("_BaseMap", texture);
            // Tekstur kulit hanya berisi rona pipi dan bibir di atas putih, jadi warna dasarnya tetap dikalikan.
            material.SetColor("_BaseColor", color);
            material.SetFloat("_SurfaceKind", SurfaceKind(data.type));
            material.SetVector("_ShadeColor1", ToVector(data.shade1));
            material.SetVector("_ShadeColor2", ToVector(data.shade2));
            material.SetFloat("_SpecStrength", data.spec);
            material.SetFloat("_RimStrength", data.rim);
            material.SetFloat("_EmissionStrength", data.emission);
            Texture2D emission = LoadTexture(textureFolder, data.emissionTexture);
            material.SetTexture("_EmissionMap", emission);
            material.SetFloat("_UseEmissionMap", emission != null ? 1f : 0f);
            if (!string.IsNullOrEmpty(data.glow)) material.SetColor("_GlowColor", ParseColor(data.glow, Color.black).linear * 1.2f);

            material.SetFloat("_AlphaCutoffEnable", data.cutout ? 1f : 0f);
            material.SetFloat("_AlphaCutoff", 0.4f);
            if (data.cutout) material.EnableKeyword("_ALPHATEST_ON");
            else material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = data.cutout ? 2450 : -1;

            if (outline)
            {
                material.SetColor("_OutlineColor", OutlineColor(color, data.type, texture != null));
                material.SetFloat("_OutlineWidth", 0.0016f);
                material.SetFloat("_CullMode", 1f);
            }
            else
            {
                material.SetFloat("_CullMode", data.doubleSided ? 0f : 2f);
            }
            return material;
        }

        /// <summary>Garis tepi memakai versi gelap dari warna dasarnya, bukan hitam pekat, agar tampak lembut.</summary>
        private static Color OutlineColor(Color color, string type, bool textured)
        {
            Color c = color.linear;
            Color line;
            switch (type)
            {
                case "skin":
                    line = new Color(c.r * 0.33f, c.g * 0.13f, c.b * 0.13f);
                    break;
                case "hair":
                    line = new Color(c.r * 0.25f, c.g * 0.25f, c.b * 0.25f);
                    break;
                default:
                    line = new Color(c.r * c.r * 0.35f + c.r * 0.06f, c.g * c.g * 0.35f + c.g * 0.06f, c.b * c.b * 0.35f + c.b * 0.06f);
                    break;
            }
            if (textured)
            {
                line.r /= Mathf.Lerp(1f, c.r, 0.6f);
                line.g /= Mathf.Lerp(1f, c.g, 0.6f);
                line.b /= Mathf.Lerp(1f, c.b, 0.6f);
            }
            line = line.gamma;
            line.a = 1f;
            return line;
        }

        private static float SurfaceKind(string type)
        {
            switch (type)
            {
                case "skin": return 1f;
                case "metal": return 2f;
                case "hair": return 3f;
                case "gem": return 4f;
                case "flat": return 5f;
                default: return 0f;
            }
        }

        private static Vector4 ToVector(float[] values)
        {
            return values != null && values.Length >= 3 ? new Vector4(values[0], values[1], values[2], 1f) : new Vector4(0.62f, 0.58f, 0.72f, 1f);
        }

        // ------------------------------------------------------------------ lingkungan

        /// <summary>
        /// Material dunia dibuat dua versi bila perlu: HDRP/Lit untuk bangunan, dan shader vegetasi
        /// (angin, lumut, variasi warna) untuk pohon, rumput, dan batu.
        /// </summary>
        public static Material BuildWorld(WorldMaterial data, bool nature)
        {
            Shader lit = Shader.Find("HDRP/Lit");
            Material material = new Material(lit) { enableInstancing = true };
            Color color = ParseColor(data.color, Color.white);
            material.SetColor("_BaseColor", color);
            material.SetColor("_Color", color);
            Texture2D albedo = LoadTexture(ProjectPaths.Textures, string.IsNullOrEmpty(data.texture) ? string.Empty : data.texture + "_A");
            Texture2D normal = LoadTexture(ProjectPaths.Textures, string.IsNullOrEmpty(data.texture) ? string.Empty : data.texture + "_N");
            Texture2D mask = LoadTexture(ProjectPaths.Textures, string.IsNullOrEmpty(data.texture) ? string.Empty : data.texture + "_M");
            material.SetTexture("_BaseColorMap", albedo);
            material.SetTexture("_MainTex", albedo);
            material.SetTexture("_NormalMap", normal);
            material.SetTexture("_MaskMap", mask);
            material.SetFloat("_Smoothness", data.smoothness);
            material.SetFloat("_Metallic", data.metallic);
            material.SetFloat("_SpecularOcclusionMode", 1f);

            if (!string.IsNullOrEmpty(data.emission) && data.emissionNits > 0f)
            {
                // Kristal dan rune tampak sama terang sepanjang hari (bobot eksposur nol). Jendela dan lampu
                // memakai nit sungguhan, jadi baru terlihat menyala ketika hari mulai gelap.
                bool household = data.name == "M_Window" || data.name == "M_LampGlow";
                float strength = household ? (data.name == "M_Window" ? 34f : 170f) : Mathf.Lerp(0.9f, 4f, Mathf.InverseLerp(900f, 6000f, data.emissionNits));
                Color glow = ParseColor(data.emission, Color.black).linear * strength;
                material.SetFloat("_UseEmissiveIntensity", 0f);
                material.SetColor("_EmissiveColor", glow);
                material.SetColor("_EmissiveColorLDR", ParseColor(data.emission, Color.black));
                material.SetFloat("_EmissiveExposureWeight", household ? 1f : 0f);
            }

            DiffusionProfileSettings profile = null;
            if (data.kind == "foliage")
            {
                bool cut = albedo != null;
                material.SetFloat("_AlphaCutoffEnable", cut ? 1f : 0f);
                material.SetFloat("_AlphaCutoff", 0.4f);
                material.SetFloat("_Cutoff", 0.4f);
                material.SetFloat("_DoubleSidedEnable", 1f);
                material.SetFloat("_DoubleSidedNormalMode", 2f);
                material.SetFloat("_ReceivesSSR", 0f);
                material.SetFloat("_MaterialID", 5f);
                material.SetFloat("_Thickness", 0.18f);
                material.SetFloat("_TransmissionMask", 0.8f);
                profile = AssetDatabase.LoadAssetAtPath<DiffusionProfileSettings>(FoliageProfile);
                if (profile == null) material.SetFloat("_MaterialID", 1f);
            }
            if (data.kind == "triplanar")
            {
                material.SetFloat("_UVBase", 5f);
                material.SetFloat("_TexWorldScale", 0.085f);
                material.SetVector("_UVMappingMask", new Vector4(0f, 0f, 0f, 0f));
            }

            HDMaterial.ValidateMaterial(material);
            if (nature) SwitchShader(material, SurfaceShaderBuilder.Nature());
            else if (data.name.StartsWith("M_Crystal", StringComparison.Ordinal)) SwitchShader(material, SurfaceShaderBuilder.Crystal());
            string path = ProjectPaths.Materials + "Dunia/" + data.name + (nature ? "_Alam" : string.Empty) + ".mat";
            material = ProjectPaths.Save(material, path);
            // HDRP menyimpan rujukan profil sebagai bagian dari berkas material, jadi materialnya harus sudah tersimpan.
            if (profile != null) HDMaterial.SetDiffusionProfile(material, profile);
            return material;
        }

        /// <summary>Mengganti shader tanpa kehilangan kata kunci, urutan render, dan pass yang sudah disahkan HDRP.</summary>
        public static void SwitchShader(Material material, Shader shader)
        {
            if (shader == null || material.shader == shader) return;
            string[] keywords = material.shaderKeywords;
            int queue = material.renderQueue;
            bool[] passes = new bool[ManagedPasses.Length];
            for (int i = 0; i < passes.Length; i++) passes[i] = material.GetShaderPassEnabled(ManagedPasses[i]);
            material.shader = shader;
            material.shaderKeywords = keywords;
            material.renderQueue = queue;
            for (int i = 0; i < passes.Length; i++) material.SetShaderPassEnabled(ManagedPasses[i], passes[i]);
        }

        // ------------------------------------------------------------------ utilitas

        public static Texture2D LoadTexture(string folder, string file)
        {
            return string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(folder + file + ".png");
        }

        private static Color ParseColor(string html, Color fallback)
        {
            return !string.IsNullOrEmpty(html) && ColorUtility.TryParseHtmlString(html, out Color color) ? color : fallback;
        }
    }
}
