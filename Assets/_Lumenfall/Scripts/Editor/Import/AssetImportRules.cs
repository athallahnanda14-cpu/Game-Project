using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Aturan impor untuk model, animasi, tekstur, dan suara Lumenfall. Berlaku otomatis untuk setiap
    /// berkas di folder proyek ini, jadi tidak ada pengaturan yang perlu diklik satu per satu.
    /// </summary>
    internal sealed class AssetImportRules : AssetPostprocessor
    {
        private static Dictionary<string, bool> loops;

        public override uint GetVersion()
        {
            return 1;
        }

        private bool IsIn(string folder)
        {
            return assetPath.StartsWith(folder, StringComparison.Ordinal);
        }

        private void OnPreprocessModel()
        {
            if (!IsIn(ProjectPaths.Art)) return;
            ModelImporter importer = (ModelImporter)assetImporter;
            bool character = IsIn(ProjectPaths.Characters) || IsIn(ProjectPaths.Enemies);
            bool clip = IsIn(ProjectPaths.Animations);

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.bakeAxisConversion = false;
            importer.preserveHierarchy = true;
            importer.sortHierarchyByName = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
            importer.importConstraints = false;
            importer.importBlendShapes = character;
            importer.importBlendShapeNormals = ModelImporterNormals.None;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            importer.indexFormat = ModelImporterIndexFormat.Auto;
            importer.optimizeMeshPolygons = true;
            importer.optimizeMeshVertices = true;
            importer.weldVertices = true;
            importer.keepQuads = false;
            importer.addCollider = false;
            importer.generateSecondaryUV = false;
            importer.isReadable = !clip;

            // Nama material dari Blender dipakai untuk memasangkan material Lumenfall pada prefab.
            importer.materialImportMode = clip ? ModelImporterMaterialImportMode.None : ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            importer.animationType = character || clip ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.importAnimation = clip;
            if (!clip) return;
            importer.resampleCurves = true;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationRotationError = 0.12f;
            importer.animationPositionError = 0.10f;
            importer.animationScaleError = 0.5f;
        }

        private void OnPreprocessAnimation()
        {
            if (!IsIn(ProjectPaths.Animations)) return;
            ModelImporter importer = (ModelImporter)assetImporter;
            ModelImporterClipAnimation[] clips = importer.defaultClipAnimations;
            if (clips.Length == 0) return;
            string clipName = Path.GetFileNameWithoutExtension(assetPath);
            bool loop = Loops().TryGetValue(clipName, out bool value) && value;
            ModelImporterClipAnimation item = clips[0];
            item.name = clipName;
            item.loopTime = loop;
            item.wrapMode = loop ? WrapMode.Loop : WrapMode.Default;
            importer.clipAnimations = new[] { item };
        }

        private static Dictionary<string, bool> Loops()
        {
            if (loops != null) return loops;
            loops = new Dictionary<string, bool>();
            foreach (KeyValuePair<string, ClipDescription> pair in ClipDescription.ReadAll()) loops[pair.Key] = pair.Value.loop;
            return loops;
        }

        private void OnPreprocessTexture()
        {
            TextureImporter importer = (TextureImporter)assetImporter;
            if (IsIn(ProjectPaths.Interface) || assetPath == ProjectPaths.World + "WorldMap.jpg")
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = true;
                importer.mipmapFilter = TextureImporterMipFilter.KaiserFilter;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Trilinear;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!IsIn(ProjectPaths.Art) && !IsIn(ProjectPaths.World)) return;

            string file = Path.GetFileNameWithoutExtension(assetPath);
            importer.mipmapEnabled = true;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 8;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (!IsIn(ProjectPaths.Textures))
            {
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.wrapMode = IsIn(ProjectPaths.World) ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                return;
            }
            if (file.EndsWith("_N", StringComparison.Ordinal))
            {
                importer.textureType = TextureImporterType.NormalMap;
                return;
            }
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = !file.EndsWith("_M", StringComparison.Ordinal);
            if (!file.StartsWith("F_", StringComparison.Ordinal)) return;

            // Daun dan rumput: tepi tidak boleh menipis ketika dilihat dari jauh.
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.mipMapsPreserveCoverage = true;
            importer.alphaTestReferenceValue = 0.4f;
        }

        private void OnPreprocessAudio()
        {
            if (!IsIn(ProjectPaths.Audio)) return;
            AudioImporter importer = (AudioImporter)assetImporter;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            bool music = IsIn(ProjectPaths.Audio + "Music/");
            bool loop = Path.GetFileName(assetPath).StartsWith("loop_", StringComparison.Ordinal);
            settings.loadType = music ? AudioClipLoadType.Streaming : loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = music || loop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            settings.quality = 0.75f;
            settings.preloadAudioData = !music;
            importer.defaultSampleSettings = settings;
            importer.forceToMono = false;
            importer.loadInBackground = music;
        }
    }
}
