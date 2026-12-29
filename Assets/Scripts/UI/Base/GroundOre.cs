/// <summary>KYH : 지상에서 다루는 창고 광물 공통 정보 (종류 목록 · 한글 이름 · 굴착 광물 종류 변환)</summary>
public static class GroundOre
{
    /// <summary>KYH : 지상 창고 광물 5종 (표시 순서)</summary>
    public static readonly EOre[] StorageOres =
    {
        EOre.Copper,
        EOre.Iron,
        EOre.Gold,
        EOre.Diamond,
        EOre.Abyssite
    };

    /// <summary>KYH : StorageOres와 같은 순서의 굴착 · 정산 광물 종류 (석탄은 연료로 바로 쓰여 제외)</summary>
    public static readonly OreType[] StorageOreTypes = System.Array.ConvertAll<EOre, OreType>(StorageOres, ToOreType);

    /// <summary>KYH : 광물 한글 이름 (광물 테이블 기준)</summary>
    public static string GetName(EOre ore)
    {
        return OreCatalog.GetName(ToOreType(ore));
    }

    /// <summary>KYH : 지상 광물 (EOre)을 굴착 광물 (OreType)로 변환</summary>
    public static OreType ToOreType(EOre ore)
    {
        switch (ore)
        {
            case EOre.Copper:
                return OreType.Copper;

            case EOre.Iron:
                return OreType.Iron;

            case EOre.Gold:
                return OreType.Gold;

            case EOre.Diamond:
                return OreType.Diamond;

            case EOre.Abyssite:
                return OreType.Abyssite;

            default:
                return OreType.Coal;
        }
    }
}
