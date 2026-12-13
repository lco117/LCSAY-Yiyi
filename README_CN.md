<h1 align="center">译译 Yiyi</h1>

<p align="center">
  <b>LCSAY 的吉祥物，装到 VRChat 模型上：飘在你身边，你说话、翻译的时候它跟着做反应。</b><br>
  <b>中文</b> | <a href="README.md">English</a>
</p>

<p align="center">
  <a href="https://github.com/lco117/LCSAY-Yiyi/actions/workflows/build.yml"><img src="https://github.com/lco117/LCSAY-Yiyi/actions/workflows/build.yml/badge.svg" alt="CI"></a>
  <a href="https://github.com/lco117/LCSAY-Yiyi/releases/latest"><img src="https://img.shields.io/github/v/release/lco117/LCSAY-Yiyi?label=release" alt="最新版本"></a>
  <a href="https://github.com/lco117/LCSAY-Yiyi/releases"><img src="https://img.shields.io/github/downloads/lco117/LCSAY-Yiyi/total?label=downloads" alt="下载量"></a>
  <img src="https://img.shields.io/badge/Unity-2022.3%20%C2%B7%20VRChat-4da3ff" alt="Unity 2022.3, VRChat">
  <a href="LICENSE"><img src="https://img.shields.io/badge/code-MIT-4da3ff" alt="代码 MIT"></a>
  <a href="LICENSE-ASSETS"><img src="https://img.shields.io/badge/assets-CC%20BY--NC%204.0-4da3ff" alt="素材 CC BY-NC 4.0"></a>
</p>

<p align="center"><img src="docs/turntable.gif" width="320" alt="译译转一圈"></p>

> **现状：** 只在 Unity 编辑器播放模式里试过，还没有上传到 VRChat 里验证。
> 遇到问题请提 [Issue](https://github.com/lco117/LCSAY-Yiyi/issues)。

## 它会做什么

- 飘在身边，稍慢半拍地跟着你；表情菜单里可以藏起来，或让它停在原地。
- 头顶气泡显示 [LCSAY](https://github.com/lco117/LCSAY) 正在做什么。
- 摸它有反应。
- 30 种状态，每种都有自己的动作和表情。

<p align="center"><img src="docs/actions.gif" width="720" alt="译译的部分动作"></p>

## 装到模型上

需要 Unity 2022.3、VRChat Avatars SDK 和 [Modular Avatar](https://modular-avatar.nadena.dev/)。
**先装好这两个再导入**，否则编辑器脚本编译不过。

1. 从 [Releases](https://github.com/lco117/LCSAY-Yiyi/releases/latest) 下载 `Yiyi.unitypackage` 并导入。
2. 在层级窗口里选中你的模型。
3. 点菜单 **Yiyi → 装到选中的模型**，然后保存场景。

再运行一次会替换掉原来的 `Yiyi` 节点。默认位置是按偏矮的模型调的，高了低了就拖
`Yiyi/Anchor`。占 10 bit 同步参数（`Yiyi_Show`、`Yiyi_Stay`、`LCSAY_State`）。

普通 Unity 项目：把 `Assets/Yiyi/Prefabs/Yiyi.prefab` 拖进场景，或打开 `Scenes/YiyiDemo.unity`
按 Play。状态和表情的完整表格见 [Assets/Yiyi/README.md](Assets/Yiyi/README.md)。

## 和 LCSAY 联动

在 LCSAY 的「译译」页打开 **把翻译状态发给模型**，VRChat 里打开 OSC。
这个开关在 **1.5.0 之后** 的下一个版本里提供。不用 LCSAY 也能飘、能跟随、能摸。

| `LCSAY_State` | 含义 | 动作 |
|---|---|---|
| 0 | 空闲 | Idle |
| 1 | 在听你说话 | Listening |
| 2 | 翻译中 | Translating |
| 3 | 发出去了 | Translated |
| 4 | 朗读中 | Talk |
| 5 | 听到对方说话 | Wink |
| 6 | 失败 | Again |
| 100～129 | 在 LCSAY「译译」页手点的动作（1.5.3 之后的版本） | 全部 30 个，顺序见 `YiyiAvatarInstall.cs` 里的 `Acts` |

用你自己的模型也行：加一个 Int 参数 `LCSAY_State`，动画随你接。

## 许可

- 代码（`*.cs`、`*.shader`、脚本、CI）：[MIT](LICENSE)。
- 素材（模型、贴图、材质、动画、控制器、prefab、场景、预览图）：[CC BY-NC 4.0](LICENSE-ASSETS)。
  使用请署名“Yiyi by lco117”并附本仓库链接；不得商用。
