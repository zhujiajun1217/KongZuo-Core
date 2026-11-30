# 第二批道具文字贴图
5张PNG，每张2048×2048 RGBA；上半正面、下半背面。配套.meta固定GUID。
正面UV offset=(0,0.5) scale=(1,0.5)；背面 offset=(0,0) scale=(1,0.5)。
sRGB底色，非无缝纹理；配合两面平面/重排UV使用，未绑定场景。
生成方式：本地Python/Pillow确定性纸纹与字体排版，无AI图像生成、无外部素材下载。
文字、纸张等级和解锁边界见交付manifest；母版无“正面/背面”等制作标签。
重新生成命令：python Tools/Batch02/generate_batch02.py
