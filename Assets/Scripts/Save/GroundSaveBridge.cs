using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 지상 씬 저장 연결 (저장 데이터 적용 · 변경 시 자동 저장) · 지상 창고는 수량 제한 없음</summary>
public class GroundSaveBridge : MonoBehaviour
{
    [Header("시설 · 골드 · 창고")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;
    [SerializeField] private CRuntimeFacility_Storage _storage;

    [Header("자동 저장")]
    [SerializeField, Min(0.2f)] private float _autoSaveCheckSeconds = 1f;

    // 변경 비교용 값 묶음 : 골드 · 시설 레벨 5종 · 광물별 (수량 · 보너스 배분율) · 보너스 해금 · 유물 해금
    private static readonly int SnapshotLength = 1 + FacilityLevelSave.Facilities.Length + GroundOre.StorageOres.Length * 2 + 2;

    private readonly int[] _savedSnapshot = new int[SnapshotLength];
    private readonly int[] _currentSnapshot = new int[SnapshotLength];

    private SaveManager _saveManager;
    private bool _isRestored;
    private float _nextCheckTime;

    private void OnEnable()
    {
        _facilityManager.OnFacilityChanged += HandleFacilityChanged;
    }

    private void OnDisable()
    {
        _facilityManager.OnFacilityChanged -= HandleFacilityChanged;
    }

    /// <summary>KYH : 시설 · UI 초기화 (각 Start)가 끝난 다음 프레임에 저장 데이터 적용</summary>
    private IEnumerator Start()
    {
        _saveManager = SaveManager.Instance;

        yield return null;
        ApplySavedState();

        UpdateSavedSnapshot();
        _isRestored = true;
    }

    /// <summary>KYH : 일정 간격으로 지상 상태를 비교해 바뀌었으면 저장</summary>
    private void Update()
    {
        if (!_isRestored || Time.unscaledTime < _nextCheckTime)
        {
            return;
        }

        _nextCheckTime = Time.unscaledTime + _autoSaveCheckSeconds;

        if (HasChanged())
        {
            CaptureAndSave();
        }
    }

    /// <summary>KYH : 게임 종료 직전 마지막 상태 저장</summary>
    private void OnApplicationQuit()
    {
        if (_isRestored && HasChanged())
        {
            CaptureAndSave();
        }
    }

    #region ==== 복원 ====

    /// <summary>KYH : 시설 레벨 → 골드 → 지상 창고 → 유물 해금 → 동상 보너스 순서로 복원</summary>
    private void ApplySavedState()
    {
        GameSaveData save = _saveManager.Current;

        FacilityLevelRestorer.Restore(_facilityManager, _costTable, _goldManager, save.facilities);

        _goldManager.Initialize();
        _goldManager.EarnGold(save.gold);

        SetUnlimitedCapacity();

        Dictionary<EOre, CStorage_Data> storageData = _storage.GetStorageRuntimeData();

        foreach (EOre ore in GroundOre.StorageOres)
        {
            if (!storageData.TryGetValue(ore, out CStorage_Data data))
            {
                continue;
            }

            data.MakeZero();
            int count = save.GetGroundOre(ore);

            if (count > 0)
            {
                data.IncreaseCount(count);
            }
        }

        save.RestoreRelics();
        save.RestoreOreBonus();
    }

    /// <summary>KYH : 창고 강화는 굴착 적재 한도만 올리므로 지상에서는 레벨 최대치를 덮어써 제한을 없앰</summary>
    private void HandleFacilityChanged(EFacility facility)
    {
        if (facility == EFacility.Storage)
        {
            SetUnlimitedCapacity();
        }
    }

    /// <summary>KYH : 지상 창고 광물별 최대 수량을 int 최대값으로</summary>
    private void SetUnlimitedCapacity()
    {
        foreach (CStorage_Data data in _storage.GetStorageRuntimeData().Values)
        {
            data.SetMaximum(int.MaxValue);
        }
    }

    #endregion ==== 복원 ====

    #region ==== 저장 ====

    /// <summary>KYH : 현재 골드 · 시설 레벨 · 지상 창고 · 유물 해금 · 동상 보너스를 저장 데이터에 옮기고 파일로 저장</summary>
    public void CaptureAndSave()
    {
        if (_saveManager == null)
        {
            return;
        }

        GameSaveData save = _saveManager.Current;

        save.gold = _goldManager.GetGold();

        foreach (EFacility facility in FacilityLevelSave.Facilities)
        {
            save.facilities.Set(facility, _facilityManager.GetFacilityLevel(facility));
        }

        foreach (EOre ore in GroundOre.StorageOres)
        {
            save.SetGroundOre(ore, _storage.GetOreAmount(ore));
        }

        save.CaptureRelics();
        save.CaptureOreBonus();

        _saveManager.Save();
        UpdateSavedSnapshot();
    }

    #endregion ==== 저장 ====

    #region ==== 변경 비교 ====

    /// <summary>KYH : 마지막 저장 이후 저장 대상 값이 바뀌었는지 (미리 만든 배열로 비교)</summary>
    private bool HasChanged()
    {
        FillSnapshot(_currentSnapshot);

        for (int i = 0; i < SnapshotLength; i++)
        {
            if (_currentSnapshot[i] != _savedSnapshot[i])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>KYH : 현재 값을 마지막 저장 기준으로 기록</summary>
    private void UpdateSavedSnapshot()
    {
        FillSnapshot(_savedSnapshot);
    }

    /// <summary>KYH : 저장 대상 값을 배열에 순서대로 채움</summary>
    private void FillSnapshot(int[] snapshot)
    {
        int index = 0;
        snapshot[index++] = _goldManager.GetGold();

        foreach (EFacility facility in FacilityLevelSave.Facilities)
        {
            snapshot[index++] = _facilityManager.GetFacilityLevel(facility);
        }

        for (int i = 0; i < GroundOre.StorageOres.Length; i++)
        {
            snapshot[index++] = _storage.GetOreAmount(GroundOre.StorageOres[i]);
            snapshot[index++] = OreBonus.GetBonusRate(GroundOre.StorageOreTypes[i]);
        }

        snapshot[index++] = OreBonus.IsUnlocked ? 1 : 0;
        snapshot[index] = RelicUnlocks.ToMask();
    }

    #endregion ==== 변경 비교 ====
}
