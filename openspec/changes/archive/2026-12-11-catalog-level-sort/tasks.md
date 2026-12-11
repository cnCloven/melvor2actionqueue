# Tasks

## 1. 数据模型与插件提取

- [x] 1.1 `CatalogNode` 新增 `Level`（int?），null 不序列化；验证：`QueueTests` 覆盖带/不带 Level 的序列化与反序列化，`dotnet test` 通过
- [x] 1.2 插件抓取叶子动作时，从配方 `Requirements`（ConditionGroup）条件组里找 `ExperienceCondition`，读 `Experience`（最低经验值），经 `StandardExperienceTable.Default.GetLevelFromXp` 换算成等级写入 `Level`；验证：真实存档跑一次目录抓取，`catalog.json` 里出现带等级的叶子（如钓鱼钓点）
- [x] 1.3 配方查不到经验条件时该动作不带 `Level`；验证：`catalog.json` 中无等级动作没有 `Level` 字段，且旧目录文件（无该字段）读取不报错

## 2. 启动器显示与排序

- [x] 2.1 级联下拉框选项显示 "名称 (Lv N)"，无等级只显示名称；验证：启动器选中技能后下拉项文本带等级后缀
- [x] 2.2 同级选项按等级升序稳定排序，无等级排最后；验证：`QueueTests` 排序测试通过，且启动器下拉顺序与测试一致

## 3. 测试收尾

- [x] 3.1 `QueueTests` 补齐等级提取换算、排序、无等级兜底、旧目录兼容用例；验证：`dotnet test` 全部通过
