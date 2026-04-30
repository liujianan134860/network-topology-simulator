# NetworkSimDesigner — 网络拓扑仿真设计器

一个基于 **WPF (.NET Framework 4.8)** 的交互式网络拓扑设计与仿真平台。支持拖拽式创建路由器/节点/结果组件，自动生成邻接矩阵和路由矩阵，并内置多跳排队网络仿真引擎。

---

## 目录

- [功能概览](#功能概览)
- [技术栈](#技术栈)
- [架构设计](#架构设计)
- [项目结构](#项目结构)
- [快速开始](#快速开始)
- [使用指南](#使用指南)
- [API 参考](#api-参考)
- [算法说明](#算法说明)
- [优化路线图](#优化路线图)
- [常见问题](#常见问题)

---

## 功能概览

### 核心功能

| 功能 | 描述 |
|------|------|
| 🖱️ 拖拽设计 | 从工具箱拖放组件到画布，创建网络拓扑 |
| 🔗 智能连线 | 鼠标拖拽创建连接，自动计算正交路径 |
| 📐 矩阵生成 | 自动生成邻接矩阵、对称连接矩阵、路由矩阵 |
| ⚡ 网络仿真 | 基于 M/M/1 排队论的多跳延迟仿真 |
| 🎨 属性编辑 | 双击组件编辑参数（到达率、服务率、客户数等） |
| 💾 保存/加载 | 支持 XAML 格式序列化保存和打开 |
| 🖨️ 打印支持 | 支持打印当前画布 |
| 🏷️ 自动编号 | 组件自动编号（router_1, node_1, result_1） |

### 组件类型

| 组件 | 图标 | 用途 | 可配置参数 |
|------|------|------|-----------|
| **Router** | 路由器图标 | 网络交换/路由节点 | Service Rate (服务率) |
| **Node** | 节点图标 | 终端/用户节点 | Customer Count, Arrival Rate, Avg Packet Size |
| **Result** | 结果图标 | 仿真结果展示 | 只读，显示输出 |
| **Connection** | 连接线 | 节点间链路 | Type, Delay, Arrival Rate, Demand |

### 工具箱 — 6 类模具

- **流程图 (FlowChart)** — 标准流程图形状
- **形状 (Shape)** — 基本几何图形
- **节点 (Node)** — 网络节点
- **交换机 (Switch)** — L2/L3 交换机
- **接入点 (AccessPoint)** — 无线接入点
- **符号 (Symbol)** — 常用符号

---

## 技术栈

### 当前版本

| 技术 | 版本 |
|------|------|
| .NET Framework | 4.8 |
| WPF | 内置 |
| Ribbon Controls | System.Windows.Controls.Ribbon |
| 开发工具 | Visual Studio 2022 |
| 语言 | C# 7.3+ |

### 推荐升级

| 技术 | 说明 |
|------|------|
| .NET 6/8 | 可迁移至 .NET Core 实现跨平台 |
| Newtonsoft.Json | 替代 XML 序列化，更灵活 |
| NLog / Serilog | 结构化日志 |
| xUnit + Moq | 单元测试与模拟框架 |

---

## 架构设计

### 当前架构 (优化前)

`
┌─────────────────────────────────────────────┐
│                 Window1.xaml.cs              │
│   (UI 事件 + 命令绑定 + 仿真 + 文件 I/O)     │
├─────────────────────────────────────────────┤
│               DesignerCanvas.cs              │
│   (拖拽 + 选择 + 矩阵计算 + 路由算法)        │
├─────────────────────────────────────────────┤
│  Connection.cs  │  DesignerItem.cs           │
│  (21K+ 行)      │  (数据+视图混合)           │
├─────────────────────────────────────────────┤
│  PathFinder.cs  │  SimulationHelper.cs       │
│  (正交路径算法)  │  (M/M/1 排队仿真)         │
└─────────────────────────────────────────────┘
`

### 目标架构 (优化后)

`
┌──────────┐   ┌──────────────┐   ┌───────────┐
│  Views/   │──▶│  ViewModels/ │──▶│  Models/  │
│ (XAML)    │   │ (逻辑+状态)  │   │ (数据)    │
├──────────┤   ├──────────────┤   ├───────────┤
│ MainWin  │   │ DesignerVM   │   │ NetworkNode│
│ Property │   │ SimulationVM │   │ Connection │
│ Results  │   │ RibbonVM     │   │ SimResult │
└──────────┘   └──────┬───────┘   └───────────┘
                      │
              ┌───────▼───────┐
              │   Services/    │
              │ MatrixCalc     │
              │ Simulation     │
              │ Export/IO      │
              │ PathFinder     │
              │ UndoRedo       │
              └───────────────┘
`

### 设计原则

1. **单一职责** — 每个类只负责一个功能维度
2. **依赖反转** — 面向接口编程，IXXXService 解耦实现
3. **可测试性** — 业务逻辑纯计算方法，不依赖 UI
4. **可观测性** — 全局异常捕获 + 结构化日志
5. **可扩展性** — 组件类型用枚举，新增类型无需改核心代码

---

## 项目结构 (优化版)

`
DiagramDesigner/
│
├── App.xaml / App.xaml.cs              # 应用程序入口 + 全局异常处理
├── Window1.xaml / .cs                  # 主窗口（待拆分为 MVVM）
├── DiagramDesigner.sln                 # 解决方案文件
│
├── Controls/                           # 🎛️ 自定义控件
│   ├── DragThumb.cs                    # 拖拽手柄
│   ├── ResizeThumb.cs                  # 缩放手柄
│   └── RelativePositionPanel.cs        # 相对定位面板
│
├── Converters/                         # 🔄 值转换器
│   └── DoubleConverter.cs
│
├── DesignerCanvas.cs                   # 🎨 设计画布核心
├── DesignerCanvas.Commands.cs          #   命令绑定
├── DesignerItem.cs                     #   设计项数据模型
├── Connection.cs                       #   连接线（待按职责拆分）
├── Connector.cs                        #   连接器
├── ConnectionAdorner.cs                #   连接装饰器
├── ConnectorAdorner.cs                 #   连接器装饰器
├── RubberbandAdorner.cs                #   框选装饰器
├── SelectionService.cs                 #   选择服务
│
├── PathFinder.cs                       # 🗺️ 正交路径算法
├── SimulationHelper.cs                 # ⚡ 仿真引擎
├── Toolbox.cs                          # 🧰 工具箱逻辑
├── ToolboxItem.cs                      #   工具箱项
│
├── ArrowSymbolValues.cs                # ➡️ 箭头符号常量
├── IGroupable.cs                       # 接口：可编组
├── ISelectable.cs                      # 接口：可选择
│
├── ApplicationPanel.xaml / .cs         # 📋 属性编辑面板
├── LinkPanel.xaml / .cs                # 🔗 链路管理面板
├── PropertyEditorWindow.xaml / .cs     # 📝 属性编辑器
├── PropertyWindow.xaml / .cs           # 📄 属性窗口
├── ConnectionPropertiesWindow.xaml/.cs # 🔌 连接属性窗口
├── ResultWindow.xaml / .cs             # 📊 仿真结果窗口
├── WiredLinkPropertyWindow.xaml/.cs    # 有线链路属性窗口
├── GridLengthAnimation.cs              # 动画辅助
│
├── Resources/                          # 🎨 资源文件
│   ├── Styles/                         #   WPF 样式
│   │   ├── Shared.xaml
│   │   ├── Expander.xaml
│   │   ├── GroupBox.xaml
│   │   ├── ScrollBar.xaml
│   │   └── ToolBar.xaml
│   ├── Stencils/                       #   形状模具
│   │   ├── FlowChartStencils.xaml
│   │   ├── ShapeStencils.xaml
│   │   ├── NodesStencils.xaml
│   │   ├── SwitchesStencils.xaml
│   │   ├── AccessPointsStencils.xaml
│   │   └── SymbolStencils.xaml
│   ├── ApplicationToolbar.xaml
│   ├── Connection.xaml
│   ├── DesignerItem.xaml
│   ├── Toolbox.xaml
│   ├── ToolboxItem.xaml
│   └── Images/                         #   图标资源 (50+)
│
├── Properties/                         # ⚙️ 项目属性
├── app.config                          #   应用配置
├── .gitignore                          # ✅ Git 忽略规则
├── README.md                           # ⭐ 本文档
└── COMMUNICATION_IMPROVEMENT_PLAN.md
`

---

## 快速开始

### 前置条件

- Windows 7+
- Visual Studio 2022（或 msbuild 命令行工具）
- .NET Framework 4.8 SDK

### 构建与运行

```bash
# 克隆仓库
git clone <repo-url>
cd DiagramDesigner

# 使用 Visual Studio
# 双击 DiagramDesigner.sln → F5 运行

# 使用命令行
msbuild DiagramDesigner.csproj /p:Configuration=Debug

# 运行测试
msbuild DiagramDesigner.Tests.csproj /p:Configuration=Debug
```

> 项目使用 WPF Ribbon 控件，需要 Windows 10/11 运行。不支持 Linux/macOS。

### 近期优化

| 优化项 | 状态 |
|--------|------|
| `ComponentType` 枚举替代魔数 `"node"`/`"router"`/`"result"` | ✅ |
| 全局异常捕获（AppDomain + Dispatcher） | ✅ |
| 空 catch 块增加异常类型限定 | ✅ |
| 删除重复 `DoubleConverter.cs`（已合并到 `Converters/`） | ✅ |
| 文件重命名 `SimulationHelper .cs` → `SimulationHelper.cs` | ✅ |
| `.gitignore` 排除 bin/obj/publish/.vs/*.pfx | ✅ |
| 单元测试项目 `DiagramDesigner.Tests` (MSTest) | ✅ |
| `.csproj` 清理（ToolsVersion 17.0, 移除旧 ClickOnce 签名配置） | ✅ |
.\bin\Debug\DiagramDesigner.exe
`

### 首次使用流程

`
1. 从左侧工具箱拖拽组件到画布
2. 在组件间拖拽创建连接
3. 双击组件编辑参数
4. 点击 Ribbon 中的 "Run" 按钮执行仿真
5. 查看结果矩阵和延迟输出
`

---

## 使用指南

### 1. 画布操作

| 操作 | 方式 |
|------|------|
| 添加组件 | 从工具箱拖拽到画布 |
| 选择 | 单击选择 / 框选多选 |
| 移动 | 拖拽选中的组件 |
| 缩放 | 拖拽边缘手柄 |
| 删除 | 选中后按 Delete |
| 连接 | 从组件边缘连接器拖出到目标 |

### 2. 参数配置

**Node（节点）参数：**

| 参数 | 说明 | 默认值 |
|------|------|--------|
| Customer Count | 客户/数据包数量 | 空 |
| Arrival Rate | 到达率 (λ) | 0 |
| Average Packet Size | 平均包大小 | 空 |

**Router（路由器）参数：**

| 参数 | 说明 | 默认值 |
|------|------|--------|
| Service Rate | 服务率 (μ) | 0 |

**Connection（连接）参数：**

| 参数 | 说明 | 默认值 |
|------|------|--------|
| Delay | 传播延迟 | 0 |
| Arrival Rate | 到达率 | 0 |
| Demand | 带宽需求 | 1 |
| Type | 连接类型 (type1/type2) | type1 |

### 3. 矩阵生成

**对称连接矩阵** — GenerateSymmetricConnectionMatrix()
- 行/列：所有 Router + Node（按类型+名称排序）
- 值：连接延迟（对称矩阵）
- 排除 Node-Node 的 type1 连接

**邻接矩阵 → 路由矩阵**
- 输入：邻接矩阵 (N×N)
- 输出：下一跳路由表（基于 Dijkstra 最短路径）
- 不可达节点标记为 -1

### 4. 仿真执行

点击 Run 按钮触发多跳 M/M/1 排队仿真：

`
输入                             输出
├── Customer Count               ├── 每跳排队等待时间 (Wq)
├── Arrival Rate                 ├── 每跳服务时间 (S)
├── Avg Packet Size              ├── 每跳离开时间 (E)
└── Service Rates[]              └── 平均总延迟 (ms)
`

---

## API 参考

### 核心类

**DesignerCanvas**

| 方法 | 返回 | 说明 |
|------|------|------|
| GenerateSymmetricConnectionMatrix(out labels) | double[,] | 生成对称连接矩阵 |
| GenerateRoutingMatrix(double[,] adj) | int[,] | 基于 Dijkstra 生成路由矩阵 |
| ComputeNextHops(double[,] adj, int src) | Dictionary<int,int> | 计算下一跳映射 |
| GetRouterServiceRates() | Dictionary<string,double> | 获取所有路由器的服务率 |

**SimulationHelper**

| 方法 | 返回 | 说明 |
|------|------|------|
| RunMultiHopSimulation(customers, rate, pktSize, rates[]) | double | 多跳排队网络仿真 |

**PathFinder**

| 方法 | 返回 | 说明 |
|------|------|------|
| GetConnectionLine(source, sink, showLastLine) | List<Point> | 计算正交连接路径点集 |

### 核心接口

`csharp
public interface ISelectable
{
    bool IsSelected { get; set; }
    bool IsGroupMember { get; set; }
}

public interface IGroupable
{
    Guid Guid { get; }
    Guid ParentGuid { get; set; }
}
`

---

## 算法说明

### 1. 正交路径算法 (PathFinder)

`
输入：源连接器 + 目标连接器
输出：正交折线点集

步骤：
1. 计算起点/终点坐标（含边距偏移）
2. 检查直线可见性 → 直接连接
3. 寻找最近可见邻居 → 绕障碍
4. 递归直到路径连通
5. 后处理：移除冗余拐点优化路径
`

### 2. Dijkstra 最短路径

`
输入：邻接矩阵 (N×N) + 源节点编号
输出：到所有可达节点的下一跳

复杂度：O(N²)
实现：标准 Dijkstra + 前驱节点回溯
特殊：不可达节点标记为 -1
`

### 3. M/M/1 多跳排队仿真

`
对每跳 h：
  s[h][i] = l[i] / C[h]                // 服务时间 = 包长 / 带宽
  wq[h][i] = max(0, wq[h][i-1] + s[h][i-1] - Δa[i])  // 排队等待
  e[h][i] = a[i] + wq[h][i] + s[h][i]  // 离开时间
  a_next[i] = e[h][i]                   // 下一跳到达时间

总延迟 = Σ(wq + s) / N
`

---

## 优化路线图

### ✅ 已识别问题（12项）

| 优先级 | 问题 | 影响 | 方案 |
|--------|------|------|------|
| P0 | 无 .gitignore | 泄露编译产物 | 添加 .gitignore |
| P0 | 异常被吞没 | 无法定位错误 | 全局异常处理 + 日志 |
| P1 | 文件名含空格 | 构建兼容性 | 重命名 SimulationHelper .cs |
| P1 | 魔幻字符串 | 修改成本高 | 枚举替代 |
| P1 | 空 catch 块 | 调试困难 | 补充日志记录 |
| P2 | csproj 陈旧 | 构建现代化 | 清理升级配置 |
| P2 | Canvas 频繁枚举 | 性能下降 | 添加子元素缓存 |
| P2 | 无单元测试 | 质量无保障 | 添加 xUnit 测试项目 |
| P3 | 无 Undo/Redo | 误操作无法恢复 | 实现命令模式 |
| P3 | 巨型文件 | 维护困难 | 按职责拆分 |
| P3 | 缺少缩放/导出 | 功能不完整 | 添加功能 |
| P4 | 无 MVVM | 耦合严重 | 架构重构 |

### 📅 阶段实施计划

`
Phase 1 ─ 基础设施（约 2 小时）
  ├── 添加 .gitignore
  ├── 添加全局异常处理
  ├── 重命名 SimulationHelper .cs
  └── 清理 csproj 配置

Phase 2 ─ 代码质量（约 4 小时）
  ├── 枚举 + 常量提取
  ├── 空 catch 补充日志
  ├── Canvas 子元素缓存
  └── Connection.cs 按职责拆分

Phase 3 ─ 测试与工具（约 6 小时）
  ├── 单元测试项目（算法层）
  ├── 日志系统
  ├── Undo/Redo 命令栈
  └── 导出功能（PNG/SVG）

Phase 4 ─ 架构升级（约 40 小时）
  ├── MVVM 分层重构
  ├── 依赖注入
  ├── 异步仿真 + 进度报告
  └── 缩放/导航控件
`

---

## 常见问题

### Q: 构建时报错 "无法找到证书"
A: 在 csproj 中注释或删除 ClickOnce 签名配置：
`xml
<!-- 删除或注释以下内容 -->
<!-- <PropertyGroup>
  <GenerateManifests>true</GenerateManifests>
  <SignManifests>true</SignManifests>
</PropertyGroup> -->
`

### Q: 仿真结果不准确
A: 仿真使用固定种子 
ew Random(42)，结果可复现。建议多次运行取统计平均值。

### Q: 如何添加新的组件类型？
A: 当前需修改 DesignerCanvas.OnDrop() 和 ApplicationPanel.cs 中的对应分支。优化后只需添加枚举值 + 注册模具 XAML。

### Q: 支持导出为什么格式？
A: 当前仅支持 XAML 序列化保存。可通过打印功能导出为 XPS。

---

## 许可证

本项目为内部工具，许可证待定。

---

*文档版本: v2.0（优化版）· 生成日期: 2026-04-30*
