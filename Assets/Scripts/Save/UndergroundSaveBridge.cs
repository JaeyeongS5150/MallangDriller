using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 저장 연결 (출격 전 저장 데이터 적용, 출격 결과 확정 시 지하 적재함 → 지상 창고 이전 후 저장)</summary>
public class UndergroundSaveBridge : MonoBehaviour
{
    [Header("DrillRunController")]
    [SerializeField] private DrillRunController _drillRunController;

    [Header("시설 오브젝트")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;

    [Header("테스트 (슬라임 동상 구현 전 보너스 정산 확인용)")]
    [SerializeField] private bool _isTestOreBonus;
    [SerializeField, Min(1f)] private float _testOreBonusMultiplier = 1.5f;

    private void OnEnable()
    {
        _drillRunController.RunEnded += HandleRunEnded;
    }

    private void OnDisable()
    {
        _drillRunController.RunEnded -= HandleRunEnded;
    }

    /// <summary>KYH :시설 레벨(드릴 속도 · 연료 · 드론 · 적재함 한도)과 굴착 진행 기록 복원</summary>
    public void ApplySavedState()
    {
        GameSaveData save = SaveManager.Instance.Current;

        FacilityLevelRestorer.Restore(_facilityManager, _costTable, _goldManager, save.facilities);

        if (save.hasProgress && !_drillRunController.TryRestoreProgress(save.progress))
        {
            Debug.LogWarning("굴착 진행 기록 복원 실패 (최고 깊이 · 해금 구역)");
        }

        if (_isTestOreBonus)
        {
            OreBonus.Set(true, _testOreBonusMultiplier);
        }
    }

    /// <summary>KYH : 출격 결과 확정(같은 출격은 한 번만)</summary>
    private void HandleRunEnded(DrillRunResult result)
    {
        GameSaveData save = SaveManager.Instance.Current;
        string runId = result.RunId.ToString();

        if (runId == save.lastSettledRunId)
        {
            return;
        }

        foreach (EOre ore in GroundOre.StorageOres)
        {
            int amount = OreBonus.Apply(_drillRunController.GetStoredAmount(ore));
            save.SetGroundOre(ore, save.GetGroundOre(ore) + amount);
        }

        save.progress = _drillRunController.CreateProgressData();
        save.hasProgress = true;
        save.lastSettledRunId = runId;

        SaveManager.Instance.Save();
    }
}
