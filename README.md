# AmethystExtras

面向 Among Us 的独立 BepInEx 6 插件，配合官方 Amethyst 1.2.8 使用，不修改官方 Amethyst 文件。

## 已加入的功能

### 界面与交互优化

- 修复官方 1.2.8 菜单字体模糊：按屏幕高度补偿官方 `MenuScale`，桌面端按 1:1 渲染。
- Zoom 滚轮保护：打开好友列表、设置菜单、大厅查看/编辑面板、游戏设置时，滚轮交给界面，不缩放游戏镜头。
- 菜单点击穿透修复：官方 Amethyst 面板与扩展面板互斥，打开一个会关闭另一个，避免点击穿透和叠层抢焦点。
- 扩展面板：
  - ESC 关闭
  - 1.2.0 风格圆角卡片、按钮、胶囊开关
  - 1.2.0 弹簧式渐变打开动画
  - 使用 1.2.0 风格细滚动条
- 左上角“扩展”按钮：
  - 1.2.0 按钮样式
  - 按住可拖动
  - 自动记忆上一次位置（保存到 BepInEx 配置文件）

### 开局与会议修复

- 开局介绍文本修复：如果 SHHH! 之后开场介绍的伪装者数量显示为 0，会按实际伪装者数量修正。
- 会议退出玩家修复：
  - 退出的玩家标记为已离开
  - 隐藏其投票按钮
  - 不写入弃票
  - 房主票数归零后补调用 `CheckForEndVoting`

### 客户端识别

- 通过官方 Amethyst 的 `ModList.GetRemote` 识别其他玩家上报的客户端信息。
- 扩展面板玩家列表显示例如：
  - `[Amethyst 版本]`
  - `[Amethyst 版本 / Extras 版本]`
  - 其他通过 Amethyst API 上报的 Mod 名称
- 自定义客户端版本号：扩展面板底部“身份标识修改”输入框，或配置项 `UI/ClientVersion`（默认 `1.2.8hotfix1`，最长 24 字符）。输入框修改后立即保存并生效；其他 Amethyst 玩家会在头顶身份标中看到 `Amethyst <你填的内容> 用户`。

### GuardPlus 反作弊提示

仅提示，不自动踢出、不自动封禁、不自动惩罚。

- 超远击杀
- 击杀冷却绕过
- 狼刀无效/目标仍存活
- 非内鬼破坏
- 开局保护期破坏
- 多破坏/同时破坏
- 连续/快速破坏
- 严重破坏期间关门
- 远程修复
- 反复假修复
- 好友码为空、格式异常、重复前缀

提示带玩家名和颜色归因，走官方 1.2.8 顶栏通知。

### 应急预案

在扩展面板中手动操作：

- 强制修复
- 强制结束会议
- 远程开会
- 跳过倒计时
- 选择玩家后踢出/封禁
  - 房主直接执行
  - 非房主发送踢人请求，可能连带自己被踢出

### 其他

- 游戏信息指南职业详细设置
- Rewired `SetTouchType` 报错抑制

## 安装

将 `AmethystExtras.dll` 放到 `Among Us/BepInEx/plugins/`，与官方 Amethyst DLL 共存。

## 构建

需要 .NET 6 SDK 和游戏的 BepInEx interop 程序集。`AmethystExtras.csproj` 中的 `GameDir` 指向本机 Among Us 目录，可按实际路径调整。

```powershell
dotnet build AmethystExtras.csproj
```

产物：`bin/Debug/netcoreapp6.0/AmethystExtras.dll`。

---

本项目完全由 AI 生成，请谨慎使用。
