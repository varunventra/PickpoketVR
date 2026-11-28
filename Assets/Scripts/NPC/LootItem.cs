using UnityEngine;

[System.Serializable]
public class LootItem
{
    public string itemName;
    public int value;
    public Color itemColor;
    public bool isJunk;
    [Range(0f, 1f)] public float weight; // pseudo-haptic weight: 0 = light, 1 = heavy

    public static LootItem[] ValuableItems = new LootItem[]
    {
        new LootItem { itemName = "Cash", value = 40, itemColor = new Color(0.3f, 0.65f, 0.3f), weight = 0.2f },
        new LootItem { itemName = "Wallet", value = -1, itemColor = new Color(0.4f, 0.26f, 0.13f), weight = 0.6f },  // -1 = random value at steal time
        new LootItem { itemName = "Phone", value = 60, itemColor = new Color(0.2f, 0.2f, 0.2f), weight = 0.7f },
        new LootItem { itemName = "Watch", value = 80, itemColor = new Color(1f, 0.84f, 0f), weight = 0.4f },
        new LootItem { itemName = "Jewellery", value = 120, itemColor = new Color(0.9f, 0.75f, 0.1f), weight = 0.3f },
        new LootItem { itemName = "Gun", value = 150, itemColor = new Color(0.15f, 0.15f, 0.15f), weight = 1.0f },
        new LootItem { itemName = "Drugs", value = 100, itemColor = new Color(0.95f, 0.95f, 0.95f), weight = 0.3f },
    };

    public static LootItem[] JunkItems = new LootItem[]
    {
        new LootItem { itemName = "Old Receipt", value = 0, itemColor = new Color(0.95f, 0.95f, 0.8f), isJunk = true, weight = 0.05f },
        new LootItem { itemName = "Gum Wrapper", value = 0, itemColor = new Color(0.3f, 0.7f, 0.9f), isJunk = true, weight = 0.05f },
        new LootItem { itemName = "Condom Packet", value = 0, itemColor = new Color(0.8f, 0.2f, 0.3f), isJunk = true, weight = 0.1f },
        new LootItem { itemName = "Car Keys", value = 0, itemColor = Color.gray, isJunk = true, weight = 0.15f },
    };

    /// <summary>
    /// Resolve the actual value of an item at steal time.
    /// Wallet is a gamble: could be empty ($0) or loaded ($5-$200).
    /// </summary>
    public static LootItem ResolveValue(LootItem item)
    {
        if (item.itemName == "Wallet" && item.value == -1)
        {
            int walletValue;
            float roll = Random.value;
            if (roll < 0.2f) walletValue = 0;              // 20% empty wallet
            else if (roll < 0.5f) walletValue = Random.Range(5, 25);    // 30% light
            else if (roll < 0.8f) walletValue = Random.Range(25, 80);   // 30% decent
            else walletValue = Random.Range(80, 200);       // 20% jackpot

            return new LootItem
            {
                itemName = walletValue == 0 ? "Empty Wallet" : $"Wallet (${walletValue})",
                value = walletValue,
                itemColor = item.itemColor,
                isJunk = walletValue == 0,
                weight = item.weight
            };
        }
        return item;
    }

    public static LootItem GetRandom()
    {
        // 25% chance of junk
        if (Random.value < 0.25f)
        {
            return JunkItems[Random.Range(0, JunkItems.Length)];
        }

        // Weighted valuable items
        float roll = Random.value;
        if (roll < 0.25f) return ValuableItems[0];     // Cash 25%
        if (roll < 0.50f) return ValuableItems[1];     // Wallet 25% (value unknown until stolen)
        if (roll < 0.65f) return ValuableItems[2];     // Phone 15%
        if (roll < 0.78f) return ValuableItems[3];     // Watch 13%
        if (roll < 0.88f) return ValuableItems[4];     // Jewellery 10%
        if (roll < 0.95f) return ValuableItems[5];     // Gun 7%
        return ValuableItems[6];                        // Drugs 5%
    }
}
