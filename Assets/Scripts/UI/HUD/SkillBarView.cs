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

    [Header("정밀 탐지")]
    [SerializeField, Min(0f)] private float _precisionFuelCost = 10f;
    [SerializeField, Min(0f)] private float _precisionCooldownSeconds = 30f;

    // TODO KYH : 퀘스트 시스템이 생기면 해금 상태를 받아 SetPrecisionUnlocked로 반영
    [SerializeField] private bool _isPrecisionUnlocked;

    [Header("테스트 (두 스킬 모두 해금)")]
    [SerializeField] private bool _isUnlockAllForTest;

    private DrillRunController _drillRunController;
    private PrecisionDetection _precisionDetection;
    private Guid _cooldownRunId;
    private double _precisionReadyTime;

    private bool IsHologramUnlocked => _isUnlockAllForTest || (_drillRunController != null && _drillRunController.HologramUnlocked);
    private bool IsPrecisionUnlocked => _isUnlockAllForTest || _isPrecisionUnlocked;

    private void Awake()
    {
        // 프리팹이라 씬 오브젝트는 시작 시 찾아 둠
        _drillRunController = FindObjectOfType<DrillRunController>();
        _precisionDetection = FindObjectOfType<PrecisionDetection>();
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

    public void SetPrecisionUnlocked(bool isUnlocked)
    {
        _isPrecisionUnlocked = isUnlocked;
    }

    #region ==== 홀로그램 드론 ====

    private void TryActivateHologram()
    {
        if (_drillRunController != null)
        {
            _drillRunController.Run.TryActivateHologram(IsHologramUnlocked);
        }
    }

    #endregion ==== 홀로그램 드론 ====

    #region ==== 정밀 탐지 ====

    /// <summary>KYH : 굴착 중 · 효과 없음 · 대기 끝 · 연료가 비용보다 많을 때만 발동하고 재사용 대기 시작</summary>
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

        // TODO KYH : DrillRun에 연료 차감 공개 함수가 생기면 _precisionFuelCost만큼 차감
        _precisionReadyTime = _drillRunController.Run.Elapsed + _precisionCooldownSeconds;
    }

    private bool CanActivatePrecision()
    {
        if (_precisionDetection == null || !IsPrecisionUnlocked || _precisionDetection.IsActive)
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

    private void RefreshButtons()
    {
        DrillRun run = _drillRunController.Run;
        bool isHologramUnlocked = IsHologramUnlocked;

        _hologramButton.SetState(
            isHologramUnlocked,
            run.CanActivateHologram(isHologramUnlocked),
            run.IsHologramActive ? (float)run.HologramRemaining : 0f,
            (float)run.HologramCooldownRemaining,
            (float)DrillRun.HologramCooldown);

        bool hasPrecision = _precisionDetection != null;

        _precisionButton.SetState(
            hasPrecision && IsPrecisionUnlocked,
            CanActivatePrecision(),
            hasPrecision && _precisionDetection.IsActive ? _precisionDetection.RemainingTime : 0f,
            GetPrecisionCooldownRemaining(),
            _precisionCooldownSeconds);
    }
}
