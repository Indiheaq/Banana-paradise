using System;
using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Local save: profile, currency, unlocks and settings.</summary>
    [Serializable]
    public class SaveData
    {
        public string name = "";
        public bool buddy = true;   // little monkey on your shoulder
        public int gear;   // owner cosmetics that are switched on
        public int color, hat, glasses;
        public int back, aura, hands, suit, pet;
        public int accessory = 5;   // new players start out wearing the Banana Badge
        public int coins = 100;
        public List<string> owned = new List<string>();
        public List<string> secrets = new List<string>();
        public string lastDaily = "";
        public int streak;
        public bool micOn = true;
        public bool smoothTurn;
        public float voiceVolume = 1f;
        public string server = "192.168.1.10";
        public int tutorialStep;
        public string deviceId = "", ownerKey = "";
        public bool ownerTag = true, creatorTag = true, testerTag;
        public bool coOwnerTag, apeTag, modelerTag;
        public int gifts;              // owner: which gift items you are wearing
        public int granted, giftsOff;  // gifts the owner gave you, and the ones you took off
        public float[] bestTimes = new float[7];

        const string Key = "branchbound.save";
        public static SaveData Current;

        public static void Load()
        {
            Current = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key, "{}")) ?? new SaveData();
            if (string.IsNullOrEmpty(Current.name)) Current.name = "Monkey" + UnityEngine.Random.Range(100, 999);
            if (string.IsNullOrEmpty(Current.deviceId)) { Current.deviceId = Guid.NewGuid().ToString("N"); Save(); }
            if (Current.bestTimes == null) Current.bestTimes = new float[7];
            if (Current.bestTimes.Length != 7) System.Array.Resize(ref Current.bestTimes, 7);   // keep old records
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Current));
            PlayerPrefs.Save();
        }

        public void AddCoins(int amount) { coins += amount; Save(); }

        /// <summary>The item worn in a shop category.</summary>
        public int Worn(int category)
        {
            int[] worn = { hat, glasses, accessory, back, aura, hands, suit, pet };
            return worn[category];
        }

        public void Wear(int category, int item)
        {
            switch (category)
            {
                case 0: hat = item; break;
                case 1: glasses = item; break;
                case 2: accessory = item; break;
                case 3: back = item; break;
                case 4: aura = item; break;
                case 5: hands = item; break;
                case 6: suit = item; break;
                case 7: pet = item; break;
            }
        }

        public bool Owns(string item) { return owned.Contains(item); }

        public bool Buy(string item, int price)
        {
            if (Owns(item)) return true;
            if (coins < price) return false;
            coins -= price;
            owned.Add(item);
            Save();
            return true;
        }

        /// <summary>Returns coins granted, or 0 if already claimed today. Streak adds up to +60.</summary>
        public int ClaimDaily()
        {
            DateTime today = DateTime.UtcNow.Date;
            string key = today.ToString("yyyy-MM-dd");
            // Ordinal compare also refuses a clock that was turned backwards.
            if (string.CompareOrdinal(key, lastDaily) <= 0) return 0;
            streak = lastDaily == today.AddDays(-1).ToString("yyyy-MM-dd") ? streak + 1 : 1;
            lastDaily = key;
            int reward = 50 + Mathf.Min(streak - 1, 6) * 10;
            AddCoins(reward);
            return reward;
        }
    }
}
