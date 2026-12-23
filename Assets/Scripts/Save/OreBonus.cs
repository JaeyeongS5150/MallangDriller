using UnityEngine;

/// <summary>KYH : 정산 시 광물 보너스 배율 (슬라임 동상 해금 전에는 잠금 · 배율 1)</summary>
public static class OreBonus
{
    public static bool IsUnlocked { get; private set; }
    public static float Multiplier { get; private set; } = 1f;

    /// <summary>KYH : 보너스 해금 여부와 배율 설정</summary>
    public static void Set(bool isUnlocked, float multiplier)
    {
        // TODO KYH : 유물 전시(슬라임 동상) 진행 시 저장 데이터를 읽어 출격 전에 호출
        IsUnlocked = isUnlocked;
        Multiplier = isUnlocked ? Mathf.Max(1f, multiplier) : 1f;
    }

    /// <summary>KYH : 획득량에 보너스 배율을 적용한 최종 수량 (소수점 버림)</summary>
    public static int Apply(int amount)
    {
        return IsUnlocked ? Mathf.FloorToInt(amount * Multiplier) : amount;
    }
}
