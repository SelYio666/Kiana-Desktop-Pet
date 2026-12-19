# 琪亚娜桌宠 · Android 1.0 Beta 1

[完整版 APK · 115 MiB](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/download/android-v1.0.0-beta.1/Kiana-Pet-Android.apk) · [基础版 APK · 64 MiB](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/download/android-v1.0.0-beta.1/Kiana-Pet-Lite.apk) · [离线扩展包 · 51 MiB](https://github.com/SelYio666/Kiana-Desktop-Pet/releases/download/android-v1.0.0-beta.1/Kiana-Offline-Pack.zip)

支持 Android 9 及以上。0.1 和 0.2 用户直接覆盖安装。两个 APK 共用签名、包名和本地数据。完整版已经带有全部资源，基础版可以在「设置 → 导入资源包」中直接选 ZIP，不用解压。应用离线运行，无需 Key。

<img src="docs/stage.png" width="235" alt="动作剧场"> <img src="docs/closet.png" width="235" alt="衣柜"> <img src="docs/beta.png" width="235" alt="抱枕入睡">

## 开始陪伴

1. 应用内可直接互动。点「开启悬浮陪伴」并允许在其他应用上层显示，回桌面后即可见到她。回到本应用、锁屏或熄屏时暂停显示。
2. 单击头顶摸头，点身体打招呼。连续轻点三次会害羞或跺脚，鼓脸后 8 秒内喂饭团会收到比心。双击切换形态。长按打开互动菜单。
3. 拖动可移动角色，双指缩放可调整大小。放到左右边缘时会吸附并收成半个头像，轻点展开。设置中可以分别关闭吸附、半隐藏、气泡和横屏缩小。
4. 底部漫游和闲置省电按需开启。Q 版和全身用迈步图集，半身沿底边移动。开启省电后，闲置 30 秒转为静态待机并暂停漫游和随机活动。长按菜单、通知或应用主按钮可关闭悬浮。进程退出后需手动重启悬浮。

## 衣柜、动作和生活

- 「互动」可打开衣柜、动作剧场或送礼。除终焉原装，还可选猫耳日常、兔兔睡衣、圣芙蕾雅校服、冬日毛衣和夏日休闲。五套衣服是待机立绘，三种形态可用。动作和走路时暂时穿原装。夜间睡衣可选，手动换装会关闭自动切换。
- 12 个动作包括揉眼哈欠、伸懒腰、跺脚、转圈、擦眼泪、探头、听歌、抱枕睡觉、挥手、整理头发、坐下晃腿和追蝴蝶。三种形态共 36 段。半身有 9 段来自全身素材的特写。全身和半身的整理头发、坐下晃腿、追蝴蝶采用分帧播放。部分视频有轻微构图变化。
- 「日常」可保持读书、喝饮料、听歌或抱猫，点身体听她回应。作息按手机时间变化，含早安、午饭、下午茶、晚间陪伴、节日、生日、充电水晶和低电量提醒。可以关闭。
- 番茄钟为单次计时，喝水提醒按间隔重复。仅在主界面或悬浮窗可见时显示，熄屏期间顺延至再次可见。用同一入口可取消。未使用系统精确闹钟。
- 「手记」内可查看当月相伴日历、成就、已收集动作和心情。点日历设生日，只存月日。亲密度共 10 级，每 20 秒最多加 1 点，每天最多加 12 点，满级 420 点。缺席不扣分。原先的好感度保留。
- 「设置」底部可导出或恢复 JSON。恢复前先备份，恢复会覆盖成长记录、生日和衣柜选择。个人存档与资源包分开，两个平台暂不互通。

<img src="docs/overlay.png" width="225" alt="悬浮台词"> <img src="docs/walk.png" width="225" alt="底边漫游"> <img src="docs/journal.png" width="225" alt="相伴手记">

## 权限

[跨应用显示](https://developer.android.com/reference/android/Manifest.permission#SYSTEM_ALERT_WINDOW)仅用于手动开启的悬浮窗。Android 通过[前台服务](https://developer.android.com/develop/background-work/services/fgs/service-types#special-use)保持角色显示。应用不申请联网、无障碍、录屏、麦克风或文件访问权限。悬浮窗覆盖的矩形区域会接收触摸，遮挡时可拖开或收成头像。

## 源码构建

在 Windows 上准备 JDK 21、Android SDK Platform 35、Build Tools 35.0.1 和带 libvpx、libwebp_anim 和动画 WebP 解码的 FFmpeg 9。设置 `JAVA_HOME` 和 `ANDROID_HOME`，将 FFmpeg 加入 PATH。在仓库根目录运行

```powershell
powershell.exe -NoProfile -File android/build.ps1
```

脚本从仓库的 `assets/` 拆分透明图集，将 12 个 WebM 动作转成透明动画 WebP，并复制 `android/movies/` 里的 6 段比心和抱猫动画。构建无需调用生成模型。然后使用 AAPT2、javac、D8、zipalign 和 apksigner 打包，输出 `android/dist/Kiana-Pet-Android.apk`。默认还会将 `extra` 下的 36 段动画和衣柜打包，使用 `-Lite` 构建基础版。仅改 Java 代码时可加 `-SkipMedia`。脚本默认生成仅供本地测试的证书。正式签名请配置 `PET_STORE` 为专用密钥库的绝对路径，`PET_STORE_PASSWORD` 为密码。密钥不要提交到仓库。自行签名的 APK 无法直接覆盖安装使用另一证书签名的版本。

## 验证

用 Python 和 Pillow 运行 `python android/tests/verify.py android/dist/Kiana-Pet-Android.apk` 检查完整包，基础包追加 `--lite`。已在 Android 15 模拟器测试多种屏幕尺寸。不同厂商的真机后台策略仍需验证。

在独立模拟器上安装 APK，确认无悬浮权限时可使用应用内互动。按上述步骤手动授权后，在桌面和其他应用中检查拖动、双击、长按、收起、关闭、锁屏与恢复。系统允许[应用隐藏第三方悬浮窗](https://developer.android.com/reference/android/view/Window#setHideOverlayWindows(boolean))。

代码与构建脚本使用 MIT 许可证，角色图、动画、图标及截图另见[素材说明](../ASSETS.md)。
