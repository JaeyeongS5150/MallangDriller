using System;
using UnityEngine;

/// <summary>SJY : 지층별 가중치에 따른 광물 랜덤 추천</summary>
public class OreSelector
{
    private readonly OreTable _oreTable;
    private readonly StratumOreTable _stratumOreTable;
    private readonly StratumController _stratumController;

    /// <summary>SJY : 광물 추첨에 필요한 데이터 초기화</summary>
    public OreSelector(OreTable oreTable, StratumOreTable stratumOreTable, StratumController stratumController)
    {
        if (oreTable == null || !oreTable.IsLoaded)
        {
            throw new InvalidOperationException("광물 테이블이 초기화되지 않았습니다.");
        }

        if (stratumOreTable == null || !stratumOreTable.IsLoaded)
        {
            throw new InvalidOperationException("지층별 광물 확률 테이블이 초기화되지 않았습니다.");
        }

        if (stratumController == null)
        {
            throw new ArgumentNullException(nameof(stratumController));
        }

        _oreTable = oreTable;
        _stratumOreTable = stratumOreTable;
        _stratumController = stratumController;
    }

    /// <summary>SJY : 현재 지층에 해당하는 광물 랜덤 추첨</summary>
    public OreData SelectOre()
    {
        StratumData currentStratum = _stratumController.CurrentStratum;

        if (currentStratum == null)
        {
            throw new InvalidOperationException("현재 지층 데이터가 존재하지 않습니다.");
        }

        return SelectOre(currentStratum.StratumType);
    }

    /// <summary>SJY : 지정한 지층의 광물 랜덤 추첨</summary>
    public OreData SelectOre(StratumType stratumType)
    {
        StratumOreData stratumOreData = _stratumOreTable.GetStratumOreData(stratumType);
        OreType oreType = SelectOreType(stratumOreData);

        return _oreTable.GetOreData(oreType);
    }

    /// <summary>SJY : 광물 가중치에 따른 광물 종류 추첨</summary>
    private OreType SelectOreType(StratumOreData stratumOreData)
    {
        int randomValue = UnityEngine.Random.Range(0, stratumOreData.TotalWeight);
        int cumulativeWeight = 0;

        foreach (OreType oreType in stratumOreData.Weights.Keys)
        {
            cumulativeWeight += stratumOreData.GetWeight(oreType);

            if (randomValue < cumulativeWeight)
            {
                return oreType;
            }
        }

        throw new InvalidOperationException($"광물 추첨에 실패했습니다. Stratum: {stratumOreData.StratumType}");
    }

}
