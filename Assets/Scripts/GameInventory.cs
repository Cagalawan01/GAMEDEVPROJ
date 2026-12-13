using System.Collections.Generic;

public static class GameInventory
{
    public static readonly List<string> Items = new List<string>();

    public static void AddItem(string itemName)
    {
        if (!string.IsNullOrEmpty(itemName) && !Items.Contains(itemName))
        {
            Items.Add(itemName);
        }
    }

    public static bool RemoveItem(string itemName)
    {
        return !string.IsNullOrEmpty(itemName) && Items.Remove(itemName);
    }

    public static void Clear()
    {
        Items.Clear();
    }

    public static string GetDescription(string itemName)
    {
        if (itemName == "Dried Blue Flower")
        {
            return "the petals are paper-thin and the stem is tied with blue thread";
        }
        if (itemName == "Lantern Committee Sheet")
        {
            return "It lies on the teacher's table with two names missing. Use it on Hana to sign.";
        }
        if (itemName == "Pressed Blue Flower")
        {
            return "The petals are pressed flat with careful folds.";
        }
        return "";
    }

    public static string GetIconResource(string itemName)
    {
        if (itemName == "Dried Blue Flower")
        {
            return "blue_flower_item";
        }
        if (itemName == "Lantern Committee Sheet")
        {
            return "item_lantern_sheet";
        }
        if (itemName == "Pressed Blue Flower")
        {
            return "item_pressed_flower";
        }
        return "blue_flower_item";
    }
}
