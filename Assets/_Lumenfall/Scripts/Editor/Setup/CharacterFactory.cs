using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using RayTracingMode = UnityEngine.Experimental.Rendering.RayTracingMode;
using ToonFile = Lumenfall.EditorTools.MaterialFactory.ToonFile;
using ToonSet = Lumenfall.EditorTools.MaterialFactory.ToonSet;

namespace Lumenfall.EditorTools
{
    /// <summary>
    /// Merakit prefab karakter, musuh, dan senjata dari FBX: memasang material toon, garis tepi,
    /// pemutar animasi, fisika rambut dan rok, serta soket senjata.
    /// </summary>
    internal static class CharacterFactory
    {
        public static List<PrefabEntry> Build(SetupReport report)
        {
            List<PrefabEntry> entries = new List<PrefabEntry>();
            foreach (string folder in Folders(ProjectPaths.Characters)) Add(entries, report, folder, name => BuildSkinned(name, ProjectPaths.Characters + name + "/"));
            foreach (string folder in Folders(ProjectPaths.Enemies))
            {
                if (File.Exists(ProjectPaths.Enemies + folder + "/" + folder + ".fbx")) Add(entries, report, folder, name => BuildSkinned(name, ProjectPaths.Enemies + name + "/"));
            }
            foreach (string model in Models(ProjectPaths.Enemies)) Add(entries, report, model, BuildCreature);
            foreach (string model in Models(ProjectPaths.Weapons)) Add(entries, report, model, BuildWeapon);
            return entries;
        }

        private static void Add(List<PrefabEntry> entries, SetupReport report, string name, Func<string, GameObject> build)
        {
            try
            {
                GameObject prefab = build(name);
                entries.Add(new PrefabEntry { name = name, prefab = prefab });
            }
            catch (Exception exception)
            {
                report.Fail("Prefab " + name + " gagal dibuat: " + exception.Message);
                Debug.LogException(exception);
            }
        }

        private static IEnumerable<string> Folders(string root)
        {
            string[] paths = Directory.GetDirectories(root);
            Array.Sort(paths, StringComparer.Ordinal);
            foreach (string path in paths) yield return Path.GetFileName(path);
        }

        private static IEnumerable<string> Models(string root)
        {
            string[] paths = Directory.GetFiles(root, "*.fbx");
            Array.Sort(paths, StringComparer.Ordinal);
            foreach (string path in paths) yield return Path.GetFileNameWithoutExtension(path);
        }

        // ------------------------------------------------------------------ karakter bertulang

