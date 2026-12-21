# 模具及易损件寿命管控系统（MoldLifeSys）

面向制造产线模具与标准易损件的全生命周期 / 更换记录管控系统。通过二维码标识资产，PC 端做台账与查询，移动端扫码完成上机 / 下机 / 维修 / 更换等现场操作，桌面端工具负责二维码生成与打印。

## 功能特性

- **资产建档与二维码标识**：资产编号唯一，二维码内容 = URL 前缀 + 资产编号，扫码直达详情页
- **模具 / 切刀全生命周期**：使用次数追踪、寿命预警、返厂 / 自主维修、换刀、报废
- **标准易损件（胶圈 / 吸嘴）**：记录更换次数与使用时长，自动计算本次使用天数
- **资产分类生命周期配置**：通过 `AssetCategoryConfig` 表按分类配置管控方式，无需改代码即可扩展新分类
- **机台在位查询**：按机台查资产、按资产反查机台
- **操作履历与日志**：全量操作日志、登录日志
- **PC 端 + 移动端 + 统一 API**：ASP.NET Core MVC + WebAPI 合并部署
- **桌面端 WinForms 工具**：离线二维码生成、批量打印、直连数据库建档
- **可选单点登录（SSO）**：支持与外部平台通过签名票据对接

## 技术栈

| 层 | 技术 |
|---|---|
| 运行时 | .NET 8 (LTS) |
| Web 后端 | ASP.NET Core 8 MVC + WebAPI + EF Core 8 |
| 数据库 | SQL Server 2016+ |
| 认证 | Cookie 认证（Web）+ JWT（API） |
| 桌面端 | WinForms + QRCoder |
| 移动端 | 响应式 MVC 视图 |
| 测试 | xUnit + EF Core InMemory |

## 目录结构

```
MoldLifeSys/
├── MoldLifeSys.sln
├── database/                        # 数据库初始化与迁移脚本
│   ├── MoldLifeDb_Init.sql
│   ├── Migration_v2_AssetCategory.sql
│   └── Run-SqlScript.ps1
├── docs/                            # 详细设计文档
├── src/
│   ├── MoldLifeSys.Shared/          # 实体、DTO、常量、状态机、DbContext
│   ├── MoldLifeSys.Web/             # Web 应用（PC + Mobile + API）
│   ├── MoldLifeSys.WinForms/        # 桌面端二维码工具
│   └── MoldLifeSys.Tests/           # 单元测试
├── LICENSE
└── README.md
```

## 快速开始

### 1. 环境准备

- .NET 8 SDK
- SQL Server 2016+（本地或可访问的实例）

### 2. 初始化数据库

```powershell
.\database\Run-SqlScript.ps1 -Server localhost -DatabaseName master -File .\database\MoldLifeDb_Init.sql
.\database\Run-SqlScript.ps1 -Server localhost -DatabaseName MoldLifeDb -File .\database\Migration_v2_AssetCategory.sql
```

### 3. 配置本地敏感项

复制示例配置并填写本机配置（该文件已被 `.gitignore` 忽略，不会提交）：

```powershell
Copy-Item src/MoldLifeSys.Web/appsettings.Local.example.json src/MoldLifeSys.Web/appsettings.Local.json
```

至少修改：

- `ConnectionStrings:DefaultConnection`
- `Jwt:Secret`（≥ 32 位随机字符串）
- `QrCode:UrlPrefix`
- `Sso`（仅启用单点登录时填写）

桌面端同理，可在输出目录放 `appsettings.Local.json` 覆盖连接串与二维码参数。

### 4. 构建与运行

```powershell
dotnet restore
dotnet build MoldLifeSys.sln
dotnet test src/MoldLifeSys.Tests/MoldLifeSys.Tests.csproj
dotnet run --project src/MoldLifeSys.Web/MoldLifeSys.Web.csproj --urls "http://localhost:5199"
```

### 5. 默认账号

首次启动且数据库无 `admin` 账号时会自动创建：

| 账号 | 密码 | 角色 |
|---|---|---|
| `admin` | `admin@123` | 管理员 |

> 生产环境请在首次登录后立即修改默认密码，并替换所有示例密钥与占位配置。

## 文档

- [项目介绍](项目介绍.md)
- [软件技术方案](docs/1_软件技术方案.md)
- [数据库设计文档](docs/2_数据库设计文档.md)
- [统一接口 API 文档](docs/3_统一接口API文档.md)
- [配置索引文档](docs/4_配置索引文档.md)
- [业务状态流转与规则说明](docs/5_业务状态流转与规则说明.md)
- [部署与运维手册](docs/6_部署与运维手册.md)
- [权限与安全设计说明](docs/7_权限与安全设计说明.md)

## 更新说明

### v1.0.0（2026-12-17）开源首发

**核心能力**

- 资产建档与二维码标识：支持模具 / 切刀完整生命周期，以及胶圈 / 吸嘴等标准易损件的更换次数与使用时长管理
- 资产分类生命周期配置：通过 `AssetCategoryConfig` 按分类配置管控方式，可扩展新资产分类
- PC 端台账查询、移动端扫码操作、统一 RESTful API 与 WinForms 二维码工具
- 操作履历、登录日志、机台在位查询、可选平台单点登录（SSO）
- 提供数据库初始化脚本与易损件扩展迁移脚本，内置 178 项单元测试

**开源与安全调整**

- 采用 MIT License 开源，补充 README、LICENSE 与 `.gitignore`
- 移除内网 IP、数据库凭据、JWT 密钥、SSO 密钥、真实企业名称及业务资产编号样例
- 本地敏感配置统一通过被忽略的 `appsettings.Local.json` 注入，Web 与 WinForms 均支持本地覆盖
- 清理文档中的本地磁盘路径链接，示例代码统一替换为通用占位值

**文档**

- 提供软件技术方案、数据库设计、API 文档、配置索引、业务规则、部署运维与安全设计等完整文档

## 开源协议

本项目基于 [MIT License](LICENSE) 开源。
