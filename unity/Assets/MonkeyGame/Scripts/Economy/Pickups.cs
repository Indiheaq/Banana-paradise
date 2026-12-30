using System.Collections.Generic;
using UnityEngine;

namespace Branchbound
{
    /// <summary>Coins (respawn each visit) and golden-banana secrets (collected once).</summary>
    public class Pickups
    {
        class Item { public GameObject go; public string secretId; }
        readonly List<Item> items = new List<Item>();

        public void Build(Transform root, int map, MapInfo info)
        {
            items.Clear();
            var gold = World.Hex(0xffd21e);
            foreach (var p in info.coins)
            {
                var coin = World.Shape(PrimitiveType.Cylinder, root, p, new Vector3(0.3f, 0.025f, 0.3f), gold, false,
                    Quaternion.Euler(90, 0, 0), 0.4f);
                items.Add(new Item { go = coin });
            }
            for (int i = 0; i < info.secrets.Count; i++)
            {
                string id = map + ":" + i;
                if (SaveData.Current.secrets.Contains(id)) continue;
                var banana = new GameObject("Secret " + id);
                banana.transform.SetParent(root, false);
                banana.transform.localPosition = info.secrets[i];
                for (int k = -2; k <= 2; k++)
                    World.Ball(banana.transform, new Vector3(k * 0.08f, k * k * 0.025f, 0), Vector3.one * (0.13f - Mathf.Abs(k) * 0.02f), gold, false, 0.8f);
                items.Add(new Item { go = banana, secretId = id });
            }
        }

        public void Tick(PlayerRig rig, Hud hud)
        {
            Vector3 head = rig.HeadPosition, body = head + Vector3.down * 0.35f;
            for (int i = items.Count - 1; i >= 0; i--)
            {
                var item = items[i];
                item.go.transform.Rotate(0, 90 * Time.deltaTime, 0, Space.World);
                Vector3 p = item.go.transform.position;
                if (Vector3.Distance(p, body) > 0.6f && Vector3.Distance(p, rig.HandPosition(0)) > 0.3f &&
                    Vector3.Distance(p, rig.HandPosition(1)) > 0.3f) continue;
                if (item.secretId != null)
                {
                    SaveData.Current.secrets.Add(item.secretId);
                    SaveData.Current.AddCoins(100);
                    hud.Toast("Golden banana found! +100 (" + SaveData.Current.secrets.Count + "/18)");
                }
                else
                {
                    SaveData.Current.AddCoins(5);
                    hud.Toast("+5 coins");
                }
                Object.Destroy(item.go);
                items.RemoveAt(i);
            }
        }
    }
}
