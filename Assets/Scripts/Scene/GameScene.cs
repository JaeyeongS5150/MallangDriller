using UnityEngine;

/// <summary>KYH : 굴착 씬(MiningScene) 흐름 관리 (수동 귀환 확인 → 출격 종료 → 정산 → 기지 / 엔딩 전환)</summary>
public class GameScene : MonoBehaviour
{
    private const string ReturnConfirmMessage = "굴착을 멈추고 귀환할까요?";

    [Header("참조")]
    [SerializeField] private GameHUD _gameHUD;
    [SerializeField] private MiningDataSource _dataSource;

    [Header("연결할 씬 이름")]
    [SerializeField] private string _baseSceneName;
    [SerializeField] private string _endingSceneName;
    [SerializeField] private float _fadeDuration = 0.5f;

    private string _settledRunId;
    private bool _isLeaving;

    private void OnEnable()
    {
        _gameHUD.OnReturnClicked += HandleReturnClicked;
        _dataSource.OnRunEnded += HandleRunEnded;
        _dataSource.OnResultRestored += HandleRunEnded;
    }

    private void OnDisable()
    {
        _gameHUD.OnReturnClicked -= HandleReturnClicked;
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

    /// <summary>KYH : 출격 종료 결과 수신 - 같은 출격은 한 번만 정산</summary>
    private void HandleRunEnded(RunResult result)
    {
        if (result.RunId == _settledRunId)
        {
            return;
        }

        _settledRunId = result.RunId;
        _gameHUD.SetInteractable(false);

        // 귀환 확인 팝업이 떠 있는 중에 연료가 바닥난 경우 등 - 열린 팝업을 닫고 결과를 띄움
        PopupManager.Instance.CloseAll();

        SettlementPopup popup = PopupManager.Instance.Open<SettlementPopup>();

        if (popup != null)
        {
            popup.Setup(result, _dataSource.OreCounts, () => HandleSettlementConfirmed(result));
        }
    }

    /// <summary>KYH : 정산 확인 (목표 깊이 도달은 엔딩, 그 외는 기지로 한 번만 전환)</summary>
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
            return;
        }

        if (FadeUI.Instance.LoadScene(targetScene, _fadeDuration))
        {
            _isLeaving = true;
        }
    }

    #endregion ==== 정산 ====
}
