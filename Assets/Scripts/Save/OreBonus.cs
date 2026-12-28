using System.Collections.Generic;

/// <summary>KYH : 정산 시 광물 보너스 배율 (슬라임 동상 해금 전에는 잠금 · 배율 1) · SJY : 광물별 배분율</summary>
public static class OreBonus
{
    public const int MaxTotalBonus = 100;
    public const int BonusStep = 25;

    private static readonly Dictionary<OreType, int> _bonusRates = new Dictionary<OreType, int>()
    {
        { OreType.Copper, 0 },
        { OreType.Iron, 0 },
        { OreType.Gold, 0 },
        { OreType.Diamond, 0 },
        { OreType.Abyssite, 0 }
    };

    public static bool IsUnlocked { get; private set; }

    #region ==== 광물별 보너스 ====

    /// <summary>SJY : 정산 보너스 해금 상태 설정</summary>
    public static void SetUnlocked(bool isUnlocked)
    {
        IsUnlocked = isUnlocked;
    }

    /// <summary>SJY : 광물별 보너스 배율 일괄 설정</summary>
    public static bool TrySetBonusRates(IReadOnlyDictionary<OreType, int> bonusRates)
    {
        if (bonusRates == null || bonusRates.Count != _bonusRates.Count)
        {
            return false;
        }

        int total = 0;

        foreach (KeyValuePair<OreType, int> pair in bonusRates)
        {
            if (!_bonusRates.ContainsKey(pair.Key) || pair.Value < 0 || pair.Value > MaxTotalBonus || pair.Value % BonusStep != 0)
            {
                return false;
            }

            total += pair.Value;
        }

        if (total != MaxTotalBonus)
        {
            return false;
        }

        foreach (KeyValuePair<OreType, int> pair in bonusRates)
        {
            _bonusRates[pair.Key] = pair.Value;
        }

        return true;
    }

    /// <summary>SJY : 광물별 설정 보너스 조회</summary>
    public static int GetBonusRate(OreType oreType)
    {
        return _bonusRates.TryGetValue(oreType, out int rate) ? rate : 0;
    }

    /// <summary>SJY : 전체 설정 보너스 합계 조회</summary>
    public static int GetTotalBonusRate()
    {
        int total = 0;

        foreach (int rate in _bonusRates.Values)
        {
            total += rate;
        }

        return total;
    }

    /// <summary>SJY : 광물별 실제 정산 배율 조회</summary>
    public static float GetMultiplier(OreType oreType)
    {
        return IsUnlocked ? 1f + GetBonusRate(oreType) * 0.01f : 1f;
    }

    /// <summary>SJY : 광물별 보너스가 적용된 최종 수량 계산</summary>
    public static int Apply(OreType oreType, int amount)
    {
        if (!IsUnlocked)
        {
            return amount;
        }

        return amount + (int)((long)amount * GetBonusRate(oreType) / 100);
    }

    /// <summary>SJY : 광물별 보너스 초기화</summary>
    public static void ResetBonusRates()
    {
        _bonusRates[OreType.Copper] = 0;
        _bonusRates[OreType.Iron] = 0;
        _bonusRates[OreType.Gold] = 0;
        _bonusRates[OreType.Diamond] = 0;
        _bonusRates[OreType.Abyssite] = 0;
    }

    #endregion ==== 광물별 보너스 ====
}
