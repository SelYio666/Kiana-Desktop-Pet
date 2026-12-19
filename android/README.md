# 琪亚娜桌宠 · Android 预览版 0.2.0

[下载安卓 APK](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/download/android-v0.2.0/Kiana-Pet-Android.apk) · [预览版说明与校验值](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/tag/android-v0.2.0)

面向 Android 9 及以上，已在 Android 15 模拟器测试。无需账号或网络连接。桌宠使用原生 Java 和 Android 系统组件，沿用 Windows 版角色素材。项目为非官方同人作品。

<img src="docs/home.png" width="235" alt="应用内互动界面"> <img src="docs/cat.png" width="235" alt="抱橘猫"> <img src="docs/journal.png" width="235" alt="相伴手记">

## 新动作和手记

- 0.1.0 用户直接覆盖安装即可。三种形态都能在「互动」里比心，在「日常」里抱橘猫。也可以长按悬浮角色，从菜单直接点播。
- 打开「手记」可击掌、送比心或查看心情。主动互动每 20 秒最多获得 1 点好感度，冷却中仍会回应。自动日常不加分，心情在 45 秒后恢复自在。
- 好感度达到 5、15、30、60 点时依次解锁挥手时的专属问候、双倍爱心、紫晶星光和混合特效。关闭手记里的记录开关会保留当前进度。
- 在「设置」里可以分别关闭比心和抱猫的连续动画、爱心与星光特效。关闭连续动画后使用两帧姿势图。

## 使用

1. 安装并打开应用。主界面可以直接摸头、投喂、切换形态、查看日常动作和猜拳。
2. 点「开启悬浮陪伴」，在系统列表找到「琪亚娜桌宠」，允许显示在其他应用上层，然后返回应用。通知权限用于显示常驻通知及关闭按钮。
3. 回到桌面或打开其他应用。回到桌宠主界面、锁屏、熄屏时会暂时收起。部分应用会禁止悬浮，部分厂商的省电策略可能会停止服务。
4. 关闭悬浮可用角色长按菜单、应用主按钮或通知操作。进程被终止或重启手机后需手动开启。

| 操作 | 反应 |
| --- | --- |
| 轻点头顶或身体 | 摸头、挥手。隔一秒连点三次会害羞或鼓脸。 |
| 鼓脸后 8 秒内喂饭团 | 吃完比心 |
| 双击 | 在 Q 版、全身、半身之间切换 |
| 拖动悬浮窗 | 拎起并记住新位置 |
| 长按悬浮窗 | 打开互动、睡觉、收成头像和关闭菜单 |
| 轻点头像 | 恢复原大小 |
| 日常动作中点身体 | 展示星图、递杯子、跟着节拍眨眼或蹭猫 |

<img src="docs/overlay.png" width="235" alt="悬浮比心"> <img src="docs/menu.png" width="235" alt="长按打开快捷菜单">

应用内「设置」可调悬浮大小、透明度，开关动态待机和随机日常。位置、形态、显示设置和手记保存在手机本地，应用内和悬浮窗共用。手机端暂未移植 Windows 的甩出反弹和休息计时，两个平台不共享存档。

## 权限

[跨应用显示](https://developer.android.com/reference/android/Manifest.permission#SYSTEM_ALERT_WINDOW)仅用于手动开启的悬浮窗。Android 通过[前台服务](https://developer.android.com/develop/background-work/services/fgs/service-types#special-use)保持角色显示。应用不申请联网、无障碍、录屏、麦克风或文件访问权限。悬浮窗覆盖的矩形区域会接收触摸，遮挡时可拖开或收成头像。

## 源码构建

在 Windows 上准备 JDK 21、Android SDK Platform 35、Build Tools 35.0.1 和带 libvpx、libwebp_anim 的 FFmpeg。设置 `JAVA_HOME` 和 `ANDROID_HOME`，将 FFmpeg 加入 PATH。在仓库根目录运行

```powershell
powershell.exe -NoProfile -File android/build.ps1
```

脚本从仓库的 `assets/` 拆分透明图集，将 12 个 WebM 动作转成透明动画 WebP，并复制 `android/movies/` 里的 6 段比心和抱猫动画。构建无需调用生成模型。然后使用 AAPT2、javac、D8、zipalign 和 apksigner 打包，输出 `android/dist/Kiana-Pet-Android.apk`。仅改 Java 代码时可加 `-SkipMedia`。脚本默认生成仅供本地测试的证书。正式签名请配置 `PET_STORE` 为专用密钥库的绝对路径，`PET_STORE_PASSWORD` 为密码。密钥不要提交到仓库。自行签名的 APK 无法直接覆盖安装使用另一证书签名的版本。

## 验证

在独立模拟器上安装 APK，确认无悬浮权限时可使用应用内互动。按上述步骤手动授权后，在桌面和其他应用中检查拖动、双击、长按、收起、关闭、锁屏与恢复。系统允许[应用隐藏第三方悬浮窗](https://developer.android.com/reference/android/view/Window#setHideOverlayWindows(boolean))。

代码与构建脚本使用 MIT 许可证，角色图、动画、图标及截图另见[素材说明](../ASSETS.md)。
