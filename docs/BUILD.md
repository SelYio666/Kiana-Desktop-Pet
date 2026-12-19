# 构建与动画

## 编译

使用 64 位 Windows 10 或 11、.NET Framework 4.8、Windows PowerShell 5.1 或 PowerShell 7。将支持 libvpx-vp9 的 FFmpeg 加入 PATH，预留 1 GB 空间。在可写目录中执行

```powershell
git clone https://github.com/SelYio666/Kiana-Desktop-Pet.git
Set-Location Kiana-Desktop-Pet
.\build.ps1 -Test
```

脚本从 Windows 的 .NET Framework 目录调用 C# 编译器。它在 `build/` 中解码动画并写入中间文件，再将图集、图标和动画嵌入 `dist/Kiana-Desktop-Pet.exe`。构建和运行都不调用视频生成服务。发布版没有代码签名。

## 测试

构建时可省略 `-Test`。打开此选项时，脚本会等待以下两个模式执行完毕并检查退出码。

- `--check` 检查图集、透明通道、点击及拖动判定、形态切换、反弹与休眠唤醒。同时检查旧配置迁移、设置面板控件和多显示器边界判断。预览图为 `build/check.png` 与 `build/settings-preview.png`，错误写入 `build/test-error.txt`。
- `--window-test` 通过实际窗口和菜单检查 12 段动画是否随时间换帧。测试模拟全屏状态切换，检查暂时隐藏、托盘找回和安静模式。测试窗口忽略真实鼠标输入，错误写入 `build/live-error.txt`。该测试需要交互式桌面。

## 设置与显示

`src/SettingsWindow.cs` 实现形态预览、滑块和开关。`src/Preferences.cs` 负责显示策略和设置同步。全屏检测比较前台窗口矩形与桌宠所在的显示器边界，不读取窗口标题或画面。自动隐藏与手动隐藏分别记录，退出全屏不会撤销手动隐藏。若开启了任务栏自动隐藏，普通最大化窗口也可能覆盖整屏并触发隐藏。

## 替换素材

主程序在 `src/Pet.cs`。窗口通过 UpdateLayeredWindow 显示透明图像。动画按需解码，拖动和甩出使用工作区坐标。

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

素材以每秒 24 帧播放。全身拎起原片的部分发梢越过画面右缘，选用其中连续的 28 帧，其余片段为 107 帧。脚本用 libvpx-vp9 保留透明通道。中间文件以小端 Int32 保存总帧数，之后依次为每帧的 Int32 字节数和 PNG 数据。

更换角色时，建议先沿用相同的文件名、构图和尺寸。若修改图集布局，请同步修改 `LoadArt`。若修改角色比例，请检查 `Sprite` 的缩放、`OnHead` 的点击范围和 `Half` 的屏幕边界。片段长度变化时，请调整构建脚本中的帧数检查，并在新构建目录中生成，避免混入旧帧。
