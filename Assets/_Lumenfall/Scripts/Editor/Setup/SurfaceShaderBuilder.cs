using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Shader vegetasi, kristal, dan daratan dibangun dari Lit.shader dan TerrainLit.shader milik HDRP yang
    /// terpasang, lalu ditambah angin, lumut, tebing triplanar, dan variasi warna. Karena mengikuti versi HDRP
    /// di komputer ini, semuanya selalu cocok dengan ray tracing, bayangan, dan DLSS bawaan.
    /// </summary>
    internal static class SurfaceShaderBuilder
    {
        private const string MaterialFolder = "Packages/com.unity.render-pipelines.high-definition/Runtime/Material/";
        private const string IncludeFolder = ProjectPaths.Root + "Shaders/Include/";

        public static void Build(SetupReport report)
        {
            string properties = Include(MaterialFolder + "Lit/LitProperties.hlsl");
            string data = Include(MaterialFolder + "Lit/LitData.hlsl");
            string splat = Include(MaterialFolder + "TerrainLit/TerrainLit_Splatmap.hlsl");
            Generate(report, "Lit/Lit.shader", "HDRP/Lit", "Lumenfall/Nature", ProjectPaths.NatureShader, new[]
            {
                (properties, properties + "\n    " + Include(IncludeFolder + "NatureDefines.hlsl")),
                (data, Include(IncludeFolder + "NatureData.hlsl"))
            });
            Generate(report, "Lit/Lit.shader", "HDRP/Lit", "Lumenfall/Crystal", ProjectPaths.CrystalShader, new[]
            {
                (data, Include(IncludeFolder + "CrystalData.hlsl"))
            });
            Generate(report, "TerrainLit/TerrainLit.shader", "HDRP/TerrainLit", "Lumenfall/Terrain", ProjectPaths.TerrainShader, new[]
            {
                (splat, Include(IncludeFolder + "TerrainSurface.hlsl"))
            });
        }

        /// <summary>Shader vegetasi bila tersedia, kalau tidak HDRP/Lit.</summary>
        public static Shader Nature()
        {
            return Resolve(ProjectPaths.NatureShader, "HDRP/Lit");
        }

        /// <summary>Shader kristal bila tersedia, kalau tidak HDRP/Lit.</summary>
        public static Shader Crystal()
        {
            return Resolve(ProjectPaths.CrystalShader, "HDRP/Lit");
        }

        /// <summary>Shader daratan bila tersedia, kalau tidak HDRP/TerrainLit.</summary>
        public static Shader Terrain()
        {
            return Resolve(ProjectPaths.TerrainShader, "HDRP/TerrainLit");
        }

        private static void Generate(SetupReport report, string file, string original, string name, string target, (string from, string to)[] edits)
        {
            string text = ReadPackageFile(MaterialFolder + file);
            string title = "Shader \"" + original + "\"";
            bool known = text.Contains(title);
            foreach ((string from, string _) in edits) known &= text.Contains(from);
            if (!known)
            {
                report.Warn("Susunan " + file + " pada versi HDRP ini berbeda. Bagian yang memakainya kembali ke " + original + ".");
                return;
            }
            text = text.Replace(title, "Shader \"" + name + "\"");
            foreach ((string from, string to) in edits) text = text.Replace(from, to);
            text = "// Dibuat otomatis dari " + Path.GetFileName(file) + " HDRP oleh Tools/Lumenfall. Perubahan manual akan tertimpa.\n" + text;

            ProjectPaths.EnsureFolder(Path.GetDirectoryName(target).Replace('\\', '/'));
            if (!File.Exists(target) || File.ReadAllText(target) != text)
            {
                File.WriteAllText(target, text, new UTF8Encoding(false));
                AssetDatabase.ImportAsset(target, ImportAssetOptions.ForceSynchronousImport);
            }
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(target);
            if (shader == null || ShaderUtil.ShaderHasError(shader)) report.Fail("Shader " + name + " tidak lolos kompilasi, dipakai " + original + ".");
        }

        private static Shader Resolve(string path, string fallback)
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            return shader != null && !ShaderUtil.ShaderHasError(shader) ? shader : Shader.Find(fallback);
        }

        private static string Include(string path)
        {
            return "#include \"" + path + "\"";
        }

        private static string ReadPackageFile(string virtualPath)
        {
            PackageInfo package = PackageInfo.FindForAssetPath(virtualPath);
            if (package == null) throw new InvalidOperationException("Paket HDRP belum terpasang.");
            string relative = virtualPath.Substring(package.assetPath.Length).TrimStart('/');
            return File.ReadAllText(Path.Combine(package.resolvedPath, relative)).Replace("\r\n", "\n");
        }
    }
}
