# 生产监控平台（DeviceMonitor1）

基于 **WPF（.NET 8）** 的车间生产监控与数据采集系统。上位机通过 **Modbus RTU** 周期轮询从站寄存器，实时展示环境与设备数据，提供车间机台浏览、设备管理、报警中心、历史数据查询与聚合、串口与点位配置等功能；采集历史与报警记录基于 **EF Core + SQLite** 持久化。

> **数据说明**：环境、设备、点位实时值及历史报表均来自 Modbus 从站（界面截图使用 Modbus Slave 模拟从站）；总览大屏中的产能/质量、能耗、人力、生产计数以及车间机台明细当前为演示数据。

[功能特性](#功能特性) · [界面预览](#界面预览) · [技术栈](#技术栈) · [系统架构](#系统架构) · [核心实现](#核心实现) · [默认点位表](#默认点位表) · [快速开始](#快速开始) · [目录结构](#目录结构) · [已知限制与后续计划](#已知限制与后续计划)

---

## 功能特性

- **登录与注册**：独立登录窗口，支持滑动切换登录/注册；账号保存在本地 SQLite `T_Users` 表，包含重名校验、密码长度校验（不少于 6 位）与两次密码一致性校验，登录成功后进入主界面。
- **总览大屏**：实时时钟、机台总数、生产计数与不良计数；环境 7 项、设备 8 项读数通过采集层实时刷新；展示产能/质量图表、报警列表、数据异常报警比例环图、能耗雷达、人力统计及四个车间汇总卡片，支持从车间卡片下钻至详情页。
- **车间监控**：覆盖贴片、封装、焊接、测试四个车间的机台总数及作业中/等待/故障/停机统计；详情页展示每台机台的工单与任务进度环形图，支持按状态筛选及返回上一页。
- **设备管理**：包含连接状态、串口参数、点位总览、采集层状态四张概览卡片；16 点位实时值表格支持按分组/状态筛选、名称或地址搜索，以及单点「手动重读」。
- **报警中心**：展示未确认/进行中/总数/已确认统计卡片；支持按状态筛选、搜索与分页，并提供报警确认操作（状态写回数据库）。
- **数据报表**：展示今日条数、最早/最晚采样时间及持久化状态；支持按日期范围、点位与聚合周期（原始数据 / 按小时平均 / 按日汇总）查询 `T_Readings`，筛选条件变更后自动触发查询（500 ms 防抖）并分页展示。
- **系统设置**：支持串口参数配置与范围校验、点位表增删改、测试连接（试读 `40001` 起的 2 个寄存器）及恢复默认。
- **后台服务**：
  - `PlcPollingService`：按采集周期（默认 500 ms）轮询 Modbus 从站，合并连续寄存器以减少请求次数，异常时降级逐点读取；
  - `PersistenceService`：每 5 分钟将最新有效快照批量写入采集历史，并暴露落库状态；
  - `AlarmRecordService`：启动时初始化预置报警记录（按编号去重）；
  - 启动时后台自动清理 30 天前的历史采集记录。

## 界面预览

| 登录 | 注册 |
| :---: | :---: |
| ![登录](docs/screenshots/login.png) | ![注册](docs/screenshots/register.png) |

### 总览大屏

![总览大屏](docs/screenshots/dashboard.png)

### 车间监控

| 车间列表 | 车间详情（机台卡片 / 状态筛选） |
| :---: | :---: |
| ![车间列表](docs/screenshots/workshop.png) | ![车间详情](docs/screenshots/workshop-detail.png) |

### 设备管理（通讯概览 + 点位实时表）

![设备管理](docs/screenshots/device.png)

### 报警中心

![报警中心](docs/screenshots/alarm.png)

### 数据报表（历史采集数据 / 查询与聚合）

![数据报表](docs/screenshots/report.png)

### 系统设置

| 通讯配置 | 点位表 |
| :---: | :---: |
| ![系统设置](docs/screenshots/settings.png) | ![点位表](docs/screenshots/settings-points.png) |

## 技术栈

| 类别 | 选型 |
| --- | --- |
| 框架 | .NET 8 / WPF（`net8.0-windows`） |
| 架构模式 | MVVM（`CommunityToolkit.Mvvm 8.4.2`） |
| 依赖注入 | `Microsoft.Extensions.DependencyInjection 11.0.0` |
| 数据持久化 | `EF Core 8.0.20` + SQLite（Code First 迁移） |
| Modbus 通讯 | `NModbus4 2.1.0` + `System.IO.Ports 8.0.0` |
| UI 组件 | `MaterialDesignThemes 4.9.0` + 自定义深色样式 |
| 图表控件 | `LiveCharts.Wpf 0.9.7` |

## 系统架构

核心设计围绕**采集与界面解耦**及**短生命周期 `DbContext`**展开：后台采集线程仅更新内存快照，UI 通过定时器批量读取；持久化、报警与报表均通过 `IDbContextFactory<MyDbContext>` 按需创建上下文。

```mermaid
flowchart LR
    PLC["Modbus RTU 从站"] <-->|"NModbus4 / 串口"| Client["ModbusRtuPlcClient<br/>信号量串行化"]

    subgraph Services["后台服务与数据层"]
        Polling["PlcPollingService<br/>周期轮询 / 合并读块"]
        Latest[("Latest 内存快照<br/>ConcurrentDictionary")]
        Persist["PersistenceService<br/>每 5 分钟批量落库"]
        Seed["AlarmRecordService<br/>启动写入预置报警"]
        Auth["AuthService"]
        DB[("SQLite<br/>T_Users / T_Readings / T_Alarms")]
    end

    subgraph Views["界面与 ViewModel"]
        Login["登录窗口"]
        Monitor["总览大屏 VM"]
        Device["设备管理 VM"]
        Alarm["报警中心 VM"]
        Report["数据报表 VM"]
        Settings["系统设置 VM"]
    end

    Client <--> Polling
    Polling --> Latest
    Latest -->|"10 秒内有效快照"| Persist
    Persist --> DB
    Seed --> DB

    Latest -->|"200 ms 刷新"| Monitor
    Latest -->|"500 ms 刷新"| Device
    Device -->|"手动重读"| Client

    Settings -->|"测试连接"| Client
    Settings -->|"保存并重启"| Polling

    DB <-->|"查询 / 确认写回"| Alarm
    DB -->|"查询与聚合"| Report
    Login <--> Auth
    Auth <--> DB
```

## 核心实现

### Modbus RTU 采集

- `PlcClient/ModbusRtuPlcClient.cs` 封装串口连接与 `NModbus4` 的 RTU 读写，使用信号量串行化串口访问；`PlcClient/PlcValue.cs` 负责地址解析与寄存器解码。
- 点位采用 1 基展示地址（如 `40001`），由 `PlcValue.TryParseHoldingAddress` 转为 0 基偏移；支持 `UInt16 / Int16 / UInt32 / Int32 / Float32` 及缩放系数 `Scale`（如振动、气压按 `0.1` 换算）。
- `Services/PlcPollingService.cs` 后台轮询逻辑：
  - 未连接时自动调用 `ConnectAsync`，读失败时记录状态并断开重连；
  - 将连续地址点位合并为读块，单块不超过 120 个寄存器（Modbus 单次读保持寄存器上限为 125）；默认 16 个点位位于 `40001–40020` 连续区间，可合并为单次读取；
  - 整块读取触发 `Illegal Data Address` 异常时降级为逐点读取，单点越界时保留上次有效值；
  - 结果写入线程安全的 `ConcurrentDictionary<string, double> Latest`，同步更新 `Status` 与 `LastUpdate`。
- 采集线程只写入 `Latest`，界面通过定时器批量读取（总览大屏 200 ms、设备管理 500 ms），避免界面刷新与采集轮询互相阻塞。
- 参数约束：读取超时必须小于采集周期（默认读超时 350 ms、采集周期 500 ms），保存前在设置页校验。

### 持久化与查询

- `Services/PersistenceService.cs` 每 5 分钟将 `Latest` 中的 16 个点位写入一批 `T_Readings`（16 点 × 288 批/天 ≈ 4,608 行/天）。若距上次成功采集超过 10 秒或从未采集成功，则跳过本次写入并更新状态文本；异常与状态均会在报表页的「数据持久化状态」卡片中展示。
- 通过 `IDbContextFactory<MyDbContext>` 管理 `DbContext` 生命周期，避免长生命周期上下文造成的跟踪累积与并发问题；启动时执行 `Migrate()` 自动创建或升级表结构，并在后台清理 30 天前的历史记录。
- `ReportUCViewModel` 支持按日期范围与点位筛选，并提供三种聚合方式：原始数据（数据库分页）、按小时平均、按日汇总（内存分组求平均后分页）。

### 报警中心

- 实体 `AlarmRecord` 映射至 `T_Alarms`，包含 `Num`（编号）、`AlarmMessage`、`StartAt`、`EndAt`（可空，空值表示进行中）与 `IsAcked`（是否确认）；持续时间由界面基于 `StartAt / EndAt` 实时计算，不冗余落库。
- 当前由 `AlarmRecordService.SaveStaticAlarms()` 在启动时写入 4 条预置报警（按 `Num` 去重）用于演示；报警中心支持筛选、搜索、分页及确认状态写回。

### 登录与导航

- 登录窗口使用 MaterialDesign 的 `Transitioner` 实现登录/注册滑动切换，`Services/AuthService.cs` 提供认证与注册接口。
- `App.OnStartup` 在登录成功后显示主窗口并启动采集、持久化与报警初始化服务；关闭登录窗口则直接退出程序。
- 主窗口包含六个导航页，`MainWinViewModel` 按菜单缓存页面实例，车间详情通过返回栈回到上一页。
- 各页面 ViewModel 基于 `CommunityToolkit.Mvvm` 的 `[ObservableProperty]` 与 `[RelayCommand]` 生成属性和命令；`App.xaml` 中的 `DataTemplate` 负责 ViewModel 到 View 的映射，服务均通过依赖注入解析。

### 系统设置

- 支持串口、波特率、数据位、校验位、停止位、从站地址、读取超时与采集周期配置（均带范围校验），以及点位表增删改。
- 「测试连接」会临时暂停轮询，按当前配置连接从站并试读 `40001` 起的 2 个寄存器，完成后恢复轮询；「保存」后立即按新配置重启采集服务。

## 默认点位表

| 点位 | 展示地址（1 基） | 寄存器范围 | 数据类型 | 单位 | 说明 |
| --- | :---: | :---: | :---: | :---: | --- |
| 车间温度 | 40001 | 40001–40002 | Float32 | ℃ | 占 2 个寄存器 |
| 车间湿度 | 40003 | 40003–40004 | Float32 | % | 占 2 个寄存器 |
| 光照 | 40005 | 40005 | UInt16 | Lux | |
| 噪音 | 40006 | 40006 | UInt16 | dB | |
| PM2.5 | 40007 | 40007 | UInt16 | µg/m³ | |
| 硫化氢 | 40008 | 40008 | UInt16 | PPM | |
| 氮气 | 40009 | 40009 | UInt16 | PPM | |
| 当日产量 | 40010 | 40010–40011 | UInt32 | 件 | 占 2 个寄存器 |
| 电能 | 40012 | 40012–40013 | Float32 | kWh | 占 2 个寄存器 |
| 电压 | 40014 | 40014 | UInt16 | V | |
| 电流 | 40015 | 40015 | UInt16 | A | |
| 压差 | 40016 | 40016 | Int16 | kPa | |
| 设备温度 | 40017 | 40017 | Int16 | ℃ | |
| 振动 | 40018 | 40018 | UInt16 | mm/s | `Scale = 0.1` |
| 转速 | 40019 | 40019 | UInt16 | r/min | |
| 气压 | 40020 | 40020 | Int16 | kPa | `Scale = 0.1` |

> 车间统计点位（`40021–40036`，共 16 个）当前未启用，车间统计与机台明细统一使用本地演示数据，避免在未接入车间统计从站时与本地 44 台机台明细出现数量不一致。

## 快速开始

### 环境要求

- Windows 10 / 11
- .NET 8 SDK
- 可用串口及 Modbus RTU 从站（真实设备或 Modbus Slave 等模拟工具）

### 启动运行

```powershell
dotnet restore
dotnet run --project DeviceMonitor1
```

也可使用 Visual Studio 2022 打开 `DeviceMonitor1.sln` 直接运行。默认串口参数为 `COM3 / 9600 / 8 / N / 1 / 从站 1`（读超时 350 ms、采集周期 500 ms），可在「系统设置」中调整。

### 首次使用流程

1. 首次启动会自动创建 SQLite 数据库并打开登录窗口；点击「注册账号」（密码不少于 6 位）后登录。
2. 连接串口并启动从站后，前往「设备管理」查看连接状态与 16 个点位的实时值（未连接时显示状态提示与「无数据」）。使用 Modbus Slave 模拟时，按上表配置 `40001–40020` 共 20 个保持寄存器；`40018` 与 `40020` 写入整数值（界面按 `× 0.1` 换算）。
3. 采集数据每 5 分钟批量落库一次，可在「数据报表」中按日期、点位和聚合周期查询。

### 数据库与迁移

- 默认数据库路径：`%LOCALAPPDATA%\DeviceMonitor1\data\deivce.db`（启动时自动清理 30 天前的采集记录）。
- 采用 EF Core Code First + SQLite，迁移文件位于 `DeviceMonitor1/Migrations/`，包含 `T_Users`（账号）、`T_Readings`（采集历史）、`T_Alarms`（报警记录）三张表，实体配置通过 `ApplyConfigurationsFromAssembly` 自动加载。
- 修改实体模型后生成并应用迁移（需先安装 `dotnet-ef` 工具）：

```powershell
dotnet ef migrations add <Name> --project DeviceMonitor1
dotnet ef database update --project DeviceMonitor1
```

## 目录结构

```text
DeviceMonitor1/
├─ DeviceMonitor1.sln
├─ README.md
├─ docs/screenshots/                 # README 使用的界面截图
└─ DeviceMonitor1/
   ├─ App.xaml / App.xaml.cs         # 应用入口、依赖注入、登录流程与生命周期
   ├─ MyDbContext.cs                 # EF Core 上下文
   ├─ MyDesignTimeDbContextFactory.cs
   ├─ Entities/                      # User / Readings / AlarmRecord
   ├─ EntityConfigs/                 # 实体表映射与索引配置
   ├─ Migrations/                    # EF Core 迁移
   ├─ Models/                        # 界面模型与默认配置（AppSettings、PlcPoint、PointDefaults 等）
   ├─ PlcClient/                     # Modbus RTU 客户端与寄存器解析
   ├─ Services/                      # 采集、持久化、认证、报警种子与数据库路径
   ├─ ViewModels/                    # 各页面 ViewModel（CommunityToolkit.Mvvm）
   ├─ Views/                         # 登录窗口、主窗口与各功能页面
   ├─ StylesDic/                     # 按钮与操作按钮样式
   └─ Resource/                      # 字体与图片资源
```

## 已知限制与后续计划

**当前已知限制**

- 实时报警引擎尚未实现，当前 `T_Alarms` 数据来自启动时写入的 4 条预置报警。
- 系统设置保存仅在当前运行期生效，重启程序后恢复默认值。
- 总览大屏中的产能/质量图表、能耗雷达、人力统计、车间机台及生产计数（`1643` / 不良 `023`）为演示数据。
- 本地账号密码目前以明文存储（仅用于演示），不适用于生产环境。

**后续计划**

- [ ] 实现基于阈值的实时报警引擎（报警产生、恢复检测、去重与阈值配置界面）
- [ ] 将系统设置（串口参数与点位表）持久化到本地配置文件或数据库
- [ ] 账号密码改为加盐哈希存储
- [ ] 增加历史数据导出（CSV / Excel）以及长周期运行的数据归档与降采样