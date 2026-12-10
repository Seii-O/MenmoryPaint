# 《错时相册》可复用程序组件 Demo

此目录包含一套基于 Unity 2022.3、UGUI 与旧输入接口的可复用解谜框架，以及由该框架搭建的三个可运行关卡。

## 运行

打开以下任一场景并进入 Play Mode：

- `Scenes/Level_01_Classroom.unity`
- `Scenes/Level_02_ClockTower.unity`
- `Scenes/Level_03_Rooftop.unity`

保存的场景可以直接编辑。展开 Hierarchy 中的 `UI_Root`，即可调整背景、热点、画册及册页槽位、拓印、摆放预览和锚点。选中默认隐藏的面板，在 Inspector 顶部勾选激活即可预览。预览后取消勾选再保存，避免面板在开局时遮住探索界面。

`LevelRoot` 上可编辑画册绑定、时间状态和布局，子对象上可编辑谜题完成事件、推进条件和反馈文案。密码面板的 `PasswordPuzzle` 保存答案，天台记忆面板的 `MemoryPuzzleController` 保存正确顺序。`Data` 中的册页资源可在 Inspector 修改名称、描述和图片。

- 在 `UI_Root / SceneBackground / SceneContent` 下调整热点位置、尺寸、图片和按钮事件。给 `LevelRoot / TimeStateController` 的 Present Objects 和 Past Objects 指定场景对象，即可按时间切换对象显隐。
- 在 `UI_Root / MemoryPanel` 下编辑三张册页按钮和槽位。册页按钮的 On Click 指定 `Select(PageDefinition)` 及其册页，槽位按钮的 On Click 指定 `Place(int)` 及从 0 开始的槽位编号。答案顺序和操作提示在面板的控制器上设置。
- 在 `RubbingPanel` 下调整 `TracePoint_0` 到 `TracePoint_5` 的位置和点击范围。热点的 `RubbingTarget` 提供点位顺序、按住时长和松手窗口。
- 编辑 `PlacedPage` 的 Rect Transform 与 Image 可调整摆放起点和默认外观。锚点的 `PlacementTarget` 可调整起始偏角、目标时间、位置和角度容差。

`Memory Paint > Build Complete Demo` 只用于创建缺失场景或迁移旧场景。已有可编辑层级的关卡会被跳过。

## 操作

- Q：过去 / 现在切换
- E：打开画册、确认选中的册页或提交摆放。在 Unity 测试时先聚焦 Game 视图，也可以点击右下角的画册按钮。
- WASD：平移册页或旧照片
- 拓印时按住当前亮点，变绿后松开。提前松开、超时或移出范围要重试当前点。
- 摆放时鼠标左键拖动旋转，按住左 Shift 微调位置和角度。
- F：钟楼布局 A / B 切换
- R：天台旧照片对照
- Esc：关闭画册、拓印、密码或记忆面板，也可取消摆放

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
- `GameProgressManager`：仅记录本次 Play Mode 的进度。切换关卡会保留册页与谜题状态，退出 Play Mode 后重新开始。

具体规则在组件中实现；册页、关卡颜色、文字与关联目标保存在 ScriptableObject 或场景配置中。
