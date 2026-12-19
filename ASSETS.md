# 素材说明

本项目是非官方同人作品。琪亚娜·卡斯兰娜、《崩坏3》及相关角色设计、商标等权利归各自权利人所有。

| 文件 | 内容与来源 |
| --- | --- |
| `assets/poses.png`、`assets/full.png`、`assets/desk.png` | 参考角色设定图，使用 OpenAI 图像生成工具制作的三组姿势图 |
| `assets/*-reactions.png` | 以三种形态的姿势图为参考，使用 OpenAI 图像生成工具补画的 24 张表情动作，排成三张透明图集 |
| `docs/reactions.png`、`docs/reaction-page.png` | 测试程序渲染的表情特效和点播面板 |
| `assets/*-guess.png` | 以三张表情图集为参考，使用 OpenAI 图像生成工具补画的三组猜拳动作，每组 8 个姿势 |
| `docs/gestures.png`、`docs/match-page.png` | 测试程序渲染的猜拳姿势和对局面板 |
| `assets/*-daily.png` | 以三张表情图集为参考，使用 OpenAI 图像生成工具补画的读星图、喝热饮、听歌、抱橘猫姿势，每个形态 8 张 |
| `docs/daily.png`、`docs/daily-page.png` | 测试程序渲染的日常互动效果和日常陪伴面板 |
| `assets/Kiana.ico` | 从 Q 版角色图制作的窗口和托盘图标 |
| `assets/animations/*.webm` | 使用 MiniMax H3 生成绿幕视频，经 FFmpeg 抠像、去绿边、裁切及静音处理后导出的透明动画 |
| `docs/preview.gif`、发布页演示视频 | 通过脚本依次播放三种形态的互动动画，添加标题和背景制作的演示 |
| `docs/settings.png`、`docs/companion.png`、`docs/journal.png` | 测试程序渲染的桌宠、陪伴设置和相伴手记面板，包含上述角色图 |
| `docs/crystals.png`、`docs/edge-tabs.png` | 测试程序使用现有动画和姿势图渲染的特效与贴边头像 |
| `android/movies/*.webp` | 以三种形态的比心和抱猫姿势为首帧，使用 MiniMax H3 生成 6 段视频，经 FFmpeg 去绿幕、裁切并转成透明动画 |
| `android/wardrobe.png`、`android/walk.png`、`android/gestures.png` | 使用内置 OpenAI 图像生成工具，参考已有正面、Q 版角色姿势制作的待机衣柜、走路和分帧动作图集 |
| `android/extra/*.webp` | 12 段 Q 版与 9 段全身由 MiniMax H3 生成，另外 9 段半身剪自全身素材。整理头发、坐下晃腿和追蝴蝶的全身与半身版来自分帧图集。共 36 个动画文件 |
| `android/docs/*.png`、APK 内角色素材 | Android 模拟器截图，以及基于上述图集和动画裁切、转码的 PNG 和透明 WebP。系统界面、图标和壁纸归各自权利人所有 |

仓库根目录的 MIT 许可证只适用于程序源代码和构建脚本。上述视觉素材及其在可执行文件中的副本不纳入该许可证。项目没有授予第三方角色设计或商标的使用许可。

若要用这个程序制作其他角色的桌宠，可按[构建说明](docs/BUILD.md)替换为自制或已获授权的素材。如有署名或权利方面的问题，请通过仓库 Issues 联系维护者。
