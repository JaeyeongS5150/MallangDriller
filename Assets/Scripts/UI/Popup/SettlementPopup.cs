using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 출격 결과 · 정산 팝업 (종료 사유 / 가동 시간 · 도달 · 최고 깊이 / 획득 광물 / 예상 수익)</summary>
public class SettlementPopup : PopupBase
{
    private const string BonusColor = "#7F7F7F";

    // 표시 순서 (석탄은 연료로 바로 쓰여 정산 대상이 아님)
    private static readonly OreType[] SettlementOres =
    {
        OreType.Copper,
        OreType.Iron,
        OreType.Gold,
        OreType.Diamond,
        OreType.AbyssStone
    };

    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _resultLabelText;
    [SerializeField] private TMP_Text _resultValueText;
    [SerializeField] private TMP_Text _totalText;
    [SerializeField] private Button _confirmButton;

    private Action _onConfirmed;

    /// <summary>KYH : 정산 중에는 ESC로 닫히지 않음 (확인 버튼으로만 진행)</summary>
    public override bool CanCloseWithEscape => false;

    private void Awake()
    {
        _confirmButton.onClick.AddListener(HandleConfirmClicked);
    }

    /// <summary>KYH : 출격 결과와 확인 시 실행할 동작 설정 (Open 후 호출)</summary>
    public void Setup(RunResult result, IReadOnlyDictionary<OreType, int> oreCounts, Action onConfirmed)
    {
        if (_titleText != null)
        {
            _titleText.text = GetEndReasonText(result.EndReason);
        }

        BuildResultText(result, oreCounts, out string labels, out string values);
        _resultLabelText.text = labels;
        _resultValueText.text = values;
        _totalText.text = $"예상 수익 : {CalculateExpectedGold(oreCounts).ToString("N0", CultureInfo.InvariantCulture)} G";

        _onConfirmed = onConfirmed;
        _confirmButton.interactable = true;
    }

    protected override void OnClose()
    {
        _onConfirmed = null;
    }

    /// <summary>KYH : 종료 사유 표시 문구</summary>
    private static string GetEndReasonText(RunEndReason reason)
    {
        switch (reason)
        {
            case RunEndReason.ManualReturn:
                return "수동 귀환";
            case RunEndReason.FuelEmpty:
                return "연료 소진";
            case RunEndReason.GoalReached:
                return "목표 깊이 도달";
            default:
                return reason.ToString();
        }
    }

    /// <summary>KYH : 항목 · 값 문구를 줄 단위로 나란히 생성 (광물은 보너스 포함 최종 수량, 보너스 해금 시 값 뒤에 작게 정산식 표시)</summary>
    private static void BuildResultText(RunResult result, IReadOnlyDictionary<OreType, int> oreCounts, out string labels, out string values)
    {
        StringBuilder labelBuilder = new StringBuilder();
        StringBuilder valueBuilder = new StringBuilder();

        void AddLine(string label, string value)
        {
            labelBuilder.AppendLine(label);
            valueBuilder.AppendLine(value);
        }

        AddLine("가동 시간", FormatPlayTime(result.PlayTimeSeconds));
        AddLine("도달 깊이", $"{FormatMeter(result.ReachedDepth)} m");
        AddLine("최고 기록", $"{FormatMeter(result.HighestDepth)} m{(result.IsNewRecord ? " (갱신!)" : string.Empty)}");
        AddLine(string.Empty, string.Empty);

        bool hasOre = false;

        foreach (OreType ore in SettlementOres)
        {
            int amount = GetAmount(oreCounts, ore);

            if (amount <= 0)
            {
                continue;
            }

            hasOre = true;

            int bonusAmount = OreBonus.Apply(ore, amount);
            float bonusMultiplier = OreBonus.GetMultiplier(ore);

            string value = $"{FormatCount(OreBonus.Apply(amount))}개";

            if (OreBonus.IsUnlocked && bonusMultiplier > 1f)
            {
                string multiplier = OreBonus.Multiplier.ToString("0.##", CultureInfo.InvariantCulture);
                value += $"  <size=70%><color={BonusColor}>({FormatCount(amount)} x {multiplier})</color></size>";
            }

            AddLine(OreCatalog.GetName(ore), value);
        }

        if (!hasOre)
        {
            AddLine("획득 광물", "없음");
        }

        labels = labelBuilder.ToString();
        values = valueBuilder.ToString();
    }

    /// <summary>KYH : 획득 광물(보너스 포함)을 모두 판매했을 때의 금액 - 교환소 판매 계산(기본가 x 판매 배율, 광물별 버림)과 동일</summary>
    private static long CalculateExpectedGold(IReadOnlyDictionary<OreType, int> oreCounts)
    {
        float saleRate = GetSaleRate();
        long total = 0;

        foreach (OreType ore in SettlementOres)
        {
            int amount = OreBonus.Apply(ore, GetAmount(oreCounts, ore));

            if (amount > 0)
            {
                total += Mathf.FloorToInt(OreCatalog.GetPrice(ore) * amount * saleRate);
            }
        }

        return total;
    }

    /// <summary>KYH : 교환소 레벨에 따른 판매 배율 (백세웅 님 교환소와 같은 식 : 교환소 수치 x 0.01 + 1)</summary>
    private static float GetSaleRate()
    {
        CFacilityManager facilityManager = FindObjectOfType<CFacilityManager>();

        if (facilityManager == null || facilityManager.Data == null)
        {
            return 1f;
        }

        return facilityManager.Data.ExchangeData * 0.01f + 1f;
    }

    private static int GetAmount(IReadOnlyDictionary<OreType, int> oreCounts, OreType ore)
    {
        return oreCounts != null && oreCounts.TryGetValue(ore, out int amount) ? amount : 0;
    }

    private static string FormatCount(int count)
    {
        return count.ToString("N0", CultureInfo.InvariantCulture);
    }

    private static string FormatMeter(double depth)
    {
        return ((long)Math.Max(0d, depth)).ToString("N0", CultureInfo.InvariantCulture);
    }

    /// <summary>KYH : 가동 시간을 분:초 (1시간 이상이면 시:분:초) 형식으로</summary>
    private static string FormatPlayTime(double seconds)
    {
        TimeSpan time = TimeSpan.FromSeconds(Math.Max(0d, seconds));

        return time.TotalHours >= 1d
            ? $"{(int)time.TotalHours}:{time.Minutes:00}:{time.Seconds:00}"
            : $"{time.Minutes:00}:{time.Seconds:00}";
    }

    /// <summary>KYH : 확인 - 버튼을 잠그고 팝업을 닫은 뒤 설정된 동작을 한 번만 실행</summary>
    private void HandleConfirmClicked()
    {
        Action onConfirmed = _onConfirmed;

        _confirmButton.interactable = false;
        Close();
        onConfirmed?.Invoke();
    }
}
