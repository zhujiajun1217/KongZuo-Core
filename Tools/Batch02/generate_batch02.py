DATA_JSON = '{"props": [{"id": "B2_P01", "name": "抽屉便签", "file": "T_B2_P01_DrawerNote_Atlas.png", "size": "105×65毫米", "age": 3, "where": "化妆台右抽屉内侧", "front": "那本旧节目册别扔，\\n凭证在里面。", "back": "镜背那枚铜扣，\\n向右拨开，册子在后头。\\n\\n芸", "lookFront": "先看“节目册／凭证”，这是寻找载体的提示，不是密码。", "lookBack": "翻面看“镜背铜扣／向右拨”，把下一调查点指向镜后。", "lineFront": "“她特意留着那本节目册。”", "lineBack": "“铜扣在镜子后面，先去看看。”", "event": "READ_DRAWER_NOTE / READ_DRAWER_NOTE_BACK", "evidence": "只确认线索载体与镜背操作；不涉及出走动机。"}, {"id": "B2_P02", "name": "购票凭证", "file": "T_B2_P02_PurchaseVoucher_Atlas.png", "size": "150×85毫米", "age": 2, "where": "镜后节目册封底夹层", "front": "购票凭证\\n临槐 → 江州\\n1992年7月17日\u300023:40\\n经办留记\u3000壹张\\n本凭证不作乘车使用", "back": "票买了。路费还差三块。\\n那也得去。\\n\\n七月十七\u3000芸", "lookFront": "读日期、路线、23:40和“本凭证不作乘车使用”。", "lookBack": "看旅费账和“那也得去”，确认是沈芸自己的离开意愿。", "lineFront": "“买过票，不等于已经上车。”", "lineBack": "“钱还没凑齐，她还是想走。”", "event": "READ_VOUCHER / READ_VOUCHER_BACK", "evidence": "购票安排已证；实际取票、登车、离镇仍未知。"}, {"id": "B2_P03", "name": "未寄出的信", "file": "T_B2_P03_UnsentLetter_Atlas.png", "size": "210×148毫米（折页）", "age": 2, "where": "与购票凭证同在封底夹层，独立可检视", "front": "兰：\\n承山说外面不见得好，我知道。\\n可是好不好，总该我自己看看。\\n若你愿意，等我安顿下来——", "back": "七月十七\\n\\n（此面其余留白）", "lookFront": "看沈芸谈离开与未写完的末行；不得把“兰”写成已寄达证据。", "lookBack": "看日期、折痕和没有邮戳；背面最后一行留白，不添加秘密指认。", "lineFront": "“信没有写完。她想走，也舍不得。”", "lineBack": "“没有寄出的痕迹。顾兰读没读过，还不知道。”", "event": "READ_UNSENT_LETTER / INSPECT_UNSENT_LETTER_BACK", "evidence": "沈芸的愿望与关系；不证明顾兰知道全部计划。"}, {"id": "B2_P04", "name": "许承山会合纸条", "file": "T_B2_P04_MeetingNote_Atlas.png", "size": "125×90毫米", "age": 3, "where": "服装间许承山工作服内袋", "front": "芸：\\n换幕的时候你从化妆间把包拿过来，\\n我先去把东西放好。\\n十一点，后门碰头，\\n我们一道去车站。\\n——承山", "back": "七月十七\\n\\n（折痕处略有铅笔蹭印，无新增正文）", "lookFront": "一次读完，不折叠遮蔽“我们一道去车站”；笔迹与署名同时可见。", "lookBack": "核对同日日期、反复折叠与工作服内袋保存痕迹。", "lineFront": "“十一点在后门碰头。他确实打算陪她去车站。”", "lineBack": "“同一天的纸条。刚才那段残响没有说完。”", "event": "READ_XU_NOTE / INSPECT_XU_NOTE_BACK", "evidence": "有共同离开计划；不能证实兑现，不能证明他没有控制或伤害行为。"}, {"id": "B2_P05", "name": "旧戏箱钥匙登记标签", "file": "T_B2_P05_KeyRegister_Atlas.png", "size": "140×90毫米", "age": 4, "where": "服装间靠墙旧戏箱侧面，可取下翻检", "front": "长明戏楼\u3000道具登记\\n地下道具仓／旧铁锁戏箱\\n保管钥匙：周明生\\n登记：一九九二年七月", "back": "归还时请放回原挂处。\\n\\n木工复核\u3000许承山", "lookFront": "比对“周明生／钥匙／旧铁锁戏箱”，关联第一章遗物。", "lookBack": "观察许承山复核署名与P04署名笔势；只作辅助来源核验。", "lineFront": "“周明生的钥匙，原来还有这处用途。”", "lineBack": "“许承山复核过登记。他在这里做木工。”", "event": "READ_KEY_TAG / INSPECT_KEY_TAG_BACK", "evidence": "钥匙用途有现实依据；不揭示箱内物品，也不证明票在箱中。"}], "shots": [["XU_00", "00–03", "玩家原位，朝桌角红线；进入检视前保存站位", "红线轻动，2004环境退至-6dB", "无", "SFX_XU_THREAD_RUB@0.2；AMB_2004_ROOM淡出1.5秒", "已读P02正面＋P03正面，手动查看红线；仅触发一次"], ["XU_01", "03–08", "35mm等效，中景，眼高1.55m；不横移", "1992暖光；沈芸把布衣收进布包", "无", "AMB_1992_BACKSTAGE@3.0；SFX_BAG_CLOTH@4.0", "镜头不展示包内车票"], ["XU_02", "08–13", "门口侧中景；先听声后见人", "许承山进门，停下回头听走廊", "许：你不能现在走。", "SFX_XU_STEPS@8.0；VO_XU_01@10.0；AMB_HALL_MURMUR@11.0", "不加反派重击或威胁低频"], ["XU_03", "13–20", "50mm双人中近景；沈芸保留完整面部", "沈芸停下收包，转身；许抬手尚未碰她", "沈：你不是说会和我一起吗？／许：我知道。可外面还有人，再等一会儿。", "VO_SHEN_01@13.4；VO_XU_02@16.0", "这是已有疑点中的反证，不允许删句强化诬指"], ["XU_04", "20–26", "50mm沈芸近景后接双人侧面", "沈芸拎包准备过门；许下意识伸手", "沈：你是不是也觉得，我不该走？", "VO_SHEN_02@20.5；SFX_BAG_LIFT@24.0", "不展示锁门、钥匙或电闸"], ["XU_05", "26–32", "65mm手腕近景，接50mm中景；不慢放", "许抓腕一次；沈芸立即挣开；许手停在半空", "许：我不是那个意思。／沈：那就放开。你不能替我决定。", "SFX_SLEEVE_GRIP@26.3；VO_XU_03@26.6；SFX_SLEEVE_RELEASE@28.3；VO_SHEN_03@28.6", "抓腕是可确认行为；不美化、不重复、不加暴力升级"], ["XU_06", "32–36", "35mm门口全身双人；固定", "许站在门口，沈芸与他保持距离；画面在下一动作前断开", "无", "AMB_1992_BACKSTAGE于35.5淡出0.25秒；SFX_ECHO_CUT@35.8", "不展示他后来让路或不让路；不伪造完整因果"], ["XU_07", "36–41", "回到2004保存视角，0.4秒淡回；无强制转头", "红线停止；恢复玩家操作", "林：他说‘不能现在走’……是说不许离开小镇，还是还有别的事？", "AMB_2004_ROOM淡入0.8秒；VO_LIN_XU_01@37.0", "仅写入冲突已见／动机待查，开放暂时假设"]], "beats": [["B01", "取得P02前后", "离开安排成立", "23:40凭证＋旅费账", "她准备离镇", "已证：购票安排；未知：是否登车", "不写“她已走了”"], ["B02", "读P03，调查红线", "保留两人关系的复杂性", "承山劝她考虑外界；沈芸坚持自决", "两人亲密但意见不同", "未寄信已读", "不给单一恶人标签"], ["B03", "首次XU残响", "先误导：阻止离开？", "抓腕、挡门、‘不能现在走’；同时保留‘会和我一起’", "玩家可能怀疑许在控制她", "冲突行为已证／动机未知", "不把玩家猜测写成案件事实"], ["B04", "残响结束后0–20秒", "消化窗口", "可选假设：阻拦离开／时间另有安排／无法判断", "可以暂时下判断", "所有选项均能继续，无正确音效", "不是卡关或评分题"], ["B05", "进入服装间", "给可验证的新来源", "工作服名签‘许承山’，内袋折纸", "寻找当晚安排", "衣袋可检视", "不靠不明作者纸条单独洗白"], ["B06", "完整阅读P04", "后翻案：重新解释‘现在’", "十一点后门碰头＋一道去车站＋同日署名", "他有帮她离开的计划", "修正：计划共同离开；仍保留抓腕事实", "不写“许完全无辜”或“已经一起上车”"], ["B07", "P05与钥匙关联", "把注意力移向现实用途", "保管钥匙周明生／旧铁锁戏箱", "沈芸取钥匙可能为找东西", "现实用途已证；取钥匙目的未定", "不揭箱内车票或顾兰藏票"], ["B08", "后续东门短残响（接口）", "限制翻案结论", "起火后沈芸仍试图开门", "计划没有直接等于成功离开", "是否登车仍未知；继续调查门", "不揭锁门者、断电者、遇难结局"]]}'
DOC_TEXT = "# 《空座》第二章 · 化妆台与许承山交付包\n版本：B2 v1.0｜2026-11-30｜策划、对白、分镜、文字贴图、检视台本\n\n## 交付范围与依据\n本包交付六项：三步谜题和卡关提示、残响镜头/动作/音效cue表、纸条反转节拍、道具完整文案和老化规格、第二批5张正反面贴图图集、逐件检视台本。未实现Unity场景交互、Timeline、配音或音效文件；cue表中的资源ID是待制作清单，不代表已有音源。现有序章与第一章场景不修改。\n\n依据用户原稿《空座》序章与前两章剧情剧本_V0.3_30-40分钟版.docx的2-3～2-6；用完整剧情剧本v0.1和游戏剧本大纲核对人物与后续真相边界。原V0.3采用抽屉便签→布袋节目册；本次按用户明确指定，改为抽屉→镜后→节目册封底夹层。只调整寻物顺序，不新增数字密码、不改人物因果。本包新增物证背面、铜扣结构、复核署名、细分提示和cue时间均为本次制作稿，未冒充原稿既有事实。\n\n已经删掉的后台入口小桌、旧镜、凳子不恢复。谜题使用化妆间内部已有的主化妆台/墙镜；镜后是墙镜背板的小储物槽，夹层是节目册的封底口袋，不是建筑夹层或新增密室。\n\n## ① 化妆台三步谜题：抽屉→镜后→夹层\n目标：用约3分钟可控探索，证明沈芸有具体离镇安排，并读到未寄信；不证明她登车，不提前揭断电、藏票者或死因。新玩家目标中位用时180秒，含阅读；不是倒计时。\n\n| 步骤/预算 | 可见目标与玩家输入 | 因果线索 | 反馈与保存 | 下一目标 |\n|---|---|---|---|---|\n| S0，0–15秒 | 进入化妆间；主化妆台右抽屉露出纸角；E查看，拖动/转动或翻面 | 纸角保证站在桌前即可发现；其他抽屉给“空的”一次反馈 | 进入DRAWER_SEEN；开启提示计时 | 查看抽屉便签 |\n| S1，15–55秒 | E拉开右抽屉，检视P01正反面 | 正面“节目册／凭证”；背面“镜背铜扣向右拨” | 一声木轨摩擦；P01录入笔记；读背面置DRAWER_NOTE_BACK_READ | 检查墙镜背面铜扣 |\n| S2，55–100秒 | 镜右侧有宽度明确的铜扣热点；E拨扣，E打开侧背板，取出节目册 | 铜扣右侧有擦亮弧痕；不需要玩家把整面镜子举起或站上桌 | 扣响、背板开，节目册落入检视；MIRROR_CACHE_OPEN；笔记保存位置 | 检查节目册封底 |\n| S3，100–180秒 | 翻到封底，看到内衬翘边与一截凭证纸；E揭开夹层 | 接缝宽、翘边明显；检视文字：“封底比别处厚” | 干纸摩擦；P02、P03分别成为可检视物；COMPARTMENT_OPEN；两件证据必定写入背包 | 读购票凭证和未寄信，再调查桌角红线 |\n\n操作约定：E调查/执行当前热点；检视中提供“翻到背面／查看正面／放回”，实际键位由后续检视UI统一映射；Esc退出不清空步骤。不要把E翻面与E关闭阅读放在同一帧消费。镜后取物只需一次，空槽此后可查但不再产出副本。反向先看镜扣、先翻到封底也可解，不以“未读提示”硬锁真实可见物；缺失证据用笔记回溯补齐。没有工具消耗、失败重置、抽屉顺序惩罚。\n\n最小状态：DRAWER_OPEN、P01_FRONT_READ、P01_BACK_READ、MIRROR_CACHE_OPEN、PROGRAM_ACQUIRED、COMPARTMENT_OPEN、P02_FRONT_READ、P02_BACK_READ、P03_FRONT_READ、XU_ECHO_SEEN、P04_FRONT_READ、P05_FRONT_READ。道具获取与阅读分开存；重复打开仅重看，不重复奖励或重播。残响只要求P02_FRONT_READ、P03_FRONT_READ且主动检查红线；背面旅费账不是唯一主线锁。P01翻面提示已提示过但未读也不阻止S2。\n\n### 分层卡关提示：可直接使用的文案\n计时按当前步骤无有效进展累计，打开文档阅读、暂停、检视旋转和无障碍朗读时暂停；有新进展即清零。轻提示只播一次；笔记提示由玩家展开；不在2分钟时自动解题。关闭提示选项仍可在调查笔记手动查看。\n\n| 当前状态 | 45秒环境反馈 | 75秒林砚轻提示 | 120秒笔记明确提示 |\n|---|---|---|---|\n| 未开右抽屉 | 纸角在暖光中形成浅色轮廓，不闪烁 | “右边抽屉里，好像夹着一张纸。” | “化妆台右抽屉：拉开后拿起便签。” |\n| 已见P01正面，未见背面 | 检视UI静态显示“可翻面”图标 | “这张纸背面，也有字。” | “翻看抽屉便签背面，查看镜背铜扣的提示。” |\n| 镜扣未开 | 铜扣弧形磨痕边缘提亮一次 | “纸上说的是镜背，铜扣就在镜子右边。” | “靠近墙镜右侧，调查铜扣并向右拨开；不用移动整面镜子。” |\n| 已得节目册，未开夹层 | 封底内衬边缘自然翘起 | “封底比前面几页厚，边角还翘着。” | “检视节目册，翻到封底，调查翘起的内衬，打开封底夹层。” |\n| 夹层已开，但未读凭证或信 | 背包新物件有静态未读点 | “里面还有东西没看完。” | “背包里阅读购票凭证和未寄出的信；读完后调查桌角旧红线。” |\n| 残响后不知去向 | 服装间门牌在正常路线内可见 | “那件工作服，也许还留着他的东西。” | “到化妆间旁的服装间，检查挂着‘许承山’名签的工作服内袋。” |\n\n错误反馈：“这个抽屉里没有别的东西。”／“背板已经打开了。”／“这里只剩节目册留下的灰印。”／“夹层里的东西已经收好了，可以在背包重看。”读过凭证后退出：“沈芸原计划23:40离镇；是否登车，仍没有证据。”\n\n## ② 许承山残响：镜头、动作、声音\n主残响41秒，前置检视/结束思考另预算60～120秒。时间是导演轴上的相对秒数，允许配音落地后整体伸缩，不允许裁掉改变证据含义的台词。完整逐行表见02_残响镜头与音效Cue.csv。\n\n全段不越过门口视角去拍配电室，不展示20:13或电闸；不用“反派专属”动机音乐替人物定罪。只表现真实冲突与记忆缺口。对白字幕默认开，抓腕与松手的动作也有可读画面；低动态音量模式仍听清对白。音效方向以人物/门口世界坐标定位，VO居中保清晰。所有cue通过XU_ECHO实例唯一ID去重；退出/跳过时统一淡出，恢复2004环境声与保存视角。\n\n首次残响允许暂停与字幕回看，不强迫无法跳过；“跳过”确认后展示静态摘要“他抓住她手腕、她挣开；他挡在门口，后续动作未显现”，再提交XU_ECHO_SEEN。重播可随时退出，不重复发放证据；打断退出或读档发生在提交之前时，允许重新触发。结束只有在玩家关闭摘要/恢复操作后才开始下一提示计时。不得在抓腕瞬间冻结角色让玩家误以为场景仍可操作。\n\n主观假设UI：“阻拦离开／时间另有安排／无法判断”，不计分、不锁门、不放正确或错误音效。初始笔记：“已见：抓腕、挣脱、挡门。待查：‘现在’指什么，他后来是否让开。”角色越界行为不能因P04被改成“误会，什么也没发生”。\n\n## ③ 纸条反转节拍\n详表见03_纸条反转节拍.csv。总顺序：离开计划→关系冲突→不完整残响→保留假设→实名工作服→完整纸条→钥匙用途关联→东门事实进一步限制结论。\n\n公平误导来自截断残响的证据不足，不来自隐藏已经翻开的纸条后半句。P04正面一次完整呈现，检视没有“先读威胁话、翻面才出现免责句”的强行设计。若玩家先拿P04再触发残响，台词改为：“纸条说要一起走，可他刚才还是抓住了她。那段争执还缺一截。”笔记直接保存两件事实并列，不能让系统强制忘记已读证据。\n\nP04正面阅读后替换旧假设的显示标签为“已修正”，旧内容仍在历史记录可见；新增“共同离开计划有书面依据／是否执行未知”。不要弹“凶手排除”。P05只把钥匙与道具仓物件联系起来，不把“地下”变成第二章必须进入B1的新任务。顾兰纸套和“车票怎么不见了”继续作为可选后续素材，本批未制作，不能假称这5张已经覆盖它们。\n\n## ④ 道具文字、纸质与老化\n五件正文、背面、尺寸与检视台本均以delivery_manifest.json为唯一文字源；CSV和贴图由同一源生成，防止改字不同步。\n\n老化分级：1轻微米白、无断裂；2十二年室内夹藏，边缘茶黄与柔和折痕；3多次折叠携带，折线发白、轻指油/单侧潮斑；4长期外露，边黄明显、装订孔磨损，关键字保持可读；5严重烧蚀仅限非关键背景。本批不采用5级。2004检视的是1992遗留物，不能把受保护夹层纸烧成火灾现场焦炭，不能让所有纸张具有同一水渍和破口。\n\n- P01三级：普通便笺，右下角油渍，单横折；正反面撕边一致，纸张颜色可和沈芸手记接近，但不靠颜色成为唯一解法。\n- P02二级：薄米黄凭证纸，无现代二维码/身份证号/实名系统图标；非真实铁路票样，画面须明确写“不作乘车使用”，不能做成检过票的存根。印刷正文深褐，背面楷体手记。无验票孔。\n- P03二级：暖白信纸，三折，未封口/未寄出，墨线稳定；不加邮戳、泪滴、血迹或已经寄达的收件地址。背面括号说明只用于本台本，实际贴图仅写“七月十七”，余白。\n- P04三级：工作服内袋折纸，双向折痕、边缘手汗、灰尘；全文连续清楚；正面末行署名和背面日期同等清晰。背面括号制作说明不印成正文；不添加断电计划。\n- P05四级：厚卡登记签，两处穿孔/压痕，边缘积灰；正文日期和保管人不可缺笔。背面复核签名是本次新增辅助核验，不能独立替代正面会合内容。无“票已存地下”字样。\n\n## ⑤ 第二批5张贴图与导入规格\n交付Textures目录恰好5张PNG，均2048×2048、RGBA、sRGB底色图；每张上半正面、下半背面，Unity UV：正面offset(0,0.5)/scale(1,0.5)，背面offset(0,0)/scale(1,0.5)。UV是完整半图，纸边透明留白，不另裁切以免坐标漂移。正反面使用同一外轮廓；不写“正面/背面”在实际纸面上。小件实体按表中毫米尺寸制作，检视时放大到屏幕可读，场景中不必把纸做成巨幅标语。\n\n这些是可导入的道具底色图集，不是表面法线/粗糙度，也不是已套到现有模型的材质。原FBX不可默认使用本UV；程序或美术需要两面独立平面/UV重排。建议检视纸面使用双面薄片：背面UV显式映射，避免正面文字镜像透印。Alpha Clip阈值约0.5，测试灰边；正常纸面不做半透明；金属度0，粗糙度建议0.85～0.95。\n\n贴图中仅关键可见文字，台本括号不是正文。正反面全部文字有中文重排阅读层，显示尺寸不足时按钮“阅读”打开同一manifest正文。保留原PNG作为母版，不用有损JPG覆盖。命名和UV清单见README。首次导入可启用mipmap，检视画面确认中文笔画不糊；本包附.meta以固定GUID，未绑定场景。\n\n## ⑥ 检视台本、事件与验收\n见06_逐件正反面检视台本.md和06_检视脚本.csv。此处“检视脚本”是逐件内容、表演和事件台本/机器可读数据，不是已接入工程的C#检视系统；符合本次确认的文档交付范围。\n\n进入任一道具：先完整正面，0.2秒缓入、随玩家自由停留；翻面动画约0.35秒，可跳过动画但不替玩家自动阅读。关键阅读标记只由显式“阅读/确认”提交，不能由悬停、打开背包或镜头扫过自动获得。P01背面引导镜后；P02背面丰富人物；P03背面核对未寄状态；P04一次完整翻案；P05关联钥匙。每件背面都有调查目的，空白不塞新凶手线索。\n\n可访问性：全文文本层和可调字级；不以音效/颜色/笔迹比较作唯一通路；字幕包括“木轨摩擦”“铜扣轻响”等必要环境声。证据笔记记录来源位置、阅读面和事实/推测区别。退出后放回原位或背包固定槽，不丢失、不重复生成。\n\n验收：5张图集可打开、2048×2048 RGBA、10面文字与manifest一致；中文字不越纸边；P04全句“我们一道去车站”不被折痕遮挡；P02没有检票事实；三步允许逆序、不软锁；保存于任一步可恢复；三档提示不抢阅读时间；P04先读分支不倒退；残响跳过/中断/重播不重复发放；第二章结尾不泄露断电者、锁门者或死亡结局。后续落地需3名未读剧本玩家实测提示与通关用时，本包不宣称完成了这些试玩。\n"
from pathlib import Path
import json,csv,random,math,uuid
from PIL import Image,ImageDraw,ImageFont,ImageFilter
import numpy as np
ROOT=Path.cwd()
OUT=ROOT/'Docs/第二章交付_B2_20261130'
TEX=ROOT/'Assets/KongZuo/Art/Batch02_Documents/Textures'
OUT.mkdir(parents=True,exist_ok=True);TEX.mkdir(parents=True,exist_ok=True)
data=json.loads(DATA_JSON)
(OUT/'delivery_manifest.json').write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf-8')
(OUT/'01_第二章策划交付.md').write_text(DOC_TEXT,encoding='utf-8')
def writecsv(name,head,rows):
 with (OUT/name).open('w',encoding='utf-8-sig',newline='') as f:
  w=csv.writer(f);w.writerow(head);w.writerows(rows)