        private static GameObject BuildSkinned(string name, string folder)
        {
            ToonFile file = MaterialFactory.ReadToon(folder + name + ".materials.json");
            ToonSet set = MaterialFactory.BuildToon(file, folder + "Textures/");
            GameObject root = new GameObject(name);
            try
            {
                GameObject model = Place(folder + name + ".fbx", root.transform);
                CharacterVisual visual = root.AddComponent<CharacterVisual>();
                visual.model = model.transform;

                Animator animator = model.GetComponent<Animator>();
                if (animator == null) animator = model.AddComponent<Animator>();
                animator.runtimeAnimatorController = null;
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                visual.animationPlayer = model.AddComponent<AnimationPlayer>();

                // Bentuk bertulang harus disusun ulang untuk ray tracing di setiap frame. Hanya karakter pemain yang
                // layak dibayar semahal itu; musuh dan warga dilewati supaya pertarungan ramai tetap ringan.
                bool playable = folder.StartsWith(ProjectPaths.Characters, StringComparison.Ordinal) && !name.StartsWith("Villager", StringComparison.Ordinal);
                List<Renderer> bodies = new List<Renderer>();
                List<Renderer> outlines = new List<Renderer>();
                foreach (SkinnedMeshRenderer item in model.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    bool face = item.name == "Face";
                    Material[] outline = Assign(item, set);
                    Bounds bounds = item.localBounds;
                    bounds.Expand(1.6f);
                    item.localBounds = bounds;
                    item.updateWhenOffscreen = false;
                    item.skinnedMotionVectors = true;
                    item.shadowCastingMode = face ? ShadowCastingMode.Off : ShadowCastingMode.On;
                    item.receiveShadows = true;
                    item.rayTracingMode = playable && !face ? RayTracingMode.DynamicGeometry : RayTracingMode.Off;
                    bodies.Add(item);
                    if (face)
                    {
                        if (item.sharedMesh != null && item.sharedMesh.blendShapeCount > 0)
                        {
                            FaceController controller = root.AddComponent<FaceController>();
                            controller.face = item;
                            visual.face = controller;
                        }
                        continue;
                    }
                    outlines.Add(SkinnedOutline(item, outline));
                }
                visual.renderers = bodies.ToArray();
                visual.outlines = outlines.ToArray();
                visual.head = Find(model.transform, "Head");
                visual.chest = Find(model.transform, "Chest");
                visual.weaponRight = Find(model.transform, "Weapon.R");
                visual.weaponLeft = Find(model.transform, "Weapon.L");
                visual.back = Find(model.transform, "Back");
                if (visual.head == null || visual.weaponRight == null) throw new InvalidOperationException("Tulang kepala atau soket senjata tidak ditemukan.");

                if (file.chains != null && file.chains.Length > 0)
                {
                    SpringBones springs = root.AddComponent<SpringBones>();
                    springs.chains = BuildChains(file, model.transform);
                    visual.springs = springs;
                }
                return SavePrefab(root, name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static SpringChain[] BuildChains(ToonFile file, Transform model)
        {
            Dictionary<string, Transform> bones = new Dictionary<string, Transform>();
            foreach (Transform item in model.GetComponentsInChildren<Transform>(true)) bones[item.name] = item;
            List<SpringChain> chains = new List<SpringChain>();
            foreach (MaterialFactory.ToonChain data in file.chains)
            {
                List<Transform> found = new List<Transform>();
                foreach (string bone in data.bones)
                {
                    if (bones.TryGetValue(bone, out Transform value)) found.Add(value);
                }
                if (found.Count == 0) continue;
                SpringChain chain = new SpringChain { name = data.name, bones = found.ToArray() };
                Tune(chain);
                chains.Add(chain);
            }
            return chains.ToArray();
        }

        /// <summary>Rambut lebih kaku daripada kain; rok dan jubah ditahan kapsul pada kaki.</summary>
        private static void Tune(SpringChain chain)
        {
            string name = chain.name;
            if (name.StartsWith("Hair", StringComparison.Ordinal))
            {
                bool back = name.StartsWith("HairB", StringComparison.Ordinal) || name.StartsWith("HairT", StringComparison.Ordinal);
                chain.stiffness = back ? 150f : 230f;
                chain.damping = 0.20f;
                chain.gravity = 2.4f;
                chain.windScale = back ? 5f : 3.5f;
                chain.carry = 0.86f;
                chain.limit = back ? 42f : 24f;
                chain.collideBody = back;
            }
            else if (name.StartsWith("Skirt", StringComparison.Ordinal))
            {
                chain.stiffness = 220f;
                chain.damping = 0.24f;
                chain.gravity = 2f;
                chain.windScale = 2.5f;
                chain.carry = 0.93f;
                chain.limit = 30f;
                chain.inward = 0.30f;
                chain.collideLegs = true;
            }
            else if (name.StartsWith("Coat", StringComparison.Ordinal) || name.StartsWith("Panel", StringComparison.Ordinal) || name.StartsWith("Petal", StringComparison.Ordinal))
            {
                chain.stiffness = 170f;
                chain.damping = 0.22f;
                chain.gravity = 2f;
                chain.windScale = 3f;
                chain.carry = 0.90f;
                chain.limit = 34f;
                chain.inward = 0.20f;
                chain.collideLegs = true;
            }
            else if (name.StartsWith("Cape", StringComparison.Ordinal))
            {
                chain.stiffness = 95f;
                chain.damping = 0.18f;
                chain.gravity = 3.6f;
                chain.windScale = 4.5f;
                chain.carry = 0.86f;
                chain.limit = 48f;
                chain.collideBody = true;
                chain.collideLegs = true;
            }
            else
            {
                chain.stiffness = 130f;
                chain.damping = 0.18f;
                chain.gravity = 3.4f;
                chain.windScale = 4f;
                chain.carry = 0.88f;
                chain.limit = 40f;
                chain.collideLegs = true;
            }
        }

        private static SkinnedMeshRenderer SkinnedOutline(SkinnedMeshRenderer source, Material[] materials)
        {
            GameObject item = new GameObject(source.name + " Garis");
            item.transform.SetParent(source.transform.parent, false);
            item.transform.localPosition = source.transform.localPosition;
            item.transform.localRotation = source.transform.localRotation;
            item.transform.localScale = source.transform.localScale;
            SkinnedMeshRenderer outline = item.AddComponent<SkinnedMeshRenderer>();
            outline.sharedMesh = source.sharedMesh;
            outline.bones = source.bones;
            outline.rootBone = source.rootBone;
            outline.localBounds = source.localBounds;
            outline.sharedMaterials = materials;
            outline.quality = source.quality;
            outline.skinnedMotionVectors = true;
            PrepareOutline(outline);
            return outline;
        }

        // ------------------------------------------------------------------ makhluk dan senjata tanpa tulang

        private static GameObject BuildCreature(string name)
        {
            return BuildStatic(name, ProjectPaths.Enemies, false);
        }

        private static GameObject BuildWeapon(string name)
        {
            return BuildStatic(name, ProjectPaths.Weapons, true);
        }

        private static GameObject BuildStatic(string name, string folder, bool socketSpace)
        {
            ToonFile file = MaterialFactory.ReadToon(folder + name + ".materials.json");
            ToonSet set = MaterialFactory.BuildToon(file, folder + "Textures/");
            GameObject root = new GameObject(name);
            try
            {
                GameObject model = Place(folder + name + ".fbx", root.transform);
                List<Renderer> bodies = new List<Renderer>();
                List<Renderer> outlines = new List<Renderer>();
                foreach (MeshRenderer item in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (socketSpace)
                    {
                        // Senjata dimodelkan dalam ruang tulang tangan, jadi rotasi impor dihapus.
                        item.transform.localPosition = Vector3.zero;
                        item.transform.localRotation = Quaternion.identity;
                        item.transform.localScale = Vector3.one;
                    }
                    Material[] outline = Assign(item, set);
                    item.shadowCastingMode = ShadowCastingMode.On;
                    bodies.Add(item);
                    outlines.Add(StaticOutline(item, outline));
                }
                if (!socketSpace)
                {
                    CharacterVisual visual = root.AddComponent<CharacterVisual>();
                    visual.model = model.transform;
                    visual.renderers = bodies.ToArray();
                    visual.outlines = outlines.ToArray();
                }
                return SavePrefab(root, name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static MeshRenderer StaticOutline(MeshRenderer source, Material[] materials)
        {
            GameObject item = new GameObject(source.name + " Garis");
            item.transform.SetParent(source.transform.parent, false);
            item.transform.localPosition = source.transform.localPosition;
            item.transform.localRotation = source.transform.localRotation;
            item.transform.localScale = source.transform.localScale;
            item.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
            MeshRenderer outline = item.AddComponent<MeshRenderer>();
            outline.sharedMaterials = materials;
            PrepareOutline(outline);
            return outline;
        }

        // ------------------------------------------------------------------ bagian bersama

        private static GameObject Place(string modelPath, Transform parent)
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null) throw new FileNotFoundException("Model belum terimpor: " + modelPath);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            return model;
        }

        /// <summary>Mencocokkan material impor dengan material Lumenfall lewat namanya.</summary>
        private static Material[] Assign(Renderer renderer, ToonSet set)
        {
            Material[] source = renderer.sharedMaterials;
            Material[] body = new Material[source.Length];
            Material[] outline = new Material[source.Length];
            for (int i = 0; i < source.Length; i++)
            {
                string key = source[i] != null ? source[i].name : string.Empty;
                if (!set.body.TryGetValue(key, out body[i])) throw new InvalidOperationException("Material \"" + key + "\" pada " + renderer.name + " tidak ada di berkas JSON.");
                outline[i] = set.outline[key];
            }
            renderer.sharedMaterials = body;
            return outline;
        }

        private static void PrepareOutline(Renderer outline)
        {
            outline.shadowCastingMode = ShadowCastingMode.Off;
            outline.receiveShadows = false;
            outline.lightProbeUsage = LightProbeUsage.Off;
            outline.reflectionProbeUsage = ReflectionProbeUsage.Off;
            outline.rayTracingMode = RayTracingMode.Off;
        }

        private static Transform Find(Transform root, string boneName)
        {
            if (root.name == boneName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = Find(root.GetChild(i), boneName);
                if (found != null) return found;
            }
            return null;
        }

        private static GameObject SavePrefab(GameObject root, string name)
        {
            string folder = ProjectPaths.Prefabs + "Karakter";
            ProjectPaths.EnsureFolder(folder);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/" + name + ".prefab", out bool success);
            if (!success) throw new InvalidOperationException("Prefab tidak tersimpan.");
            return prefab;
        }
    }
}
