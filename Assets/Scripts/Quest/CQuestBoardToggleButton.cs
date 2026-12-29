using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BSU : 퀘스트 보드를 여닫는 HUD 버튼 전용 컴포넌트
/// </summary>
[RequireComponent(typeof(Button))]
public class CQuestBoardToggleButton : MonoBehaviour
{
    [Header("연결 대상")]
    [SerializeField] private CQuestBoardUI _questBoardUI;

    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();

        if (_questBoardUI == null)
        {
            _questBoardUI = FindObjectOfType<CQuestBoardUI>();
        }

        _button.onClick.AddListener(OnClickOpenButton);
    }

    private void OnDestroy()
    {
        if (_button != null)
        {
            _button.onClick.RemoveListener(OnClickOpenButton);
        }
    }

    private void OnClickOpenButton()
    {
        if (_questBoardUI != null)
        {
            _questBoardUI.ToggleBoard();
        }
    }
}