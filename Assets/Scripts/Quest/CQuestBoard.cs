using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// BSU : 진행 중인 퀘스트의 광물 납품 조건을 검사하고 완료를 처리하는 퀘스트 게시판(시설)
/// </summary>
public class CQuestBoard : MonoBehaviour
{
    [Header("연동")]
    [SerializeField] private CQuestManager _questManager;
    [SerializeField] private CRuntimeFacility_Storage _storageRuntime;

    /// <summary>
    /// BSU : 해당 퀘스트의 광물 요구량을 현재 창고에서 충족하는지 확인
    /// </summary>
    public bool CanCompleteQuest(int questId)
    {
        if (_questManager == null || _storageRuntime == null) return false;
        if (!_questManager.TryGetActiveQuest(questId, out CQuestDataSO quest)) return false;

        var runtimeMap = _storageRuntime.GetStorageRuntimeData();
        if (runtimeMap == null) return false;

        IReadOnlyList<QuestOreRequirement> reqs = quest.RequiredOres;
        for (int i = 0; i < reqs.Count; i++)
        {
            QuestOreRequirement req = reqs[i];
            if (req.ore == EOre.None || req.requiredCount <= 0) continue;

            if (!runtimeMap.TryGetValue(req.ore, out CStorage_Data data) || data == null)
            {
                return false;
            }

            if (data.GetCount() < req.requiredCount)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// BSU : UI 표시용 - 퀘스트 완료까지 부족한 광물 수량 목록 반환
    /// </summary>
    public List<QuestOreRequirement> GetMissingOres(int questId)
    {
        List<QuestOreRequirement> missing = new();
        if (_questManager == null || _storageRuntime == null) return missing;
        if (!_questManager.TryGetQuest(questId, out CQuestDataSO quest)) return missing;

        var runtimeMap = _storageRuntime.GetStorageRuntimeData();
        IReadOnlyList<QuestOreRequirement> reqs = quest.RequiredOres;

        for (int i = 0; i < reqs.Count; i++)
        {
            QuestOreRequirement req = reqs[i];
            if (req.ore == EOre.None || req.requiredCount <= 0) continue;

            int currentCount = 0;
            if (runtimeMap != null && runtimeMap.TryGetValue(req.ore, out CStorage_Data data) && data != null)
            {
                currentCount = data.GetCount();
            }

            int diff = req.requiredCount - currentCount;
            if (diff > 0)
            {
                missing.Add(new QuestOreRequirement
                {
                    ore = req.ore,
                    requiredCount = diff
                });
            }
        }

        return missing;
    }

    /// <summary>
    /// BSU : 요구 광물을 차감하고 퀘스트 매니저에 완료(보상 지급 + 후속 퀘스트 해금) 요청
    /// </summary>
    public bool TryCompleteQuest(int questId)
    {
        if (!CanCompleteQuest(questId)) return false;
        if (!_questManager.TryGetActiveQuest(questId, out CQuestDataSO quest)) return false;

        var runtimeMap = _storageRuntime.GetStorageRuntimeData();
        IReadOnlyList<QuestOreRequirement> reqs = quest.RequiredOres;

        // 1. 광물 차감 (CStorage_Data 차감 메서드명에 맞게 수정 가능)
        for (int i = 0; i < reqs.Count; i++)
        {
            QuestOreRequirement req = reqs[i];
            if (req.ore == EOre.None || req.requiredCount <= 0) continue;

            if (runtimeMap.TryGetValue(req.ore, out CStorage_Data data) && data != null)
            {
                data.IncreaseCount(-req.requiredCount);
            }
        }

        // 2. 완료 확정 및 보상 지급
        _questManager.MarkCompleted(questId);
        return true;
    }
}