using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CGoldUI : MonoBehaviour
{
    public static CGoldUI Instance { get; private set; }

    [SerializeField] private TMP_Text _goldText;
    [SerializeField] private CGoldManager _goldManager;

    [Header("테스트용 골드 추가 (선택)")]
    [SerializeField] private Button _testAddGoldButton;
    [SerializeField] private int _testGoldAmount = 100;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (_goldManager == null)
        {
            _goldManager = FindObjectOfType<CGoldManager>();
        }

        if (_testAddGoldButton != null)
        {
            _testAddGoldButton.onClick.AddListener(OnClickTestAddGold);
        }
    }

    private void OnDestroy()
    {
        if (_testAddGoldButton != null)
        {
            _testAddGoldButton.onClick.RemoveListener(OnClickTestAddGold);
        }
    }

    private void OnEnable()
    {
        if (_goldManager == null)
        {
            _goldManager = FindObjectOfType<CGoldManager>();
        }

        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= HandleGoldChanged;
            _goldManager.OnGoldChanged += HandleGoldChanged;
            HandleGoldChanged(_goldManager.GetGold());
        }
    }

    private void OnDisable()
    {
        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= HandleGoldChanged;
        }
    }

    public void BindGoldManager(CGoldManager goldManager)
    {
        if (_goldManager != null)
        {
            _goldManager.OnGoldChanged -= HandleGoldChanged;
        }

        _goldManager = goldManager;

        if (isActiveAndEnabled && _goldManager != null)
        {
            _goldManager.OnGoldChanged += HandleGoldChanged;
            HandleGoldChanged(_goldManager.GetGold());
        }
    }

    private void OnClickTestAddGold()
    {
        if (_goldManager == null)
        {
            return;
        }

        _goldManager.EarnGold(_testGoldAmount);
    }

    private void HandleGoldChanged(int currentGold)
    {
        if (_goldText != null)
        {
            _goldText.text = $"{currentGold}G";
        }
    }
}