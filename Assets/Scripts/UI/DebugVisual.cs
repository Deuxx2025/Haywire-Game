using UnityEngine;
using TMPro;
using System.Collections.Generic;

public class DebugVisual : MonoBehaviour
{
    [SerializeField] TMP_Text label;
    [SerializeField] int maxLines = 3;

    readonly Queue<string> lines = new Queue<string>();

    void OnEnable()
    {
        Application.logMessageReceived += OnLog;
    }

    void OnDisable()
    {
        Application.logMessageReceived -= OnLog;
    }

    void OnLog(string message, string stackTrace, LogType type)
    {
        lines.Enqueue(message);
        while (lines.Count > maxLines)
        {
            lines.Dequeue();
        }
        label.text = string.Join("\n", lines);
    }
}
