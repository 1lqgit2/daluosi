using System;
using UnityEngine;

public class ScrewBoxUnlockManager : MonoBehaviour
{
    public int id;

    private void Start()
    {
        Invoke(nameof(Check), .01f); ;     
    }

    private void Check()
    {
        if (PlayerPrefs.HasKey("Box" + id))
        {
            UnlockBox();
        }
    }

    private void UnlockBox()
    {
        ScrewBoxSpawner spawner = FindFirstObjectByType<ScrewBoxSpawner>();
        if (spawner == null)
        {
            Debug.LogWarning("[螺丝盒] 场景里找不到 ScrewBoxSpawner，本次解锁跳过");
            return;
        }

        Color boxColor = spawner.GetBoxColor();

        if (boxColor == Color.black)
            return;

        ScrewBox screwBox = GetComponentInParent<ScrewBox>();
        if (screwBox == null)
        {
            Debug.LogWarning("[螺丝盒] 父节点上没有 ScrewBox，本次解锁跳过");
            return;
        }

        screwBox.enabled = true;
        screwBox.SetColor(boxColor);

        ExtraScrewPanel extraScrewPanel = FindFirstObjectByType<ExtraScrewPanel>();
        if (extraScrewPanel != null)
        {
            extraScrewPanel.CheckScrews();
        }

        Destroy(gameObject);
    }

    private void OnMouseDown()
    {
        // 这里原来直接 AdsManager.Instance.ShowRewardedAd(this)。
        // 场景里没挂 AdsManager 时就是 NullReferenceException（ScrewBoxUnlockManager.cs:39）。
        // AdsManager.Instance 现在找不到会自动创建，这里再兜一层，避免广告入口缺失时点不动。
        Debug.Log($"[螺丝盒] 点击螺丝盒 id={id}，请求激励视频解锁");

        AdsManager ads = AdsManager.Instance;
        if (ads == null)
        {
            Debug.LogError("[螺丝盒] AdsManager 不可用，无法播放解锁广告");
            return;
        }

        ads.ShowRewardedAd(this);
    }

    public void Unlock()
    {
        PlayerPrefs.SetString("Box" + id, "");
        UnlockBox();
    }
}
