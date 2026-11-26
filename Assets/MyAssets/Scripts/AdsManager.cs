using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 广告入口（只走抖音小游戏）。
///
/// 这里不再直接调用任何第三方广告 SDK，而是把请求转发给 AdSDK 里的
/// AdManager → TikTokPlatform 链路：
///
///     AdsManager（本类，游戏层调用点）
///         └─ AdManager（AdSDK/Scripts，平台选择 + TT.InitSDK）
///               └─ TikTokPlatform（TTRewardedVideoAd / TTInterstitialAd）
///
/// 对外 API（Instance / enableAds / ShowInterstitialAd / ShowRewardedAd /
/// LoadBannerAd / CreateBannerView / DestroyAd）保持不变，所以 GameManager、
/// ScrewBoxUnlockManager 等调用方无需修改。
/// </summary>
public class AdsManager : MonoBehaviour
{
    private static AdsManager instance;

    /// <summary>
    /// 全局广告入口。
    /// 用属性而不是裸静态字段：场景里没挂 AdsManager（或挂在未激活物体上）时自动补一个，
    /// 否则 ScrewBoxUnlockManager.OnMouseDown 这类调用点会直接
    /// NullReferenceException: Object reference not set to an instance of an object。
    /// </summary>
    public static AdsManager Instance
    {
        get
        {
            if (instance == null)
            {
                // 先找场景里已有的（包括未激活的），没有再运行时创建
                instance = FindFirstObjectByType<AdsManager>(FindObjectsInactive.Include);
            }

            if (instance == null)
            {
                var go = new GameObject("[AdsManager]");
                // AddComponent 会立刻执行 Awake，Awake 里会把 instance 补成自己
                instance = go.AddComponent<AdsManager>();
                Debug.Log("[广告] 场景中没有 AdsManager，已自动创建广告入口");
            }

            return instance;
        }
    }

    [Tooltip("总开关。关闭后所有广告请求都会被忽略（奖励也不会发放）")]
    public bool enableAds = true;

    [Header("抖音小游戏配置（留空则用 AdManager 里的默认值）")]
    [Tooltip("小游戏 AppID，仅用于 ECPM/转化回传埋点，不影响广告播放")]
    public string douyinAppId = "";

    [Tooltip("激励视频广告位，可填多个（每次随机取一个）。留空用 AdManager 默认广告位")]
    public List<string> rewardedVideoAdIds = new List<string>();

    [Tooltip("插屏广告位，可填多个（每次随机取一个）。留空用 AdManager 默认广告位")]
    public List<string> interstitialAdIds = new List<string>();

    [Tooltip("看激励视频领金币的数量，要和按钮上显示的数字一致（默认 150）")]
    public int rewardVideoCoins = 150;

    // 抖音广告链路
    private AdManager adManager;

    // 激励视频防连点：一次只允许播一个，回调里再放开
    private bool rewardedBusy;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // DontDestroyOnLoad 只对根物体生效：挂在 Canvas 子节点上时会静默失败，
        // 切场景后 Instance 变成「已销毁对象」，所以先挪到根节点。
        if (transform.parent != null)
        {
            transform.SetParent(null, true);
        }

        DontDestroyOnLoad(gameObject);

