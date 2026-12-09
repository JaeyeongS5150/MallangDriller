using System;
using System.Collections.Generic;

/// <summary>SJY : 지층별 광물 등장 확률 테이블 관리</summary>
public class StratumOreTable
{
    private const string TablePath = "Tables/StratumOreTable";
    private const int RequiredTotalWeight = 100;

    private readonly Dictionary<int, StratumOreData> _map = new Dictionary<int, StratumOreData>();

    public IReadOnlyDictionary<int, StratumOreData> Map => _map;
    public bool IsLoaded { get; private set; }

    #region ==== 초기화 ====

    public void Initialize()
    {
        if (IsLoaded)
        {
            return;
        }

        LoadTable();
        ValidateTable();

        IsLoaded = true;
    }

    /// <summary>SJY : CSV 파일에서 지층별 광물 확률 로드</summary>
    private void LoadTable()
    {
        _map.Clear();

        List<Dictionary<string, string>> rows = CSVReader.Read(TablePath);

        foreach (Dictionary<string, string> row in rows)
        {
            StratumOreData stratumOreData = CreateStratumOreData(row);
            int id = (int)stratumOreData.StratumType;

            if (_map.ContainsKey(id))
            {
                throw new FormatException($"지층 ID가 중복되었습니다. ID: {id}");
            }

            _map.Add(id, stratumOreData);
        }
    }

    /// <summary>SJY : CSV 문자열 데이터를 지층별 광물 확률 데이터로 변환</summary>
    private StratumOreData CreateStratumOreData(Dictionary<string, string> row)
    {
        int id = int.Parse(row["LayerID"]);
        StratumType stratumType = (StratumType)id;

        if (!Enum.IsDefined(typeof(StratumType), stratumType))
        {
            throw new FormatException($"존재하지 않는 지층입니다. ID: {id}");
        }

        Dictionary<OreType, int> weights = new Dictionary<OreType, int>();

        foreach (OreType oreType in Enum.GetValues(typeof(OreType)))
        {
            string columnName = oreType.ToString();

            if (!row.TryGetValue(columnName, out string value))
            {
                throw new FormatException($"광물 확률 열이 누락되었습니다. ID: {id}, Column: {columnName}");
            }

            int weight = int.Parse(value);

            if (weight < 0 || weight > RequiredTotalWeight)
            {
                throw new FormatException($"광물 가중치가 잘못되었습니다. ID: {id}, OreType: {oreType}, Weight: {weight}");
            }

            weights.Add(oreType, weight);
        }

        StratumOreData stratumOreData = new StratumOreData(stratumType, weights);

        ValidateStratumOreData(stratumOreData);

        return stratumOreData;
    }

    #endregion ==== 초기화 ====

    #region ==== 데이터 검증 ====

    /// <summary>SJY : 지층별 광물 가중치 합계 검사</summary>
    private void ValidateStratumOreData(StratumOreData stratumOreData)
    {
        if (stratumOreData.TotalWeight != RequiredTotalWeight)
        {
            throw new FormatException($"광물 가중치 합계가 100이 아닙니다. Stratum: {stratumOreData.StratumType}, Total: {stratumOreData.TotalWeight}");
        }
    }

    /// <summary>SJY : 전체 지층 확률 데이터 누락 검사</summary>
    private void ValidateTable()
    {
        foreach (StratumType stratumType in Enum.GetValues(typeof(StratumType)))
        {
            if (!_map.ContainsKey((int)stratumType))
            {
                throw new FormatException($"지층 확률 데이터가 누락되었습니다. Stratum: {stratumType}");
            }
        }
    }

    #endregion ==== 데이터 검증 ====


    #region ==== 데이터 참조 ====

    /// <summary>SJY : 지층 ID에 해당하는 광물 확률 데이터 반환</summary>
    public StratumOreData GetStratumOreData(int id)
    {
        if (!IsLoaded)
        {
            throw new InvalidOperationException("지층별 광물 확률 테이블이 초기화되지 않았습니다");
        }

        if (!_map.TryGetValue(id, out StratumOreData stratmOreData))
        {
            throw new KeyNotFoundException($"지층 확률 데이터를 찾을 수 없습니다. ID: {id}");
        }

        return stratmOreData;
    }

    /// <summary>SJY : 지층 종류에 해당하는 광물 확률 데이터 반환</summary>
    public StratumOreData GetStratumOreData(StratumType stratumType)
    {
        return GetStratumOreData((int)stratumType);
    }

    #endregion ==== 데이터 참조 ====
}
