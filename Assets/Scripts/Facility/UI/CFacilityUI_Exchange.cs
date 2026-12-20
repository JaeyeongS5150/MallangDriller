using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CFacilityUI_Exchange : CFacilityUpgradeUI
{
	#region 인스펙터

	[Header("각 데이터와 연결")]
	[SerializeField] private CRuntimeFacility_Exchange _exchange;

    [Header("교환소의 업그레이드 비용")]
    [SerializeField] private TMP_Text _upgradeCost;

    [Header("교환소의 현재 판매율")]
	[SerializeField] private TMP_Text _saleRate;

    #endregion

    #region 내부변수

    #endregion

    public override void EnablePopup()
    {
        base.EnablePopup();

        _saleRate.text = $"현재 판매율 {_exchange.Data.ExchangeData}";
        _upgradeCost.text = $"업그레이드 : {_upgradeCostTable.GetUpgradeCost(EFacility.Exchange)}G";
    }
}
