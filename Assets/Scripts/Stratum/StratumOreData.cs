using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;

/// <summary>SJY : 지층별 광물 등장 가중치 데이터 관리</summary>
public class StratumOreData
{
    public StratumType StratumType { get; }
    public IReadOnlyDictionary<OreType, int> Weights { get; }
    public int TotalWeight { get; }

    /// <summary>SJY : 지층별 광물 가중치 생성자</summary>
    public StratumOreData(StratumType stratumType, Dictionary<OreType, int> weights)
    {
        if (weights == null)
        {
            throw new ArgumentException(nameof(weights));
        }

        StratumType = stratumType;
        Weights = new ReadOnlyDictionary<OreType, int>(new Dictionary<OreType, int>(weights));

        foreach (int weight in Weights.Values)
        {
            TotalWeight += weight;
        }
    }

    /// <summary>SJY : 지정한 광물의 등장 가중치 반환</summary>
    public int GetWeight(OreType oreType)
    {
        Weights.TryGetValue(oreType, out int weight);

        return weight;
    }


}
