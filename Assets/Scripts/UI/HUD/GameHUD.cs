using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 굴착 씬 HUD : 데이터 창구 (MiningDataSource)의 값을 각 View에 전달하고 귀환 버튼 입력을 알림</summary>
public class GameHUD : MonoBehaviour
{
    private const string NextStratumName = "다음 구간";

    [Header("데이터 창구")]
    [SerializeField] private MiningDataSource _dataSource;

    [Header("표시 View")]
    [SerializeField] private DepthInfoView _depthInfoView;
    [SerializeField] private FuelGaugeView _fuelGaugeView;
    [SerializeField] private OreSlotListView _oreSlotListView;
    [SerializeField] private RecordAlertView _recordAlertView;
    [SerializeField] private OreGainEffectView _oreGainEffectView;
    [SerializeField] private Button _returnButton;

    private double _bestDepthAtRunStart;
    private bool _hasShownRecordAlert;

    #region ==== 이벤트 ====

    /// <summary>KYH : 귀환 버튼을 눌렀을 때</summary>
    public event Action OnReturnClicked;

    #endregion ==== 이벤트 ====

    private void Awake()
    {
        _returnButton.onClick.AddListener(HandleReturnClicked);
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Start()
    {
        RefreshAll();
    }

    /// <summary>KYH : 귀환 버튼 입력 허용 여부 설정</summary>
    public void SetInteractable(bool isInteractable)
    {
        _returnButton.interactable = isInteractable;
    }

    #region ==== 이벤트 구독 ====

    private void SubscribeEvents()
    {
        _dataSource.OnRunStarted += HandleRunRefreshed;
        _dataSource.OnRunRefreshed += HandleRunRefreshed;
        _dataSource.OnDepthChanged += HandleDepthChanged;
        _dataSource.OnHighestDepthChanged += HandleHighestDepthChanged;
        _dataSource.OnStratumChanged += HandleStratumChanged;
        _dataSource.OnFuelChanged += HandleFuelChanged;
        _dataSource.OnOreCountChanged += HandleOreCountChanged;
        _dataSource.OnOreGained += HandleOreGained;
    }

    private void UnsubscribeEvents()
    {
        _dataSource.OnRunStarted -= HandleRunRefreshed;
        _dataSource.OnRunRefreshed -= HandleRunRefreshed;
        _dataSource.OnDepthChanged -= HandleDepthChanged;
        _dataSource.OnHighestDepthChanged -= HandleHighestDepthChanged;
        _dataSource.OnStratumChanged -= HandleStratumChanged;
        _dataSource.OnFuelChanged -= HandleFuelChanged;
        _dataSource.OnOreCountChanged -= HandleOreCountChanged;
        _dataSource.OnOreGained -= HandleOreGained;
    }

    #endregion ==== 이벤트 구독 ====

    #region ==== 갱신 ====

    /// <summary>KYH : 현재 데이터로 HUD 전체 갱신</summary>
    private void RefreshAll()
    {
        HandleDepthChanged(_dataSource.CurrentDepth);
        _depthInfoView.SetHighestDepth(_dataSource.HighestDepth);
        HandleFuelChanged(_dataSource.CurrentFuel, _dataSource.MaxFuel);

        if (_dataSource.CurrentStratum != null)
        {
            HandleStratumChanged(_dataSource.CurrentStratum);
        }

        _oreSlotListView.ResetCounts();

        foreach (var pair in _dataSource.OreCounts)
        {
            _oreSlotListView.SetCount(pair.Key, pair.Value);
        }
    }

    /// <summary>LSH : 출격 시작 당시의 최고 깊이를 기준으로 같은 출격에서 기록 알림을 한 번만 표시</summary>
    private void HandleRunRefreshed()
    {
        _bestDepthAtRunStart = _dataSource.HighestDepthAtRunStart;
        _hasShownRecordAlert = _dataSource.HighestDepth > _bestDepthAtRunStart;
        SetInteractable(_dataSource.IsRunning);
        RefreshAll();
    }

    private void HandleDepthChanged(double depth)
    {
        _depthInfoView.SetCurrentDepth(depth);
        UpdateRemainingDistance(depth);
    }

    /// <summary>KYH : 최고 깊이 표시 · 출격 시작 시점의 기록을 처음 넘을 때 한 번만 알림 (첫 출격 0m 기록은 제외)</summary>
    private void HandleHighestDepthChanged(double highestDepth)
    {
        _depthInfoView.SetHighestDepth(highestDepth);

        if (_hasShownRecordAlert || _bestDepthAtRunStart <= 0d || highestDepth <= _bestDepthAtRunStart)
        {
            return;
        }

        _hasShownRecordAlert = true;

        if (_recordAlertView != null)
        {
            _recordAlertView.Show(highestDepth);
        }
    }

    private void HandleStratumChanged(StratumData stratumData)
    {
        _depthInfoView.SetStratumName(stratumData.StratumName);
    }

    private void HandleFuelChanged(double currentFuel, double maxFuel)
    {
        _fuelGaugeView.SetFuel(currentFuel, maxFuel);
    }

    private void HandleOreCountChanged(OreType oreType, int count)
    {
        _oreSlotListView.SetCount(oreType, count);
    }

    /// <summary>KYH : 광물 획득 연출 (아이콘 이동 · 증가량 · 초과 알림)</summary>
    private void HandleOreGained(OreGainResult gain)
    {
        if (_oreGainEffectView != null)
        {
            _oreGainEffectView.Play(gain, _dataSource.DroneTransform);
        }
    }

    #endregion ==== 갱신 ====

    #region ==== 다음 구간 ====

    /// <summary>KYH : 다음 구간까지 남은 거리 갱신 (마지막 구간이면 숨김)</summary>
    private void UpdateRemainingDistance(double depth)
    {
        if (TryGetNextStratumDepth(depth, out int nextStartDepth))
        {
            _depthInfoView.SetRemainingDistance(NextStratumName, nextStartDepth - depth);
            return;
        }

        _depthInfoView.HideRemainingDistance();
    }

    /// <summary>KYH : 현재 깊이보다 깊은 구간 중 가장 가까운 시작 깊이 찾기</summary>
    private bool TryGetNextStratumDepth(double depth, out int nextStartDepth)
    {
        nextStartDepth = int.MaxValue;

        if (_dataSource.StratumDatas == null)
        {
            return false;
        }

        foreach (StratumData stratumData in _dataSource.StratumDatas)
        {
            if (stratumData == null || stratumData.StartDepth <= depth)
            {
                continue;
            }

            nextStartDepth = Mathf.Min(nextStartDepth, stratumData.StartDepth);
        }

        return nextStartDepth != int.MaxValue;
    }

    #endregion ==== 다음 구간 ====

    private void HandleReturnClicked()
    {
        OnReturnClicked?.Invoke();
    }
}
