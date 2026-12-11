# 译译（Yiyi）— LCSAY 吉祥物 3D 版

内置渲染管线（Unity 2022.3，和 VRChat 同版本）。全高约 55 cm，脚尖在原点，正面朝 +Z。

## 用法
- 把 `Prefabs/Yiyi.prefab` 拖进场景。
- 打开 `Scenes/YiyiDemo.unity`，按 Play：左边按钮切状态，右键拖动转着看。
- 代码：`yiyi.Show(YiyiMood.Love);`，或直接 `animator.SetInteger("Mood", 6);`
- 重新生成材质 / 动画 / Prefab：菜单 Yiyi → Rebuild Prefab（会覆盖手改的这些资源）。

## 状态（Mood 的数值）
| 值 | 名字 | 表情包 | 值 | 名字 | 说明 |
|---|---|---|---|---|---|
| 0 | Idle | 待机（带眨眼） | 15 | Peek | 在吗？ |
| 1 | Hi | 你好呀 | 16 | Wave | 挥手 * |
| 2 | Ok | 收到！ | 17 | Cheer | 欢呼 * |
| 3 | Huh | 啥？ | 18 | Clap | 拍手 * |
| 4 | Translating | 翻译中… | 19 | Dance | 跳舞 * |
| 5 | Again | 再说一遍？ | 20 | Spin | 转圈 |
| 6 | Love | 比心 | 21 | Dizzy | 晕 |
| 7 | Cry | 呜呜 | 22 | Shy | 害羞 * |
| 8 | Angry | 哼！ | 23 | Sad | 难过 |
| 9 | Shock | ！？ | 24 | Smug | 得意 |
| 10 | Awesome | 太强了 | 25 | Listening | 面罩声波 |
| 11 | Sleep | 晚安 | 26 | Loading | 转圈加载 |
| 12 | Wink | 懂了 | 27 | Jump | 跳 |
| 13 | Recording | 录音红点 | 28 | LookAround | 左右看 |
| 14 | Talk | 说话 | 29 | Translated | 文→A |

带 * 的动作会出现一对悬浮小手。原设计没有手，只在这些动作里显示；不想要就别用这几个状态。

## 表情（`Yiyi_Eyes` 材质的 `_Expression`，0–31）
睁眼 0、笑 1、眨眼 2、三点 3、>< 4、睡 5、爱心 6、星星 7、疑惑 8、惊讶 9、生气 10、哭 11、wink 12、
一点 13、两点 14、空 15、难过 16、得意 17、螺旋 18、XX 19、害羞 20、水汪汪 21、无语 22、问号 23、
叹号 24、加载 25 / 30、对勾 26、声波 27–29、文A 31。

## 骨骼
`Root → Body → Head → Antenna1 → Antenna2`，`Body → Tail / HandL / HandR`。
`YiyiGaze` 让眼睛看向主相机，`YiyiSpring` 让天线随移动甩动。

## VRChat
装到模型上：选中模型 → 菜单 Yiyi → 装到选中的模型（需要 VRChat Avatars SDK 和 Modular Avatar）。
VRChat 会去掉自定义脚本（`Yiyi`、`YiyiGaze`、`YiyiSpring`、`YiyiDemo`），安装脚本改用 FX 层和
PhysBone 驱动。还没在 VRChat 里实测过。
