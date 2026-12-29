using System;
using UnityEngine;

public class CGameSessionHolder : MonoBehaviour
{
    public static CGameSessionHolder Instance { get; private set; }
    public CGameSessionData Session { get; private set; } = new CGameSessionData();

    public static event Action<float, EQuestLocationTrigger> OnRunDepthRecorded;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public static bool ReportRunDepth(float depth)
    {
        if (Instance == null || Instance.Session == null)
        {
            Debug.LogWarning("[CGameSessionHolder] Instance 또는 Session이 아직 초기화되지 않았습니다.");
            return false;
        }

        bool updated = Instance.Session.RecordRunDepth(depth);
        if (updated)
        {
            OnRunDepthRecorded?.Invoke(Instance.Session.MaxReachedDepth, Instance.Session.HighestReachedZone);
        }

        return updated;
    }
}