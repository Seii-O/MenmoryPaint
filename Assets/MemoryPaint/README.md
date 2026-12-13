# 《未完成的画册》Unity 白盒

此目录包含一套基于 Unity 2022.3、UGUI 与旧输入接口的可复用解谜框架，以及由该框架搭建的三个可运行关卡。

## 运行

发布版本由 `MainMenu.unity` 启动。开始游戏进入教室并重置本次进度，继续游戏读取单一继续档。没有存档时继续按钮停用。

打开以下任一场景并进入 Play Mode：

- `Scenes/Level_01_Classroom.unity`
- `Scenes/Level_02_ClockTower.unity`
- `Scenes/Level_03_Rooftop.unity`

从教室开始，可沿钟楼侧门、维修平台和天台楼梯走通三章。三个场景也可以单独运行。调试用的章节跳转在 `UI_Root / HUD_Footer / DemoNavigation`，默认隐藏。

## 编辑场景

- 在 `UI_Root / SceneBackground` 下展开固定视角，调整热点、线索、门、接缝和出口。选中隐藏视角后，可在编辑态临时激活预览。
- `LevelRoot` 下的 `SpatialViewNavigator` 保存初始视角和视角列表。按钮的 On Click 决定点门或楼梯会前往哪个视角。
- 接缝上的 `PassagePlacementTarget` 可调册页两端的偏移、朝向、吸附容差、反接权限和可连接的目的地。`SpatialPassage` 管理入口、连廊内部、错误尽头和返回路线。
- `LevelRoot / 跨时间接力` 上的 `RooftopRelay` 可调限时（默认 18 秒）、倒计时文案、钟声事件、门状态、失败复位和结局顺序。照片的 `PlacementTarget` 可调整主锚点和第二处扶手影子锚点。
- `LevelRoot` 的 `BookController` 管理册页和落点绑定。过去、现在和布局 A/B 的对象显隐分别由 `TimeStateController` 和 `LayoutSwitchController` 管理。册页名称、描述和图片位于 `Data`。
- 在 `RubbingPanel` 下调整 `TracePoint_0` 到 `TracePoint_5` 的位置和点击范围。热点的 `RubbingTarget` 提供点位顺序、按住时长和松手窗口。
- 编辑 `PlacedPage` 的 Rect Transform 与 Image 可调整摆放起点和默认外观。锚点的 `PlacementTarget` 可调整起始偏角、目标时间、位置和角度容差。

当前场景已编排并保存。`Memory Paint > Author Spatial Chapters` 可迁移旧场景，已有编排的关卡会被跳过。进入任一关的 Play Mode 后，`Memory Paint > Test Spatial Chapters (Play Mode)` 可以回归检查分支通行、短廊复用及天台超时重试。该检查直接授予测试册页并对齐目标，供验证流程连接。

## 操作

- Q：过去 / 现在切换
- E：打开画册、确认选中的册页或提交摆放。在 Unity 测试时先聚焦 Game 视图，也可以点击右下角的画册按钮。
- WASD：平移册页或旧照片
- 拓印时按住当前亮点，变绿后松开。提前松开、超时或移出范围要重试当前点。
- 摆放时鼠标左键拖动旋转，按住左 Shift 微调位置和角度。
- F：钟楼和天台的布局 A / B 切换
- R：天台旧照片对照
- ESC：取消当前摆放或关闭画册、拓印、密码和记忆面板。探索时打开暂停菜单，再按一次继续游戏。
- Esc：打开暂停菜单，再按 Esc 或点击「继续游戏」返回原来的画面。点击「返回主菜单」会保存当前关卡、册页及已完成的谜题和线索。下次继续从该关卡入口恢复。正在摆放的拓片和未完成的倒计时会重新开始。两个菜单的「退出游戏」直接退出。

## 组件边界

- `GameModeController`：输入状态仲裁
- `TimeStateController`：过去 / 现在状态
- `PageInventory` + `PageDefinition`：册页数据与获得状态
- `RubbingController` + `RubbingTarget`：通用拓印
- `PagePlacementController` + `PlacementTarget`：通用平移、旋转、锚点校验
- `BookController`：画册选择与使用
- `PuzzleState`：独立谜题完成状态
- `LayoutSwitchController`：钟楼空间布局
- `MemoryPuzzleController`：三段记忆排序
- `PasswordPuzzle`：可配置密码锁
- `GameProgressManager`：管理跨关卡进度。暂停菜单返回主菜单时写入继续档。
- `MainMenuController` 与 `PauseMenuController`：现有菜单画面及按钮绑定。主菜单位于 MainMenu 的 Canvas 下，关卡的暂停面板位于 `UI_Root / PauseMenu`。

具体规则在组件中实现；册页、关卡颜色、文字与关联目标保存在 ScriptableObject 或场景配置中。
