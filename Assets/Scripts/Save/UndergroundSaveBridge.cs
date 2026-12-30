using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 저장 연결 (저장 데이터 적용 · 출격 결과를 지상 창고 · 엔딩 대기 기록에 반영)</summary>
public class UndergroundSaveBridge : MonoBehaviour
{
    [Header("굴착 컨트롤러")]
    [SerializeField] private DrillRunController _drillRunController;

    private void OnEnable()
    {
        _drillRunController.RunEnded += HandleRunEnded;
    }

    private void OnDisable()
    {
        _drillRunController.RunEnded -= HandleRunEnded;
    }

    /// <summary>KYH : 굴착 진행 기록 · 유물 해금 · 퀘스트 보상 해금 · 동상 보너스 복원 (시설 레벨은 게임 세션에 이미 적용됨)</summary>
    public void ApplySavedState()
    {
        GameSaveData save = SaveManager.Instance.Current;

        if (save.hasProgress && !_drillRunController.TryRestoreProgress(save.progress))
        {
            Debug.LogWarning("굴착 진행 기록 복원 실패 (최고 깊이 · 해금 구역)");
        }

        save.RestoreRelics();
        QuestRewardLink.SyncRelics(save.session);
        QuestRewardLink.ApplyToDrill(save.session, _drillRunController);
        save.RestoreOreBonus();
    }

    /// <summary>KYH : 출격 결과 확정 : 지상 창고 · 최고 도달 깊이 · 굴착 진행 · 엔딩 대기 기록 후 저장 (같은 출격은 한 번만)</summary>
    private void HandleRunEnded(DrillRunResult result)
    {
        GameSaveData save = SaveManager.Instance.Current;
        string runId = result.RunId.ToString();

        if (runId == save.lastSettledRunId)
        {
            return;
        }

        // 광물별 보너스 적용 (정산 화면의 최종 수량과 동일)
        foreach (EOre ore in GroundOre.StorageOres)
        {
            int amount = OreBonus.Apply(GroundOre.ToOreType(ore), _drillRunController.GetStoredAmount(ore));
            save.SetGroundOre(ore, save.GetGroundOre(ore) + amount);
        }

        // 퀘스트 활성화 판단용 최고 도달 깊이 · 구간 기록 (게임 세션)
        CGameSessionHolder.ReportRunDepth((float)result.HighestDepth);

        save.CaptureRelics();
        save.progress = _drillRunController.CreateProgressData();
        save.hasProgress = true;
        save.lastSettledRunId = runId;

        if (result.IsEnding)
        {
            save.SetPendingEnding(runId);
        }

        SaveManager.Instance.Save();
    }
}
