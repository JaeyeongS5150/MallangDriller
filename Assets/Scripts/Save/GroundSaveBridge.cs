using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 지상 씬 저장 연결 (진입 시 저장 데이터 적용, 출격 직전 지상 상태 저장) · 지상 창고는 수량 제한 없음</summary>
public class GroundSaveBridge : MonoBehaviour
{
    [Header("시설 오브젝트")]
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;
    [SerializeField] private CGoldManager _goldManager;
    [SerializeField] private CRuntimeFacility_Storage _storage;

    private void OnEnable()
    {
        _facilityManager.OnFacilityChanged += HandleFacilityChanged;
    }

    private void OnDisable()
    {
        _facilityManager.OnFacilityChanged -= HandleFacilityChanged;
    }

    /// <summary>KYH : 시설 · UI 초기화(각 Start)가 끝난 다음 프레임에 저장 데이터 적용</summary>
    private IEnumerator Start()
    {
        yield return null;
        ApplySavedState();
    }

    /// <summary>KYH : 시설 레벨 → 골드 → 지상 창고 순서로 복원</summary>
    private void ApplySavedState()
    {
        GameSaveData save = SaveManager.Instance.Current;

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
    }

    /// <summary>KYH : 창고 강화는 굴착 적재 한도만 올리므로, 지상에서는 레벨 최대치를 덮어써 제한을 없앰</summary>
    private void HandleFacilityChanged(EFacility facility)
    {
        if (facility == EFacility.Storage)
        {
            SetUnlimitedCapacity();
        }
    }

    private void SetUnlimitedCapacity()
    {
        foreach (CStorage_Data data in _storage.GetStorageRuntimeData().Values)
        {
            data.SetMaximum(int.MaxValue);
        }
    }

    /// <summary>KYH : 출격 직전 - 현재 골드 · 시설 레벨 · 지상 창고를 저장 데이터에 옮기고 파일로 저장</summary>
    public void CaptureAndSave()
    {
        GameSaveData save = SaveManager.Instance.Current;

        save.gold = _goldManager.GetGold();

        foreach (EFacility facility in FacilityLevelSave.Facilities)
        {
            save.facilities.Set(facility, _facilityManager.GetFacilityLevel(facility));
        }

        foreach (EOre ore in GroundOre.StorageOres)
        {
            save.SetGroundOre(ore, _storage.GetOreAmount(ore));
        }

        SaveManager.Instance.Save();
    }
}
