# 化妆间与观众整合记录

来源：
- 化妆间：KongZuoCoreart01 备份。
- 观众及配套演出依赖：KongZuoCore art02。

已写入：
- 1992 化妆间预制体、2004 化妆间装修场景及现有完整资源。
- 主线共享剧院 Reality2004 新增装修实例，并同步旧装修显示与碰撞资源设置。
- 序章、第一章、第二章同步旧装修显示设置；保留第二章专用碰撞网格。
- 观众模型资源目录、坐姿与转头代码、配套沈芸模型/动作资源目录及场景绑定。
- 第二章导演仅合入动作时长兼容调用，保留当前项目暂停、存档与照片隔离改动。

原始文件备份：Backup/Integration-20261219-225709/original。
原有 14 个未提交文件已核对保留；其中第二章导演叠加了上述兼容调用。
manifest.json 记录来源和复制时的哈希；runtime-sync.json 记录主线同步的修改。

验证：
- 首轮 Unity 6000.3.26f1 脚本编译成功，退出码 0。
- 六个已修改场景/预制体文件的本地对象 ID 无重复。
- art02 新增资源有 78 个 Git LFS 占位文件。已从本机缓存/官方仓库恢复 6 个，剩余 72 个（含 Wong.fbx 和 ShenYun.fbx）。下载连接持续超时，已保留分段供续传。
- 完整资源检查未通过：观众模型仍为 LFS 占位内容，缺少骨骼，无法验证坐姿。
- 现有完整流程回归在 stage=101 超时：测试等待 Bootstrap 自动进入章节，当前项目已有存档选择主菜单，未修改产品逻辑迁就旧测试。
- 第二章站立交互回归遇 Unity 原生崩溃，退出码 3221225477，未取得通过结果。
- 最终 Unity 后台导入与脚本编译成功，退出码 0；已运行 KZProgressGuard.RestoreIfOrphaned，恢复崩溃测试隔离的正式进度。

备份项目缺少以下 21 个原文件（原 .meta 已留存于备份的 missing-asset-metadata 目录）：

- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/候场须知.png
- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/化妆间门匾.png
- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/天蟾舞台·抗金兵.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/妆位号牌.png
- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/良友一九三〇·剧照丙.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/良友一九三〇·剧照乙.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间墙饰/良友一九三〇·剧照甲.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/case.fbx
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/case_Albedo.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/case_Metal.png
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/case_Normal.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/lamp.fbx
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/lamp_Albedo.png
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/lamp_Metal.png
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/lamp_Normal.png
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/phone.fbx
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/phone_Albedo.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/phone_Metal.png
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/phone_Normal.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/rosewood.jpg
- Assets/KongZuo/Art/Art01/Materials/化妆间精细道具/后台号码盘.png

这些缺失会影响化妆间墙饰贴图、电话、台灯、箱子等细节，不能据此宣称装修效果已完整验证。
检查入口：KZArtIntegrationAudit.Run；Unity 日志位于 Logs/ArtIntegration-Compile.log 和 Logs/ArtIntegration-Audit.log。

续传：在项目根目录运行 python Tools/ArtIntegration/resume_lfs.py，使用同一来源提交的 GitHub 官方媒体地址，复用已下载分段并校验 SHA-256。下载完成后，运行 Unity 检查入口 KZArtIntegrationAudit.Run。

当前状态：整合已写入，原有修改保留；资源仍不完整，未通过完整视觉和播放验收。
