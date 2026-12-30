using System.Collections.Generic;
using System.Linq;
using MallangDriller.Drilling;

/// <summary>KYH : 퀘스트 보상 해금 ID를 유물 · 굴착 해금 (스타트 대시 출발 구역 · 홀로그램 드론)에 연결</summary>
public static class QuestRewardLink
{
    // 보상 해금 ID → 유물
    private static readonly Dictionary<string, ERelic> RelicByUnlockId = new Dictionary<string, ERelic>
    {
        { "OreBonus", ERelic.SettlementBonus },
        { "StartDash_2", ERelic.StartDash },
        { "PrecisionScan", ERelic.PrecisionDetection },
        { "HologramDrone", ERelic.HologramDrone }
    };

    // 출발 구역 2 · 3 · 4를 여는 보상 해금 ID (앞 구역부터 순서대로)
    private static readonly string[] StartZoneUnlockIds = { "StartDash_2", "StartDash_3", "StartDash_4" };

    // 굴착 컨트롤러에 알리는 퀘스트 키 (스타트 대시는 앞 구역부터 순서대로 열려야 함)
    private static readonly (string UnlockId, string DrillQuestKey)[] DrillQuests =
    {
        ("StartDash_2", "SD01"),
        ("StartDash_3", "SD02"),
        ("StartDash_4", "SD03"),
        ("HologramDrone", "AS02")
    };

    /// <summary>KYH : 보상 해금 ID 하나에 해당하는 유물 해금 (연결된 유물이 없으면 무시)</summary>
    public static void UnlockRelic(string unlockId)
    {
        if (!string.IsNullOrEmpty(unlockId) && RelicByUnlockId.TryGetValue(unlockId, out ERelic relic))
        {
            RelicUnlocks.TryUnlock(relic);
        }
    }

    /// <summary>KYH : 게임 세션에 기록된 해금 ID로 유물 해금 상태 맞추기 (저장 데이터 복원 이후)</summary>
    public static void SyncRelics(CGameSessionData session)
    {
        foreach (string unlockId in session.UnlockedSkills.Concat(session.UnlockedPassives))
        {
            UnlockRelic(unlockId);
        }
    }

    /// <summary>KYH : 게임 세션의 스타트 대시 보상으로 열린 출발 구역 수 (1구역 포함 · 앞 구역부터 이어진 것만)</summary>
    /// <summary>KYH : 해당 출발 구역을 여는 보상 해금 ID (2구역부터 · 없으면 null)</summary>
    public static string GetStartZoneUnlockId(int zone)
    {
        int index = zone - 2;

        return index >= 0 && index < StartZoneUnlockIds.Length ? StartZoneUnlockIds[index] : null;
    }

    public static int GetUnlockedStartZoneCount(CGameSessionData session)
    {
        int count = 1;

        foreach (string unlockId in StartZoneUnlockIds)
        {
            if (!session.UnlockedPassives.Contains(unlockId) && !session.UnlockedSkills.Contains(unlockId))
            {
                break;
            }

            count++;
        }

        return count;
    }

    /// <summary>KYH : 게임 세션에 기록된 해금 ID를 굴착 컨트롤러에 퀘스트 완료로 알림 (이미 반영된 것은 컨트롤러가 무시)</summary>
    public static void ApplyToDrill(CGameSessionData session, DrillRunController controller)
    {
        foreach ((string unlockId, string drillQuestKey) in DrillQuests)
        {
            if (session.UnlockedSkills.Contains(unlockId) || session.UnlockedPassives.Contains(unlockId))
            {
                controller.TryCompleteQuest(drillQuestKey);
            }
        }
    }
}
