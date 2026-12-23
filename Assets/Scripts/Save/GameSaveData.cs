using System;
using System.Collections.Generic;
using MallangDriller.Drilling;

/// <summary>KYH : 저장 파일 한 개에 담는 진행 데이터 (지상 재고 · 골드 · 시설 레벨 · 굴착 진행 · 중복 정산 방지)</summary>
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

    /// <summary>KYH : 불러온 데이터가 정상 범위인지 확인</summary>
    public bool IsValid()
    {
        if (version != CurrentVersion || gold < 0 || facilities == null || !facilities.IsValid() || groundOres == null)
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
