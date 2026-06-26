# 五子棋 · 人机对战

基于 **C# / .NET 8 / WPF** 的五子棋人机对战桌面应用，采用 MVVM 架构、扁平化 UI 设计体系，以及带威胁评估的极小化极大 AI。

## 功能

- 15×15 标准棋盘，先连五子获胜
- 人机对战：可选执黑/执白
- 四档难度：入门 / 普通 / 专家 / 大师（迭代加深搜索，最深 8 层）
- 可选黑棋禁手：三三、四四、长连
- 悔棋（人机模式下自动撤回双方最近一手）
- 落子预览、最后一手标记、获胜高亮
- 异步 AI 计算，不阻塞界面

## 项目结构

```
src/
  Gobang.Core/     # 领域模型、胜负判定、AI（无 WPF 依赖）
  Gobang/          # WPF 界面、主题、控件
tests/
  Gobang.Core.Tests/
docs/
  C#-WPF-开发规范.md
  软件设计风格规范.md
```

## 运行

需要 [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)。

```bash
dotnet run --project src/Gobang/Gobang.csproj
```

## 测试

```bash
dotnet test
```

## 文档

- [C# WPF 开发规范](docs/C#-WPF-开发规范.md)
- [软件设计风格规范（WPF 版）](docs/软件设计风格规范.md)
