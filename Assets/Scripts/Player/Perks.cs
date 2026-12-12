using UnityEngine;

[CreateAssetMenu(menuName = "Perks/Perk")]
public class Perks : ScriptableObject
{
    [SerializeField]public StatType stat;
    public float cooldown = 20f;
    public float add;
    public float mult = 1f;
    public bool healOnApply;
    public float duration;
}
