using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 굴착 씬 흐름 관리 (수동 귀환 확인 → 출격 종료 → 정산 → 기지 / 엔딩 전환)</summary>
public class GameScene : MonoBehaviour
{
    private const string ReturnConfirmMessage = "굴착을 멈추고 귀환할까요?";
    private const string LoadFailMessage = "다음 화면으로 이동하지 못해 타이틀로 돌아왔어요";

    [Header("HUD · 데이터 창구")]
    [SerializeField] private GameHUD _gameHUD;
    [SerializeField] private MiningDataSource _dataSource;

    [Header("전환할 씬")]
    [SerializeField] private string _baseSceneName;
    [SerializeField] private string _endingSceneName;
    [SerializeField] private float _fadeDuration = 0.5f;

    // 이번 출격에서 창고가 가득 차 버린 광물별 수량 (석탄 제외)
    private readonly Dictionary<OreType, int> _discardedCounts = new Dictionary<OreType, int>();

    private string _settledRunId;
    private bool _isLeaving;

    private void OnEnable()
    {
        _gameHUD.OnReturnClicked += HandleReturnClicked;
        _dataSource.OnRunStarted += HandleRunStarted;
        _dataSource.OnOreGained += HandleOreGained;
        _dataSource.OnRunEnded += HandleRunEnded;
        _dataSource.OnResultRestored += HandleRunEnded;
    }

    private void OnDisable()
    {
        _gameHUD.OnReturnClicked -= HandleReturnClicked;
        _dataSource.OnRunStarted -= HandleRunStarted;
        _dataSource.OnOreGained -= HandleOreGained;
        _dataSource.OnRunEnded -= HandleRunEnded;
        _dataSource.OnResultRestored -= HandleRunEnded;
    }

    #region ==== 귀환 ====

    /// <summary>KYH : 귀환 버튼 입력 시 확인 팝업 표시 (출격 중일 때만)</summary>
    private void HandleReturnClicked()
    {
        if (!_dataSource.IsRunning)
        {
            return;
        }

        // TODO KYH : 확인 팝업이 떠 있는 동안 굴착을 멈출지 팀 회의 후 결정
        ComfirmPopup popup = PopupManager.Instance.Open<ComfirmPopup>();

        if (popup != null)
        {
            popup.Setup(ReturnConfirmMessage, HandleReturnConfirmed);
        }
    }

    /// <summary>KYH : 귀환 확정 (입력을 잠그고 종료 요청)</summary>
    private void HandleReturnConfirmed()
    {
        if (!_dataSource.IsRunning)
        {
            return;
        }

        _gameHUD.SetInteractable(false);
        _dataSource.RequestReturn();
    }

    #endregion ==== 귀환 ====

    #region ==== 정산 ====

    private void HandleRunStarted()
    {
        _discardedCounts.Clear();
    }

    /// <summary>KYH : 창고 초과로 버린 광물 누적 (석탄은 연료로 쓰여 정산 대상 아님)</summary>
    private void HandleOreGained(OreGainResult gain)
    {
        if (gain.OverflowAmount <= 0 || gain.OreType == OreType.Coal)
        {
            return;
        }

        _discardedCounts.TryGetValue(gain.OreType, out int discarded);
        _discardedCounts[gain.OreType] = discarded + gain.OverflowAmount;
    }

    /// <summary>KYH : 출격 종료 결과 수신 : 같은 출격은 한 번만 정산</summary>
    private void HandleRunEnded(RunResult result)
    {
        if (result.RunId == _settledRunId)
        {
            return;
        }

        _settledRunId = result.RunId;
        _gameHUD.SetInteractable(false);

        // 열려 있는 팝업 (귀환 확인 등)을 닫고 결과를 띄움
        PopupManager.Instance.CloseAll();

        SettlementPopup popup = PopupManager.Instance.Open<SettlementPopup>();

        if (popup != null)
        {
            popup.Setup(result, _dataSource.OreCounts, () => HandleSettlementConfirmed(result), _discardedCounts);
        }
    }

    /// <summary>KYH : 정산 확인 (목표 깊이 도달은 엔딩 / 그 외는 기지로 한 번만 전환 · 실패하면 타이틀로)</summary>
    private void HandleSettlementConfirmed(RunResult result)
    {
        if (_isLeaving)
        {
            return;
        }

        string targetScene = result.EndReason == RunEndReason.GoalReached ? _endingSceneName : _baseSceneName;

        if (string.IsNullOrEmpty(targetScene))
        {
            Debug.LogWarning($"{result.EndReason} 이후 이동할 씬 이름 미설정 (GameScene Inspector)");
        }

        // 실패해도 타이틀로 이동하므로 다시 누를 수 없게 잠금
        _isLeaving = true;
        SceneFallback.TryLoadScene(targetScene, _fadeDuration, LoadFailMessage);
    }

    #endregion ==== 정산 ====
}
