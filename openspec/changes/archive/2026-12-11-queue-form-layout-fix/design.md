# Design

## Context

MainForm 按 `QueueForm.RequestedHeight`（= ReasonStrip + EditorHeight + EndBoxHeight + ButtonsHeight + MinListArea）定窗口高度。实测（UI Automation）：耗材技能三级级联状态下，"添加"按钮渲染在窗口底边之下约 42px、"耗尽"单选下半截被裁——控件存在但不可见。根因：级联编辑器 `_editor` TableLayoutPanel 的四行都是 Absolute(30) 行高，隐藏行不塌缩仍占空间；而 `EditorHeight`（QueueForm.cs）只统计可见行数，两者不一致导致 RequestedHeight 低估实际高度。

## Goals / Non-Goals

**Goals:**
- RequestedHeight 与实际布局高度一致
- 所有技能选择状态下底部控件完整可见、可点击

**Non-Goals:**
- 不改 plans.json/catalog.json、不改插件逻辑
- 不做窗口可缩放改造（保持 FixedSingle）

## Decisions

1. **隐藏的级联行把行高置零**
   在 `ApplyCascade` 里与可见性切换同步设置 `_editor.RowStyles[i] = Absolute(0)`（隐藏）或 `Absolute(RowHeight)`（显示），与 `UpdateEndBox` 对 `_endBox.RowStyles[1]/[2]` 的既有做法一致。这样实际布局高度 == EditorHeight（可见行数 × RowHeight），RequestedHeight 不再低估。
2. **保持 RequestedHeight = ReasonStrip + EditorHeight + EndBoxHeight + ButtonsHeight + MinListArea**
   修正行高后该公式即与实际布局一致；不引入额外余量，避免窗口忽大忽小。
3. **验证方式：UI Automation**
   修复后用 UIAutomation 断言底部控件矩形完全落在窗口客户区内（本次调查已建立该验证手段）。

## Risks / Trade-offs

- [TableLayoutPanel 行样式在布局后修改可能不立即生效] → ApplyCascade 在可见性变更同一处改行高并触发 HeightChanged，布局引擎下次布局即生效
- [其他状态（无限技能、未选技能）也有类似偏差] → 同一修复覆盖所有状态；修复后逐状态验证
