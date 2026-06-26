# C# WPF 开发规范

> 适用范围：本仓库内所有 **C# / .NET / WPF** 桌面应用（含五子棋等独立工具）。  
> 视觉与交互细则见同目录 [`软件设计风格规范.md`](./软件设计风格规范.md)。  
> 文档版本：1.0 · 与 `src/Gobang` 参考实现同步维护。

---

## 1. 目标与原则

### 1.1 工程目标

- **可维护**：业务逻辑与 UI 解耦，单文件职责清晰，便于 Code Review。
- **可测试**：核心领域逻辑不依赖 `System.Windows`，可在单元测试中直接验证。
- **可扩展**：主题、控件、服务通过约定目录与接口组织，新增功能不破坏既有结构。
- **一致体验**：颜色、字号、间距、按钮语义统一来自 ResourceDictionary，禁止页面内散落魔法值。

### 1.2 核心原则

| 原则 | 说明 |
|------|------|
| MVVM 优先 | View 只负责展示与输入转发；状态与命令在 ViewModel；规则在 Model/Service |
| 薄 Code-behind | `*.xaml.cs` 仅保留 `InitializeComponent`、极少数无法用绑定表达的 UI 钩子 |
| 显式依赖 | 通过构造函数注入或工厂创建，避免 ViewModel 直接 `new` 具体服务实现 |
| 异步不阻塞 UI | 耗时操作（AI 计算、IO）使用 `async/await`，结果回 UI 线程更新 |
| 资源集中 | 颜色、样式、模板放入 `Themes/`，业务文案可放 `Resources/Strings` |
| 最小依赖 | 不引入无必要 NuGet；选用包时须在 README 或本文档说明用途 |

---

## 2. 技术栈与版本

| 项 | 约定 |
|----|------|
| 运行时 | **.NET 8**（LTS）或团队统一指定的更高 LTS |
| UI 框架 | **WPF**（`Microsoft.NET.Sdk` + `UseWPF=true`） |
| 语言版本 | C# **12**，`LangVersion` 与 SDK 默认一致 |
| MVVM 辅助 | 可选 `CommunityToolkit.Mvvm`；小项目可用自研 `RelayCommand` |
| 测试 | `xUnit` + `FluentAssertions`（核心逻辑）；UI 自动化按需 |
| 目标平台 | `net8.0-windows`，`SupportedOSPlatformVersion` 与最低部署 OS 对齐 |

```xml
<!-- 项目文件基线 -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
    <ApplicationManifest>app.manifest</ApplicationManifest>
  </PropertyGroup>
</Project>
```

---

## 3. 解决方案结构

```
Gobang.sln
src/
  Gobang/                          # 主 WPF 应用
    App.xaml                       # 应用入口、全局资源合并
    MainWindow.xaml
    Themes/                        # 设计令牌与控件样式
      Colors.xaml
      Typography.xaml
      Buttons.xaml
      Controls.xaml
    Controls/                      # 可复用自定义控件（Flat*）
    Converters/                    # IValueConverter / IMultiValueConverter
    ViewModels/                    # 视图模型 + 命令
    Models/                        # 领域模型、枚举、不可变记录
    Services/                      # AI、持久化、音效等应用服务
    Assets/                        # 图片、字体、音效
tests/
  Gobang.Core.Tests/               # 不引用 WPF 的核心测试
docs/
```

### 3.1 命名空间

- 根命名空间与程序集名一致：`Gobang`。
- 子文件夹映射子命名空间：`Gobang.ViewModels`、`Gobang.Services.Ai`。

### 3.2 文件命名

| 类型 | 规则 | 示例 |
|------|------|------|
| 窗口 / 页面 | `PascalCase` + 角色后缀 | `MainWindow.xaml` |
| 用户控件 | 功能名 + `Control` / 语义名 | `BoardControl.xaml` |
| ViewModel | 视图名 + `ViewModel` | `GameViewModel.cs` |
| 服务接口 | `I` + 名 + `Service` | `IGameAiService.cs` |
| 转换器 | 源类型 + `To` + 目标 + `Converter` | `StoneToBrushConverter.cs` |

---

