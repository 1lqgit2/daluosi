using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 激励广告确认弹窗（"看视频得奖励？" → 确认 → 播抖音激励视频 → 发奖）。
///
/// 用法：AdConfirm.Show(看完之后要执行的奖励回调)。
/// 注意：不要再在 UI 上直接对这个弹窗的 GameObject 做 SetActive(true) ——
/// 那样虽然能把面板显示出来，但 onCompleted 是空的，广告看完也不会发任何奖励。
/// </summary>
public class AdConfirm : MonoBehaviour
{
    private static AdConfirm instance;

    [SerializeField] private Button btnClose;
    [SerializeField] private Button btnConfirm;
    private Action onCompleted;

    /// <summary>
    /// 弹出确认框。
    /// </summary>
    /// <param name="callBack">
    /// 激励视频「看完」后执行的回调（发奖励）。传 null 时会退回默认的「看视频得金币」，
    /// 避免出现广告播完却什么都没发生的情况。
    /// </param>
    public static void Show(Action callBack = null)
    {
        if (instance == null)
        {
            // 场景里可能已经预置了一份 inactive 的 AdConfirm（Awake 还没跑），优先复用它，
            // 免得再从 Resources 实例化一份，出现两个弹窗抢 static instance。
            instance = FindFirstObjectByType<AdConfirm>(FindObjectsInactive.Include);
        }

        if (instance == null)
        {
            // 加载 AdConfirm 预制体
            GameObject prefab = Resources.Load<GameObject>("AdConfirm");
            if (prefab == null)
            {
                Debug.LogError("AdConfirm 预制体未找到，请确保其位于 Resources 文件夹中。");
                return;
            }

            // 实例化 AdConfirm
            GameObject adConfirmInstance = Instantiate(prefab);
            instance = adConfirmInstance.GetComponent<AdConfirm>();

            if (instance == null)
            {
                Debug.LogError("AdConfirm 脚本未附加到预制体上，请检查预制体设置。");
                Destroy(adConfirmInstance);
                return;
            }
        }

        // 设置回调并显示弹窗
        instance.onCompleted = callBack;
        // 对「一直是 inactive、Awake 还没跑」的场景实例，这一句会顺带把它唤醒并绑好按钮事件
        instance.gameObject.SetActive(true);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 这里原来有一句 gameObject.SetActive(false)。
        // 它和「场景里预置一个 inactive 实例 + 按钮 SetActive 打开」的用法冲突：
        // 被激活的瞬间 Awake 又把自己关掉，面板根本显示不出来。
        // 现在改为：实例化出来的对象由 Show() 负责显示，没人会误开它。
        btnClose?.onClick.AddListener(this.OnClose);
        btnConfirm?.onClick.AddListener(this.OnConfirm);
    }

    private void OnClose()
    {
        this.gameObject.SetActive(false);
    }

    private void OnConfirm()
    {
        // 兜底：如果有人从 UI 上直接 SetActive 打开了这个弹窗（没走 Show），
        // onCompleted 是空的 —— 广告看完也不会有奖励。这里退回默认的金币奖励。
        if (onCompleted == null)
        {
            Debug.LogWarning("[广告] AdConfirm 没有业务回调（多半是按钮直接 SetActive 打开的面板，没走 Show），按默认「看视频得金币」发放奖励");
            onCompleted = DefaultCoinReward;
        }

        var ads = AdsManager.Instance;
        if (ads == null)
        {
            Debug.LogError("[广告] AdsManager 不可用，无法播放广告");
            OnAdError("广告服务未初始化");
            return;
        }

        Debug.Log("[广告] AdConfirm 确认观看，开始请求激励视频");
        // 统一走 AdsManager：总开关、防连点、编辑器 mock 都在那一层处理
        ads.ShowRewardedAd(OnAdWatched, OnAdError);
    }

    private void OnAdWatched()
    {
        // 取出来再清空：连点两下 Go 也只会发一次奖励
        var callback = onCompleted;
        onCompleted = null;

        if (callback == null)
        {
            Debug.LogError("[广告] 激励视频看完了，但奖励回调是空的，本次没有任何奖励（检查面板是不是被 SetActive 直接打开）");
        }
        else
        {
            Debug.Log($"[广告] 激励视频观看完成，执行奖励回调：{callback.Method.Name}");
            callback.Invoke();
        }

        OnClose();
    }

    private void DefaultCoinReward()
    {
        var ads = AdsManager.Instance;
        if (ads == null)
        {
            return;
        }

        ads.GrantCoinReward(ads.rewardVideoCoins);
    }

    private void OnAdError(string errorMessage)
    {
        Debug.LogError($"广告播放失败: {errorMessage}");
        // 加载 AdError 预制体
        GameObject adErrorPrefab = Resources.Load<GameObject>("AdError");
        if (adErrorPrefab != null)
        {
            // 实例化 AdError
            GameObject adErrorInstance = Instantiate(adErrorPrefab, transform.position, Quaternion.identity);
            // 1 秒后销毁实例
            Destroy(adErrorInstance, 1.5f);
        }
        else
        {
            Debug.LogError("AdError 预制体未找到，请确保其位于 Resources 文件夹中。");
        }
    }
}
