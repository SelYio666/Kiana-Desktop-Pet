# 构建与动画

## 编译

使用 64 位 Windows 10 或 11、.NET Framework 4.8、Windows PowerShell 5.1 或 PowerShell 7。将支持 libvpx-vp9 和动画 WebP 解码的 FFmpeg 9 加入 PATH，预留 3 GB 空间。在可写目录中执行

```powershell
git clone https://github.com/SelYio666/Kiana-Desktop-Pet.git
Set-Location Kiana-Desktop-Pet
.\build.ps1 -Test
```

脚本从 Windows 的 .NET Framework 目录调用 C# 编译器。它在 `build/` 中解码动画并写入中间文件，再将图集、图标和动画嵌入 `dist/Kiana-Desktop-Pet.exe`。构建和运行都不调用视频生成服务。发布版没有代码签名。

Windows 1.12 还会读取 `android/movies` 下六个透明动画。每个动作 80 帧，按每秒 18 帧播放。比心单次播放，抱猫循环播放。

## 测试

构建时可省略 `-Test`。打开此选项时，脚本会等待以下两个模式执行完毕并检查退出码。

- `--check` 检查图集、透明通道、点击及拖动判定、形态切换、反弹、旧配置迁移、两页设置和多显示器边界。通过模拟空闲时长检查自动打盹、手动睡眠、唤醒和提醒计时。预览图保存在 `build/` 下的 `check.png`、`settings-preview.png`、`companion-preview.png` 和 `bubble-preview.png`，错误写入 `build/test-error.txt`。
- `--window-test` 通过实际窗口和菜单检查 12 段动画是否随时间换帧。测试模拟全屏切换和提醒到期，检查暂时隐藏、托盘找回、安静模式、气泡消失及鼠标穿透窗口样式。测试窗口忽略真实鼠标输入，错误写入 `build/live-error.txt`。该测试需要交互式桌面。

相伴手记的逻辑位于 `src/Bond.cs`，界面位于 `src/JournalPage.cs`。两种测试还会模拟连续摸头、暂停成长、等级上限、分时问候与重复问候拦截。窗口测试会点击击掌按钮并保存 `build/journal-preview.png`。测试使用独立的内存状态，不写入用户的好感度或设置。

## 日常陪伴

`src/Daily.cs` 读取 `assets/*-daily.png`。四列依次是读星图、喝热饮、听歌和抱橘猫，上下两排为每个动作的两个姿势。替换素材时请同步检查 `LoadDailyArt` 的裁切范围和 `DrawDaily` 里的蒸汽、音符位置。播放由桌宠主计时器驱动，按经过时间切换图像。单击身体时优先显示回应姿势，双击仍然切换形态。

`src/DailyPage.cs` 实现点播、保持和频率选择。设置文件的第 26 项为自动频率，0、1、2 分别对应关闭、偶尔、经常，旧版设置默认为 1。自动活动复用待机动作调度，保持动作仅延长当前活动，休息提醒和打盹仍会生效。

`src/DailyTests.cs` 检查旧配置迁移、频率、切换形态、点击与拖动、安静模式、打盹和提醒，输出 `build/daily.png` 与 `build/daily-page.png`。

## 猜拳

`src/Guessing.cs` 管理本次运行的比分、预选手势和动作时间。每次开局或提交手势后会随机预选下一手。前 0.65 秒做准备，随后亮拳，1.8 秒时显示得分和表情。亮拳结束前不接受重复提交。面板和桌宠读取同一回合的时间，即使拖动打断动作，回合也只结算一次。比分只保存在内存中。

`src/MatchPage.cs` 绘制比分和出拳按钮。三张 `assets/*-guess.png` 图集的上排为准备、石头、剪刀、布，下排为欢呼、揉眼睛、摊手、点赞。替换图集时请同步检查 `LoadGameArt` 的裁切范围和面板内 Q 版按钮的取景范围。

`src/MatchTests.cs` 覆盖九种组合、平局、连点、两种终局、重开、跨形态和关闭面板后的比分。测试会在 `build/` 下输出 `gestures.png`、`match-page.png`、`match-win.png`。

## 表情与投喂

