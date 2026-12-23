using UnityEngine;

/// <summary>KYH : 석재영 님 광물 테이블(OreTable.csv)에서 한글 이름 · 아이콘 · 기본 가격 조회 (처음 사용할 때 한 번 로드)</summary>
public static class OreCatalog
{
    private static OreTable _table;
    private static bool _isLoadFailed;

    /// <summary>KYH : 광물 한글 이름 (테이블이 없으면 enum 이름)</summary>
    public static string GetName(OreType type)
    {
        return TryGetTable(out OreTable table) ? table.GetOreData(type).Name : type.ToString();
    }

    /// <summary>KYH : 광물 아이콘 스프라이트 (없으면 null)</summary>
    public static Sprite GetSprite(OreType type)
    {
        return TryGetTable(out OreTable table) ? table.GetSpriteByOreID((int)type) : null;
    }

    /// <summary>KYH : 광물 1개 기본 판매가 (교환소 배율 적용 전)</summary>
    public static int GetPrice(OreType type)
    {
        return TryGetTable(out OreTable table) ? table.GetOreData(type).Price : 0;
    }

    private static bool TryGetTable(out OreTable table)
    {
        if (_table == null && !_isLoadFailed)
        {
            try
            {
                OreTable loaded = new OreTable();
                loaded.Initialize();
                _table = loaded;
            }
            catch (System.Exception exception)
            {
                _isLoadFailed = true;
                Debug.LogError($"광물 테이블 로드 실패 : {exception.Message}");
            }
        }

        table = _table;

        return table != null;
    }
}
