using UnityEngine;
using UnityEngine.UI;

/// <summary>KYH : 지상씬 테스트 버튼 (창고에 광물 5종 채우기 · 정식 빌드에서는 테스트 패널을 숨김)</summary>
public class BaseTestButtons : MonoBehaviour
{
    [Header("테스트 패널 · 버튼")]
    [SerializeField] private GameObject _testPanel;
    [SerializeField] private Button _fillOreButton;

    [Header("광물 채우기")]
    [SerializeField] private CRuntimeFacility_Storage _storage;
    [SerializeField, Min(1)] private int _fillAmount = 10;

    private void Awake()
    {
        _testPanel.SetActive(false);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.F8))
        {
            _testPanel.SetActive(!_testPanel.activeSelf);
        }
    }

    private void OnEnable()
    {
        _fillOreButton.onClick.AddListener(HandleFillOreClicked);
    }

    private void OnDisable()
    {
        _fillOreButton.onClick.RemoveListener(HandleFillOreClicked);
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
}
