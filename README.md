# gpt小龙娘 · 桌面打字伴侣

霜铃（程序名 gpt小龙娘）是一个 Windows 桌面小挂件。她会跟着敲键节奏打字，空闲时眨眼、喝可可、伸懒腰，久未互动会自己睡着。打得够快，她会自己戴上墨镜，进入**狂暴模式**。

**[下载 1.2 可执行文件](releases/gpt小龙娘1.2.exe)**　·　[旧版本 1.0 / 1.1](https://github.com/luolikong666/gpt-dot/releases/tag/v1.2.0)　·　[三版眼嘴对比](assets/face-1.2.png)　·　[六组新增动作](assets/idle-1.2.gif)　·　[按键反馈示例](assets/preview-keys.gif)　·　[狂暴模式示例](assets/glasses-1.2.gif)

升级前请先从系统托盘退出旧版。各版共用原有的单实例标识，同时运行会唤回已打开的版本。1.2 的托盘提示中会显示「霜铃 1.2」。

## 1.2 更新

![自然眨眼慢放与单眼眨动](assets/blink-1.2.gif)

- **眼睛** 单独处理左右眼的眼皮、睫毛和视线。自然闭眼和笑眼分别有 12 档开合幅度，半眯时保留原画的虹膜，泪光沿着下眼睑淡出。睡觉时眼线轻轻下弯，微笑时向上弯。
- **嘴部** 微笑、嘟嘴、咀嚼、哈欠、惊讶和喝水使用同一张脸部底图。保留原画张嘴的形状，让嘴角收拢时周围肤色保持稳定。
- **待机** 在 1.1 的 20 种待机动作上增加歪头听、左右张望、揉困眼、捂嘴偷乐、追云朵和悄悄比心。保持原有的自动触发条件、间隔和休眠时间，换轮时避开刚播过的动作。
- **点播** 右键点角色，打开「表情小剧场」即可点播 18 个表情。关闭「小云朵」后，自动轮换跳过两个与云朵有关的动作，「追云朵」菜单项也会变灰。
- **尾巴** 补全杯子后方的尾根和卷尾内侧，避免角色活动时露出透明缺口。

## 狂暴模式彩蛋（含动图）

持续打字会自动触发狂暴模式。速度按每分钟有效敲击次数估算，没有手动入口。

| 模式 | 进入条件 | 放慢后 |
| --- | --- | --- |
| 狂暴模式 | 每分钟达到 91 次，最近 4 秒内至少 7 次，前后两个 2 秒内各至少 3 次 | 低于每分钟 75 次（最近 2.4 秒少于 3 次）时退出 |

程序用最近 4 秒内的首尾敲击时间和间隔数估速，避免短促连按误触发。

**狂暴模式** 下，霜铃会自动戴上墨镜，镜片里的彩色代码错速下滑，键盘亮起红蓝粉背光。每次落键都会扩散方格光波，显示器背面的连击牌最多显示 999。小云朵会戴上红蓝像素耳机，跟随敲击弹跳，身后带着方块拖尾。关闭「小云朵」会同时隐藏耳机和拖尾，霜铃的特效照常显示。

![持续快打触发狂暴模式，放慢后自动摘镜](assets/glasses-1.2.gif)

文档只写到这一档：敲得足够快，她还会换一副样子，具体留给你自己撞见。

字母、数字和标点参与计速，中文输入按有效敲击估算。长按连发、Ctrl / Alt / Win 快捷键、功能键、桌宠虚拟键盘和演示动作都不计入。镜片符号由程序独立绘制。

关闭「按键弹字」或未识别到文本框时，狂暴模式也能触发。计速只使用短时敲击时间戳。关闭弹字时，手指和光波落在模拟键位上，不弹出字符。切换弹字开关不会清空计速进度。

![开启和关闭弹字时的按键反馈对照](assets/typing-sunglasses.png)

## 1.1 更新亮点

- 1.1 首次调整了闭眼与微笑素材，1.2 进一步修正眼尾、刘海和嘴角色差。
- **新增 12 种待机动作与表情** 哼歌、发呆、打瞌睡、偷笑、蹭蹭、挥手、嚼嚼、鼓起脸、害羞、闪亮亮、欢呼、得意，参考 `PC2005-cloud/dsh-pet` 的陪伴感思路设计，全部使用原有角色素材与渲染机制。
- **右键手动触发** 菜单新增「表情小剧场」，可随时点播任意新动作。待机时也会与原有待机动作一起自然轮换。
- 原有打字反馈、单实例、点击穿透、低动态模式等机制保持不变。

## 使用

适用于运行 .NET Framework 4.8 的 Windows 10 / 11。双击单个 exe 即可使用，无需安装 Python 或编译工具。

- 滚轮可切换 6 档大小。右键菜单提供「减少动态效果」「互动气泡」「按键弹字」「跟随鼠标」等开关。
- 开启鼠标穿透后，可以从系统托盘菜单恢复点击。窗口沿用原来的不抢焦点、置顶和单实例逻辑。
- 在自动待机条件满足时，通常会在上次动作结束约 6 至 9.6 秒后开始下一次动作。打字、鼠标交互、暂停、休眠和摘星游戏仍按原规则处理。

## 按键与隐私

1. 通过 Windows Raw Input 获取按键事件，驱动敲击动作。按键状态和短时动画队列只在本机内存中使用，不写入键盘历史，不向网络传输。
2. 弹字依赖焦点、控件类型、密码和只读等属性。程序不读取编辑框里的文本。密码框或判断超时时可退回只表现敲击节奏，未确认可编辑时可能只显示按键动作。
3. 「本窗口临时跟键」用于无法识别的输入框，切换窗口会关闭。自绘密码框可能无法可靠识别。关闭「按键弹字」会隐藏字符，敲击节奏和连击数仍可能显示。如需停止全部按键反馈，请暂停陪打。

## 源码和构建

1.2 的主程序源码位于 [src/Companion](src/Companion)。[Scene.cs](src/Companion/Scene.cs) 负责场景和调度，[Face.cs](src/Companion/Face.cs) 负责表情，[Idle.cs](src/Companion/Idle.cs) 负责待机动作，[Pet.cs](src/Companion/Pet.cs) 负责窗口和菜单，[Pulse.cs](src/Companion/Pulse.cs) 处理输入和过滤，[Sunglasses.cs](src/Companion/Sunglasses.cs) 负责计速和墨镜绘制，[Arcade.cs](src/Companion/Arcade.cs) 绘制键盘灯效与连击牌，[PixelFont.cs](src/Companion/PixelFont.cs) 提供像素字形。其余几个小文件负责手势识别、命中判定和绘制辅助，按文件名即可判断用途。

[Build.ps1](Build.ps1) 使用 Windows 的 .NET Framework 组件和 Roslyn 编译器。它会寻找本地工作目录、NuGet 缓存或 Visual Studio 中的 Roslyn。也可以用 `-Compiler` 指向 `Microsoft.Net.Compilers.Toolset` 包内的 `tasks\net472\csc.exe`。本次构建使用 5.13.0 版。

在仓库根目录执行以下命令。默认输出到 `releases`，也可以用 `-Output` 指定另一份输出。

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Build.ps1 -Review
```

[离屏检查工具](tools/Review12.cs) 直接加载编译好的 exe，检查表情菜单、轮换、眨眼遮挡、输入打断、计速临界值、降档、误触发和六档尺寸下的镜片反光与闭眼表现。它不运行主入口，不注册真实输入监听。

- [assets/character](assets/character) 包含原画和已生成的面部素材，普通构建可直接使用。图标为 [assets/frost.ico](assets/frost.ico)。
- 如需重新制作眼嘴图层，可用安装了 Pillow 的 Python 运行 `python tools/face.py`，再编译主程序。制作预览图可用 `python tools/previews.py`。本次使用 Python 3.10 和 Pillow 12.3。
- 原有的 `src/TestPulse.cs`、`src/Review.cs` 及 `assets/frames` 保留作历史参考，不参与 1.2 的编译。

## 许可证与参考

[MIT](LICENSE)

角色和动画使用本项目原有画稿。待机轮换参考了 [dsh-pet 的自播选择](https://github.com/PC2005-cloud/dsh-pet/blob/a02a498ca4384c5f71c5aac7039b62c5222c1b8e/dsh-pet/src/client/pet/animation/next-animation.ts) 和 [候选动作排重](https://github.com/PC2005-cloud/dsh-pet/blob/a02a498ca4384c5f71c5aac7039b62c5222c1b8e/dsh-pet/src/shared/pickers.ts) 的思路。所有新增动作都由本地 WPF 场景绘制。
