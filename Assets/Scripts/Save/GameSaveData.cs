using System;
using System.Collections.Generic;
using MallangDriller.Drilling;

/// <summary>KYH : 저장 파일 한 개에 담는 진행 데이터 (지상 재고 · 골드 · 시설 레벨 · 굴착 진행 · 동상 보너스 · 엔딩 이력 · 중복 정산 방지)</summary>
[Serializable]
public class GameSaveData
{
    public const int CurrentVersion = 1;

    public int version = CurrentVersion;
    public string savedAtUtc;

    public int gold;
    public FacilityLevelSave facilities = new FacilityLevelSave();
    public List<OreCountSave> groundOres = new List<OreCountSave>();

    public bool hasProgress;
    public DrillProgress progress;

    // 같은 출격 결과가 지상 창고에 두 번 옮겨지지 않도록 마지막으로 반영한 출격 ID
    public string lastSettledRunId;

    // 슬라임 동상 정산 보너스 (해금 여부 · 광물별 배분율)
    public bool oreBonusUnlocked;
    public List<OreBonusRateSave> oreBonusRates = new List<OreBonusRateSave>();

    // 엔딩 이력 : 목표 깊이에 도달한 출격 ID(엔딩 확인 전) · 엔딩을 확인한 출격 ID · 엔딩 확인 횟수
    public string pendingEndingRunId;
    public string clearedEndingRunId;
    public int endingClearCount;

    public bool HasPendingEnding => !string.IsNullOrEmpty(pendingEndingRunId) && pendingEndingRunId != clearedEndingRunId;
    public bool HasClearedEnding => endingClearCount > 0;

    public int GetGroundOre(EOre ore)
    {
        foreach (OreCountSave entry in groundOres)
        {
            if (entry.ore == ore)
            {
                return entry.count;
            }
        }

        return 0;
    }

    public void SetGroundOre(EOre ore, int count)
    {
        for (int i = 0; i < groundOres.Count; i++)
        {
            if (groundOres[i].ore == ore)
            {
                groundOres[i] = new OreCountSave(ore, count);
                return;
            }
        }

        groundOres.Add(new OreCountSave(ore, count));
    }

    #region ==== 엔딩 이력 ====

    /// <summary>KYH : 목표 깊이에 도달한 출격 기록 (엔딩 확인 전까지 유지)</summary>
    public void SetPendingEnding(string runId)
    {
        pendingEndingRunId = runId;
    }

    /// <summary>KYH : 엔딩 확인 처리 : 대기 중인 출격 ID를 확인 이력으로 옮기고 횟수 증가 (같은 출격은 한 번만 집계)</summary>
    public bool TryClearPendingEnding()
    {
        if (!HasPendingEnding)
        {
            return false;
        }

        clearedEndingRunId = pendingEndingRunId;
        pendingEndingRunId = null;
        endingClearCount++;

        return true;
    }

    #endregion ==== 엔딩 이력 ====

    #region ==== 동상 보너스 ====

    /// <summary>KYH : 현재 OreBonus 상태(해금 · 광물별 배분율)를 저장 데이터로 옮김</summary>
    public void CaptureOreBonus()
    {
        oreBonusUnlocked = OreBonus.IsUnlocked;
        oreBonusRates.Clear();

        foreach (OreType oreType in GroundOre.StorageOreTypes)
        {
            oreBonusRates.Add(new OreBonusRateSave(oreType, OreBonus.GetBonusRate(oreType)));
        }
    }

    /// <summary>KYH : 저장된 동상 보너스를 OreBonus에 적용 (저장값이 없거나 맞지 않으면 초기화 · 잠금)</summary>
    public void RestoreOreBonus()
    {
        OreBonus.ResetBonusRates();
        OreBonus.SetUnlocked(false);

        if (!oreBonusUnlocked || oreBonusRates == null || oreBonusRates.Count == 0)
        {
            return;
        }

        Dictionary<OreType, int> rates = new Dictionary<OreType, int>();

        foreach (OreBonusRateSave entry in oreBonusRates)
        {
            rates[entry.ore] = entry.rate;
        }

        if (OreBonus.TrySetBonusRates(rates))
        {
            OreBonus.SetUnlocked(true);
        }
    }

    #endregion ==== 동상 보너스 ====

    /// <summary>KYH : 불러온 데이터가 정상 범위인지 확인</summary>
    public bool IsValid()
    {
        if (version != CurrentVersion || gold < 0 || facilities == null || !facilities.IsValid() || groundOres == null || endingClearCount < 0)
        {
            return false;
        }

        foreach (OreCountSave entry in groundOres)
        {
            if (entry.count < 0)
            {
                return false;
            }
        }

        if (oreBonusRates != null)
        {
            foreach (OreBonusRateSave entry in oreBonusRates)
            {
                if (entry.rate < 0 || entry.rate > OreBonus.MaxTotalBonus)
                {
                    return false;
                }
            }
        }

        return true;
    }
}

/// <summary>KYH : 시설 5종 레벨</summary>
[Serializable]
public class FacilityLevelSave
{
    public const int MinLevel = 1;
    public const int MaxLevel = 15;

    public static readonly EFacility[] Facilities =
    {
        EFacility.Drill,
        EFacility.FuelTank,
        EFacility.Storage,
        EFacility.Drone,
        EFacility.Exchange
    };

    public int drill = MinLevel;
    public int fuelTank = MinLevel;
    public int storage = MinLevel;
    public int drone = MinLevel;
    public int exchange = MinLevel;

    public int Get(EFacility facility)
    {
        switch (facility)
        {
            case EFacility.Drill:
                return drill;

            case EFacility.FuelTank:
                return fuelTank;

            case EFacility.Storage:
                return storage;

            case EFacility.Drone:
                return drone;

            case EFacility.Exchange:
                return exchange;

            default:
                return MinLevel;
        }
    }

    public void Set(EFacility facility, int level)
    {
        switch (facility)
        {
            case EFacility.Drill:
                drill = level;
                break;

            case EFacility.FuelTank:
                fuelTank = level;
                break;

            case EFacility.Storage:
                storage = level;
                break;

            case EFacility.Drone:
                drone = level;
                break;

            case EFacility.Exchange:
                exchange = level;
                break;
        }
    }

    public bool IsValid()
    {
        foreach (EFacility facility in Facilities)
        {
            int level = Get(facility);

            if (level < MinLevel || level > MaxLevel)
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>KYH : 광물 한 종류의 수량</summary>
[Serializable]
public struct OreCountSave
{
    public EOre ore;
    public int count;

    public OreCountSave(EOre ore, int count)
    {
        this.ore = ore;
        this.count = count;
    }
}

/// <summary>KYH : 광물 한 종류의 동상 보너스 배분율 (%)</summary>
[Serializable]
public struct OreBonusRateSave
{
    public OreType ore;
    public int rate;

    public OreBonusRateSave(OreType ore, int rate)
    {
        this.ore = ore;
        this.rate = rate;
    }
}
