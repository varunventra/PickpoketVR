using UnityEngine;

[System.Serializable]
public class LootItem
{
    public string itemName;
    public int value;
    public Color itemColor;
    public bool isJunk;

    public static LootItem[] ValuableItems = new LootItem[]
    {
        new LootItem { itemName = "Loose Change", value = 5, itemColor = new Color(0.72f, 0.53f, 0.04f) },
        new LootItem { itemName = "Keys", value = 10, itemColor = Color.gray },
        new LootItem { itemName = "Wallet", value = 25, itemColor = new Color(0.4f, 0.26f, 0.13f) },
        new LootItem { itemName = "Phone", value = 50, itemColor = new Color(0.2f, 0.2f, 0.2f) },
        new LootItem { itemName = "Watch", value = 75, itemColor = new Color(1f, 0.84f, 0f) },
        new LootItem { itemName = "Gold Chain", value = 100, itemColor = new Color(1f, 0.76f, 0.03f) },
    };

    public static LootItem[] JunkItems = new LootItem[]
    {
        new LootItem { itemName = "Condom", value = 0, itemColor = new Color(0.8f, 0.2f, 0.3f), isJunk = true },
        new LootItem { itemName = "Used Tissue", value = 0, itemColor = new Color(0.9f, 0.9f, 0.85f), isJunk = true },
        new LootItem { itemName = "Lint Ball", value = 0, itemColor = new Color(0.6f, 0.6f, 0.6f), isJunk = true },
        new LootItem { itemName = "Gum Wrapper", value = 0, itemColor = new Color(0.3f, 0.7f, 0.9f), isJunk = true },
        new LootItem { itemName = "Old Receipt", value = 1, itemColor = new Color(0.95f, 0.95f, 0.8f), isJunk = true },
        new LootItem { itemName = "Fidget Spinner", value = 2, itemColor = new Color(0.2f, 0.6f, 0.9f), isJunk = true },
        new LootItem { itemName = "Broken Earbuds", value = 1, itemColor = new Color(0.1f, 0.1f, 0.1f), isJunk = true },
        new LootItem { itemName = "Expired Coupon", value = 0, itemColor = new Color(1f, 0.95f, 0.5f), isJunk = true },
        new LootItem { itemName = "Business Card", value = 0, itemColor = new Color(1f, 1f, 1f), isJunk = true },
        new LootItem { itemName = "Half-eaten Candy", value = 0, itemColor = new Color(0.9f, 0.4f, 0.1f), isJunk = true },
    };

    public static LootItem GetRandom()
    {
        // 30% chance of junk
        if (Random.value < 0.3f)
        {
            return JunkItems[Random.Range(0, JunkItems.Length)];
        }

        // Weighted valuable items
        float roll = Random.value;
        if (roll < 0.28f) return ValuableItems[0];     // Loose Change 28%
        if (roll < 0.53f) return ValuableItems[1];      // Keys 25%
        if (roll < 0.73f) return ValuableItems[2];      // Wallet 20%
        if (roll < 0.88f) return ValuableItems[3];      // Phone 15%
        if (roll < 0.96f) return ValuableItems[4];      // Watch 8%
        return ValuableItems[5];                         // Gold Chain 4%
    }
}
