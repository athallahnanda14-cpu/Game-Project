using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>
    /// Penghubung antara prefab karakter dan permainan: soket senjata, kilat terkena serangan,
    /// aura, efek larut, garis tepi, serta pembaruan animasi dan fisika rambut.
    /// </summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        private static readonly int FlashColor = Shader.PropertyToID("_FlashColor");
        private static readonly int AuraColor = Shader.PropertyToID("_AuraColor");
        private static readonly int DissolveId = Shader.PropertyToID("_Dissolve");
        private static readonly int DissolveEdge = Shader.PropertyToID("_DissolveEdgeColor");
        private static readonly int DitherId = Shader.PropertyToID("_Dither");

        public Renderer[] renderers = Array.Empty<Renderer>();
        public Renderer[] outlines = Array.Empty<Renderer>();
        public AnimationPlayer animationPlayer;
        public SpringBones springs;
        public FaceController face;
        public Transform model;
        public Transform head;
        public Transform chest;
        public Transform weaponRight;
        public Transform weaponLeft;
        public Transform back;

        private readonly List<Material> materials = new List<Material>();
        private readonly List<Renderer> weaponRenderers = new List<Renderer>();
        private readonly List<Material> weaponMaterials = new List<Material>();
        private GameObject weapon;
        private GameObject wings;
        private float flash;
        private Color flashColor = Color.white;
        private Color aura;
        private Color auraTarget;
        private float dissolve;
        private float dissolveTarget;
        private float dissolveSpeed = 1.4f;
        private float dither;
        private bool visible = true;
        private bool ready;

        public Transform WeaponTransform => weapon != null ? weapon.transform : weaponRight;
        public string WeaponModel { get; private set; }
        public float Dissolve => dissolve;
        public Vector3 Wind { get; set; }

        /// <summary>Titik pangkal dan ujung bilah dalam ruang lokal senjata untuk jejak tebasan.</summary>
        public Vector3 BladeBase { get; private set; } = new Vector3(0f, 0.15f, 0f);
        public Vector3 BladeTip { get; private set; } = new Vector3(0f, 1f, 0f);

        private void Awake()
        {
            Prepare();
        }

        public void Prepare()
        {
            if (ready) return;
            ready = true;
            foreach (Renderer item in renderers) Collect(item, materials);
            foreach (Renderer item in outlines) Collect(item, materials);
            if (springs != null) springs.Build();
        }

        private static void Collect(Renderer item, List<Material> into)
        {
            if (item == null) return;
            Material[] instances = item.materials;
            into.AddRange(instances);
        }

        /// <summary>Memasang model senjata pada tangan yang sesuai jenisnya.</summary>
        public void EquipWeapon(string modelName, WeaponKind kind)
        {
            Prepare();
            if (WeaponModel == modelName && weapon != null) return;
            if (weapon != null) Destroy(weapon);
            weaponRenderers.Clear();
            weaponMaterials.Clear();
            WeaponModel = modelName;
            GameObject prefab = GameCatalog.Instance.Prefab(modelName);
            Transform socket = kind == WeaponKind.Tome ? weaponLeft : weaponRight;
            if (prefab == null || socket == null) return;
            weapon = Instantiate(prefab, socket);
            weapon.name = modelName;
            weapon.transform.localPosition = Vector3.zero;
            weapon.transform.localRotation = Quaternion.identity;
            weapon.transform.localScale = Vector3.one;
            if (kind == WeaponKind.Tome) weapon.AddComponent<FloatingBook>().Follow(socket, transform);
            foreach (Renderer item in weapon.GetComponentsInChildren<Renderer>(true))
            {
                weaponRenderers.Add(item);
                Collect(item, weaponMaterials);
                item.enabled = visible;
            }
            MeasureBlade(kind);
        }

        /// <summary>Memutar kitab sihir supaya halamannya terlihat oleh penonton di layar karakter.</summary>
        public void PresentWeapon()
        {
            if (weapon != null && weapon.TryGetComponent(out FloatingBook book)) book.Presenting = true;
        }

        private void MeasureBlade(WeaponKind kind)
        {
            float top = 1f;
            foreach (MeshFilter filter in weapon.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                Bounds bounds = filter.sharedMesh.bounds;
                Vector3 max = weapon.transform.InverseTransformPoint(filter.transform.TransformPoint(bounds.max));
                Vector3 min = weapon.transform.InverseTransformPoint(filter.transform.TransformPoint(bounds.min));
                top = Mathf.Max(max.y, min.y);
            }
            BladeTip = new Vector3(0f, top, 0f);
            BladeBase = new Vector3(0f, kind == WeaponKind.Polearm ? top * 0.62f : top * 0.22f, 0f);
        }

        public void SetWeaponVisible(bool value)
        {
            foreach (Renderer item in weaponRenderers)
            {
                if (item != null) item.enabled = value && visible;
            }
        }

        public void ShowWings(bool value)
        {
            if (value && wings == null)
            {
                GameObject prefab = GameCatalog.Instance.Prefab("GliderWings");
                if (prefab == null || back == null) return;
                wings = Instantiate(prefab, back);
                wings.transform.localPosition = Vector3.zero;
                wings.transform.localRotation = Quaternion.identity;
            }
            if (wings != null) wings.SetActive(value);
        }

        public void SetVisible(bool value)
        {
            Prepare();
            visible = value;
            foreach (Renderer item in renderers) if (item != null) item.enabled = value;
            foreach (Renderer item in outlines) if (item != null) item.enabled = value;
            foreach (Renderer item in weaponRenderers) if (item != null) item.enabled = value;
            if (!value && wings != null) wings.SetActive(false);
        }

        public void SetVisibleIfChanged(bool value)
        {
            if (visible != value) SetVisible(value);
        }

        public void Flash(Color color, float amount = 1f)
        {
            flashColor = color;
            flash = Mathf.Max(flash, amount);
        }

        public void SetAura(Color color, float strength)
        {
            auraTarget = new Color(color.r, color.g, color.b, strength);
        }

        public void SetDissolve(float value, float speed, Color edge)
        {
            dissolveTarget = value;
            dissolveSpeed = speed;
            Color bright = edge * 5f;
            bright.a = 1f;
            Apply(DissolveEdge, bright);
        }

        public void SetDissolveInstant(float value)
        {
            dissolve = dissolveTarget = value;
            ApplyFloat(DissolveId, value);
        }

        /// <summary>Memudarkan karakter ketika kamera terlalu dekat.</summary>
        public void SetCameraDistance(float distance)
        {
            float value = 1f - Mathf.Clamp01((distance - 0.55f) / 0.75f);
            if (Mathf.Abs(value - dither) < 0.002f) return;
            dither = value;
            ApplyFloat(DitherId, value);
        }

        private void Apply(int id, Color value)
        {
            foreach (Material material in materials) material.SetColor(id, value);
            foreach (Material material in weaponMaterials) material.SetColor(id, value);
        }

        private void ApplyFloat(int id, float value)
        {
            foreach (Material material in materials) material.SetFloat(id, value);
            foreach (Material material in weaponMaterials) material.SetFloat(id, value);
        }

        /// <summary>Memajukan animasi memakai waktu lokal karakter (berhenti saat hitstop).</summary>
        public void Tick(float localDelta)
        {
            Prepare();
            if (springs != null) springs.ResetPose();
            if (animationPlayer != null) animationPlayer.Tick(localDelta);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (springs != null && visible) springs.Simulate(dt, Wind);

            if (flash > 0f)
            {
                flash = Mathf.MoveTowards(flash, 0f, dt * 7f);
                Apply(FlashColor, new Color(flashColor.r, flashColor.g, flashColor.b, Mathf.Clamp01(flash)));
            }
            if (aura != auraTarget)
            {
                aura = Color.Lerp(aura, auraTarget, 1f - Mathf.Exp(-9f * dt));
                if (Mathf.Abs(aura.a - auraTarget.a) < 0.004f) aura = auraTarget;
                Apply(AuraColor, aura);
            }
            if (!Mathf.Approximately(dissolve, dissolveTarget))
            {
                dissolve = Mathf.MoveTowards(dissolve, dissolveTarget, dt * dissolveSpeed);
                ApplyFloat(DissolveId, dissolve);
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in materials) if (material != null) Destroy(material);
            foreach (Material material in weaponMaterials) if (material != null) Destroy(material);
        }
    }
}
