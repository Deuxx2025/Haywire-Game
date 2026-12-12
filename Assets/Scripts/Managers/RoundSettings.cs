
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "RoundSettings", menuName = "Haywire/Round Settings")]
public class RoundSettings : ScriptableObject
{
    [Serializable]
    public class EnemyWeight
    {
        public EnemyData enemyData;

        [Min(0)]
        public int weight = 1;
    }

    [Serializable]
    public class RoundConfig
    {
        [Min(1)]
        public int roundNumber = 1;

        [Min(0)]
        public int enemyCount = 5;

        public List<EnemyWeight> enemyWeights = new();
    }

    [Header("Rounds 1-10")]
    public List<RoundConfig> rounds = new();

    [Header("Round 11 onwards")]
    [Min(0)]
    public int enemiesPerRoundAfter10 = 25;

    public RoundConfig GetRoundConfig(int roundNumber)
    {
        int configuredRound = Mathf.Min(roundNumber, 10);

        return rounds.Find(r => r.roundNumber == configuredRound);
    }

    public int GetEnemyCount(int roundNumber)
    {
        if (roundNumber > 10)
            return enemiesPerRoundAfter10;

        RoundConfig config = GetRoundConfig(roundNumber);
        return config != null ? config.enemyCount : 0;
    }
}