writecsv('02_残响镜头与音效Cue.csv',['镜号','秒数','镜头','动作','台词','声音cue与触发时间','边界/条件'],data['shots'])
writecsv('03_纸条反转节拍.csv',['节拍','触发','目的','可见证据','玩家理解','笔记状态','不得透露'],data['beats'])
writecsv('04_道具清单与全文.csv',['ID','道具','实体尺寸','老化等级','位置','正面全文','背面全文','事实边界'],[[p['id'],p['name'],p['size'],p['age'],p['where'],p['front'],p['back'],p['evidence']] for p in data['props']])
rows=[];inspection=['# 逐件正反面检视台本\n版本B2 v1.0｜内容/交互台本，尚未接入Unity。\n']
for p in data['props']:
 inspection+=['## '+p['id']+' '+p['name'], '位置：'+p['where']+'。','正面看点：'+p['lookFront']+'\n\n正面旁白：'+p['lineFront'],'背面看点：'+p['lookBack']+'\n\n背面旁白：'+p['lineBack'],'事件：'+p['event']+'。\n\n可写入的证据：'+p['evidence']+'\n']
 for side in ['Front','Back']:
  k='front' if side=='Front' else 'back';look='look'+side;line='line'+side
  rows.append([p['id'],p['name'],'正面' if side=='Front' else '背面',p[k],p[look],p[line],p['event'].split(' / ')[0 if side=='Front' else 1],p['evidence']])
