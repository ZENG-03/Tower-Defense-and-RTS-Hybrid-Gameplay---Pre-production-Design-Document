IAP 与埋点/分析设计（概要）

目标
- 为 MVP 预留并实现基础埋点与 IAP 接口，保证内测能收集关键行为数据并验证变现漏斗。

一、关键指标（KPI）
- 新手完成率（Onboarding Completion）
- 留存：D1 / D7
- 日活 DAU / 月活 MAU
- 平均单次会话时长（Avg Session Length）
- 付费转化率（Purchase Conversion）＝付费用户数 / 活跃用户数
- ARPDAU（每日人均收入）
- LTV（7/30 天）
- 崩溃率（Crashes per DAU）

二、事件埋点清单（事件名，参数）
1) session_start
- params: device_model, os, app_version, channel
- 用途：计算 DAU/留存

2) tutorial_start / tutorial_complete
- params: step_index, time_spent
- 用途：新手漏斗分析

3) level_start / level_complete / level_fail
- params: level_id, attempt_id, time_spent, money_at_start, money_at_end, wave_reached
- 用途：关卡难度、通关率分析

4) tower_built / tower_upgraded / tower_sold
- params: tower_id, level, cost
- 用途：玩法偏好、经济闭环验证

5) hero_used / hero_skill_cast
- params: hero_id, skill_id, cooldown_left
- 用途：技能使用频率与强度分析

6) virtual_currency_earned / virtual_currency_spent
- params: source (win, sale, iap_reward), amount, balance_after
- 用途：经济系统追踪

7) purchase_initiated / purchase_completed / purchase_failed
- params: product_id, price_local, currency, payment_method, success(boolean)
- 用途：付费漏斗与付费点效果评估

8) ad_shown / ad_completed / ad_failed
- params: ad_type (rewarded, interstitial), placement_id, reward_granted
- 用途：广告收益与 UX 影响监测

9) error / exception
- params: error_code, message, stack_trace(optional)
- 用途：崩溃率与问题定位

10) custom_ugc_upload / ugc_download
- params: content_id, size_bytes, author_id
- 用途：UGC 活动与收益分成后期分析

三、事件命名规范与实现注意
- 统一小写下划线命名（snake_case）
- 参数尽量标准化（如 currency 使用 ISO 4217）
- 重要事件尽量保证至少一次“防丢失”发包（本地缓存 + 重试）
- 敏感信息不可上传（用户隐私字段需脱敏或哈希）

四、IAP 集成要点
- 使用 Unity IAP 或平台 SDK（Google Play Billing, Apple StoreKit）
- 购买流程：客户端发起购买 -> 平台支付 -> 收到回调 -> 客户端上报 purchase_completed -> 后端验单（推荐） -> 发放物品/货币
- 验单建议：MVP 可先做客户端验证并上报回端，阶段后接入服务器端验证（提高安全）
- 失败与回滚：购失败需提示并回滚本地临时变化；网络异常时本地记录 pending purchase

五、分析平台与埋点实现建议
- 推荐：Firebase Analytics + Firebase Crashlytics（集成方便、免费层可用）或 Unity Analytics / Adjust（按需）
- 后端埋点：重要支付事件同时上报至自建后端（或用云函数）以做二次验证与数据一致性
- 采样策略：高频事件可做采样（如每 N 次或概率采样），但核心指标事件不采样

六、数据仓库与报表
- 事件入库：使用 BigQuery / Snowflake（或 Firebase 的 BigQuery 绑定）便于探索性分析
- 报表：至少建立留存、付费漏斗、关卡胜率、崩溃率仪表盘（Data Studio / Tableau）

七、测试与验收
- 在 QA 测试包中打开模拟付款、异常回调路径，验证 purchase_failed、purchase_completed 与 server_verify 流程
- 校验关键埋点能在分析后台看到（session_start、level_complete、purchase_completed）

八、隐私与合规
- 在隐私政策中列出使用的第三方分析/崩溃 SDK
- 遵守目标市场隐私法规（GDPR / CCPA）；若收集个人数据需提供匿名/删除选项

九、交付物（MVP 需要）
- 埋点表（CSV/Excel，可直接给策划与开发）
- 集成示例（Unity 中的事件上报封装类示例）
- IAP 验单流程文档与测试用例

—— 结束 ——
