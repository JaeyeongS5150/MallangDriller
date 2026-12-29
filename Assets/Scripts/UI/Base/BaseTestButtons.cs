using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 지상씬 테스트 버튼 (창고에 광물 5종 채우기 · 유물 모두 해금)</summary>
public class BaseTestButtons : MonoBehaviour
{
    [Header("테스트 버튼")]
    [SerializeField] private Button _fillOreButton;
    [SerializeField] private Button _unlockRelicsButton;

    [Header("광물 채우기")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField, Min(1)] private int _fillAmount = 10;

    private void OnEnable()
    {
        _fillOreButton.onClick.AddListener(HandleFillOreClicked);
        _unlockRelicsButton.onClick.AddListener(HandleUnlockRelicsClicked);
    }

    private void OnDisable()
    {
        _fillOreButton.onClick.RemoveListener(HandleFillOreClicked);
        _unlockRelicsButton.onClick.RemoveListener(HandleUnlockRelicsClicked);
    }

    /// <summary>KYH : 광물마다 정한 수량만큼 추가 (창고가 가득 차면 그 광물은 멈춤)</summary>
    private void HandleFillOreClicked()
    {
        foreach (EOre ore in GroundOre.StorageOres)
        {
            for (int i = 0; i < _fillAmount; i++)
            {
                if (!_storage.AddOre(ore))
                {
                    break;
                }
            }
        }
    }

    /// <summary>KYH : 모든 유물 해금</summary>
    private void HandleUnlockRelicsClicked()
    {
        foreach (ERelic relic in RelicUnlocks.All)
        {
            RelicUnlocks.TryUnlock(relic);
        }
    }
}