        // 提前把抖音平台准备好：场景里若有 AdManager 就复用，没有就自己建一个。
        // 放在 Awake 而不是第一次点广告时创建，是为了让 AdManager.Start() 里的
        // TT.InitSDK 与广告实例预创建尽早跑起来（插屏有"启动 15 秒内不可展示"的限制）。
        EnsureDouyinAdManager();
    }

    #region 初始化

    /// <summary>
    /// 保证 AdManager（抖音平台）存在并且锁定在抖音小游戏平台。
    /// </summary>
    private AdManager EnsureDouyinAdManager()
    {
        if (adManager != null)
        {
            return adManager;
        }

        adManager = AdManager.Instance;

        if (adManager == null)
        {
            var go = new GameObject("[DouyinAdManager]");
            adManager = go.AddComponent<AdManager>();

            // AddComponent 会立刻执行 AdManager.Awake（它自己会 DontDestroyOnLoad），
            // 但 Start 要到下一帧的 Start 阶段才跑，所以这里赋值一定能被 Start 读到。
            adManager.adPlatformType = AdPlatformType.TickTok;
            adManager.AppId = douyinAppId;
            adManager.videoAdIdList = rewardedVideoAdIds != null ? new List<string>(rewardedVideoAdIds) : new List<string>();
            adManager.interAdIdList = interstitialAdIds != null ? new List<string>(interstitialAdIds) : new List<string>();

            Debug.Log("[广告] 场景中没有 AdManager，已自动创建抖音广告平台实例");
        }
        else
        {
            // 场景里本来就配置了 AdManager：强制走抖音，忽略它 Inspector 里可能残留的其他平台选项
            adManager.adPlatformType = AdPlatformType.TickTok;
        }

        return adManager;
    }

    #endregion

    #region 插屏广告

    /// <summary>
    /// 播放插屏广告。
    /// 抖音侧限制：广告模块启动 15 秒内不展示、两次插屏间隔不少于 30 秒，
    /// 未加载完成时会自动跳过并重新加载，这些都由 TikTokPlatform 处理。
    /// </summary>
    /// <param name="onClosed">
    /// 插屏流程结束回调：广告被关闭、或本次根本没放出来（冷却中/未加载/失败）都会回调一次。
    /// 重开本关、进下一关这类"广告之后才能继续"的逻辑要挂在这里，不能再 Show 完立刻切场景。
    /// </param>
    public void ShowInterstitialAd(Action onClosed = null)
    {
        if (!enableAds)
        {
            onClosed?.Invoke();
            return;
        }

        var manager = EnsureDouyinAdManager();
        if (manager == null)
        {
            Debug.LogWarning("[广告] 抖音广告平台不可用，插屏广告已跳过");
            onClosed?.Invoke();
            return;
        }

        manager.ShowInterstitialAd(onClosed);
    }

    #endregion

    #region 激励视频

    /// <summary>
    /// 播放激励视频。
    /// 看完（ended == true）才发放奖励：传了 screwBoxUnlockManager 就解锁螺丝盒，否则发金币。
    /// </summary>
    /// <param name="screwBoxUnlockManager">为空表示"看视频领金币"，金币数量取 rewardVideoCoins</param>
    public void ShowRewardedAd(ScrewBoxUnlockManager screwBoxUnlockManager)
    {
        ShowRewardedAd(screwBoxUnlockManager, rewardVideoCoins);
    }

    /// <summary>
    /// 播放激励视频（指定金币奖励数量）。
    /// </summary>
    /// <param name="screwBoxUnlockManager">为空表示"看视频领金币"</param>
    /// <param name="coins">看完后发放的金币数量（仅当 screwBoxUnlockManager 为空时生效）</param>
    public void ShowRewardedAd(ScrewBoxUnlockManager screwBoxUnlockManager, int coins)
    {
        ShowRewardedAd(
            () =>
            {
                if (screwBoxUnlockManager != null)
                {
                    UnlockScrewBoxReward(screwBoxUnlockManager);
                }
                else
                {
                    GiveCoinsReward(coins);
                }
            },
            (error) => Debug.LogWarning($"[广告] 激励视频未完成，不发奖励：{error}"));
    }

    /// <summary>
    /// 带回调的激励视频（AdConfirm 这类弹窗 UI 用）。看完调 onSuccess，没看完/失败调 onFail，
    /// 两个回调都只会来一次，且都会先解除防连点锁。
    /// </summary>
    public void ShowRewardedAd(Action onSuccess, Action<string> onFail)
    {
        // 防连点：广告没关之前再点也只认一次，避免叠着弹两个激励视频、重复发奖
        if (rewardedBusy)
        {
            Debug.LogWarning("[广告] 激励视频正在播放中，已忽略本次重复请求");
            onFail?.Invoke("激励视频正在播放中");
            return;
        }

        if (!enableAds)
        {
            onFail?.Invoke("广告总开关已关闭");
            return;
        }

        var manager = EnsureDouyinAdManager();
        if (manager == null)
        {
            Debug.LogWarning("[广告] 抖音广告平台不可用，激励视频已跳过");
            onFail?.Invoke("抖音广告平台不可用");
            return;
        }

        rewardedBusy = true;

        manager.ShowRewardedVideoAd(
            () =>
            {
                rewardedBusy = false;

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.Play("Buy");
                }

                onSuccess?.Invoke();
            },
            (error) =>
            {
                // 没看完 / 加载失败都不发奖励，只打日志
                rewardedBusy = false;
                onFail?.Invoke(error);
            });
    }

    /// <summary>
    /// 开始页「看视频得金币」入口：先弹 AdConfirm 确认框，确认后再播激励视频，看完发金币。
    /// </summary>
    public void ShowCoinRewardAd(int coins)
    {
        AdConfirm.Show(() => GrantCoinReward(coins));
    }

    /// <summary>
    /// 直接发放金币奖励。留给 AdConfirm 在没有业务回调时兜底使用。
    /// </summary>
    public void GrantCoinReward(int amount)
    {
        GiveCoinsReward(amount);
    }

    /// <summary>
    /// 兼容旧调用：抖音侧的资源由 TikTokPlatform 自动预创建与重建，
    /// 这里只负责确保平台已初始化。
    /// </summary>
    public void LoadRewardedAd()
    {
        EnsureDouyinAdManager();
    }

    private void GiveCoinsReward(int amount)
    {
        var coinsManager = FindFirstObjectByType<CoinsManager>();
        if (coinsManager == null)
        {
            Debug.LogWarning($"[广告] 场景里找不到 CoinsManager，金币奖励 +{amount} 未发放");
            return;
        }

        int before = coinsManager.collectedCoins;
        coinsManager.AddCoins(amount);
        Debug.Log($"[广告] 金币奖励已发放 +{amount}：{before} → {coinsManager.collectedCoins}");
    }

    private void UnlockScrewBoxReward(ScrewBoxUnlockManager screwBoxUnlockManager)
    {
        Debug.Log("[广告] 解锁螺丝盒奖励");
        screwBoxUnlockManager.Unlock();
    }

    #endregion

    #region 横幅广告（抖音小游戏不支持，保留空实现避免调用方报错）

    /// <summary>
    /// 抖音小游戏没有 AdMob 那种常驻横幅广告，这里保留空实现只是为了兼容旧调用。
    /// </summary>
    public void LoadBannerAd()
    {
        Debug.Log("[广告] 抖音小游戏无横幅广告，已忽略横幅请求");
    }

    public void CreateBannerView()
    {
        // 无横幅广告，无需创建
    }

    public void DestroyAd()
    {
        // 无横幅广告，无需销毁
    }

    #endregion
}
