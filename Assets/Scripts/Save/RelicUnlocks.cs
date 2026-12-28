using System;
using System.Collections.Generic;

/// <summary>KYH : 퀘스트 보상으로 해금되는 유물 (값 변경 금지)</summary>
public enum ERelic
{
    SettlementBonus = 0,
    StartDash = 1,
    PrecisionDetection = 2,
    HologramDrone = 3
}

/// <summary>KYH : 유물 해금 상태</summary>
public static class RelicUnlocks
{
    /// <summary>KYH : 모든 유물 (enum 순서)</summary>
    public static readonly ERelic[] All = (ERelic[])Enum.GetValues(typeof(ERelic));

    private static readonly HashSet<ERelic> _unlocked = new HashSet<ERelic>();

    /// <summary>KYH : 유물 하나가 새로 해금됐을 때</summary>
    public static event Action<ERelic> OnUnlocked;

    /// <summary>KYH : 해금 상태가 바뀌었을 때 (해금 · 저장 데이터 복원)</summary>
    public static event Action OnChanged;

    public static bool IsUnlocked(ERelic relic)
    {
        return _unlocked.Contains(relic);
    }

    /// <summary>KYH : 유물 해금 (이미 해금됐거나 없는 유물이면 false)</summary>
    public static bool TryUnlock(ERelic relic)
    {
        if (!Enum.IsDefined(typeof(ERelic), relic) || !_unlocked.Add(relic))
        {
            return false;
        }

        OnUnlocked?.Invoke(relic);
        OnChanged?.Invoke();

        return true;
    }

    /// <summary>KYH : 저장된 해금 목록으로 교체 (목록에 없는 유물은 잠금)</summary>
    public static void Restore(IEnumerable<ERelic> relics)
    {
        _unlocked.Clear();

        if (relics != null)
        {
            foreach (ERelic relic in relics)
            {
                if (Enum.IsDefined(typeof(ERelic), relic))
                {
                    _unlocked.Add(relic);
                }
            }
        }

        OnChanged?.Invoke();
    }

    /// <summary>KYH : 해금된 유물 목록을 순서대로 담음</summary>
    public static void CopyTo(List<ERelic> target)
    {
        target.Clear();

        foreach (ERelic relic in All)
        {
            if (_unlocked.Contains(relic))
            {
                target.Add(relic);
            }
        }
    }

    /// <summary>KYH : 해금 상태를 비트로 묶은 값</summary>
    public static int ToMask()
    {
        int mask = 0;

        foreach (ERelic relic in _unlocked)
        {
            mask |= 1 << (int)relic;
        }

        return mask;
    }
}
