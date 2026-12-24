using System.Collections;
using UnityEngine;

namespace Lumenfall
{
    /// <summary>Efek skill dan ultimate setiap karakter.</summary>
    public static class SkillLibrary
    {
        private static Game Game => Game.Instance;

        public static IEnumerator Skill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            switch (member.Data.id)
            {
                case "kaelis": return KaelisSkill(player, member, clip);
                case "seraphine": return SeraphineSkill(player, member, clip);
                case "mirelle": return MirelleSkill(player, member, clip);
                case "sylvie": return SylvieSkill(player, member, clip);
                case "freya": return FreyaSkill(player, member, clip);
                default: return LyraSkill(player, member, clip);
            }
        }

        public static IEnumerator Ultimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            switch (member.Data.id)
            {
                case "kaelis": return KaelisUltimate(player, member, clip);
                case "seraphine": return SeraphineUltimate(player, member, clip);
                case "mirelle": return MirelleUltimate(player, member, clip);
                case "sylvie": return SylvieUltimate(player, member, clip);
                case "freya": return FreyaUltimate(player, member, clip);
                default: return LyraUltimate(player, member, clip);
            }
        }

        // ------------------------------------------------------------------ alat bantu

        private static float Hit(ClipEntry clip, int index, float fallback)
        {
            return clip != null && clip.hits != null && index < clip.hits.Length ? clip.hits[index] : fallback;
        }

        private static Strike SkillStrike(string move, float multiplier, HitWeight weight, float launch = 0f)
        {
            return new Strike
            {
                Move = move,
                Multiplier = multiplier,
                Poise = weight >= HitWeight.Heavy ? 60f : 26f,
                Break = weight >= HitWeight.Heavy ? 22f : 8f,
                Push = weight >= HitWeight.Heavy ? 5f : 1.2f,
                Launch = launch,
                HitStop = weight >= HitWeight.Heavy ? 0.10f : 0.05f,
                Shake = weight >= HitWeight.Heavy ? 0.6f : 0.25f,
                Weight = weight,
                ApplyElement = true,
                Skill = true,
                Sound = weight >= HitWeight.Heavy ? "hit_heavy" : "cast_hit"
            };
        }

        private static Strike UltimateStrike(string move, float multiplier, HitWeight weight, float launch = 0f)
        {
            Strike strike = SkillStrike(move, multiplier, weight, launch);
            strike.Skill = false;
            strike.Ultimate = true;
            strike.Break *= 1.4f;
            strike.Shake *= 1.3f;
            if (weight >= HitWeight.Heavy) strike.Sound = "hit_finisher";
            return strike;
        }

        private static Vector3 OnGround(Vector3 point)
        {
            return Game.World.Ground(point.x, point.z, 12f);
        }

        private static Vector3 Aim(PlayerController player, float range)
        {
            if (player.AbilityTarget != null && MathUtil.FlatDistance(player.AbilityTarget.transform.position, player.transform.position) < range + 3f) return player.AbilityTarget.transform.position;
            return OnGround(player.transform.position + player.transform.forward * (range * 0.6f));
        }

        private static IEnumerator Seconds(float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end) yield return null;
        }

        /// <summary>Bongkah kristal yang muncul dari tanah lalu larut.</summary>
        private static void Crystal(Vector3 position, Color color, float scale, float life)
        {
            NatureEntry entry = Game.Catalog.Nature("CrystalCluster");
            if (entry == null || entry.prefab == null) return;
            GameObject item = Object.Instantiate(entry.prefab, position - Vector3.up * 0.2f, Quaternion.Euler(Random.Range(-10f, 10f), Random.Range(0f, 360f), Random.Range(-10f, 10f)));
            foreach (Collider collider in item.GetComponentsInChildren<Collider>()) collider.enabled = false;
            item.AddComponent<RisingProp>().Begin(scale, life);
            Game.Vfx.Motes(position + Vector3.up * 0.5f, color, 10, 0.7f, 1.4f, 0.18f);
        }

        // ------------------------------------------------------------------ Lyra

        private static IEnumerator LyraSkill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Lux);
            member.Trail.Emit(0.55f, color, 0.22f, 2.4f);
            Game.Audio.Play("skill_lux", player.Center, 0.9f);
            Game.Vfx.Motes(player.Center, color, 22, 1.2f, 1.8f, 0.2f);
            yield return player.WaitLocal(Hit(clip, 0, 0.5f));
            Vector3 origin = player.transform.position;
            Vector3 forward = player.transform.forward;
            CombatResolver.Area(player, member, origin + forward * 1.8f, 3.4f, SkillStrike("Bintang Jatuh", 2.1f, HitWeight.Heavy, 3f));
            Game.Vfx.ElementBurst(Element.Lux, origin + forward * 1.8f + Vector3.up, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 point = OnGround(origin + forward * (3f + i * 2.3f));
                Game.Vfx.Pillar(point, color, 9f, 1.9f, 0.5f);
                Game.Vfx.Shockwave(point, color, 2.3f, 0.4f);
                Game.Vfx.Star(point + Vector3.up * 0.7f, Color.white, 3.4f, 0.26f);
                Game.Audio.Play("star_fall", point, 0.8f, 0.95f + i * 0.08f);
                CombatResolver.Area(player, member, point, 2.3f, SkillStrike("Bintang Jatuh", 0.8f, HitWeight.Medium, 5f), 7f);
                yield return Seconds(0.10f);
            }
        }

        private static IEnumerator LyraUltimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Lux);
            Vector3 center = player.transform.position;
            Game.Vfx.Rune(center, color, 5.5f, 2.6f);
            Coroutine glow = player.StartCoroutine(Gather(player, color, 1.3f));
            yield return player.WaitLocal(Hit(clip, 0, 1.48f));
            if (glow != null) player.StopCoroutine(glow);
            Vector3 front = OnGround(player.transform.position + player.transform.forward * 2.2f);
            Game.Audio.Play("ult_burst", front, 1f, 1.1f);
            Game.Audio.Play("skill_lux", front, 0.8f, 0.8f);
            Game.Vfx.Pillar(front, Color.Lerp(color, Color.white, 0.4f), 26f, 7f, 0.9f);
            Game.Vfx.Shockwave(front, color, 9f, 0.75f);
            Game.Vfx.ElementBurst(Element.Lux, front + Vector3.up * 1.2f, 2.4f);
            Game.Graphics.PulseImpact(1f);
            CombatResolver.Area(player, member, front, 9f, UltimateStrike("Fajar Abadi", 5.2f, HitWeight.Heavy, 6f), 12f);
            Game.Party.HealAll(member.Stats.MaxHealth * 0.12f, player.Center);
            for (int i = 0; i < 10; i++)
            {
                yield return Seconds(0.17f);
                Enemy target = Game.Enemies.RandomNear(front, 13f);
                Vector2 scatter = Random.insideUnitCircle * 7f;
                Vector3 point = target != null ? target.transform.position : OnGround(front + new Vector3(scatter.x, 0f, scatter.y));
                Game.Vfx.Pillar(point, color, 13f, 1.6f, 0.42f);
                Game.Vfx.Shockwave(point, color, 2.6f, 0.36f);
                Game.Vfx.Star(point + Vector3.up * 0.8f, Color.white, 3.2f, 0.22f);
                Game.Audio.Play("star_fall", point, 0.7f, 1f + i * 0.03f);
                CombatResolver.Area(player, member, point, 2.6f, UltimateStrike("Hujan Bintang", 0.62f, HitWeight.Medium, 3f), 9f);
            }
        }

        // ------------------------------------------------------------------ Kaelis

        private static IEnumerator KaelisSkill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Ignis);
            Game.Audio.Play("skill_ignis", player.Center, 0.8f);
            member.Trail.Emit(0.8f, color, 0.24f, 2.6f);
            float hit = Hit(clip, 0, 0.62f);
            yield return player.WaitLocal(hit * 0.5f);
            Game.Vfx.Motes(player.Center, color, 26, 1.4f, 3f, 0.26f);
            yield return player.WaitLocal(hit * 0.5f);
            Vector3 origin = player.transform.position;
            Vector3 forward = player.transform.forward;
            CombatResolver.Area(player, member, origin + forward * 2f, 3.6f, SkillStrike("Mawar Bara", 2.4f, HitWeight.Heavy, 7f));
            member.Infuse(8f);
            player.Visual.SetAura(color * 1.8f, 0.55f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 point = OnGround(origin + forward * (2.6f + i * 2.1f));
                Game.Vfx.ElementBurst(Element.Ignis, point + Vector3.up * 0.7f, 0.75f);
                Game.Vfx.Pillar(point, color, 4.8f, 2.4f, 0.5f);
                Game.Vfx.Petals(point + Vector3.up, new Color(1f, 0.25f, 0.2f), 12, 5f, 0.16f);
                Game.Audio.Play("explosion", point, 0.65f, 1.1f + i * 0.05f);
                CombatResolver.Area(player, member, point, 2.4f, SkillStrike("Gelombang Bara", 0.72f, HitWeight.Medium, 4f));
                yield return Seconds(0.09f);
            }
            yield return Seconds(7.2f);
            if (player.Member != member || !member.Infused) member.Visual.SetAura(color, 0f);
            else player.Visual.SetAura(color, 0f);
        }

        private static IEnumerator KaelisUltimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Ignis);
            Game.Vfx.Rune(player.transform.position, color, 5f, 2.4f);
            Coroutine glow = player.StartCoroutine(Gather(player, color, 1f));
            float first = Hit(clip, 0, 1.06f);
            yield return player.WaitLocal(first);
            if (glow != null) player.StopCoroutine(glow);
            for (int i = 0; i < 2; i++)
            {
                Vector3 near = player.transform.position + player.transform.forward * 1.6f;
                Game.Vfx.ElementBurst(Element.Ignis, near + Vector3.up, 1.2f);
                CombatResolver.Area(player, member, near, 5f, UltimateStrike("Mahkota Rosengarten", 1.5f, HitWeight.Medium, 6f), 6f);
                yield return player.WaitLocal(Mathf.Max(0.05f, Hit(clip, i + 1, first + 0.4f) - Hit(clip, i, first)));
            }
            Vector3 center = OnGround(player.transform.position + player.transform.forward * 2.8f);
            Game.Audio.Play("ult_burst", center, 1f, 0.85f);
            Game.Audio.Play("explosion", center, 1f, 0.7f);
            Game.Vfx.ElementBurst(Element.Ignis, center + Vector3.up * 1.3f, 3f);
            Game.Vfx.Shockwave(center, color, 10f, 0.8f);
            Game.Vfx.Petals(center + Vector3.up * 2f, new Color(1f, 0.18f, 0.2f), 90, 12f, 0.24f);
            Game.Graphics.PulseImpact(1f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 ring = OnGround(center + Quaternion.Euler(0f, i * 40f, 0f) * Vector3.forward * 5f);
                Game.Vfx.Pillar(ring, color, 9f, 2.4f, 0.7f);
            }
            CombatResolver.Area(player, member, center, 8.5f, UltimateStrike("Mahkota Rosengarten", 5.8f, HitWeight.Heavy, 7f), 12f);
            foreach (PartyMember ally in Game.Party.Members) ally.BuffAttack(0.28f, 12f);
            GameEvents.ShowToast("ATK seluruh tim meningkat");
            for (int i = 0; i < 6; i++)
            {
                yield return Seconds(0.5f);
                Game.Vfx.Motes(center + Vector3.up * 0.5f, color, 24, 5f, 3f, 0.34f);
                Game.Vfx.GroundRing(center, color, 7f, 0.4f);
                CombatResolver.Area(player, member, center, 7.5f, UltimateStrike("Taman Membara", 0.5f, HitWeight.Light), 4f);
            }
        }

        // ------------------------------------------------------------------ Seraphine

        private static IEnumerator SeraphineSkill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Umbra);
            Vector3 center = OnGround(player.transform.position + player.transform.forward * 2.4f);
            Game.Audio.Play("skill_umbra", center, 0.95f);
            Game.Vfx.Rune(center, color, 4.6f, 1.5f);
            member.Trail.Emit(1f, color, 0.26f, 2.6f);
            float previous = 0f;
            for (int i = 0; i < 4; i++)
            {
                float time = Hit(clip, i, 0.28f + i * 0.16f);
                float wait = time - previous;
                previous = time;
                float elapsed = 0f;
                while (elapsed < wait)
                {
                    Game.Enemies.Pull(center, 9f, 11f * Time.deltaTime);
                    yield return null;
                    elapsed += player.LocalDelta;
                }
                Game.Vfx.Petals(center + Vector3.up, new Color(0.45f, 0.15f, 0.75f), 14, 6f, 0.18f);
                Game.Vfx.Shockwave(center, color, 4.6f, 0.36f);
                Game.Vfx.SlashLine(center + Vector3.up * 1.1f, Quaternion.Euler(0f, i * 47f, i * 25f - 30f) * Vector3.right, color, 5f);
                bool last = i == 3;
                CombatResolver.Area(player, member, center, 4.8f, SkillStrike("Tirai Malam", last ? 1.5f : 0.72f, last ? HitWeight.Heavy : HitWeight.Medium, last ? 6f : 0f));
            }
        }

        private static IEnumerator SeraphineUltimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Umbra);
            Coroutine glow = player.StartCoroutine(Gather(player, color, 0.6f));
            float first = Hit(clip, 0, 0.7f);
            yield return player.WaitLocal(first * 0.92f);
            if (glow != null) player.StopCoroutine(glow);
            Game.Enemies.SlowAll(0.04f, 3.1f);
            Game.Graphics.PulseEclipse(3.1f);
            Game.Audio.Play("time_stop", player.Center, 1f);
            float previous = first * 0.92f;
            Vector3 center = player.transform.position;
            for (int i = 0; i < 5; i++)
            {
                float time = Hit(clip, i, first + i * 0.18f);
                yield return player.WaitLocal(Mathf.Max(0.02f, time - previous));
                previous = time;
                bool last = i == 4;
                for (int s = 0; s < 5; s++)
                {
                    Vector3 offset = Random.insideUnitSphere * 5f;
                    offset.y = Mathf.Abs(offset.y) * 0.5f + 0.7f;
                    Game.Vfx.SlashLine(center + offset, Random.onUnitSphere, Color.Lerp(color, Color.white, 0.4f), 6f);
                }
                Game.Audio.Play("swing_heavy", center, 0.7f, 1.2f + i * 0.06f);
                CombatResolver.Area(player, member, center, 8.5f, UltimateStrike("Requiem Gerhana", last ? 1.9f : 0.95f, last ? HitWeight.Heavy : HitWeight.Medium), 8f);
            }
            yield return Seconds(0.45f);
            Game.Audio.Play("ult_burst", center, 1f, 0.75f);
            Game.Vfx.ElementBurst(Element.Umbra, center + Vector3.up * 1.2f, 3f);
            Game.Vfx.Shockwave(center, color, 11f, 0.8f);
            Game.Graphics.PulseImpact(1f);
            CombatResolver.Area(player, member, center, 11f, UltimateStrike("Requiem Gerhana", 4.2f, HitWeight.Heavy, 7f), 10f);
        }

        // ------------------------------------------------------------------ Mirelle

        private static IEnumerator MirelleSkill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Aqua);
            Game.Audio.Play("skill_aqua", player.Center, 0.95f);
            Game.Vfx.Rune(player.transform.position, color, 3.4f, 1.4f);
            yield return player.WaitLocal(Hit(clip, 0, 0.58f));
            Vector3 center = player.transform.position;
            Game.Vfx.ElementBurst(Element.Aqua, center + Vector3.up, 1.4f);
            Game.Vfx.Shockwave(center, color, 6.4f, 0.6f);
            Game.Vfx.GroundRing(center, color, 6f, 0.7f);
            CombatResolver.Area(player, member, center, 6.2f, SkillStrike("Pasang Naik", 1.7f, HitWeight.Medium, 5f));
            Game.Party.HealAll(member.Stats.MaxHealth * 0.14f, player.Center);
            for (int i = 0; i < 4; i++)
            {
                yield return Seconds(1f);
                Game.Vfx.Motes(player.Center, color, 14, 0.8f, 1.8f, 0.18f);
                Game.Party.HealAll(member.Stats.MaxHealth * 0.035f, player.Center);
            }
        }

        private static IEnumerator MirelleUltimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Aqua);
            Game.Vfx.Rune(player.transform.position, color, 8f, 3f);
            Coroutine glow = player.StartCoroutine(Gather(player, color, 1.3f));
            yield return player.WaitLocal(Hit(clip, 0, 1.56f));
            if (glow != null) player.StopCoroutine(glow);
            Vector3 center = player.transform.position;
            Game.Audio.Play("ult_burst", center, 1f, 1f);
            Game.Audio.Play("skill_aqua", center, 1f, 0.8f);
            Game.Vfx.ElementBurst(Element.Aqua, center + Vector3.up * 1.4f, 2.8f);
            Game.Graphics.PulseImpact(0.9f);
            CombatResolver.Area(player, member, center, 9f, UltimateStrike("Samudra Cermin", 3.4f, HitWeight.Heavy, 7f), 10f);
            for (int i = 0; i < 7; i++)
            {
                Game.Vfx.Shockwave(center, color, 8.6f, 0.7f);
                Game.Vfx.GroundRing(center, color, 8f, 0.75f);
                for (int p = 0; p < 6; p++)
                {
                    Vector3 edge = OnGround(center + Quaternion.Euler(0f, p * 60f + i * 24f, 0f) * Vector3.forward * 6.4f);
                    Game.Vfx.Pillar(edge, color, 5.5f, 1.8f, 0.6f);
                }
                Game.Audio.Play("wave", center, 0.7f, 0.95f + i * 0.03f);
                Game.Party.HealAll(member.Stats.MaxHealth * 0.05f, player.Center);
                yield return Seconds(0.62f);
                CombatResolver.Area(player, member, center, 8.6f, UltimateStrike("Samudra Cermin", 0.85f, HitWeight.Medium, 3f), 7f);
            }
        }

        // ------------------------------------------------------------------ Sylvie

        private static IEnumerator SylvieSkill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Ventus);
            Game.Audio.Play("skill_ventus", player.Center, 0.95f);
            member.Trail.Emit(1f, color, 0.24f, 2.4f);
            float previous = 0f;
            for (int i = 0; i < 4; i++)
            {
                float time = Hit(clip, i, 0.28f + i * 0.16f);
                yield return player.WaitLocal(Mathf.Max(0.02f, time - previous));
                previous = time;
                Vector3 center = OnGround(player.transform.position + player.transform.forward * 1.9f);
                bool last = i == 3;
                Game.Vfx.Petals(center + Vector3.up, new Color(0.62f, 1f, 0.72f), 14, 6.5f, 0.17f);
                Game.Vfx.Shockwave(center, color, 3.8f, 0.34f);
                if (last) Game.Vfx.Pillar(center, color, 7f, 3.4f, 0.6f);
                CombatResolver.Area(player, member, center, 3.9f, SkillStrike("Tarian Badai", last ? 1.35f : 0.62f, last ? HitWeight.Heavy : HitWeight.Medium, last ? 9.5f : 2f), 5f);
            }
        }

        private static IEnumerator SylvieUltimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Ventus);
            Coroutine glow = player.StartCoroutine(Gather(player, color, 0.6f));
            yield return player.WaitLocal(Hit(clip, 0, 0.7f));
            if (glow != null) player.StopCoroutine(glow);
            Vector3 forward = player.transform.forward;
            Vector3 center = Aim(player, 6f);
            Game.Audio.Play("ult_burst", center, 0.9f, 1.25f);
            Game.Audio.Play("skill_ventus", center, 1f, 0.75f);
            Game.Vfx.ElementBurst(Element.Ventus, center + Vector3.up, 2f);
            Game.Graphics.PulseImpact(0.8f);
            float time = 0f;
            float tick = 0f;
            float visual = 0f;
            while (time < 4.4f)
            {
                float dt = Time.deltaTime;
                time += dt;
                tick -= dt;
                visual -= dt;
                Enemy target = Game.Enemies.RandomNear(center, 14f);
                Vector3 drift = target != null ? MathUtil.Flat(target.transform.position - center).normalized : forward;
                center = OnGround(center + drift * (2.6f * dt));
                Game.Enemies.Pull(center, 9.5f, 9f * dt);
                if (visual <= 0f)
                {
                    visual = 0.07f;
                    float spin = time * 540f;
                    for (int i = 0; i < 3; i++)
                    {
                        float height = Random.Range(0.3f, 5.5f);
                        Vector3 edge = center + Quaternion.Euler(0f, spin + i * 120f, 0f) * Vector3.forward * (1.2f + height * 0.42f) + Vector3.up * height;
                        Vector3 tangent = Vector3.Cross(Vector3.up, edge - center).normalized;
                        Game.Vfx.SlashLine(edge, tangent + Vector3.up * 0.25f, color, 3.2f);
                    }
                    Game.Vfx.Petals(center + Vector3.up * 0.8f, new Color(0.65f, 1f, 0.75f), 4, 7f, 0.18f);
                    Game.Vfx.Dust(center, VfxSystem.GroundColor(center), 1, 4f, 1.2f);
                }
                if (tick <= 0f)
                {
                    tick = 0.36f;
                    Game.Vfx.Shockwave(center, color, 5f, 0.4f);
                    CombatResolver.Area(player, member, center, 5.2f, UltimateStrike("Mata Badai", 0.72f, HitWeight.Medium, 4.5f), 8f);
                }
                yield return null;
            }
            Game.Vfx.ElementBurst(Element.Ventus, center + Vector3.up * 1.5f, 2.4f);
            CombatResolver.Area(player, member, center, 6.5f, UltimateStrike("Mata Badai", 2.4f, HitWeight.Heavy, 8f), 8f);
        }

        // ------------------------------------------------------------------ Freya

        private static IEnumerator FreyaSkill(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Glacies);
            Game.Audio.Play("skill_glacies", player.Center, 0.9f);
            member.Trail.Emit(0.6f, color, 0.24f, 2.4f);
            yield return player.WaitLocal(Hit(clip, 0, 0.5f));
            Vector3 origin = player.transform.position;
            Vector3 forward = player.transform.forward;
            CombatResolver.Area(player, member, origin + forward * 1.6f, 3f, SkillStrike("Duri Beku", 1.7f, HitWeight.Heavy, 2f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 point = OnGround(origin + forward * (2.4f + i * 1.7f) + player.transform.right * ((i % 2 == 0 ? 0.4f : -0.4f)));
                Crystal(point, color, 0.55f + i * 0.07f, 1.5f);
                Game.Vfx.Dust(point, new Color(0.85f, 0.96f, 1f), 3, 2f, 0.9f);
                Game.Vfx.GroundRing(point, color, 1.7f, 0.3f);
                Game.Audio.Play("ice", point, 0.6f, 1f + i * 0.05f);
                CombatResolver.Area(player, member, point, 1.9f, SkillStrike("Duri Beku", 0.58f, HitWeight.Medium, 4f));
                yield return Seconds(0.07f);
            }
        }

        private static IEnumerator FreyaUltimate(PlayerController player, PartyMember member, ClipEntry clip)
        {
            Color color = ElementPalette.Of(Element.Glacies);
            Game.Vfx.Rune(player.transform.position, color, 6f, 2.8f);
            Coroutine glow = player.StartCoroutine(Gather(player, color, 1.3f));
            yield return player.WaitLocal(Hit(clip, 0, 1.48f));
            if (glow != null) player.StopCoroutine(glow);
            Vector3 center = player.transform.position;
            Game.Audio.Play("skill_glacies", center, 1f, 0.7f);
            Game.Enemies.FreezeNear(center, 11f, 2.2f);
            for (int ring = 1; ring <= 3; ring++)
            {
                int count = 4 + ring * 3;
                for (int i = 0; i < count; i++)
                {
                    Vector3 point = OnGround(center + Quaternion.Euler(0f, i * 360f / count + ring * 17f, 0f) * Vector3.forward * (ring * 3f));
                    Crystal(point, color, 0.6f + ring * 0.22f, 1.35f);
                }
                Game.Vfx.Shockwave(center, color, ring * 3.4f, 0.4f);
                CombatResolver.Area(player, member, center, ring * 3.4f, UltimateStrike("Nol Mutlak", 0.8f, HitWeight.Medium), 8f);
                yield return Seconds(0.14f);
            }
            yield return Seconds(0.75f);
            Game.Audio.Play("ult_burst", center, 1f, 1.15f);
            Game.Audio.Play("ice", center, 1f, 0.7f);
            Game.Vfx.ElementBurst(Element.Glacies, center + Vector3.up * 1.4f, 3f);
            Game.Graphics.PulseImpact(1f);
            CombatResolver.Area(player, member, center, 10.5f, UltimateStrike("Nol Mutlak", 5f, HitWeight.Heavy, 6f), 10f);
        }

        /// <summary>Partikel yang mengalir masuk ke tubuh selama ancang-ancang ultimate.</summary>
        private static IEnumerator Gather(PlayerController player, Color color, float seconds)
        {
            float time = 0f;
            while (time < seconds)
            {
                time += Time.unscaledDeltaTime;
                Game.Vfx.Motes(player.Center, color, 2, 1.6f, 1.4f, 0.24f);
                if (Random.value < 0.12f) Game.Vfx.Ring(player.Center, color, 2.6f, 0.3f);
                yield return null;
            }
        }
    }

    /// <summary>Menumbuhkan objek dari tanah lalu mengecilkannya kembali.</summary>
    public sealed class RisingProp : MonoBehaviour
    {
        private float scale;
        private float life;
        private float age;

        public void Begin(float targetScale, float seconds)
        {
            scale = targetScale;
            life = seconds;
            transform.localScale = Vector3.one * 0.01f;
        }

        private void Update()
        {
            age += Time.deltaTime;
            float grow = MathUtil.EaseOutBack(age / 0.18f);
            float shrink = 1f - Mathf.Clamp01((age - life) / 0.2f);
            transform.localScale = Vector3.one * Mathf.Max(0.01f, scale * grow * shrink);
            if (age > life + 0.2f) Destroy(gameObject);
        }
    }
}
