using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    readonly Dictionary<StatType, List<Modifier>> mods = new Dictionary<StatType, List<Modifier>>();
    public void AddModifier(StatType type, Modifier modifier)
    {
        if (!mods.TryGetValue(type, out List<Modifier> list))
        {
            list = new List<Modifier>();
            mods[type] = list;
        }
        list.Add(modifier);
    }

    public void RemoveModifier(StatType type, Modifier modifier)
    {
        if (mods.TryGetValue(type, out List<Modifier> list))
        {
            list.Remove(modifier);
        }
    }

    public float Get(StatType type, float baseValue)
    {
        float totalAdd = 0f;
        float totalMult = 1f;

        if (mods.TryGetValue(type, out List<Modifier> list))
        {
            foreach (Modifier m in list)
            {
                totalAdd += m.add;
                totalMult *= m.mult;
            }
        }

        return (baseValue + totalAdd) * totalMult;
    }
}
