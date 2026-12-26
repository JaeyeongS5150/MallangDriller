using System.Collections.Generic;
using UnityEngine;

/// <summary> SJY : 광물별 정산 보너스 배율 설정 관리 </summary>
public class SettlementBonusPopup : MonoBehaviour
{
    [SerializeField] private SettlementBonusSlot[] _oreSlots;

    private readonly Dictionary<OreType, int> _editingRates = new Dictionary<OreType, int>();

    public int TotalBonusRate => GetTotalBonusRate();

    private void OnEnable()
    {
        LoadBonusRates();
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    #region ==== 이벤트 ====

    /// <summary> SJY : 슬라이더 변경 이벤트 등록 </summary>
    private void SubscribeEvents()
    {
        foreach (SettlementBonusSlot slot in _oreSlots)
        {
            slot.OnBonusChanged += HandleBonusChanged;
        }
    }

    /// <summary> SJY : 슬라이더 변경 이벤트 해제 </summary>
    private void UnsubscribeEvents()
    {
        foreach (SettlementBonusSlot slot in _oreSlots)
        {
            slot.OnBonusChanged -= HandleBonusChanged;
        }
    }

    #endregion

    #region ==== 배율 관리 ====

    /// <summary> SJY : OreBonus에 저장된 광물별 배율 불러오기 </summary>
    private void LoadBonusRates()
    {
        _editingRates.Clear();

        foreach (SettlementBonusSlot slot in _oreSlots)
        {
            int rate = OreBonus.GetBonusRate(slot.OreType);
            rate = rate / SettlementBonusSlot.BonusStep * SettlementBonusSlot.BonusStep;

            _editingRates.Add(slot.OreType, rate);
            slot.SetBonusRate(rate);
        }
    }

    /// <summary> SJY : 전체 보너스 배율 합계 계산 </summary>
    private int GetTotalBonusRate()
    {
        int total = 0;

        foreach (int rate in _editingRates.Values)
        {
            total += rate;
        }

        return total;
    }

    /// <summary> SJY : 전체 배율이 100%를 초과하지 않도록 제한 </summary>
    private void HandleBonusChanged(SettlementBonusSlot slot, int rate)
    {
        if (!_editingRates.TryGetValue(slot.OreType, out int previousRate))
        {
            return;
        }

        int otherTotal = GetTotalBonusRate() - previousRate;
        int availableRate = OreBonus.MaxTotalBonus - otherTotal;

        rate = Mathf.Clamp(rate, 0, availableRate);
        rate = rate / SettlementBonusSlot.BonusStep * SettlementBonusSlot.BonusStep;

        _editingRates[slot.OreType] = rate;
        slot.SetBonusRate(rate);
    }

    /// <summary> SJY : 설정한 광물별 배율을 OreBonus에 반영 </summary>
    public bool ApplyBonusRates()
    {
        if (!OreBonus.TrySetBonusRates(_editingRates))
        {
            return false;
        }

        OreBonus.SetUnlocked(true);

        return true;
    }

    #endregion
}