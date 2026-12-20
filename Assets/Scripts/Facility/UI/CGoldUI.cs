using UnityEngine;
using TMPro;
using Unity.VisualScripting;
using UnityEngine.UI;

public class CGoldUI : MonoBehaviour
{
    public static CGoldUI Instance { get; private set; }

    #region 인스펙터

    [Header("UI")]
    [SerializeField] private TMP_Text _currentGold;
    [SerializeField] private Button _earnGold;

    [Header("골드 매니저")]
	[SerializeField] private CGoldManager _goldManager;

    [Header("테스트용")]
    [SerializeField] private int _earnGoldAmount;

    #endregion

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        _earnGold.onClick.AddListener(EarnGold);

        Refresh();
    }

    public void Refresh()
	{
        if (_currentGold == null || _goldManager == null)
        {
            return;
        }
        _currentGold.text = $"{_goldManager.GetGold()}G";
    }

    private void EarnGold()
    {
        _goldManager.EarnGold(_earnGoldAmount);

        Refresh();
    }
}
