/// <summary>KYH : 광물 1회 획득 결과 (요청 수량 중 실제 입고량과 한도 초과로 버린 양)</summary>
public readonly struct OreGainResult
{
    public readonly OreType OreType;
    public readonly int RequestedAmount;
    public readonly int StoredAmount;
    public readonly int OverflowAmount;
    public readonly int CountAfter;

    public OreGainResult(OreType oreType, int requestedAmount, int storedAmount, int overflowAmount, int countAfter)
    {
        OreType = oreType;
        RequestedAmount = requestedAmount;
        StoredAmount = storedAmount;
        OverflowAmount = overflowAmount;
        CountAfter = countAfter;
    }
}
