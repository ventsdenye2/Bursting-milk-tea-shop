using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;
using System;
using System.Collections;
using System.IO;
using TMPro;
using UnityEngine.SceneManagement;

public class MiniGameAudio : MonoBehaviour
{
    [Header("Audio Sources（放在 Canvas 下）")]
    [SerializeField] private AudioSource bgmSource;   // BGM 独立音轨（Loop）
    [SerializeField] private AudioSource sfxSource;   // 音效独立音轨（非 Loop）

    [Header("Clips")]
    [SerializeField] public AudioClip bgmClip;
    [SerializeField] public AudioClip errorClip;     // 违规操作时提示音
    [SerializeField] public AudioClip tenSecondClip;     // 倒计时10秒提示音
    [SerializeField] public AudioClip getSTHClip;   // 确认操作音效

    public static MiniGameAudio Instance { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        Debug.Log("MiniGameAudio initialized. bgmSource: " + (bgmSource != null ? "Assigned" : "Null") + ", bgmClip: " + (bgmClip != null ? bgmClip.name : "Null"));
    }

    private void Start()
    {
        Debug.Log("Starting BGM playback...");
        PlayBGM();
    }

    public void PlayBGM()
    {
        if (bgmSource == null || bgmClip == null)
        {
            Debug.LogWarning("BGM Source or Clip is missing!");
            return;
        }
        bgmSource.loop = true;
        bgmSource.volume = 1.0f; // 确保音量设置为最大值
        bgmSource.pitch = 1.0f; // 强制设置播放速度为正常
        Debug.Log("BGM pitch set to: " + bgmSource.pitch);
        if (!bgmSource.isPlaying)
        {
            bgmSource.clip = bgmClip;
            bgmSource.Play();
            Debug.Log("BGM started playing: " + bgmClip.name + ", Volume: " + bgmSource.volume);
        }
        else
        {
            Debug.Log("BGM is already playing: " + bgmClip.name + ", Volume: " + bgmSource.volume);
        }
    }

    public void PlaySFX(AudioClip clip)
    {
        if (sfxSource == null || clip == null) return;
        sfxSource.PlayOneShot(clip);
    }

    public void PlayError()
    {
        PlaySFX(errorClip);
    }

    public void PlaytenScecondWarning()
    {
        PlaySFX(tenSecondClip);
    }

    public void PlaySFXgetSTHClip()
    {
        PlaySFX(getSTHClip);
    }
}
