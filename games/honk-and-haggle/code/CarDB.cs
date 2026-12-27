using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dealer
{
    /// <summary>What has to be done to a car.</summary>
    public enum Job { Wash, Dent, Tyre, Engine, Lamp, Paint }
    public enum Part { None, Tyre, Engine, Lamp }

    /// <summary>One model of car the dealership can trade.</summary>
    public class CarSpec
    {
        public string id, ru, en;
        public int value, level;      // price of a perfect one, dealer level that unlocks it
        public float len, wid, hgt;   // metres
        public float hoodZ;           // middle of the engine bay, in front of the centre
        public string Name => Localization.IsRussian ? ru : en;
        public string Model => "Car_" + id;
    }

    public static class CarDB
    {
        static CarSpec C(string id, string ru, string en, int value, int level, float len, float wid, float hgt, float hoodZ) =>
            new CarSpec { id = id, ru = ru, en = en, value = value, level = level, len = len, wid = wid, hgt = hgt, hoodZ = hoodZ };

        public static readonly CarSpec[] All =
        {
            C("hatch",   "Малыш",       "Beanie",     1200, 1, 3.40f, 1.66f, 1.60f, 1.07f),
            C("sedan",   "Семейный",    "Homer",      2100, 1, 4.05f, 1.72f, 1.55f, 1.29f),
            C("van",     "Работяга",    "Breadbox",   3300, 2, 4.00f, 1.80f, 2.00f, 1.59f),
            C("pickup",  "Фермер",      "Haystack",   5000, 3, 4.30f, 1.84f, 1.70f, 1.42f),
            C("suv",     "Следопыт",    "Muddy",      7800, 4, 4.15f, 1.86f, 1.90f, 1.33f),
            C("coupe",   "Комета",      "Zippy",     12500, 5, 4.00f, 1.80f, 1.35f, 1.19f),
            C("classic", "Легенда",     "Duchess",   20000, 7, 4.45f, 1.80f, 1.50f, 1.40f),
            C("limo",    "Президент",   "Longfellow",32000, 9, 5.50f, 1.82f, 1.60f, 1.94f),
        };

        public static CarSpec Get(string id)
        {
            foreach (var c in All) if (c.id == id) return c;
            return All[0];
        }

        public static readonly Color[] Paints =
        {
            Hex("#E8503F"), Hex("#F08A3C"), Hex("#F7C23C"), Hex("#54B96A"), Hex("#2FB7A6"), Hex("#3FA7E0"), Hex("#3D63C9"), Hex("#8C6BD8"), Hex("#E9679A"), Hex("#F3F1EA"), Hex("#4A505C"), Hex("#A9784E")
        };
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
    }

    /// <summary>The state of one particular car (saved with the game).</summary>
    [Serializable]
    public class CarData
    {
        public string id = "hatch";
        public int paint;
        public float dirt, wear;                    // 0..1
        public float[] dent = new float[4];         // front, back, left, right: 0..1
        public bool[] tyre = new bool[4];           // true = needs a new one: front left, front right, rear left, rear right
        public bool engine, lamps;                  // true = broken
        public bool fresh;                          // painted in our booth
        public int paid, spent, price;
        public string slot = "";
        public float x, z, ry;

        public CarSpec Spec => CarDB.Get(id);

        /// <summary>Share of the full price lost to defects.</summary>
        public float Loss
        {
            get
            {
                float l = 0.10f * Mathf.Clamp01(dirt) + 0.15f * wear;
                foreach (var d in dent) l += 0.07f * Mathf.Clamp01(d);
                foreach (var t in tyre) if (t) l += 0.045f;
                if (engine) l += 0.22f;
                if (lamps) l += 0.05f;
                return Mathf.Min(l, 0.85f);
            }
        }
        public int Value => Round(Spec.value * (1f - Loss) * (fresh ? 1.06f : 1f));
        public int Stars { get { float l = Loss; return l < 0.02f ? 5 : l < 0.10f ? 4 : l < 0.22f ? 3 : l < 0.40f ? 2 : 1; } }

        public static int Round(float v) => v < 500f ? Mathf.RoundToInt(v / 5f) * 5 : v < 5000f ? Mathf.RoundToInt(v / 10f) * 10 : Mathf.RoundToInt(v / 50f) * 50;

        public bool Has(Job j)
        {
            switch (j)
            {
                case Job.Wash: return dirt > 0.02f;
                case Job.Dent: foreach (var d in dent) if (d > 0.02f) return true; return false;
                case Job.Tyre: foreach (var t in tyre) if (t) return true; return false;
                case Job.Engine: return engine;
                case Job.Lamp: return lamps;
                case Job.Paint: return wear > 0.02f;
            }
            return false;
        }

        public int Count(Job j)
        {
            int n = 0;
            if (j == Job.Dent) { foreach (var d in dent) if (d > 0.02f) n++; return n; }
            if (j == Job.Tyre) { foreach (var t in tyre) if (t) n++; return n; }
            return Has(j) ? 1 : 0;
        }

        public bool NeedsGarage => Has(Job.Dent) || Has(Job.Tyre) || Has(Job.Engine) || Has(Job.Lamp);
        public bool Perfect => Loss < 0.02f;

        /// <summary>A used car from an advert. Harder jobs show up as the dealer gets better.</summary>
        public static CarData Wreck(CarSpec s, int level, System.Random r)
        {
            var c = new CarData { id = s.id, paint = r.Next(CarDB.Paints.Length) };
            c.dirt = 0.45f + 0.55f * (float)r.NextDouble();
            int dents = 1 + (r.NextDouble() < 0.35 + 0.05 * level ? 1 : 0) + (level > 3 && r.NextDouble() < 0.3 ? 1 : 0);
            for (int i = 0; i < dents; i++) c.dent[r.Next(4)] = 0.7f + 0.3f * (float)r.NextDouble();
            if (level >= 2 || r.NextDouble() < 0.35)
            {
                int n = r.NextDouble() < 0.6 ? 1 + r.Next(2) : 0;
                for (int i = 0; i < n; i++) c.tyre[r.Next(4)] = true;
            }
            if (level >= 2 && r.NextDouble() < 0.45) c.lamps = true;
            if (level >= 2 && r.NextDouble() < 0.18 + 0.05 * level) c.engine = true;
            if (level >= 2 && r.NextDouble() < 0.5) c.wear = 0.4f + 0.6f * (float)r.NextDouble();
            return c;
        }
    }

    /// <summary>A car for sale on the board.</summary>
    [Serializable]
    public class Advert
    {
        public CarData car;
        public int ask, min;         // asking price, the least the seller takes
        public int mood = 4;         // hearts left while haggling
        public bool gone, rare;
        public string seller = "Bear";

        public static Advert Make(int level, float nose, System.Random r, bool rare = false)
        {
            var pool = new List<CarSpec>();
            foreach (var c in CarDB.All) if (c.level <= level) { pool.Add(c); if (c.level >= level - 1) pool.Add(c); }
            CarSpec s;
            if (rare)
            {
                // one class above what the dealer normally gets
                s = pool[pool.Count - 1];
                foreach (var c in CarDB.All) if (c.level > level) { s = c; break; }
            }
            else s = pool[r.Next(pool.Count)];
            var car = CarData.Wreck(s, level, r);
            float k = 0.60f + 0.20f * (float)r.NextDouble() - 0.04f * nose - (rare ? 0.10f : 0f);
            int ask = CarData.Round(car.Value * k);
            var a = new Advert { car = car, ask = ask, min = CarData.Round(ask * (0.70f + 0.16f * (float)r.NextDouble())), rare = rare, seller = People.Names[r.Next(People.Names.Length)] };
            return a;
        }
    }

    public static class People
    {
        public static readonly string[] Names = { "Bear", "Bunny", "Cat", "Fox", "Girl", "Grandpa", "Guy", "Lady", "Pig", "Frog" };
    }
}
