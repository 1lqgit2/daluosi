# 工程长期约定 — Unity6000_打螺丝ScrewSort

## 基本信息
- 文件夹名叫 Unity6000，但**实际编辑器版本是 Unity 2022.3.62f3c1**（见 `ProjectSettings/ProjectVersion.txt`）。
  导入第三方插件报 `CS1061 linearVelocity` / `CS0117 NavMesh.GetAreaNames` 这类错，就是插件按 Unity 6 写的，需回退旧 API。
- 目标平台：抖音小游戏（WebGL + TTSDK），游戏名「打螺丝 ScrewSort」。
- 唯一游戏场景：`Assets/MyAssets/Scene/Game.unity`。

## 广告架构（2026-11-24 改造后）
- 调用链：`GameManager / ScrewBoxUnlockManager → AdsManager（MyAssets/Scripts） → AdManager（AdSDK/Scripts） → TikTokPlatform → TTSDK`。
- **只保留抖音 SDK**：AdMob（GoogleMobileAds）、EDM4U、Plugins/Android、Plugins/iOS 已全部删除；
  `Assets/Plugins/ByteGame`（TTSDK + bgdt）是唯一平台 SDK。
- `AdsManager` 不再依赖任何广告 SDK：Awake 时若场景无 `AdManager` 就运行时创建 `[DouyinAdManager]`，
  并强制 `adPlatformType = TickTok`，广告位/AppId 从 AdsManager 的 Inspector 字段注入。
- 抖音小游戏无横幅广告，`LoadBannerAd/CreateBannerView/DestroyAd` 保留为空实现只为兼容旧调用。
- 抖音侧硬限制（TikTokPlatform 内已处理）：广告模块启动 15s 内不展示插屏、两次插屏间隔 ≥30s。
- **场景 `Game.unity` 里有一个根物体 `AdsManager`**（2026-11-24 18:07 加入，fileID：GO `887766554` / Transform `887766555` /
  MonoBehaviour `887766556`，已登记在 `SceneRoots` 末尾），广告位、AppId、`rewardVideoCoins` 在这里的 Inspector 填。
  它 `DontDestroyOnLoad`，切场景后场景里那份新建的会自动销毁自己（`Awake` 里的单例判断），所以不会重复。
  `AdsManager.Instance` 仍是属性：万一场景里没有（比如被误删），会 `new GameObject + AddComponent` 兜底创建 `[AdsManager]`，
  否则 `ScrewBoxUnlockManager.OnMouseDown` 会 NRE、AdConfirm 弹窗会「看完没奖励」——这两个是同一个根因。
- 奖励链路日志（排查「看完没发奖」靠它们）：`AdsManager.GiveCoinsReward` 打印 `before → after` 余额；
  `AdConfirm` 打印走业务回调还是默认金币；`ScrewBoxUnlockManager.OnMouseDown` 打印点击 id。
- 离线编译自检（不需要 Unity，实测 dotnet 9 可用）：工程根 `dotnet build Assembly-CSharp.csproj
  -p:BaseIntermediateOutputPath=Temp/objcheck/ -p:BaseOutputPath=Temp/bincheck/`，只看 `error CS`。
  改完脚本务必比 `Library/ScriptAssemblies/Assembly-CSharp.dll` 与 `.cs` 的 mtime，dll 更旧说明编辑器没重编译。

## 改造/删除前必须备份
- 备份放工程外：`C:\Unity\project\_Backup_<工程名>_<日期>_<主题>\`，内容是 `Assets` + `ProjectSettings` + `Packages`，
  并在备份根目录写 `备份说明.md`（含回滚步骤）。删完核对文件数一致再继续。

## UI 文案与字体（2026-11-24 起）
- 游戏内 UI 文案统一中文；原来的拉丁展示字体 `NEXON Football Gothic B.otf` 没有汉字字形，已弃用。
- 中文字体统一 `Assets/AdSDK/Font/DroidSansFallback`：
  - uGUI 老式 `Text` 用 TTF（guid `4b55cb2df6c16834786823b918fe5b7f`，fileID 12800000）——**老式 Text 不能用 SDF 资产**。
  - TMP 文本用 `DroidSansFallback SDF`（asset guid `781095ea128f1d64884a9fd28a6cead2`，fileID 11400000；材质 fileID `-1362382178054292002`）。
  - 换 TMP 字体时 `m_fontAsset` 和 `m_sharedMaterial` 必须成对改，只改前者会用错图集显示不出字。
- 场景 `.unity` / `.prefab` 里的中文按 Unity 的写法存成转义：`m_Text: "\u5173\u5361..."`（非 ASCII → `\uXXXX`，整体加双引号），手写脚本改文案要照这个格式。

## 顶栏 HUD 布局硬边界（`Canvas` 下，参考宽 720）
- 左上顶栏共两个按钮，同一行 `y = -64`：
  - `cebianBtn`（三横线侧栏）`x = 56`，80×80 scale 1 → 占 `16 ~ 96`
  - `Reload`（刷新）`x = 155.25`，123.13×80 scale 0.8 → 占 `106 ~ 204.5`
- **横向硬边界是顶部 `LevelText`**（RectTransform `4965195251404765256`）：rect 宽 290、居中、占 `x 215 ~ 505`。
  往左上顶栏加东西时，右边界不能超过 215。
- 这几个物体 anchor 都是 `(0,1)`、pivot `(0.5,0.5)`，anchoredPosition 直接用「中心点距左上角」算。
  但 `Reload` 的父级是 Canvas 根、`cebianBtn` 的父级是全屏 stretch 容器，虽然坐标等效，改之前先确认父级 anchor 仍是 `(0,0)-(1,1)`。
- 顶栏下方 y 从 -187 开始就是 3D 方块排布区，UI 往下压别越过 -180。

## 打包前检查
- `Assets/OPS/Obfuscator/Settings/Obfuscator_Settings.json`：`Global_Enable_Obfuscation` 与
  `Enable_AntiTampering_Protection` 必须为 False，否则 TTSDK 会 IL1005 / WebGL 运行时崩。
