using UnityEngine;

[CreateAssetMenu(menuName = "Perks/Perk")]
public class Perks : ScriptableObject
{
    [SerializeField]public StatType stat;
    public float add;
    public float mult = 1f;
    public float duration;
}
