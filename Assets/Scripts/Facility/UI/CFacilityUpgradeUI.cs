using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CFacilityUpgradeUI : CFacilityPopupUI
{
    #region 인스펙터

    [Header("Upgrade")]
    [SerializeField] protected Button _upgrade;

    [Header("텍스트")]
    [SerializeField] protected TMP_Text _upgradeCostText;
    [SerializeField] protected TMP_Text _facilityInformation;

    [Header("FacilityManager와 연동할 시설")]
    [SerializeField] protected CFacilityManager _facilityManager;
    [SerializeField] protected CFacility_UpgradeCostTable _upgradeCostTable;
    [SerializeField] protected EFacility _facility;

    #endregion

    #region 내부변수

    #endregion

    public override void EnablePopup()
    {
        base.EnablePopup();

        _upgrade.onClick.AddListener(FacilityUpgrade);

        SetUIData();
    }

    public override void DisablePopup()
    {
        base.DisablePopup();

        _upgrade.onClick.RemoveListener(FacilityUpgrade);
    }

    private void SetUIData()
    {
        _upgradeCostText.text = $"{_upgradeCostTable.GetUpgradeCost(_facility)}G";

        switch (_facility)
        {
            case EFacility.None:

                Debug.Log("팝업 UI : None");

                break;
            case EFacility.Drill:

                _facilityInformation.text = $"드릴 \n레벨 : {_facilityManager.GetFacilityLevel(_facility)} Lv \n드릴을 강화하면 드릴의 채굴 속도가 빨라집니다. \n현재 속도 : {_facilityManager.Data.DrillData}m/s";

                break;
            case EFacility.FuelTank:

                _facilityInformation.text = $"연료통 \n레벨 : {_facilityManager.GetFacilityLevel(_facility)} Lv \n연료통을 강화하면 연료 용량이 늘어납니다. \n현재 용량 : {_facilityManager.Data.FuelTankData}";

                break;
            case EFacility.Storage:

                _facilityInformation.text = $"창고 \n레벨 : {_facilityManager.GetFacilityLevel(_facility)} Lv \n창고를 강화하면 각 광물의 최대 보관 가능 수치가 늘어납니다. \n구리 : {_facilityManager.Data.StorageData[EOre.Copper]}개, 철 : {_facilityManager.Data.StorageData[EOre.Iron]}개, 금 : {_facilityManager.Data.StorageData[EOre.Gold]}개, \n다이아몬드 : {_facilityManager.Data.StorageData[EOre.Diamond]}개, 심연석 : {_facilityManager.Data.StorageData[EOre.Abyssite]}개";

                break;
            case EFacility.Drone:

                _facilityInformation.text = $"드론 \n레벨 : {_facilityManager.GetFacilityLevel(_facility)} Lv \n드론을 강화하면 드론의 탐지, 채굴 시간이 줄고 갯수가 늘어납니다. \n현재 갯수 : {_facilityManager.Data.DroneData.droneAmount}개, 탐지 시간 {_facilityManager.Data.DroneData.cooldown}초, 채굴 시간 {_facilityManager.Data.DroneData.miningTime}초";

                break;
            case EFacility.Exchange:

                _facilityInformation.text = $"교환소 \n레벨 : {_facilityManager.GetFacilityLevel(_facility)} Lv \n교환소를 강화하면 더 비싸게 팔 수 있습니다. \n현재 판매율 : {_facilityManager.Data.ExchangeData}%";

                break;
            default:

                Debug.Log("팝업 UI : default");

                break;
        }
    }

    protected void FacilityUpgrade()
    {
        _facilityManager.FacilityLevelUp(_facility);
        _upgradeCostTable.GetUpgradeCost(_facility);
        SetUIData();
        CGoldUI.Instance.Refresh();
    }
}