## 4. MVVM 架构约定

### 4.1 分层职责

```
View (XAML + 薄 code-behind)
    ↕ 绑定 / 命令 / 行为
ViewModel (可观察状态、ICommand、协调)
    ↕ 调用
Model + Services (规则、算法、持久化)
```

- **Model**：棋盘状态、落子规则、胜负判定；**不**引用 `System.Windows`。
- **ViewModel**：暴露 `ObservableCollection`、标量属性、`ICommand`；调用 Service 但不绘制 UI。
- **View**：`DataContext` 绑定 ViewModel；自定义控件通过 `DependencyProperty` 暴露可绑定表面。

### 4.2 ViewModel 基线

```csharp
public partial class GameViewModel : ObservableObject
{
    private readonly IGameAiService _ai;

    public GameViewModel(IGameAiService ai) => _ai = ai;

    [ObservableProperty]
    private string _statusText = "轮到黑棋";

    [RelayCommand(CanExecute = nameof(CanPlaceStone))]
    private async Task PlaceStoneAsync(int cellIndex)
    {
        // 更新 Model → 刷新属性 → 必要时 await _ai.GetMoveAsync(...)
    }

    private bool CanPlaceStone(int cellIndex) => /* ... */;
}
```

无 Toolkit 时：`INotifyPropertyChanged` + 自研 `RelayCommand` / `AsyncRelayCommand`，模式相同。

### 4.3 命令

| 场景 | 用法 |
|------|------|
| 同步、轻量 | `RelayCommand` / `ICommand` |
| IO、AI、网络 | `AsyncRelayCommand`，执行期间 `IsBusy=true` 禁用相关命令 |
| 带参数 | `RelayCommand<T>`；XAML `CommandParameter` 与类型一致 |
| CanExecute | 状态变化后调用 `RaiseCanExecuteChanged` 或 Toolkit 自动刷新 |

### 4.4 数据绑定

- 优先 **单向** + 显式命令；双向仅用于输入框、滑条等编辑控件。
- 禁止在 ViewModel 中持有 `Window`、`FrameworkElement` 引用。
- 列表使用 `ItemsControl` / `ListBox` + `DataTemplate`；棋盘类网格可用 `UniformGrid` 或自定义 `BoardControl` 单次绘制（性能更优）。
- 使用 `x:Static` / `StaticResource` 引用设计令牌，避免 `{Binding}` 传递颜色。

### 4.5 消息与导航

- 子窗口、对话框：通过 **接口** `IDialogService` 或弱耦合事件聚合器，不在 Model 里 `MessageBox.Show`。
- 页面切换：主窗口 `ContentControl` + `DataTemplate` 按 ViewModel 类型选模板，或简单 `Frame`（仅多页向导场景）。

---

## 5. XAML 编写规范

### 5.1 格式化

- 缩进 **4 空格**；属性过多时一个属性一行，保持字母序或「名称 → 布局 → 样式 → 绑定」分组。
- `xmlns` 顺序：WPF 默认 → `x` → 本地 `clr-namespace`。
- `x:Class` 与文件路径、命名空间一致。

### 5.2 资源与样式

```xml
<Application.Resources>
    <ResourceDictionary>
        <ResourceDictionary.MergedDictionaries>
            <ResourceDictionary Source="Themes/Colors.xaml"/>
            <ResourceDictionary Source="Themes/Typography.xaml"/>
            <ResourceDictionary Source="Themes/Buttons.xaml"/>
        </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
</Application.Resources>
```

- 颜色一律 `{StaticResource ClrPrimary}`，**禁止**页面内 `#3B82F6` 硬编码（设计规范例外须注释原因）。
- 样式命名：`FlatButtonPrimaryStyle`、`CardBorderStyle`。
- 共用 `ControlTemplate` 放 `Themes/Controls.xaml`。

### 5.3 布局

