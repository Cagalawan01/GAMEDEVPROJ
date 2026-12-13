using System.Collections.Generic;
using UnityEngine;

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
        if (itemName == "Festival Schedule Card")
        {
            bool highlighted = PlayerPrefs.GetInt("CLUE_ORIGINAL_SCHEDULE", 0) == 1;
            return highlighted
                ? "Doors 3:00, Lantern walk 4:30, Speech 5:00. (4:30 line highlighted in your Notebook.)"
                : "Doors 3:00, Lantern walk 4:30, Speech 5:00.";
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
        if (itemName == "Festival Schedule Card")
        {
            return "item_schedule_card";
        }
        return "blue_flower_item";
    }
}
