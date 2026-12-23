/// <summary>KYH : 지상에서 다루는 창고 광물 공통 정보 (종류 목록 · 한글 이름)</summary>
public static class GroundOre
{
    public static readonly EOre[] StorageOres =
    {
        EOre.Copper,
        EOre.Iron,
        EOre.Gold,
        EOre.Diamond,
        EOre.Abyssite
    };

    public static string GetName(EOre ore)
    {
        switch (ore)
        {
            case EOre.Copper:
                return "구리";

            case EOre.Iron:
                return "철";

            case EOre.Gold:
                return "금";

            case EOre.Diamond:
                return "다이아몬드";

            case EOre.Abyssite:
                return "심연석";

            default:
                return ore.ToString();
        }
    }
}
