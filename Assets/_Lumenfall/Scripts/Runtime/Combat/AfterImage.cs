using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Bayangan karakter yang membeku sesaat lalu larut, dipakai pada elakan sempurna.</summary>
    public sealed class AfterImage : MonoBehaviour
    {
        private static readonly int FlashColor = Shader.PropertyToID("_FlashColor");
        private static readonly int DitherId = Shader.PropertyToID("_Dither");

        private readonly List<Mesh> meshes = new List<Mesh>();
        private Material material;
        private Vector3 drift;
        private float life;
        private float age;

        public static void Spawn(CharacterVisual source, Color color, float seconds, Vector3 offset)
        {
            if (source == null || source.renderers.Length == 0 || source.renderers[0] == null) return;
            GameObject root = new GameObject("Bayangan");
            AfterImage image = root.AddComponent<AfterImage>();
            image.life = seconds;
            image.drift = offset * 0.8f;
            image.material = new Material(source.renderers[0].sharedMaterial);
            image.material.SetTexture("_BaseMap", null);
            image.material.SetFloat("_SurfaceKind", 5f);
            image.material.SetColor(FlashColor, new Color(color.r * 1.6f, color.g * 1.6f, color.b * 1.6f, 1f));
            image.material.SetFloat(DitherId, 0.35f);
            foreach (Renderer item in source.renderers)
            {
                SkinnedMeshRenderer skinned = item as SkinnedMeshRenderer;
                if (skinned == null || !skinned.enabled || skinned.sharedMesh == null) continue;
                Mesh baked = new Mesh { name = "Bayangan" };
                skinned.BakeMesh(baked, true);
                image.meshes.Add(baked);
                GameObject child = new GameObject(item.name);
                child.transform.SetParent(root.transform, false);
                child.transform.SetPositionAndRotation(skinned.transform.position + offset * 0.3f, skinned.transform.rotation);
                child.transform.localScale = skinned.transform.lossyScale;
                child.AddComponent<MeshFilter>().sharedMesh = baked;
                MeshRenderer view = child.AddComponent<MeshRenderer>();
                Material[] shared = new Material[baked.subMeshCount];
                for (int i = 0; i < shared.Length; i++) shared[i] = image.material;
                view.sharedMaterials = shared;
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            float t = age / Mathf.Max(life, 0.01f);
            transform.position += drift * (Time.unscaledDeltaTime * (1f - Mathf.Clamp01(t)));
            material.SetFloat(DitherId, Mathf.Lerp(0.35f, 1f, t));
            if (t >= 1f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            foreach (Mesh mesh in meshes) Destroy(mesh);
            if (material != null) Destroy(material);
        }
    }
}