| 场景 | 推荐 |
|------|------|
| 主界面行列 | `Grid` + `*` / `Auto` 行高列宽 |
| 工具栏按钮组 | `StackPanel` 水平 或 `UniformGrid` |
| 表单标签+输入 | `Grid` 两列，或 `FlatFormRow` 用户控件 |
| 棋盘 | 自定义 `Control` 自绘，或 `Canvas` + 绑定项 |
| DPI 适配 | `Viewbox` 包裹固定逻辑尺寸画布，或 `LayoutHelper.Dip` 按 `DpiScale` 换算 |

### 5.4 命名

- `x:Name` 仅用于 code-behind 或动画目标；能绑定则不命名。
- 自动化测试：`AutomationProperties.AutomationId` 与语义一致，如 `BoardCell_7_8`。

---

## 6. Code-behind 与自定义控件

### 6.1 允许出现在 code-behind 的内容

- `InitializeComponent()`
- `Loaded` 中一次性焦点设置
- 纯 UI 行为：拖拽、自定义命中测试（若未抽成 `Behavior`）
- **禁止**：业务判断、网络请求、直接修改 Model

### 6.2 自定义控件

- 优先 **继承** `Control` / `ItemsControl` 并定义 `DependencyProperty`。
- 样式中用 `DefaultStyleKey` 关联 `Themes/Generic.xaml`（类库控件）或显式 `Style`（应用内控件）。
- 依赖属性注册示例：

```csharp
public static readonly DependencyProperty ToneProperty =
    DependencyProperty.Register(
        nameof(Tone), typeof(ButtonTone), typeof(FlatButton),
        new PropertyMetadata(ButtonTone.Secondary));

public ButtonTone Tone
{
    get => (ButtonTone)GetValue(ToneProperty);
    set => SetValue(ToneProperty, value);
}
```

### 6.3 转换器

- 实现 `IValueConverter`；`ConvertBack` 不需要则 `throw new NotSupportedException()`。
- 提供 `x:Key` 单例资源，**不要**在转换器内保存可变状态。

---

## 7. C# 代码风格

### 7.1 通用

- 启用 **Nullable**；公共 API 标注 `?` / `!` 需有理由。
- `var` 用于类型明显右侧；公共成员显式类型。
- 文件范围命名空间：`namespace Gobang.Services;`
- 单文件单 public 类型（嵌套私有 DTO 除外）。

### 7.2 异步

```csharp
public async Task<Move?> ComputeMoveAsync(GameState state, CancellationToken cancellationToken)
{
    return await Task.Run(() => Search(state, cancellationToken), cancellationToken);
}
```

- UI 线程：`await` 后若更新绑定属性，默认回到 UI 上下文（`ConfigureAwait` 在 ViewModel 层通常保持默认）。
- 长任务支持 `CancellationToken`；窗口关闭时取消 AI 搜索。

### 7.3 异常与日志

- 用户可恢复错误：ViewModel 捕获 → 友好 `StatusMessage`，记日志。
- 不变量破坏：`Debug.Assert` 或抛 `InvalidOperationException`。
- 日志：小项目可用 `Microsoft.Extensions.Logging` 抽象到 `ILogger<T>`，便于测试替换。

### 7.4 性能

- 棋盘、粒子等高频绘制：重写 `OnRender` 或减少绑定项数量。
- 集合批量更新：先改 Model 再一次 `OnPropertyChanged`，或使用 `ObservableCollection` 的批量替换策略。
- AI 在后台线程运行；避免 `Dispatcher.Invoke` 阻塞。

---

## 8. 设计规范落地（WPF）

与 [`软件设计风格规范.md`](./软件设计风格规范.md) 对齐的强制项：

| 设计令牌 | ResourceDictionary Key | 说明 |
|----------|------------------------|------|
| 页面背景 | `ClrBg` | `#F5F8FD` |
| 主色 | `ClrPrimary` | 主按钮、选中 |
| 按钮高度 | `MetricControlHeight` | 38 DIP |
| 圆角 | `MetricCornerRadiusMd` | 8 |
| 主按钮 | `FlatButtonPrimaryStyle` | 禁止页面重写为渐变立体按钮 |

- 新界面 **禁止** 裸 `System.Windows.Controls.Button` + 手写 Margin 充当产品按钮；使用 `FlatButton` 或 `FlatButton*Style`。
- 成功/错误提示：统一 `MessageDialog` / `ContentDialog` 服务，规格见设计风格文档第 6.4 节。

