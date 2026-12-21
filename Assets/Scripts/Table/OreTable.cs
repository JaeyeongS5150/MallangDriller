using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>SJY : 광물 데이터 테이블 로드 및 리소스 관리</summary>
public class OreTable
{
    private const string TablePath = "Tables/OreTable";

    private readonly Dictionary<int, OreData> _map = new Dictionary<int, OreData>();
    private readonly Dictionary<int, Sprite> _spriteMap = new Dictionary<int, Sprite>();

    public IReadOnlyDictionary<int, OreData> Map => _map;
    public bool IsLoaded { get; private set; }

    #region ==== 초기화 ====

    /// <summary>SJY : 광물 테이블 초기화</summary>
    public void Initialize()
    {
        if (IsLoaded)
        {
            return;
        }

        LoadTable();
        ValidateTable();
        LoadSprites();

        IsLoaded = true;
    }

    private void LoadTable()
    {
        _map.Clear();

        List<Dictionary<string, string>> rows = CSVReader.Read(TablePath);

        foreach (Dictionary<string, string> row in rows)
        {
            OreData oreData = CreateOreData(row);

            if (_map.ContainsKey(oreData.ID))
            {
                throw new FormatException($"광물 ID가 중복되었습니다. ID: {oreData.ID}");
            }

            _map.Add(oreData.ID, oreData);
        }
    }

    /// <summary>SJY : CSV 문자열 데이터를 광물 데이터로 변환</summary>
    private OreData CreateOreData(Dictionary<string, string> row)
    {
        int id = int.Parse(row["ID"]);
        string name = row["Name"];
        OreType type = Enum.Parse<OreType>(row["Type"]);
        int price = int.Parse(row["Price"]);
        int fuelRecovery = int.Parse(row["FuelRecovery"]);
        string spritePate = row["SpritePath"];

        ValidateOreData(id, name, type, price, fuelRecovery);

        return new OreData(id, name, type, price, fuelRecovery, spritePate);
    }

    #endregion ==== 초기화 ====

    #region ==== 데이터 검증 ====

    /// <summary>SJY : 개별 광물 데이터 유효성 검사</summary>
    private void ValidateOreData(int id, string name, OreType type, int price, int fuelRecovery)
    {
        if (!Enum.IsDefined(typeof(OreType), type))
        {
            throw new FormatException($"존재하지 않는 광물 종류입니다. Type: {type}");
        }

        if (id != (int)type)
        {
            throw new FormatException($"광물 ID와 Type이 일치하지 않습니다. ID: {id}, Type: {type}");
        }
        
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new FormatException($"광물 이름이 비어 있습니다. ID: {id}");
        }
    }

    /// <summary>SJY : 전체 광물 데이터의 누락 검사</summary>
    private void ValidateTable()
    {
        foreach (OreType type in Enum.GetValues(typeof(OreType)))
        {
            if (!_map.ContainsKey((int)type))
            {
                throw new FormatException($"광물 데이터가 누락되었습니다. Type: {type}");
            }
        }
    }

    #endregion ==== 데이터 검증 ====

    #region ==== 리소스 ====

    /// <summary>SJY : 광물 스프라이트 로드 및 캐싱</summary>
    private void LoadSprites()
    {
        _spriteMap.Clear();

        Dictionary<string, Sprite[]> spriteSheets = new Dictionary<string, Sprite[]>();

        foreach (OreData oreData in _map.Values)
        {
            if (string.IsNullOrWhiteSpace(oreData.SpritePath))
            {
                continue;
            }

            if (!spriteSheets.TryGetValue(oreData.SpritePath, out Sprite[] sprites))
            {
                sprites = Resources.LoadAll<Sprite>(oreData.SpritePath);
                spriteSheets.Add(oreData.SpritePath, sprites);
            }

            string spriteName = ((OreType)oreData.ID).ToString();
            Sprite sprite = Array.Find(sprites, item => item.name == spriteName);

            if (sprite == null)
            {
                Debug.LogWarning($"광물 스프라이트를 찾을 수 없습니다. ID: {oreData.ID}, Path: {oreData.SpritePath}");

                continue;
            }

            _spriteMap.Add(oreData.ID, sprite);
        }
    }

    #endregion ==== 리소스 ====

    #region ==== 데이터 참조 ====

    /// <summary>SJY : ID에 해당하는 광물 데이터 반환</summary>
    public OreData GetOreData(int id)
    {
        if (!_map.TryGetValue(id, out OreData oreData))
        {
            throw new KeyNotFoundException($"광물 데이터를 찾을 수 없습니다. ID: {id}");
        }

        return oreData;
    }

    /// <summary>SJY : 광물 종류에 해당하는 광물 데이터 반환</summary>
    public OreData GetOreData(OreType type)
    {
        return GetOreData((int)type);
    }

    /// <summary>SJY : 광물 ID에 해당하는 스프라이트 반환</summary>
    public Sprite GetSpriteByOreID(int id)
    {
        _spriteMap.TryGetValue(id, out Sprite sprite);

        return sprite;
    }

    #endregion ==== 데이터 참조 ====
}
