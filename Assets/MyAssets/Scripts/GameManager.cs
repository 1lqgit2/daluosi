using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using Random = UnityEngine.Random;
using Imphenzia;

public class GameManager : MonoBehaviour
{
    public GameObject retryPanel, winPanel, startPanel, commingSoonPanel;
    public Text levelText;
    private bool isWin, isRetry;
    private int levelNo;
    public int skipLevelCoinAmount;
    [Tooltip("看激励视频领金币的数量，与开始页按钮上的 +150 对应")]
    public int rewardVideoCoinAmount = 150;

    [Tooltip("点重开/重试时先过一遍插屏广告。不想在 Reload 弹广告就取消勾选")]
    public bool showInterstitialOnReload = true;
    public Animator toastAnim;
    public List<GameObject> levelPrefabs;
    public List<Gradient> bgColors;
    public List<Vector3> levelPrefabsSpawnPos;

    void Awake()
    {
        Time.timeScale = 1;
        Application.targetFrameRate = 60;

        FindFirstObjectByType<GradientSkyCamera>().gradient = bgColors[Random.Range(0, bgColors.Count)];

        levelNo = PlayerPrefs.GetInt("Level", 0);
        SpawnLevelPrefab(levelNo);

        levelNo++;
        levelText.text = "第 " + levelNo.ToString() + " 关";
    }

    private void SpawnLevelPrefab(int lvlNo)
    {
        Instantiate(levelPrefabs[lvlNo], levelPrefabsSpawnPos[levelNo], Quaternion.identity);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            Time.timeScale = 1;
        }

        if (Input.GetKeyDown(KeyCode.P))
        {
            PlayerPrefs.DeleteAll();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            SceneManager.LoadScene(0);
        }

        if (Input.GetKeyDown(KeyCode.N))
        {
            Next();
        }

        if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            Touch touch = Input.GetTouch(0);
            Ray ray = Camera.main.ScreenPointToRay(touch.position);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                Debug.Log("Hit: " + hit.collider.gameObject.name);

                // Perform actions on the hit object
                if (hit.collider.GetComponent<MouseDown>())
                {
                    hit.collider.GetComponent<MouseDown>().MouseDownRay();
                }
            }
        }
    }

    public void Retry()
    {
        if (isWin)
            return;

        isRetry = true;
        Invoke(nameof(InvokeRetryGame), .5f);
    }

    private void InvokeRetryGame()
    {
        AudioManager.Instance.Play("Retry");
        retryPanel.SetActive(true);
        retryPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
    }

    public void Reload()
    {
        PlayClickSound();

        // 先放插屏，等它真正关掉（或确认这次放不出来）再重载场景：
        // 原来的写法是 Show 完立刻 LoadScene，广告还盖在屏幕上时新一局已经在跑了，
        // 玩家看完广告回来往往已经"输"了。
        if (showInterstitialOnReload)
        {
            ShowInterstitialThen(() => SceneManager.LoadScene(0));
        }
        else
        {
            SceneManager.LoadScene(0);
        }
    }

    public void StartGame()
    {
        PlayClickSound();
        startPanel.SetActive(false);
    }

    public void Win()
    {
        Debug.Log("Win");
        if (isRetry)
            return;

        isWin = true;
        Invoke(nameof(InvokeWinGame), 1);
        Debug.Log("Win 2");
    }

    private void InvokeWinGame()
    {
        AudioManager.Instance.Play("Win");

        if (levelNo < 65)
        {
            winPanel.SetActive(true);
            winPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
        }
        else
        {
            commingSoonPanel.SetActive(true);
            commingSoonPanel.transform.DOScale(new Vector3(1, 1, 1), .5f);
        }
    }

    public void Next()
    {
        PlayClickSound();
        ShowInterstitialThen(GoToNextLevel);
    }

    /// <summary>
    /// 统一入口：先放插屏，插屏关闭（或本次没放出来）后再执行 next。
    /// AdsManager 缺失时直接执行 next，避免广告把游戏流程卡死。
    /// </summary>
    private void ShowInterstitialThen(Action next)
    {
        if (AdsManager.Instance == null || !AdsManager.Instance.enableAds)
        {
            next();
            return;
        }

        AdsManager.Instance.ShowInterstitialAd(next);
    }

    /// <summary>
    /// 真正的"进下一关"：清螺丝盒解锁记录、关卡号 +1、重载场景。
    /// 单独拆出来，是为了让 SkipLevel 跳过时不用再走一次 Next()（那会多弹一次插屏）。
    /// </summary>
    private void GoToNextLevel()
    {
        // Reset Unlocked Screw Boxes
        PlayerPrefs.DeleteKey("Box" + 0);
        PlayerPrefs.DeleteKey("Box" + 1);

        PlayerPrefs.SetInt("Level", levelNo);
        SceneManager.LoadScene(0);
    }

    public void ResetGame()
    {
        PlayerPrefs.DeleteAll();
        SceneManager.LoadScene(0);
    }

    /// <summary>
    /// 开始页「看广告得金币」（jiliBtn 上显示 +150）。
    /// 先弹 AdConfirm 确认框，确认后播抖音激励视频，看完才加金币。
    /// </summary>
    public void ShowRewardVideo()
    {
        if (AdsManager.Instance == null)
        {
            Debug.LogWarning("[广告] AdsManager 不可用，无法播放激励视频");
            return;
        }

        // 走 AdsManager 的确认框入口：奖励数量与按钮上的 +150 对齐
        AdsManager.Instance.ShowCoinRewardAd(rewardVideoCoinAmount);
    }

    public void SkipLevel()
    {
        CoinsManager coinsManager = FindFirstObjectByType<CoinsManager>();
        if (coinsManager == null)
        {
            return;
        }

        // 金币不够就不该放广告：原先是先弹插屏再判断，玩家看完广告却没跳过，白看一次
        if (coinsManager.collectedCoins < skipLevelCoinAmount)
        {
            PlayClickSound();
            toastAnim.SetTrigger("Toast");
            return;
        }

        coinsManager.LessCoins(skipLevelCoinAmount);
        AudioManager.Instance.Play("Buy");

        // 扣币成功后直接进下一关；插屏在「进关之后」这一步放（只放这一次）
        ShowInterstitialThen(GoToNextLevel);
    }

    public void PlayClickSound()
    {
        AudioManager.Instance.Play("Click");
    }
}
