using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CTest_UI : MonoBehaviour
{
    [SerializeField] private CGoldManager _goldManager;
    [SerializeField] private CFacilityManager _facilityManager;
    [SerializeField] private CFacility_UpgradeCostTable _costTable;

    [Header("Gold")]
    [SerializeField] private TMP_Text _goldAmount;
    [SerializeField] private Button _earnGoldButton;
    [SerializeField] private int _howMuch = 100;

    [Header("Upgrade")]
    [SerializeField] private TMP_Text _drillCost;
    [SerializeField] private Button _drillUpgrade;

    [SerializeField] private TMP_Text _fuelTankCost;
    [SerializeField] private Button _fuelTankUpgrade;

    [SerializeField] private TMP_Text _droneCost;
    [SerializeField] private Button _droneUpgrade;

    [SerializeField] private TMP_Text _storageCost;
    [SerializeField] private Button _storageUpgrade;

    [SerializeField] private TMP_Text _exchangeCost;
    [SerializeField] private Button _exchangeUpgrade;

    private void Start()
    {
        RevealGold();
        RevealDrillCost();
        RevealFuelTankCost();
        RevealStorageCost();
        RevealDroneCost();
        RevealExchangeCost();

        _earnGoldButton.onClick.AddListener(OnClickEarnGold);

        _drillUpgrade.onClick.AddListener(OnClickUpgradeDrill);
        _fuelTankUpgrade.onClick.AddListener(OnClickUpgradeFuelTank);
        _storageUpgrade.onClick.AddListener(OnClickUpgradeStorage);
        _droneUpgrade.onClick.AddListener(OnClickUpgradeDrone);
        _exchangeUpgrade.onClick.AddListener(OnClickUpgradeExchange);
    }

    private void OnDestroy()
    {
        _earnGoldButton.onClick.RemoveListener(OnClickEarnGold);

        _drillUpgrade.onClick.RemoveListener(OnClickUpgradeDrill);
        _fuelTankUpgrade.onClick.RemoveListener(OnClickUpgradeFuelTank);
        _storageUpgrade.onClick.RemoveListener(OnClickUpgradeStorage);
        _droneUpgrade.onClick.RemoveListener(OnClickUpgradeDrone);
        _exchangeUpgrade.onClick.RemoveListener(OnClickUpgradeExchange);
    }

    private void OnClickEarnGold()
    {
        Debug.Log($"+{_howMuch}G");

        _goldManager.EarnGold(_howMuch);

        RevealGold();
    }

    private void RevealGold()
    {
        _goldAmount.text = $"{_goldManager.GetGold()}G";
    }

    private void RevealDrillCost()
    {
        _drillCost.text = $"{_costTable.GetUpgradeCost(EFacility.Drill)}G";
    }

    private void RevealFuelTankCost()
    {
        _fuelTankCost.text = $"{_costTable.GetUpgradeCost(EFacility.FuelTank)}G";
    }

    private void RevealStorageCost()
    {
        _storageCost.text = $"{_costTable.GetUpgradeCost(EFacility.Storage)}G";
    }

    private void RevealDroneCost()
    {
        _droneCost.text = $"{_costTable.GetUpgradeCost(EFacility.Drone)}G";
    }

    private void RevealExchangeCost()
    {
        _exchangeCost.text = $"{_costTable.GetUpgradeCost(EFacility.Exchnage)}G";
    }

    private void OnClickUpgradeDrill()
    {
        _facilityManager.FacilityLevelUp(EFacility.Drill);
        RevealDrillCost();
        RevealGold();
    }

    private void OnClickUpgradeFuelTank()
    {
        _facilityManager.FacilityLevelUp(EFacility.FuelTank);
        RevealFuelTankCost();
        RevealGold();
    }

    private void OnClickUpgradeStorage()
    {
        _facilityManager.FacilityLevelUp(EFacility.Storage);
        RevealStorageCost();
        RevealGold();
    }

    private void OnClickUpgradeDrone()
    {
        _facilityManager.FacilityLevelUp(EFacility.Drone);
        RevealDroneCost();
        RevealGold();
    }

    private void OnClickUpgradeExchange()
    {
        _facilityManager.FacilityLevelUp(EFacility.Exchnage);
        RevealExchangeCost();
        RevealGold();
    }
}