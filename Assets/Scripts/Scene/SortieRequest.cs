/// <summary>KYH : 지상 → 굴착 씬 출격 요청 전달 (씬 전환 사이에 한 번만 소비해 출격 ID가 하나만 생기게 함)</summary>
public static class SortieRequest
{
    /// <summary>KYH : 기본 출발 구역 (1구역)</summary>
    public const int DefaultZone = 1;

    private static int _pendingZone;

    public static bool HasPending => _pendingZone > 0;

    /// <summary>KYH : 출격 요청 등록 (이미 대기 중인 요청이 있으면 무시)</summary>
    public static bool TryRequest(int zone)
    {
        if (HasPending || zone <= 0)
        {
            return false;
        }

        _pendingZone = zone;
        return true;
    }

    /// <summary>KYH : 씬 전환에 실패했을 때 요청 취소</summary>
    public static void Cancel()
    {
        _pendingZone = 0;
    }

    /// <summary>KYH : 굴착 씬에서 요청을 한 번만 꺼내 씀</summary>
    public static bool TryConsume(out int zone)
    {
        zone = _pendingZone;
        _pendingZone = 0;
        return zone > 0;
    }
}
