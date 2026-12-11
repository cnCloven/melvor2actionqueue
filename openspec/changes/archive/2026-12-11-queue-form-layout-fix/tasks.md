# Tasks

## 1. 布局修复

- [x] 1.1 `ApplyCascade`：隐藏级联行时把对应 `_editor.RowStyles[i]` 置为 Absolute(0)，显示时恢复 RowHeight；验证：构建通过，各状态切换不抛异常
- [x] 1.2 `RequestedHeight`（ReasonStrip + EditorHeight + EndBoxHeight + ButtonsHeight + MinListArea）与实际布局一致；验证：UIAutomation/坐标断言——耗材技能三级级联、无限技能一级级联、未选技能三种状态下，"添加"按钮与结束条件单选组矩形完整落在窗口客户区内

## 2. 回归

- [x] 2.1 `dotnet test`（含既有队列测试）全部通过；验证：测试套件全绿
- [x] 2.2 release exe（含修复）重新发布到本地 `release\`，启动后各状态窗口高度正确、底部控件可见可点；验证：手动打开启动器逐状态检查