(OUT/'06_逐件正反面检视台本.md').write_text('\n\n'.join(inspection),encoding='utf-8')
writecsv('06_检视脚本.csv',['道具ID','道具','面','全文/制作备注','看点','林砚台词','阅读事件ID','证据边界'],rows)
fontprint='C:/Windows/Fonts/STSONG.TTF';fonthand='C:/Windows/Fonts/simkai.ttf'
checks=[];thumbs=[]
W=2048;H=1024
def paper(seed,level):
 rng=np.random.default_rng(seed)
 yy,xx=np.mgrid[0:H,0:W]
 edge=np.minimum.reduce([xx/140,(W-1-xx)/140,yy/105,(H-1-yy)/105])
 edge=np.clip(1-edge,0,1)
 noise=rng.normal(0,1.65,(H,W))
 rgb=np.zeros((H,W,3),np.float32);base=[223,211,179] if level>=3 else [235,224,197]
 for c in range(3):rgb[:,:,c]=base[c]+noise-edge*(10+level*2)*(1+c*.28)
 # Modest irregular age staining, not baked lighting or obscuring key letters.
 for j in range(10):
  cx=rng.choice([rng.integers(30,140),rng.integers(W-170,W-30)]);cy=rng.integers(50,H-50)
  spot=np.exp(-(((xx-cx)/rng.integers(25,100))**2+((yy-cy)/rng.integers(20,75))**2))
  rgb-=spot[:,:,None]*np.array([5,9,13])[None,None,:]*(level/3)
 rgba=np.dstack([np.clip(rgb,0,255).astype('uint8'),np.full((H,W),255,dtype='uint8')])
 im=Image.fromarray(rgba)
 mask=Image.new('L',(W,H));draw=ImageDraw.Draw(mask);rr=random.Random(seed)
 top=[(x,55+rr.randrange(-5,6)) for x in range(65,W-64,18)]
 right=[(W-65+rr.randrange(-4,5),y) for y in range(55,H-54,18)]
 bottom=[(x,H-55+rr.randrange(-5,6)) for x in range(W-65,64,-18)]
 left=[(65+rr.randrange(-4,5),y) for y in range(H-55,54,-18)]
 draw.polygon(top+right+bottom+left,fill=255)
 im.putalpha(mask);d=ImageDraw.Draw(im)
 fold=H-100
 d.line([(80,fold),(W-80,fold+2)],fill=(164,142,105,255),width=2)
 d.line([(80,fold+4),(W-80,fold+6)],fill=(238,225,195,255),width=3)
 if level>=3:
  d.line([(100,85),(104,H-85)],fill=(195,173,133,255),width=2)
 if seed==5:
  for x in [140,W-140]:d.ellipse((x-10,92,x+10,112),fill=(75,65,48,255))
 return im
