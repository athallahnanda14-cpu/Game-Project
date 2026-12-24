using System;
using System.Collections.Generic;

namespace Lumenfall
{
    /// <summary>Hasil satu tarikan.</summary>
    public struct WishResult
    {
        public string Item;
        public int Rarity;
        public bool IsCharacter;
        public bool IsNew;
        public bool Featured;
        public string Note;
        public int Pity;
    }

    /// <summary>
    /// Aturan gacha: peluang dasar, soft pity, hard pity, 50/50, dan jaminan.
    /// Kelas ini murni logika sehingga peluangnya dapat diuji tanpa membuka scene.
    /// </summary>
    public sealed class GachaSystem
    {
        public const int CostPerWish = 160;
        public const int HistoryLimit = 300;

        private readonly GameDatabase database;
        private readonly Func<SaveData> source;
        private readonly Inventory inventory;
        private readonly Random random;

        public GachaSystem(GameDatabase database, Func<SaveData> source, Inventory inventory, int seed)
        {
            this.database = database;
            this.source = source;
            this.inventory = inventory;
            random = new Random(seed);
        }

        private SaveData Save => source();

        /// <summary>Banner karakter berbagi pity; banner senjata dan standar masing-masing terpisah.</summary>
        public static string PityGroup(BannerData banner)
        {
            return banner.type == "character" ? "character" : banner.id;
        }

        public PitySave Pity(BannerData banner)
        {
            string group = PityGroup(banner);
            PitySave state = Save.pity.Find(item => item.group == group);
            if (state != null) return state;
            state = new PitySave { group = group };
            Save.pity.Add(state);
            return state;
        }

        /// <summary>Peluang bintang lima pada tarikan berikutnya.</summary>
        public static float FiveStarRate(BannerData banner, int sinceFive)
        {
            int next = sinceFive + 1;
            if (next >= banner.hardPity) return 1f;
            if (next < banner.softPity) return banner.baseRateFive;
            float step = (1f - banner.baseRateFive) / Math.Max(1, banner.hardPity - banner.softPity + 1);
            return Math.Min(1f, banner.baseRateFive + step * (next - banner.softPity + 1));
        }

        public static float FourStarRate(BannerData banner, int sinceFour)
        {
            int next = sinceFour + 1;
            if (next >= banner.pityFour) return 1f;
            return next == banner.pityFour - 1 ? Math.Max(banner.baseRateFour, 0.56f) : banner.baseRateFour;
        }

        public int Tickets(BannerData banner)
        {
            return banner.ticket == "standard" ? Save.standardTickets : Save.limitedTickets;
        }

        /// <summary>Lumen tambahan yang diperlukan bila tiket tidak cukup.</summary>
        public int LumenNeeded(BannerData banner, int count)
        {
            return Math.Max(0, count - Tickets(banner)) * CostPerWish;
        }

        public bool CanWish(BannerData banner, int count)
        {
            return Save.lumen >= LumenNeeded(banner, count);
        }

        public List<WishResult> Wish(BannerData banner, int count)
        {
            List<WishResult> results = new List<WishResult>();
            if (count <= 0 || !CanWish(banner, count)) return results;
            int lumen = LumenNeeded(banner, count);
            int tickets = count - lumen / CostPerWish;
            Save.lumen -= lumen;
            if (banner.ticket == "standard") Save.standardTickets -= tickets;
            else Save.limitedTickets -= tickets;
            for (int i = 0; i < count; i++) results.Add(PullOnce(banner));
            return results;
        }

        private WishResult PullOnce(BannerData banner)
        {
            PitySave pity = Pity(banner);
            pity.total++;
            double roll = random.NextDouble();
            float five = FiveStarRate(banner, pity.sinceFive);
            float four = FourStarRate(banner, pity.sinceFour);
            WishResult result;
            if (roll < five) result = PullFive(banner, pity);
            else if (roll < five + four) result = PullFour(banner, pity);
            else result = PullThree(banner, pity);
            Deliver(ref result);
            Record(banner, result);
            return result;
        }

        private WishResult PullFive(BannerData banner, PitySave pity)
        {
            WishResult result = new WishResult { Rarity = 5, Pity = pity.sinceFive + 1 };
            bool hasFeatured = banner.featuredFive != null && banner.featuredFive.Length > 0;
            bool featured = hasFeatured && (pity.guaranteedFive || random.NextDouble() < banner.featuredShare);
            result.Item = featured ? Pick(banner.featuredFive) : Pick(banner.standardFive);
            result.Featured = featured;
            pity.guaranteedFive = hasFeatured && !featured;
            pity.sinceFive = 0;
            pity.sinceFour++;
            return result;
        }

        private WishResult PullFour(BannerData banner, PitySave pity)
        {
            WishResult result = new WishResult { Rarity = 4, Pity = pity.sinceFour + 1 };
            bool hasFeatured = banner.featuredFour != null && banner.featuredFour.Length > 0;
            bool featured = hasFeatured && (pity.guaranteedFour || random.NextDouble() < 0.5);
            result.Item = featured ? Pick(banner.featuredFour) : Pick(banner.standardFour);
            result.Featured = featured;
            pity.guaranteedFour = hasFeatured && !featured;
            pity.sinceFour = 0;
            pity.sinceFive++;
            return result;
        }

        private WishResult PullThree(BannerData banner, PitySave pity)
        {
            pity.sinceFive++;
            pity.sinceFour++;
            return new WishResult { Rarity = 3, Pity = pity.sinceFour, Item = Pick(banner.standardThree) };
        }

        private string Pick(string[] pool)
        {
            return pool == null || pool.Length == 0 ? string.Empty : pool[random.Next(pool.Length)];
        }

        private void Deliver(ref WishResult result)
        {
            CharacterData character = database.Character(result.Item);
            if (character != null)
            {
                result.IsCharacter = true;
                result.IsNew = !inventory.Owns(result.Item);
                result.Note = inventory.GrantCharacter(result.Item);
                return;
            }
            string id = result.Item;
            result.IsNew = !Save.weapons.Exists(item => item.id == id);
            inventory.GrantWeapon(result.Item);
            if (result.Rarity == 3)
            {
                Save.stardust += 15;
                result.Note = "Debu Bintang +15";
            }
            else
            {
                int glitter = result.Rarity == 5 ? 10 : 2;
                Save.starglitter += glitter;
                result.Note = "Kilau Bintang +" + glitter;
            }
        }

        private void Record(BannerData banner, WishResult result)
        {
            Save.history.Insert(0, new WishRecord
            {
                item = result.Item,
                banner = banner.name,
                rarity = result.Rarity,
                pity = result.Pity,
                time = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
            });
            if (Save.history.Count > HistoryLimit) Save.history.RemoveRange(HistoryLimit, Save.history.Count - HistoryLimit);
        }
    }
}
