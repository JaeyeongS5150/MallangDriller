using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CTest_UI : MonoBehaviour
{
    [SerializeField] private CGoldManager _goldManager;

    [Header("UI")]
    [SerializeField] private TMP_Text _goldAmount;
    [SerializeField] private Button _earnGoldButton;
    [SerializeField] private int _howMuch = 100;

    private void Awake()
    {
        RevealGold();

        _earnGoldButton.onClick.AddListener(OnClickEarnGold);
    }

    private void OnDestroy()
    {
        _earnGoldButton.onClick.RemoveListener(OnClickEarnGold);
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
}