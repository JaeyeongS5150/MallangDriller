using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 저장 연결 (저장 데이터 적용 · 출격 결과를 지상 창고 · 엔딩 대기 기록에 반영)</summary>
public class UndergroundSaveBridge : MonoBehaviour
{
    [Header("굴착 컨트롤러")]
    [SerializeField] private DrillRunController _drillRunController;

    [Header("시설 · 골드")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;

    private void OnEnable()
    {
        _drillRunController.RunEnded += HandleRunEnded;
    }

    private void OnDisable()
    {
        _drillRunController.RunEnded -= HandleRunEnded;
    }

    /// <summary>KYH : 시설 레벨 (드릴 속도 · 연료 · 드론 · 적재함 한도) · 굴착 진행 기록 · 유물 해금 · 동상 보너스 복원</summary>
    public void ApplySavedState()
    {
        GameSaveData save = SaveManager.Instance.Current;

        FacilityLevelRestorer.Restore(_facilityManager, _costTable, _goldManager, save.facilities);

        if (save.hasProgress && !_drillRunController.TryRestoreProgress(save.progress))
        {
            Debug.LogWarning("굴착 진행 기록 복원 실패 (최고 깊이 · 해금 구역)");
        }

        save.RestoreRelics();
        save.RestoreOreBonus();
    }

    /// <summary>KYH : 출격 결과 확정 (같은 출격은 한 번만)</summary>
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
