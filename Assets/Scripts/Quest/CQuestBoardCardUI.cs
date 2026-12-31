using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// BSU : 퀘스트 보드 스크롤 리스트용 올인원 카드 UI
/// </summary>
public class CQuestBoardCardUI : MonoBehaviour
{
    [Header("텍스트")]
    [SerializeField] private TMP_Text _titleText;
    [SerializeField] private TMP_Text _descText;
    [SerializeField] private TMP_Text _requirementText;
    [SerializeField] private TMP_Text _rewardText;

    [Header("광물 아이콘")]
    [SerializeField] private TMP_SpriteAsset _oreSpriteAsset;

    [Header("제출 버튼")]
    [SerializeField] private Button _submitButton;
    [SerializeField] private TMP_Text _submitButtonLabel;

    public void Bind(
        CQuestDataSO quest,
        EQuestState state,
        bool canSubmit,
        int currentOreCount,
        int requiredOreCount,
        Action<CQuestDataSO> onSubmit)
    {
        if (quest == null)
        {
            return;
        }

        if (_titleText != null)
        {
            _titleText.text = quest.Title;
        }

        if (_descText != null)
        {
            _descText.text = quest.Description;
        }

        if (_requirementText != null)
        {
            _requirementText.richText = true;
            _requirementText.text = BuildRequirementSummary(quest.RequiredOres, currentOreCount, requiredOreCount);
        }

        if (_rewardText != null)
        {
            _rewardText.text = BuildRewardSummary(quest.Rewards);
        }

        if (_submitButton != null)
        {
            _submitButton.onClick.RemoveAllListeners();
            _submitButton.interactable = canSubmit;

            if (canSubmit && onSubmit != null)
            {
                CQuestDataSO captured = quest;
                _submitButton.onClick.AddListener(delegate ()
                {
                    onSubmit(captured);
                });
            }
        }

        if (_submitButtonLabel != null)
        {
            switch (state)
            {
                case EQuestState.Completed:
                    _submitButtonLabel.text = "완료됨";
                    break;
                case EQuestState.Active:
                    if (canSubmit)
                    {
                        _submitButtonLabel.text = "제출하기";
                    }
                    else
                    {
                        _submitButtonLabel.text = "진행 중";
                    }
                    break;
                case EQuestState.Available:
                    _submitButtonLabel.text = "수락 필요";
                    break;
                default:
                    _submitButtonLabel.text = "잠김";
                    break;
            }
        }
    }

    /// <summary>SJY : 퀘스트 요구 광물 아이콘 및 수량 표시</summary>
    private string BuildRequirementSummary(
        IReadOnlyList<QuestOreRequirement> requirements,
        int currentOreCount,
        int requiredOreCount)
    {
        if (requirements == null || requirements.Count == 0)
        {
            if (requiredOreCount > 0)
            {
                return $"요구량: {currentOreCount} / {requiredOreCount}";
            }
            return "요구량: 없음";
        }

        StringBuilder sb = new StringBuilder("요구량: ");

        for (int i = 0; i < requirements.Count; i++)
        {
            if (i > 0)
            {
                sb.Append("  ");
            }

            QuestOreRequirement req = requirements[i];
            sb.Append($"<sprite=\"OreSpriteAsset\" name=\"{req.ore}\"> {DisplayFormat.Count(req.requiredCount)}개");
        }
        return sb.ToString();
    }

    private string GetOreDisplayName(EOre ore)
    {
        switch (ore.ToString())
        {
            case "Coal":
                return "석탄";
            case "Iron":
                return "철광석";
            case "Copper":
                return "구리광석";
            case "Gold":
                return "금광석";
            case "Abyssite":
                return "심연석";
            case "Diamond":
                return "다이아몬드";
            default:
                return ore.ToString();
        }
    }

    private string BuildRewardSummary(IReadOnlyList<QuestRewardEntry> rewards)
    {
        if (rewards == null || rewards.Count == 0)
        {
            return "보상: 없음";
        }

        StringBuilder sb = new StringBuilder("보상: ");
        for (int i = 0; i < rewards.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(", ");
            }

            QuestRewardEntry r = rewards[i];
            switch (r.rewardType)
            {
                case EQuestRewardType.Gold:
                    sb.Append($"{r.goldAmount}G");
                    break;
                case EQuestRewardType.UnlockSkill:
                    sb.Append($"스킬 해금({r.unlockId})");
                    break;
                case EQuestRewardType.UnlockPassive:
                    sb.Append($"패시브 해금({r.unlockId})");
                    break;
            }
        }
        return sb.ToString();
    }
}