using TMPro;
using UnityEngine;

// Shows the current round and how many enemies are left in it.
public class RoundUI : MonoBehaviour
{
    public RoundSpawnManager spawner;

    [Header("Texts")]
    public TMP_Text roundText;
    public TMP_Text enemiesText;

    [Header("Formats ({0} is replaced by the number)")]
    public string roundFormat = "ROUND {0}";
    public string enemiesFormat = "Enemies Left: {0}";

    void Update()
    {
        if (spawner == null) return;

        if (roundText != null)
            roundText.text = string.Format(roundFormat, spawner.currentRound);

        if (enemiesText != null)
            enemiesText.text = string.Format(enemiesFormat, spawner.EnemiesLeft);
    }
}