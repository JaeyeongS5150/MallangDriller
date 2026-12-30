using System;
using MallangDriller.Drilling;
using UnityEngine;

/// <summary>KYH : 굴착 HUD 스킬 2종 입력 · 표시 (홀로그램 드론 · 정밀 탐지)</summary>
public class SkillBarView : MonoBehaviour
{
    [Header("스킬 버튼")]
    [SerializeField] private SkillButtonView _hologramButton;
    [SerializeField] private SkillButtonView _precisionButton;
    [SerializeField] private KeyCode _hologramKey = KeyCode.Alpha1;
    [SerializeField] private KeyCode _precisionKey = KeyCode.Alpha2;

    [Header("좌하단 패널")]
    [SerializeField] private GameObject _panelRoot;

    [Header("정밀 탐지 비용 · 재사용 대기")]
    [SerializeField, Min(0f)] private float _precisionFuelCost = 10f;
    [SerializeField, Min(0f)] private float _precisionCooldownSeconds = 30f;

    [Header("테스트 (두 스킬 모두 해금)")]
    [SerializeField] private bool _isUnlockAllForTest;

    private DrillRunController _drillRunController;
    private PrecisionDetection _precisionDetection;
    private Guid _cooldownRunId;
    private double _precisionReadyTime;

    /// <summary>KYH : 유물 · 퀘스트 · 테스트 중 하나로 해금됐는지</summary>
    private bool IsHologramUnlocked => _drillRunController != null
        && (IsTestUnlock || RelicUnlocks.IsUnlocked(ERelic.HologramDrone) || _drillRunController.HologramUnlocked);

    /// <summary>KYH : 정밀 탐지 오브젝트가 있고 유물 · 테스트로 해금됐는지</summary>
    private bool IsPrecisionUnlocked => _drillRunController != null && _precisionDetection != null
        && (IsTestUnlock || RelicUnlocks.IsUnlocked(ERelic.PrecisionDetection));

    // 테스트 해금은 에디터 · 개발 빌드에서만
    private bool IsTestUnlock => _isUnlockAllForTest && Debug.isDebugBuild;

    private void Awake()
    {
        // 프리팹이라 씬 오브젝트는 시작 시 찾아 둠
        _drillRunController = FindObjectOfType<DrillRunController>();
        _precisionDetection = FindObjectOfType<PrecisionDetection>();

        // 패널 활성 여부와 관계없이 구독
        RelicUnlocks.OnChanged += RefreshVisibility;

        if (_drillRunController != null)
        {
            _drillRunController.ProgressChanged += RefreshVisibility;
        }
    }

    private void Start()
    {
        RefreshVisibility();
    }

    private void OnDestroy()
    {
        RelicUnlocks.OnChanged -= RefreshVisibility;

        if (_drillRunController != null)
        {
            _drillRunController.ProgressChanged -= RefreshVisibility;
        }
    }

    private void OnEnable()
    {
        _hologramButton.OnClicked += TryActivateHologram;
        _precisionButton.OnClicked += TryActivatePrecision;
    }

    private void OnDisable()
    {
        _hologramButton.OnClicked -= TryActivateHologram;
        _precisionButton.OnClicked -= TryActivatePrecision;
    }

    /// <summary>KYH : 단축키 입력 · 버튼 상태 갱신</summary>
    private void Update()
    {
        if (_drillRunController == null)
        {
            return;
        }

        ResetCooldownOnNewRun();

        if (Input.GetKeyDown(_hologramKey))
        {
            TryActivateHologram();
        }

        if (Input.GetKeyDown(_precisionKey))
        {
            TryActivatePrecision();
        }

        RefreshButtons();
    }

    /// <summary>KYH : 해금된 스킬 버튼만 표시 (하나도 없으면 좌하단 패널째 숨김)</summary>
    private void RefreshVisibility()
    {
        bool isHologramUnlocked = IsHologramUnlocked;
        bool isPrecisionUnlocked = IsPrecisionUnlocked;

        SetActive(_hologramButton.gameObject, isHologramUnlocked);
        SetActive(_precisionButton.gameObject, isPrecisionUnlocked);
        SetActive(_panelRoot, isHologramUnlocked || isPrecisionUnlocked);
    }

    /// <summary>KYH : 상태가 바뀔 때만 켜고 끔</summary>
    private static void SetActive(GameObject target, bool isActive)
    {
        if (target != null && target.activeSelf != isActive)
        {
            target.SetActive(isActive);
        }
    }

    #region ==== 홀로그램 드론 ====

    private void TryActivateHologram()
    {
        if (IsHologramUnlocked)
        {
            _drillRunController.Run.TryActivateHologram(true);
        }
    }

    #endregion ==== 홀로그램 드론 ====

    #region ==== 정밀 탐지 ====

    /// <summary>KYH : 굴착 중 · 효과 없음 · 대기 끝 · 연료가 비용보다 많을 때만 발동하고 연료 차감 · 재사용 대기 시작</summary>
    private void TryActivatePrecision()
    {
        if (!CanActivatePrecision())
        {
            return;
        }

        _precisionDetection.Activate();

        if (!_precisionDetection.IsActive)
        {
            return;
        }

        DrillRun run = _drillRunController.Run;

        // 발동에 성공한 경우에만 연료 차감 (차감이 거절되면 발동 취소)
        if (!run.TrySpendFuel(_precisionFuelCost))
        {
            _precisionDetection.Deactivate();
            return;
        }

        _precisionReadyTime = run.Elapsed + _precisionCooldownSeconds;
    }

    private bool CanActivatePrecision()
    {
        if (!IsPrecisionUnlocked || _precisionDetection.IsActive)
        {
            return false;
        }

        DrillRun run = _drillRunController.Run;

        return run.State == DrillRunState.Drilling && GetPrecisionCooldownRemaining() <= 0f && run.Fuel > _precisionFuelCost;
    }

    private float GetPrecisionCooldownRemaining()
    {
        return Mathf.Max(0f, (float)(_precisionReadyTime - _drillRunController.Run.Elapsed));
    }

    /// <summary>KYH : 새 출격이 시작되면 정밀 탐지 재사용 대기 초기화</summary>
    private void ResetCooldownOnNewRun()
    {
        Guid runId = _drillRunController.Run.RunId;

        if (runId == _cooldownRunId)
        {
            return;
        }

        _cooldownRunId = runId;
        _precisionReadyTime = 0d;
    }

    #endregion ==== 정밀 탐지 ====

    /// <summary>KYH : 보이는 버튼만 상태 갱신</summary>
    private void RefreshButtons()
    {
        DrillRun run = _drillRunController.Run;

        if (_hologramButton.gameObject.activeSelf)
        {
            _hologramButton.SetState(
                run.CanActivateHologram(true),
                run.IsHologramActive ? (float)run.HologramRemaining : 0f,
                (float)run.HologramCooldownRemaining,
                (float)DrillRun.HologramCooldown);
        }

        if (_precisionButton.gameObject.activeSelf)
        {
            _precisionButton.SetState(
                CanActivatePrecision(),
                _precisionDetection.IsActive ? _precisionDetection.RemainingTime : 0f,
                GetPrecisionCooldownRemaining(),
                _precisionCooldownSeconds);
        }
    }
}
