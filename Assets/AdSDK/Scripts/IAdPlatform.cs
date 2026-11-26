using System;

public abstract class IAdPlatform
{
    /* 调起侧边栏 */
    public abstract void NavigateToScene(Action onSuccess, Action<string> onFail);

    /* 激励视频广告 */
    public abstract void ShowRewardedVideoAd(string adId, Action onSuccess, Action<string> onFail);

    /* 插屏广告
       onClosed：插屏流程结束的信号。以下三种情况都会回调一次，且只回调一次：
         1) 广告正常展示后用户关闭；
         2) 本次没放出来（模块启动 15s 内 / 两次间隔不足 30s / 尚未加载完成 / 创建失败）；
         3) 展示过程抛异常或广告报错。
       调用方据此继续后续逻辑（例如"重开本关"），不用自己猜广告到底放没放。 */
    public abstract void ShowInterstitialAd(string adId, Action onClosed = null);

    /** 游戏分享 */
    public abstract void ShareGame(Action<bool> callBack);
}