for n,p in enumerate(data['props'],1):
 atlas=Image.new('RGBA',(2048,2048),(0,0,0,0))
 for face,key in enumerate(['front','back']):
  im=paper(n,p['age']);d=ImageDraw.Draw(im)
  content=p[key].split('\n');content=[l for l in content if not l.startswith('（')]
  fontpath=fontprint if (key=='front' and n in [2,5]) else fonthand
  longest=max(len(l) for l in content);fontsz=min(82,int(1670/max(longest,1)),int(690/max(len(content),1)))
  font=ImageFont.truetype(fontpath,fontsz);lineh=int(fontsz*1.32)
  y=(H-lineh*len(content))//2
  for line in content:
   x=175
   if n in [2,5] and key=='front':
    x=(W-d.textlength(line,font=font))//2
   box=d.textbbox((x,y),line,font=font)
   assert box[0]>=100 and box[2]<W-100 and box[1]>90 and box[3]<H-90,(p['id'],box)
   d.text((x,y),line,font=font,fill=(56,45,37,255))
   checks.append({'id':p['id'],'side':key,'text':line,'bbox':list(box),'font_px':fontsz})
   y+=lineh
  if n==2 and key=='front':
   d.rectangle((125,105,W-125,H-105),outline=(118,83,66,255),width=3)
  atlas.alpha_composite(im,(0,face*H))
 atlas.save(TEX/p['file'])
 thumbs.append(atlas)
