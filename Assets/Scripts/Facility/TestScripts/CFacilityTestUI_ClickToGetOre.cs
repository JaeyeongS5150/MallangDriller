using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CDebugOreButtonPanelUI : MonoBehaviour
{
    [Serializable]
    private struct OreButtonEntry
    {
        public EOre ore;
        public Button button;
        public TMP_Text labelText;
    }

    [SerializeField] private CRuntimeFacility_Storage _storageRuntime;
    [SerializeField] private CFacilityUpgradeUI _upgradeUI;
    [SerializeField] private OreButtonEntry[] _entries;

    private const int GiveAmount = 1;

    private void Awake()
    {
        BindButtons();
    }

    /// <summary>
    /// BSU : 테스트용 광물 지급 버튼 이벤트 바인딩
    /// </summary>
    private void BindButtons()
    {
        if (_entries == null)
        {
            return;
        }

        for (int i = 0; i < _entries.Length; i++)
        {
            OreButtonEntry entry = _entries[i];

            if (entry.button == null || entry.ore == EOre.None)
            {
                continue;
            }

            EOre targetOre = entry.ore;

            if (entry.labelText != null)
            {
                entry.labelText.text = GetOreLabel(targetOre);
            }

            entry.button.onClick.RemoveAllListeners();
            entry.button.onClick.AddListener(() => GiveOre(targetOre));
        }
    }

    private void GiveOre(EOre ore)
    {
        if (_storageRuntime == null || ore == EOre.None)
        {
            return;
        }

        var map = _storageRuntime.GetStorageRuntimeData();

        if (map == null)
        {
            return;
        }

        CStorage_Data data = null;

        if (!map.TryGetValue(ore, out data) || data == null)
        {
            return;
        }

        data.IncreaseCount(GiveAmount);

        if (_upgradeUI != null)
        {
            _upgradeUI.Refresh();
        }
    }

    private string GetOreLabel(EOre ore)
    {
        switch (ore)
        {
            case EOre.Copper:
                return "구리";

            case EOre.Iron:
                return "철";

            case EOre.Gold:
                return "금";

            case EOre.Diamond:
                return "다이아몬드";

            case EOre.Abyssite:
                return "심연석";

            default:
                return ore.ToString();
        }
    }
}