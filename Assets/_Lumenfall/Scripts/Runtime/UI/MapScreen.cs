using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Lumenfall
{
    /// <summary>Peta dunia dengan geser, zoom, penanda, dan teleportasi.</summary>
    public sealed class MapScreen : UiScreen
    {
        private const float MapSize = 2048f;

        private readonly List<KeyValuePair<VisualElement, Vector2>> pins = new List<KeyValuePair<VisualElement, Vector2>>();
        private VisualElement view;
        private VisualElement image;
        private VisualElement pinLayer;
        private VisualElement panel;
        private VisualElement playerArrow;
        private Vector2 offset;
        private float zoom = 0.72f;
        private bool dragging;
        private bool centered;

        public override void Build(VisualElement parent)
        {
            Root = UiKit.Solid(parent, "screen");
            Header("Peta Aurelis", false);
            view = UiKit.Solid(Root, "map-view");
            image = UiKit.Box(view, "map-image");
            if (Game.Catalog.worldMap != null) image.style.backgroundImage = new StyleBackground(Game.Catalog.worldMap);
            pinLayer = UiKit.Box(view, "layer");
            BuildPins();
            view.RegisterCallback<WheelEvent>(OnWheel);
            view.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.target is Button) return;
                dragging = true;
                view.CapturePointer(evt.pointerId);
            });
            view.RegisterCallback<PointerUpEvent>(evt =>
            {
                dragging = false;
                view.ReleasePointer(evt.pointerId);
            });
            view.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!dragging) return;
                offset += new Vector2(evt.deltaPosition.x, evt.deltaPosition.y);
                Apply();
            });
        }

        private static Vector2 ToMap(Vector3 position)
        {
            float scale = MapSize / (WorldService.HalfSize * 2f);
            return new Vector2((position.x + WorldService.HalfSize) * scale, (WorldService.HalfSize - position.z) * scale);
        }

        private void BuildPins()
        {
            foreach (RegionData region in Game.Database.Regions)
            {
                // Nama wilayah ditulis di atas titik teleportasinya supaya keduanya tidak saling menutupi.
                Vector3 anchor = new Vector3(region.x, 0f, region.z);
                foreach (Waypoint waypoint in Game.Interactions.Waypoints)
                {
                    if (MathUtil.FlatDistance(waypoint.transform.position, anchor) < 130f) anchor = waypoint.transform.position;
                }
                Label label = UiKit.Title(pinLayer, region.name, "map-label");
                pins.Add(new KeyValuePair<VisualElement, Vector2>(label, ToMap(anchor)));
            }
            foreach (CampData camp in Game.Database.Camps)
            {
                VisualElement dot = Pin("icon_camp", new Vector3(camp.x, 0f, camp.z), null);
                dot.style.width = dot.style.height = 30f;
                dot.style.marginLeft = dot.style.marginTop = -15f;
                dot.style.opacity = Game.Enemies.CampCleared(camp.id) ? 0.35f : 0.9f;
            }
            foreach (Npc npc in Game.Interactions.Npcs)
            {
                if (npc.Data.service == "shop" || npc.Data.service == "forge") Pin(npc.Data.service == "shop" ? "icon_shop" : "icon_forge", npc.transform.position, null);
            }
            foreach (Waypoint waypoint in Game.Interactions.Waypoints)
            {
                Waypoint captured = waypoint;
                VisualElement pin = Pin(waypoint.Unlocked ? "icon_waypoint" : "icon_waypoint_off", waypoint.transform.position, () => ShowWaypoint(captured));
                pin.style.width = pin.style.height = 58f;
                pin.style.marginLeft = pin.style.marginTop = -29f;
            }
            Vector3? quest = Game.Quests.MarkerPosition;
            if (quest.HasValue) Pin("icon_star", quest.Value, null);
            playerArrow = Pin("icon_arrow", Game.Player.transform.position, null);
            playerArrow.style.rotate = new Rotate(Angle.Degrees(Game.Player.transform.eulerAngles.y));
        }

        private VisualElement Pin(string icon, Vector3 position, System.Action clicked)
        {
            VisualElement pin;
            if (clicked != null) pin = UiKit.Button(pinLayer, string.Empty, clicked, "map-pin");
            else pin = UiKit.Box(pinLayer, "map-pin");
            UiKit.SetImage(pin, icon);
            pins.Add(new KeyValuePair<VisualElement, Vector2>(pin, ToMap(position)));
            return pin;
        }

        private void ShowWaypoint(Waypoint waypoint)
        {
            panel?.RemoveFromHierarchy();
            panel = UiKit.Solid(view, "map-panel panel");
            UiKit.Title(panel, waypoint.Data.name, "heading");
            if (!waypoint.Unlocked)
            {
                UiKit.Text(panel, "Datangi dan aktifkan titik ini terlebih dahulu.", "muted wrap-text");
                return;
            }
            UiKit.Text(panel, "Titik teleportasi aktif.", "muted");
            Button go = UiKit.Button(panel, "Teleportasi", () => Teleport(waypoint));
            go.style.marginTop = 18f;
            go.SetEnabled(!Game.Enemies.InCombat);
            if (Game.Enemies.InCombat) UiKit.Text(panel, "Tidak bisa digunakan saat bertarung", "small muted");
        }

        private static void Teleport(Waypoint waypoint)
        {
            Game.Audio.PlayInterface("teleport", 0.9f);
            Game.Ui.CloseScreen();
            Game.Ui.FadeThrough(() =>
            {
                Game.Player.Teleport(waypoint.ArrivalPoint, Game.Player.transform.eulerAngles.y);
                Game.Vfx.Pillar(Game.Player.transform.position, new Color(0.5f, 0.88f, 1f), 12f, 2f, 1f);
                Game.Vfx.Motes(Game.Player.Center, new Color(0.6f, 0.9f, 1f), 40, 0.9f, 2.6f, 0.2f);
            }, 0.45f);
        }

        private void OnWheel(WheelEvent evt)
        {
            float before = zoom;
            zoom = Mathf.Clamp(zoom * (evt.delta.y > 0f ? 0.88f : 1.14f), MinimumZoom(), 2.4f);
            Vector2 pointer = evt.localMousePosition;
            offset = pointer - (pointer - offset) * (zoom / before);
            Apply();
        }

        /// <summary>Sebelum tata letak pertama selesai, ukuran elemen masih NaN.</summary>
        private static bool Measured(Rect rect)
        {
            return rect.width > 10f && rect.height > 10f;
        }

        private float MinimumZoom()
        {
            Rect rect = view.contentRect;
            return Measured(rect) ? Mathf.Max(0.35f, Mathf.Min(rect.width, rect.height) / MapSize * 0.96f) : 0.4f;
        }

        private void Apply()
        {
            Rect rect = view.contentRect;
            if (!Measured(rect)) return;
            float size = MapSize * zoom;
            offset.x = size < rect.width ? (rect.width - size) * 0.5f : Mathf.Clamp(offset.x, rect.width - size, 0f);
            offset.y = size < rect.height ? (rect.height - size) * 0.5f : Mathf.Clamp(offset.y, rect.height - size, 0f);
            image.style.translate = new Translate(offset.x, offset.y);
            image.style.scale = new Scale(new Vector3(zoom, zoom, 1f));
            foreach (KeyValuePair<VisualElement, Vector2> pin in pins)
            {
                pin.Key.style.translate = new Translate(offset.x + pin.Value.x * zoom, offset.y + pin.Value.y * zoom);
            }
        }

        public override void Tick(float deltaTime)
        {
            if (centered || !Measured(view.contentRect)) return;
            centered = true;
            Vector2 player = ToMap(Game.Player.transform.position);
            offset = view.contentRect.size * 0.5f - player * zoom;
            Apply();
        }

        public override bool Back()
        {
            if (panel == null || panel.parent == null) return false;
            panel.RemoveFromHierarchy();
            panel = null;
            return true;
        }
    }
}