---

## 9. 服务与依赖

### 9.1 应用入口组合

小项目可在 `App.xaml.cs` 手动组装：

```csharp
protected override void OnStartup(StartupEventArgs e)
{
    base.OnStartup(e);
    var ai = new GobangAiService();
    var vm = new GameViewModel(ai);
    new MainWindow { DataContext = vm }.Show();
}
```

规模扩大后引入 `Microsoft.Extensions.DependencyInjection` 注册 `IGameAiService`、`IDialogService`。

### 9.2 接口划分

- `IGameAiService`：输入局面，输出 AI 落点。
- `IGameStorage`：可选，保存棋谱 / 设置。
- `ISettingsService`：难度、先手、主题。

---

## 10. 测试策略

### 10.1 必测（`Gobang.Core.Tests`）

- 胜负判定（横、竖、斜、边界）
- 禁手（若规则启用）
- 合法落子 / 已满
- AI 在必胜局面能完成五连（浅层搜索冒烟）

### 10.2 可不测

- 纯 XAML 布局（除非回归特定 Bug）
- 第三方控件封装薄层

### 10.3 命名

`MethodName_State_ExpectedResult`，例如 `CheckWin_HorizontalFive_ReturnsTrue`。

---

## 11. 配置、构建与发布

- **Debug**：定义 `TRACE;DEBUG`，允许诊断日志。
- **Release**：`Optimize`、无调试符号对外分发时可剥离。
- 版本号：`AssemblyVersion` / `FileVersion` 与 `ApplicationDisplayVersion` 一致维护。
- 发布：`dotnet publish -c Release -r win-x64 --self-contained false`（按需调整 RID）。

---

## 12. 源码管理

### 12.1 忽略项

`bin/`、`obj/`、`.vs/`、`*.user`、`publish/`。

### 12.2 提交信息

```
feat(game): add threat-based AI evaluation
fix(board): correct win detection on diagonal
docs: align WPF style guide with Flat tokens
refactor(vm): extract PlaceStone command
```

### 12.3 PR 检查清单

- [ ] Model / Service 无 `System.Windows` 引用（测试项目除外）
- [ ] 新颜色/字号是否进入 `Themes/`？
- [ ] 异步命令是否处理 `IsBusy` 与取消？
- [ ] 公共 API 是否有 XML 文档注释（库代码）？
- [ ] 核心规则是否有单元测试？

---

## 13. 安全与健壮性

- 不信任外部棋谱文件：解析时校验边界与枚举。
- 设置持久化：JSON 放 `%AppData%/{AppName}/`，异常时回退默认。
- 单实例（可选）：`Mutex` 防止多开冲突。

---

## 14. 参考实现对照

| 主题 | 路径 |
|------|------|
| 应用入口与资源合并 | `src/Gobang/App.xaml` |
| 设计令牌 | `src/Gobang/Themes/Colors.xaml` |
| 扁平按钮 | `src/Gobang/Controls/FlatButton.cs` |
| 主界面 MVVM | `src/Gobang/ViewModels/GameViewModel.cs` |
| 棋盘自绘 | `src/Gobang/Controls/BoardControl.cs` |
| 领域模型 | `src/Gobang/Models/GameEngine.cs` |
| AI 服务 | `src/Gobang/Services/GobangAiService.cs` |

---

## 15. 禁止事项

1. 在 ViewModel 中直接 `MessageBox.Show` 处理所有错误（应经对话框服务或状态条）。
2. 在 `Models` 层引用 `Brush`、`Color`、`Dispatcher`。
3. 在多个 Window 复制同一套按钮 XAML 而不抽样式。
4. 在 UI 线程执行深度 AI 搜索导致界面冻结。
5. 使用已废弃的 `BackgroundWorker` 替代 `async/await`（无兼容理由时）。
6. 将业务常量散落在 XAML 与 CS 两处且不单一来源。

---

*后续新增 WPF 模块请先对照本文档与《软件设计风格规范》；冲突时以设计规范中的视觉与交互条款为准，以本文档中的架构与工程条款为准。*
