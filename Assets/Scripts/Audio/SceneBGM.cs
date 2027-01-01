using UnityEngine;

/// <summary>SJY : 씬 진입 시 배경 음악 재생</summary>
public class SceneBGM : MonoBehaviour
{
    [SerializeField] private AudioClip _bgmClip;
    [SerializeField, Range(0f, 1f)] private float _volume = 0.4f;
    [SerializeField] private bool _loop = true;

    private void Start()
    {
        PlayBGM();
    }

    /// <summary>SJY : 씬 배경 음악 재생</summary>
    private void PlayBGM()
    {
        AudioManager.Instance.StopLoopSFX();
        AudioManager.Instance.PlayBGM(_bgmClip, _volume, _loop);
    }
}