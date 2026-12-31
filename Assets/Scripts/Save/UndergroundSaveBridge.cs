using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 씬 저장 연결 (저장 데이터 적용 · 굴착 중 일정 간격으로 진행 중 출격 저장 · 이어하기 복원 · 출격 결과를 지상 창고 · 엔딩 대기 기록에 반영)</summary>
public class UndergroundSaveBridge : MonoBehaviour
{
    [Header("굴착 컨트롤러")]
    [SerializeField] private DrillRunController _drillRunController;

    [Header("진행 중 출격 저장 간격 (초)")]
    [SerializeField, Min(1f)] private float _activeRunSaveSeconds = 5f;

    // 드론 보상 처리 중이라 저장하지 못했을 때 다시 시도하는 간격
    private const float RetrySeconds = 0.5f;

    private float _nextActiveRunSaveTime;

    private void OnEnable()
    {
        _drillRunController.RunEnded += HandleRunEnded;
    }

    private void OnDisable()
    {
        _drillRunController.RunEnded -= HandleRunEnded;
    }

    #region ==== 진행 중 출격 저장 · 복원 ====

    /// <summary>KYH : 굴착 중이면 일정 간격으로 진행 중 출격 저장</summary>
    private void Update()
    {
        if (!IsRunInProgress || Time.unscaledTime < _nextActiveRunSaveTime)
        {
            return;
        }

        _nextActiveRunSaveTime = Time.unscaledTime + (TrySaveActiveRun() ? _activeRunSaveSeconds : RetrySeconds);
    }

    /// <summary>KYH : 앱이 백그라운드로 갈 때 진행 중 출격 저장 (모바일은 종료 알림 없이 꺼질 수 있음)</summary>
    private void OnApplicationPause(bool isPaused)
    {
        if (isPaused && IsRunInProgress)
        {
            TrySaveActiveRun();
        }
    }

    private void OnApplicationQuit()
    {
        if (IsRunInProgress)
        {
            TrySaveActiveRun();
        }
    }

    /// <summary>KYH : 출격이 시작돼 아직 끝나지 않은 상태 (굴착 · 일시정지 · 스타트 대시)</summary>
    private bool IsRunInProgress => _drillRunController.Run.State != DrillRunState.Base && _drillRunController.Run.State != DrillRunState.Result;

    /// <summary>KYH : 진행 중 출격을 저장 데이터에 담아 저장 (드론 보상 처리 중이면 저장하지 않고 false)</summary>
    private bool TrySaveActiveRun()
    {
        DrillRunSaveData data = _drillRunController.CreateSaveData();

        if (data == null)
        {
            return false;
        }

        SaveManager.Instance.Current.SetActiveRun(data);
        SaveManager.Instance.Save();

        return true;
    }

    /// <summary>KYH : 저장된 진행 중 출격 이어서 진행 (실패하면 그 기록을 지우고 저장 · false)</summary>
    public bool TryRestoreActiveRun()
    {
        GameSaveData save = SaveManager.Instance.Current;

        if (save.TryGetActiveRun(out DrillRunSaveData data) && _drillRunController.TryRestoreRun(data))
        {
            _nextActiveRunSaveTime = Time.unscaledTime + _activeRunSaveSeconds;
            return true;
        }

        Debug.LogWarning("진행 중 출격 복원 실패 → 기록을 지우고 기지로 이동");
        save.ClearActiveRun();
        SaveManager.Instance.Save();

        return false;
    }

    #endregion ==== 진행 중 출격 저장 · 복원 ====

    #region ==== 저장 데이터 적용 · 출격 결과 반영 ====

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

    /// <summary>KYH : 출격 결과 확정 : 지상 창고 · 최고 도달 깊이 · 굴착 진행 · 엔딩 대기 기록 · 진행 중 출격 정리 후 저장 (같은 출격은 한 번만)</summary>
    private void HandleRunEnded(DrillRunResult result)
    {
        GameSaveData save = SaveManager.Instance.Current;
        string runId = result.RunId.ToString();

        // 끝난 출격은 이어하기 대상이 아님 (정산 중 종료해도 광물은 이미 지상 창고에 있어 기지에서 시작)
        save.ClearActiveRun();

        if (runId == save.lastSettledRunId)
        {
            SaveManager.Instance.Save();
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

    #endregion ==== 저장 데이터 적용 · 출격 결과 반영 ====
}