`src/Reactions.cs` 从 `assets/{q,full,desk}-reactions.png` 读取三张图集。四列从左到右为比心、害羞、鼓脸、吃饭团，两行分别对应动作前后的姿势。换图时请按实际像素调整 `LoadReactions` 中的裁切区域，保持同一列两帧的脚底或桌面基线对齐。图集嵌入 exe，运行时按经过时间切换姿势，附加特效由 GDI+ 绘制。

`src/ReactionPage.cs` 实现点播面板。`src/ReactionTests.cs` 检查三种形态的姿势切换、快捷操作、好感冷却、安静模式、投喂回礼与动作中断，生成 `build/reactions.png` 和 `build/reaction-page.png`。

## 设置与显示

`src/Desktop.cs` 负责底边滑行、收起头像和形态切换特效。收起时复用桌宠的透明窗口，保留角色坐标，暂停陪伴计时并释放帧缓存。展开时按原坐标和大小重绘。滑行按经过的时间推进，悬停期间不累计移动距离。

静态测试模拟多屏坐标、滑行边界、鼠标悬停和旧配置迁移，保存 `build/crystals.png` 与 `build/edge-tabs.png`。窗口测试检查收起后全屏隐藏与恢复、原位展开、托盘找回、穿透恢复、拖离底边和漫游方式切换。

`src/SettingsWindow.cs` 实现形态预览、滑块和开关。`src/Preferences.cs` 负责显示策略和设置同步。全屏检测比较前台窗口矩形与桌宠所在的显示器边界，不读取窗口标题或画面。自动隐藏与手动隐藏分别记录，退出全屏不会撤销手动隐藏。若开启了任务栏自动隐藏，普通最大化窗口也可能覆盖整屏并触发隐藏。

## 陪伴功能

`src/CompanionPage.cs` 显示陪伴选项和剩余时间。`src/Companion.cs` 管理台词、气泡及计时。启用自动打盹或休息提醒时，程序每秒通过 [GetLastInputInfo](https://learn.microsoft.com/windows/win32/api/winuser/nf-winuser-getlastinputinfo) 获取当前会话的上次输入时间。计时状态只保存在内存里。手动休息和自动打盹使用同一段睡眠动画，只有自动打盹会被键鼠活动唤醒。

## 替换素材

主程序在 `src/Pet.cs`。窗口通过 UpdateLayeredWindow 显示透明图像。动画按需解码，拖动和甩出使用工作区坐标。`src/Playback.cs` 管理短暂的动作过渡和待机、睡眠的帧缓存。缓存按缩放后的像素数计算，最多占 32 MiB，切换动作或尺寸时释放。此上限不含当前绘图、解码缓冲区等其他内存。

| 前缀 | 形态 | 姿势图集 |
| --- | --- | --- |
| q | Q 版 | poses.png |
| full | 全身 | full.png |
| desk | 半身 | desk.png |

每种形态在 `assets/animations/` 都有四段 VP9 透明 WebM。以 `q-pat.webm` 为例，文件名前半段为形态，后半段为动作。

| 后缀 | 触发条件 | 播放方式 |
| --- | --- | --- |
| idle | 待机 | 往返循环 |
| pat | 点击头部 | 单次 |
| lift | 拖动 | 拖动时往返循环 |
| sleep | 休息或打盹 | 往返循环，单击可中断 |

素材以每秒 24 帧播放。全身拎起原片的部分发梢越过画面右缘，选用其中连续的 28 帧，其余片段为 107 帧。脚本用 libvpx-vp9 读取透明通道。每帧的颜色采用 JPEG 4:4:4 有损压缩，8 位透明通道单独用 Deflate 无损压缩。中间文件以小端 Int32 保存总帧数，之后每帧依次写入帧长度、JPEG 长度、JPEG 数据及压缩后的透明通道。帧长度包含 JPEG 长度字段的 4 个字节。

更换角色时，建议先沿用相同的文件名、构图和尺寸。若修改图集布局，请同步修改 `LoadArt`。若修改角色比例，请检查 `Sprite` 的缩放、`OnHead` 的点击范围和 `Half` 的屏幕边界。片段长度变化时，请调整构建脚本中的帧数检查，并在新构建目录中生成，避免混入旧帧。