def meta(p,folder=False):
 m=Path(str(p)+'.meta')
 if m.exists():return
 guid=uuid.uuid5(uuid.NAMESPACE_URL,'kongzuo/b2/'+p.relative_to(ROOT).as_posix()).hex
 if folder:
  m.write_text('fileFormatVersion: 2\nguid: '+guid+'\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
 else:
  m.write_text('fileFormatVersion: 2\nguid: '+guid+'\nTextureImporter:\n  serializedVersion: 13\n  externalObjects: {}\n  mipmaps:\n    enableMipMap: 1\n    sRGBTexture: 1\n  isReadable: 0\n  textureFormat: 1\n  maxTextureSize: 2048\n  textureSettings:\n    serializedVersion: 2\n    filterMode: 1\n    aniso: 1\n    mipBias: 0\n    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n  textureType: 0\n  textureShape: 1\n  alphaUsage: 1\n  alphaIsTransparency: 1\n  textureCompression: 0\n  userData: B2 front upper half; back lower half\n  assetBundleName: \n  assetBundleVariant: \n',encoding='utf-8')
for p in [TEX.parent,TEX]:meta(p,True)
for p in TEX.glob('*.png'):meta(p)
# Legible visual review: each card remains 840x840, 2 rows.
contact=Image.new('RGB',(2520,1800),(35,36,37));d=ImageDraw.Draw(contact)
for i,(im,p) in enumerate(zip(thumbs,data['props'])):
 x=(i%3)*840;y=(i//3)*900
 d.text((x+25,y+12),p['id']+' '+p['name'],font=ImageFont.truetype(fonthand,28),fill='white')
 thumb=im.resize((820,820),Image.Resampling.LANCZOS)
 contact.paste(thumb,(x+10,y+60),thumb)
contact.save(OUT/'05_第二批贴图总览.jpg',quality=95)
readme='''# 第二批道具文字贴图
5张PNG，每张2048×2048 RGBA；上半正面、下半背面。配套.meta固定GUID。
正面UV offset=(0,0.5) scale=(1,0.5)；背面 offset=(0,0) scale=(1,0.5)。
sRGB底色，非无缝纹理；配合两面平面/重排UV使用，未绑定场景。
生成方式：本地Python/Pillow确定性纸纹与字体排版，无AI图像生成、无外部素材下载。
文字、纸张等级和解锁边界见交付manifest；母版无“正面/背面”等制作标签。
重新生成命令：python Tools/Batch02/generate_batch02.py
'''
(TEX.parent/'README.md').write_text(readme,encoding='utf-8')
report={'atlas_count':len(list(TEX.glob('*.png'))),'face_count':10,'checks':checks,'dimensions':{},'notes':'Exact text drawn from manifest using installed Chinese fonts; visual review required.'}
for p in TEX.glob('*.png'):
 im=Image.open(p);assert im.size==(2048,2048) and im.mode=='RGBA';report['dimensions'][p.name]=list(im.size)
(OUT/'QA_贴图校验.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps({'out':str(OUT),'textures':str(TEX),'pngs':report['atlas_count'],'text_lines':len(checks)},ensure_ascii=True))
