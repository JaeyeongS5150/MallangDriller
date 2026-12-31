using MallangDriller.Drilling;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>KYH : 우상단 광물 슬롯 목록</summary>
public class OreSlotListView : MonoBehaviour
{
    /// <summary>KYH : 슬롯 하나의 광물 · 아이콘 · 임시 색</summary>
    [Serializable]
    private class OreSlotSetting
    {
        public OreType OreType;
        public Sprite Icon;
        public Color PlaceholderColor = Color.white;

        public OreSlotSetting()
        {
        }

        public OreSlotSetting(OreType oreType, Color placeholderColor)
        {
            OreType = oreType;
            PlaceholderColor = placeholderColor;
        }
    }

    [Header("슬롯 프리팹 · 부모")]
    [SerializeField] private OreSlotView _slotPrefab;
    [SerializeField] private Transform _slotRoot;

    [Header("굴착 컨트롤러")]
    [SerializeField] private DrillRunController _drillRunController;

    [Header("슬롯 (위에서부터 표시 순서)")]
    [SerializeField] private OreSlotSetting[] _slotSettings =
    {
        new OreSlotSetting(OreType.Copper, new Color(0.85f, 0.5f, 0.3f)),
        new OreSlotSetting(OreType.Iron, new Color(0.65f, 0.67f, 0.7f)),
        new OreSlotSetting(OreType.Gold, new Color(0.95f, 0.8f, 0.25f)),
        new OreSlotSetting(OreType.Diamond, new Color(0.55f, 0.9f, 0.95f)),
        new OreSlotSetting(OreType.Abyssite, new Color(0.45f, 0.3f, 0.7f)),
    };

    private readonly Dictionary<OreType, OreSlotView> _slots = new Dictionary<OreType, OreSlotView>();

    private void Awake()
    {
        BuildSlots();
    }

    private void OnEnable()
    {
        if (_drillRunController != null)
        {
            _drillRunController.RunRestored += RefreshMaxCounts;
            _drillRunController.DashFinished += RefreshMaxCounts;
        }

        RefreshMaxCounts();
    }

    private void OnDisable()
    {
        if (_drillRunController != null)
        {
            _drillRunController.RunRestored -= RefreshMaxCounts;
            _drillRunController.DashFinished -= RefreshMaxCounts;
        }
    }

    /// <summary>KYH : 해당 광물 수량 표시 (슬롯이 없는 광물은 무시)</summary>
    public void SetCount(OreType oreType, int count)
    {
        if (_slots.TryGetValue(oreType, out OreSlotView slot))
        {
            slot.SetCount(count);
        }
    }

    /// <summary>KYH : 해당 광물 슬롯 찾기</summary>
    public bool TryGetSlot(OreType oreType, out OreSlotView slot)
    {
        return _slots.TryGetValue(oreType, out slot);
    }

    /// <summary>KYH : 모든 슬롯 수량을 0으로 초기화</summary>
    public void ResetCounts()
    {
        foreach (OreSlotView slot in _slots.Values)
        {
            slot.SetCount(0);
        }

        RefreshMaxCounts();
    }

    /// <summary>SJY : 모든 광물의 최대 보관 수량 갱신</summary>
	public void RefreshMaxCounts()
    {
        if (_drillRunController == null || _drillRunController.Run.State == DrillRunState.Base)
        {
            return;
        }

        foreach (KeyValuePair<OreType, OreSlotView> pair in _slots)
        {
            EOre ore = GetStorageOre(pair.Key);
            int maxCount = _drillRunController.GetStoredMaximum(ore);

            pair.Value.SetMaxCount(maxCount);
        }
    }

    /// <summary>SJY : UI 광물 종류를 창고 광물 종류로 변환</summary>
    private static EOre GetStorageOre(OreType oreType)
    {
        return oreType switch
        {
            OreType.Copper => EOre.Copper,
            OreType.Iron => EOre.Iron,
            OreType.Gold => EOre.Gold,
            OreType.Diamond => EOre.Diamond,
            OreType.Abyssite => EOre.Abyssite,
            _ => EOre.None
        };
    }

    /// <summary>KYH : 설정 순서대로 슬롯 생성</summary>
    private void BuildSlots()
    {
        Transform root = _slotRoot != null ? _slotRoot : transform;

        foreach (OreSlotSetting setting in _slotSettings)
        {
            if (_slots.ContainsKey(setting.OreType))
            {
                Debug.LogWarning($"{setting.OreType} 슬롯 설정 중복");
                continue;
            }

            // 인스펙터에 아이콘을 따로 지정하지 않으면 광물 테이블의 스프라이트 사용
            Sprite icon = setting.Icon != null ? setting.Icon : OreCatalog.GetSprite(setting.OreType);

            OreSlotView slot = Instantiate(_slotPrefab, root);
            slot.Setup(setting.OreType, icon, setting.PlaceholderColor);

            _slots.Add(setting.OreType, slot);
        }
    }
}
