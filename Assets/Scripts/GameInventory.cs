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
        if (itemName == "Document Corner")
        {
            return "A torn corner of printed paper with a signature line and the letters \"...ncil\".";
        }
        if (itemName == "Rooftop Key")
        {
            return "A heavy brass key tagged ROOFTOP, kept on the hook behind Oliver's desk.";
        }
        if (itemName == "Overdue Ledger Slip")
        {
            return "It names a bound school ledger, three years old, never returned.";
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
        if (itemName == "Document Corner")
        {
            return "item_document_corner";
        }
        if (itemName == "Rooftop Key")
        {
            return "item_rooftop_key";
        }
        if (itemName == "Overdue Ledger Slip")
        {
            return "item_overdue_ledger_slip";
        }
        return "blue_flower_item";
    }
}
