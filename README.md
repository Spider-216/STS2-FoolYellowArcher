# 愚者 · 奶蛙

《杀戮尖塔 2》愚者外观模组。将愚者换成奶蛙，覆盖选人立绘与卡面、战斗、顶栏头像、商店和休息处，保留原版战斗表现与结算逻辑。

Naifrog is a cosmetic skin for the Fool in *Slay the Spire 2*. It covers character selection, combat, the top bar portrait, the merchant, and rest sites.

| 项目 | 信息 |
| --- | --- |
| 模组版本 / Version | `0.29.0` |
| 已测试 / Tested | Windows Steam beta `v0.114.0`（`a7b9a9c0`）；皮肤切换器 `1.0.43.0` |
| 模组 ID / Mod ID | `fool_yellow_archer` |

## 下载与安装 / Installation

1. 订阅 [Steam 创意工坊](https://steamcommunity.com/sharedfiles/filedetails/?id=3839110300)，或从 [GitHub Releases](https://github.com/Spider-216/STS2-FoolYellowArcher/releases) 的 Assets 下载 `fool_yellow_archer-0.29.0.zip`。两种方式任选一种。
2. 手动安装时，先退出游戏，再解压并把整个 `fool_yellow_archer` 文件夹放到游戏目录的 `mods/` 下。
3. 在游戏内启用模组并选择愚者。使用皮肤切换器时，在愚者的皮肤菜单选择「愚者 · 奶蛙」。首次启用后按游戏提示重启。

For manual installation, extract the `fool_yellow_archer` folder into the game's `mods/` directory, enable the mod, and select the Fool. Skin Changer is optional.

## 本地构建 / Build

Windows 下需要 .NET 9 SDK、PowerShell 和 Python 3.11 或更新版本。工程使用 `Godot.NET.Sdk 4.5.1`。请准备游戏目录下的 `sts2.dll` 与 `0Harmony.dll`，以及下列三个已经准备好的图像文件。

```text
naifrog-v1/heads.png
rest-motion-v0.20.0/rest-character.png
top-panel-avatar-v1/naifrog-avatar.png
```

然后以该素材根目录和官方安装 ZIP 运行构建。`-ReleaseZip` 可以使用已发布的 `0.29.0` 安装 ZIP 复用同一份 PCK。拥有 `0.28.0` 安装 ZIP 的开发者也可以用它重新生成 PCK 的选人卡面映射。

```powershell
.\build.ps1 `
  -GameDataDir 'D:\SteamLibrary\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64' `
  -AssetRoot 'D:\NaifrogAssets' `
  -ReleaseZip 'D:\Downloads\fool_yellow_archer-0.29.0.zip'
```

输出位于 `artifacts/fool_yellow_archer/`。仓库提供 C#、着色器、配置和打包脚本。图像由本地构建者提供，游戏本体和原版游戏素材保留在玩家各自的游戏安装中。素材与依赖说明见 [ATTRIBUTION.md](ATTRIBUTION.md)。

## 反馈 / Feedback

反馈问题时请附上游戏版本、模组版本、复现步骤和相关日志。Windows 日志位于 `%APPDATA%\SlayTheSpire2\logs\godot.log`。
