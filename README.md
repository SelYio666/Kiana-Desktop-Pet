# 琪亚娜桌宠 · Kiana Desktop Pet

住在 Windows 桌面上的琪亚娜。点一下头顶，她会眯眼微笑。拖到任务栏边，她可以趴着睡一会儿。

**[下载 Windows 版](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/latest/download/Kiana-Desktop-Pet.exe)** · [版本记录与校验文件](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/latest) · [构建与动画说明](docs/BUILD.md)

![Q 版、全身、半身三种形态的摸头、拎起与睡眠演示](docs/preview.gif)

三种形态各有待机、摸头、拎起和睡眠动画。程序使用 C# 和 Windows Forms 编写，动画随程序一起发布。运行时静音、离线，无需账号或 API Key。

## 开始使用

在 64 位 Windows 10 或 11 上下载发布页的 `Kiana-Desktop-Pet.exe` 并双击运行。需要 .NET Framework 4.8。请先从托盘退出旧版，以免同时显示多个桌宠。

| 操作 | 反应 |
| --- | --- |
| 点头顶 | 摸头，飘出爱心 |
| 点身体 | 挥手，Q 版还会比耶 |
| 双击角色 | 在 Q 版、全身和半身之间切换 |
| 按住拖动 | 拎起角色，慢慢松手可放在指定位置 |
| 快速甩出 | Q 版和全身会在工作区边缘反弹 |
| 右键 → 休息一下 | 持续睡眠，单击叫醒 |
| 右键 → 互动动作 | 点播动作，或打个约 6 秒的盹 |
| 右键 → 退出桌宠 | 保存设置并退出 |

**找不到桌宠或点不动？** 双击任务栏通知区域里的琪亚娜头像，可以解除鼠标穿透并回到主屏幕右下角。右键托盘图标也能打开菜单。

半身会自动贴到屏幕底边。Q 版和全身可在右键菜单中打开自动漫游。三种形态分别记忆大小。关闭动态待机后，互动动画仍然可用。

设置保存在 `%LOCALAPPDATA%\KianaSimplePet\settings.txt`。退出后移走此文件，下次启动会使用默认设置。程序不会设置开机启动。

## 自行构建

在 64 位 Windows 上准备 PowerShell、.NET Framework 4.8 和支持 libvpx-vp9 解码的 FFmpeg，将 `ffmpeg.exe` 加入 PATH。在仓库根目录运行

```powershell
.\build.ps1 -Test
```

生成的文件位于 `dist\Kiana-Desktop-Pet.exe`。测试会短暂显示桌宠和菜单。普通用户直接下载发布版即可，无需安装 FFmpeg。

## 项目与授权

这是《崩坏3》琪亚娜·卡斯兰娜「终焉之律者」的非官方同人项目，与游戏官方无隶属或合作关系。角色和原作相关权利归相应权利人所有。

源代码及构建脚本采用 [MIT 许可证](LICENSE)。角色图、图标、动画和演示媒体不在代码许可范围内。素材来源和复用说明见 [素材说明](ASSETS.md)。
