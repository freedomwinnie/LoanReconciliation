# LoanReconciliation 项目完整总结

> 更新日期：2026-12-19  
> 状态：阶段 1–5 完成；阶段 6 的集成测试、NgRx 列表页迁移、全栈容器化完成。阶段 6 仅剩 README 与两分钟英文演示。21 个自动化测试全过（后端 16 + 前端 5）。

## 1. 项目是什么

一个虚构的贷款对账异常处理全栈应用：报表余额与系统计算余额不一致时生成异常记录，用户在 Angular 页面查看异常列表（按状态筛选）、查看详情、填写备注结案，结案动作写入审计流水。

- 技术栈：C# / ASP.NET Core Web API / EF Core / SQL Server + Angular 22 前端（NgRx 管理列表页状态，signal 管理详情页本地状态）
- 框架版本：.NET 10 LTS，EF Core 包锁定 10.0.16，Angular 22.3，NgRx 22.0.1
- 金额规则：整数分 `long` 存储，字段名带 `Cents`；差额 = 报表余额 − 计算余额，保留正负方向；差额为 0 不生成异常
- 数据为虚构种子数据；本地连接字符串存放在 dotnet user-secrets，容器密码存放在根目录 `.env`，均不进代码库
- 运行形态两种：本地开发（dotnet run + ng serve + 现有 SQL Server 容器 11433）；全栈容器（docker compose 一键拉起 sqlserver 11434 + api 5140 + web/nginx 4200）

## 2. 结构图

```mermaid
flowchart TD
    Client["Angular 前端 localhost 4200<br/>列表页 NgRx 管理状态<br/>详情页 signal 填备注结案<br/>ExceptionApi 服务层调 API"]
    Api["LoanReconciliation.Api<br/>ExceptionsController 列表 详情 结案<br/>DTO 备注校验<br/>AppDbContext 映射与种子<br/>Program.cs DI CORS 自动迁移"]
    Core["LoanReconciliation.Core<br/>差额计算器<br/>异常与审计实体<br/>状态枚举 无框架依赖"]
    DB[("SQL Server LoanReconciliationDb<br/>Exceptions 表<br/>AuditRecords 表<br/>迁移历史表")]
    Tests["Tests 后端16 前端5<br/>差额 查询 结案 集成 前端<br/>隔离测试替身"]
    Docker["Docker Compose 三容器<br/>sqlserver api web<br/>多阶段构建 nginx 托管"]

    Client -->|HTTP / JSON| Api
    Api -->|引用| Core
    Api -->|EF Core 参数化 SQL| DB
    Tests -->|测 Controller / HTTP 管道| Api
    Docker -->|编排| Client
    Docker -->|编排| Api
    Docker -->|编排| DB
```

依赖方向单向：Api → Core，Core 不依赖任何项目。

结案流程（核心业务）：

```mermaid
flowchart TD
    A["POST 结案请求"] --> B{备注空白?}
    B -->|是| C[400 Bad Request]
    B -->|否| D{异常存在?}
    D -->|否| E[404 Not Found]
    D -->|是| F{已结案?}
    F -->|是| G[409 Conflict，不写多余审计]
    F -->|否| H[改状态 + 写审计<br/>同一次 SaveChanges 同事务提交]
    H --> I[200 返回结案后的异常]
```

## 3. 目录结构

```text
LoanReconciliation/
├── PROJECT_PLAN.md                  # 项目提纲（状态表部分滞后，以本文为准）
├── PROJECT_SUMMARY.md               # 本文件
├── FRONTEND_NOTES.md                # Angular 学习笔记
├── compose.yaml                     # 三容器编排：sqlserver / api / web
├── .env                             # 容器 SA 密码（不进 Git）
├── .gitignore
├── LoanReconciliation.slnx          # 解决方案清单
├── src/
│   ├── Dockerfile                   # 后端多阶段构建（context ./src，含 Core+Api）
│   ├── .dockerignore
│   ├── LoanReconciliation.Core/     # 领域核心：实体、枚举、差额规则
│   ├── LoanReconciliation.Api/      # Web API 层
│   │   ├── Controllers/ExceptionsController.cs
│   │   ├── Dtos/ResolveExceptionRequest.cs
│   │   ├── Data/AppDbContext.cs
│   │   ├── Migrations/
│   │   └── Program.cs
│   └── LoanReconciliation.Console/  # 阶段 1 原型验证程序
├── tests/
│   └── LoanReconciliation.Tests/
│       ├── ReconciliationCalculatorTests.cs
│       ├── ExceptionsControllerTests.cs
│       ├── CustomWebApplicationFactory.cs  # 集成测试工厂（换 InMemory 库）
│       └── ExceptionApiTest.cs             # 集成测试 4 个
└── frontend/                        # Angular 前端
    ├── Dockerfile                   # node 构建 → nginx 托管
    ├── nginx.conf                   # try_files SPA 路由回退
    └── src/app/
        ├── app.routes.ts            # 路由：'' 列表，'exceptions/:id' 详情
        ├── app.config.ts            # provideRouter/HttpClient/Store/Effects/Devtools
        ├── reconciliation-exception.ts  # 与后端 JSON 对齐的 interface
        ├── exception-api.ts         # 服务层：getAll / getById / resolve
        ├── store/                   # NgRx 四文件：actions/reducer/effects/selectors
        ├── exception-list/          # 列表页组件（dispatch + selectSignal）
        └── exception-details/       # 详情结案页组件（signal）
```

各项目职责：

- **Core**：业务概念和规则。实体类、状态枚举、差额计算。只用 C# 语言本身，不引用 ASP.NET Core / EF Core。判断标准：换数据库、换 Web 框架仍然成立的东西放这里。
- **Api**：HTTP 层和基础设施。Controller（伸向外部的手臂，每个方法定义一个 endpoint 的行为）、请求 DTO、DbContext 映射配置、迁移、启动配置。
- **Console**：命令行程序。阶段 1 验证核心规则用；以后可升级为对账批处理。
- **Tests**：xUnit 单元测试 + WebApplicationFactory 集成测试。
- **frontend**：Angular SPA。列表页状态走 NgRx，详情页本地状态用 signal。

## 4. 接口一览

| 方法 | 路径 | 说明 | 状态码 |
|---|---|---|---|
| GET | `/api/exceptions` | 全部异常，可选 `?status=Open/Resolved` 筛选 | 200；非法状态值 400 |
| GET | `/api/exceptions/{id}` | 单条详情，含计算属性 differenceCents | 200 / 404 |
| POST | `/api/exceptions/{id}/resolve` | 结案，请求体 `{ "note": "..." }` | 200 / 400 空备注 / 404 不存在 / 409 重复结案 |

本地运行：API `dotnet run --project src\LoanReconciliation.Api --launch-profile http`（http://localhost:5140）；前端在 frontend 目录 `ng.cmd serve`（http://localhost:4200）。容器运行见第 9 节。

## 5. 数据模型

**Exceptions 表**（实体 `ReconciliationException`）

| 列 | 类型 | 说明 |
|---|---|---|
| Id | int identity PK | |
| LoanId | int | 贷款编号 |
| CalculatedBalanceCents | bigint | 系统计算余额（分） |
| ReportedBalanceCents | bigint | 报表余额（分） |
| Status | nvarchar(20) | 枚举存字符串：Open / Resolved |
| CreatedAtUtc | datetime2 | |
| ResolvedAtUtc | datetime2 null | 结案时间，Open 时为 NULL |
| ResolutionNote | nvarchar(1000) null | 结案备注 |

`DifferenceCents` 是计算属性（报表 − 计算），**不建列**：能从已有数据推导的值不存储，避免多处数据不一致（单一事实来源）。定义它是为了统一概念和计算方向，API JSON 里会自动带上。EF Core 映射时用 `Ignore` 排除。

**AuditRecords 表**（实体 `AuditRecord`）：Id、ExceptionId（外键）、Action（字符串，如 Resolved）、Note、CreatedAtUtc。只追加不修改；外键 `DeleteBehavior.Restrict`，有审计记录的异常不允许删除。当前状态（Exceptions）和历史流水（AuditRecords）分离。

映射配置在 `AppDbContext.OnModelCreating`，用 Fluent API 链式调用。实体类相当于 Python 的 models.py 类定义，OnModelCreating 相当于 Column 参数部分；拆开是为了让 Core 不依赖 EF Core。枚举存字符串靠 `HasConversion<string>()`，JSON 输出字符串靠 `JsonStringEnumConverter`，两处独立。

种子数据 3 条：Id 1 贷款 101 差额 +4020 分 Open；Id 2 贷款 102 差额 −1000 分 Open；Id 3 贷款 103 差额 +10000 分 Resolved（带结案字段和一条审计种子）。本地开发库三条已全部 Resolved（手动验证 + 前端验收结案），本地演示前需重置；容器新数据卷种子是干净的（Id 1、2 Open）。

迁移两个：`InitialCreate`（建 Exceptions 表 + 种子）、`AddResolveAndAudit`（加结案列、建 AuditRecords 表）。流程：改模型 → `migrations add` 生成 → 审查生成代码 → `database update` 应用。未应用的迁移可用 `migrations remove` 撤掉重生成；已应用的只能写新迁移修正。容器启动时 `Database.Migrate()` 自动应用。

## 6. 阶段复盘

### 阶段 1：C# 基础与领域规则（2026-12-17）

建 Core/Console/Tests 三个项目，写差额计算器。领域决策：整数分避免浮点误差；差额保留方向（最初用了 Math.Abs，已纠正）。3 个 xUnit 测试覆盖正/负/零差额。

### 阶段 2：ASP.NET Core API，内存数据（2026-12-17）

Controller 风格，两个 GET 接口，先用内存种子验证 HTTP 层。学了约定式路由（类名决定路径）、依赖注入、枚举序列化成字符串、query 参数与路径参数。教训：`return Ok()` 忘了带数据，编译通过但逻辑错。策略：分层推进，每层独立验证。

### 阶段 3：EF Core + SQL Server 持久化（2026-12-17）

内存存储换真数据库，API 契约不变。学了 ORM 映射、code-first 迁移、DbContext 的 Scoped 生命周期、连接字符串放 user-secrets、async/await、AsNoTracking、LINQ 翻译参数化 SQL、OrderBy 保证顺序。排查过：容器未启动、sa 密码存错（18456）、包版本与框架不兼容；决定留在 .NET 10 LTS 并锁版本。

### 阶段 4：结案与审计（2026-12-17）

状态机 Open → Resolved，重复结案 409；请求 DTO 防 over-posting，校验分注解层和方法层；状态变更与审计插入同一次 SaveChanges 同事务；审计表只追加、外键 Restrict。bug 教训：枚举与字符串 Equals 比较永远 false；种子漏字段被迁移审查拦下。

### 阶段 5：Angular 前端（2026-12-18）

独立前端经 HTTP 调 API，后端只加 CORS（仅放行 localhost:4200）。TypeScript interface 与后端 JSON 逐字段对齐；ExceptionApi 服务层统一拼 URL；页面状态用 signal（zoneless 默认）；Observable 是冷的，subscribe 才发请求。列表页筛选与加载/空/错误状态，详情页结案含 409 提示，金额 Intl.NumberFormat，时间 DatePipe。验收：贷款 102 从页面结案，全链路走通。排查教训：前端报 500 先查后端依赖。前端测试 Vitest 5 个，HttpTestingController 隔离网络。

### 阶段 6（上）：集成测试（2026-12-19）

`WebApplicationFactory<Program>` 走完整 HTTP 管道（类比 FastAPI TestClient），工厂类把 DbContext 换成 InMemory。坑：EF Core 9+ 只 RemoveAll DbContextOptions 不够，必须同时 RemoveAll `IDbContextOptionsConfiguration<AppDbContext>`，否则残留 SqlServer provider 报错。4 个集成测试：GET 列表验枚举 JSON 字符串、POST 结案 200、空白备注 400（验 DTO 注解在管道中拦截，单元测试测不到）、重复结案 409。IClassFixture 全类共用一个数据库，三个 POST 各用不同 id 避免顺序依赖。`dotnet test` 16/16。

### 阶段 8 提前：NgRx 列表页迁移（2026-12-19）

为大型 Angular 项目做准备，把列表页状态从组件 signal 迁到经典 NgRx：actions（事件声明）→ reducer（纯函数折叠旧状态+action 算新状态，不可变更新）→ effects（副作用隔离，switchMap 调 API 防筛选乱序）→ selectors（读取）。组件只 dispatch 和 selectSignal，模板零改动。Redux DevTools 时间线验证 action 序列。列表 spec 改 provideMockStore。前端测试仍 5/5。概念：reducer 名来自函数式 reduce 折叠，当前状态 = 初始状态 + 全部 action 折叠，故可回放（类比审计流水）；side effect 是返回值之外对外部世界的影响，隔离到 effect 保 reducer 纯；NgRx effect 是应用级 action 触发，与 React useEffect（组件生命周期级）、Angular signal 的 effect() 是三个同名不同物。状态管理分层：组件本地 signal、跨组件服务+signal、大型全局 NgRx。

### 阶段 6（下）：全栈容器化（2026-12-19）

三容器 compose 编排，`docker compose up --build` 一键拉起：

- **sqlserver**：官方镜像 2022，宿主机端口 11434（避开现有 11433），命名卷 sqldata，healthcheck 用 sqlcmd 探活，api 等 service_healthy 才启动
- **api**：src/Dockerfile 多阶段（sdk 镜像 restore+publish → aspnet 运行时镜像只带 dll）。先 COPY csproj 再 restore 利用层缓存。连接字符串环境变量注入（`ConnectionStrings__DefaultConnection`），启动自动 Migrate 灌种子。端口 5140:8080
- **web**：frontend/Dockerfile 多阶段（node:24-alpine npm ci + build → nginx:alpine 只带静态文件）。nginx.conf 的 try_files 做 SPA 路由回退，详情页刷新不 404。端口 4200:80

关键理解：Dockerfile 管单个镜像怎么造，compose 管一组容器怎么协作（内部网络服务名互通、环境变量、端口映射、卷、启动顺序）；build context 是 COPY 的边界，后端 Dockerfile 放 src 是因为 context 需同时含 Core 和 Api；EXPOSE 只是声明，ports 才真正映射；前端 API 调用发生在浏览器里，所以 baseUrl 写 localhost:5140 能通、CORS 白名单 4200 对得上；dll 在 publish 时编译生成，镜像里没有源码；restore 按 csproj 清单下 NuGet 包，类比 npm ci 按 package.json+lock 装依赖。

踩坑：csproj COPY 目标少结尾斜杠被当文件名；nginx 指令少分号；YAML 卷冒号加空格被解析成键值对。

## 7. 测试（21 个）

后端 16 个 xUnit（`dotnet test`），前端 5 个 Vitest（frontend 目录 `ng.cmd test`）：

- 差额计算 3：正/负/零差额
- 查询 5：全部、Open 筛选、Resolved 筛选、详情差额、详情 404
- 结案 4：成功写审计、重复 409 且不写多余审计、缺失 404、空备注 400
- 集成 4：GET 枚举 JSON、POST 结案 200、空白备注 400、重复 409（走完整 HTTP 管道）
- 前端服务 3：getAll 查询参数、getById 路径、resolve POST body
- 前端组件 2：列表/详情 should create（列表已改 mock store）

开发方式是 test-accompanied（测试伴随开发）：定验收标准 → 写实现 → 手动验证 → 固化自动化测试。不是严格 TDD。

测试要点：Arrange-Act-Assert；断言分层（先类型/状态码，再数据）；Assert.All 空集合也通过须配数量断言；SingleAsync 断言恰好一条；断言副作用与无副作用同样重要。InMemory provider 不执行真 SQL、不强制外键，测逻辑和配置；真库行为靠手动验证和容器把关。

## 8. 关键概念速记

- **框架层级**：C# 语言 → .NET 平台 → ASP.NET Core Web 框架（≈ FastAPI+uvicorn+内置件，覆盖面近 Django）→ EF Core ORM（≈ SQLAlchemy）。ASP.NET 不带 Core 是老 .NET Framework。
- **MVC**：Model 数据与规则、View 显示、Controller 接请求调 Model。本项目后端只有 M+C 返回 JSON，View 由 Angular 接管。endpoint 是 URL+方法组合，port 是端口号。
- **async/await**：方法标 async、返回 Task<T>、调用加 await。不要 async void，不要 .Result/.Wait()。
- **变更跟踪**：DbContext 跟踪查出的实体，改属性后 SaveChanges 生成 UPDATE。只读加 AsNoTracking；要改的不能加，否则静默不保存。
- **DI 生命周期**：单例全进程一份；Scoped 每请求一个，DbContext 必须 Scoped。
- **DTO**：API 边界传输对象，防 over-posting，契约与实体分离，类比 Pydantic schema。
- **枚举比较**：内部用 == 加枚举值；字符串只出现在数据库和 JSON。
- **状态码**：400 输入不合格、404 不存在、409 与当前状态冲突、200 成功。
- **CORS**：白名单加在 API 侧写前端来源；浏览器预检拦截，curl 无 CORS；同域名反代则同源无 CORS；禁止 AllowAnyOrigin 图省事。
- **SPA**：单页应用，只有一个 index.html，路由切换靠 JS 换组件；刷新深链接靠服务器回退 index.html。
- **package.json vs lock**：意图 vs 结果，购物清单 vs 收银小票；npm ci 严格按 lock 装。
- **供应链风险**：依赖越深信任的陌生作者越多（left-pad、event-stream、xz、Log4Shell）。对策：优先框架内置与大厂包、锁版本、扫漏洞、小功能自己写。
- **秘密管理**：本地 user-secrets，容器 .env，生产环境变量或 Key Vault。密码不进 Git、不贴聊天。

## 9. 常用命令

```powershell
# 全栈容器演示（根目录，需 .env 里有 MSSQL_SA_PASSWORD）
docker compose up --build        # 前台，看日志
docker compose up -d --build     # 后台
# 浏览器开 http://localhost:4200，API http://localhost:5140/api/exceptions
docker compose down              # 停容器保留数据卷
docker compose down -v           # 连数据卷一起删（下次全新种子）

# 本地开发：构建 / 测试（API 运行时先 Ctrl+C 停掉，否则 dll 被锁）
dotnet build
dotnet test

# 本地运行 API + 前端（两个终端）
dotnet run --project src\LoanReconciliation.Api --launch-profile http
ng.cmd serve                     # frontend 目录，http://localhost:4200
ng.cmd test                      # Vitest watch，q 退出

# 迁移
dotnet ef migrations add <Name> --project src\LoanReconciliation.Api --startup-project src\LoanReconciliation.Api
dotnet ef database update --project src\LoanReconciliation.Api --startup-project src\LoanReconciliation.Api
```

注意：容器 api 占宿主机 5140 时，本地 dotnet run 前先停容器 api。PowerShell 里 npm/ng 用 .cmd 后缀绕执行策略，Dockerfile 里是 Linux 不需要。

## 10. 已知短板与下一步

- 阶段 6 剩余：README（启动说明 + .env 设置）、两分钟英文演示提纲
- 阶段 7（可选）：对接 LendFlow 获取计算余额，ICalculatedBalanceProvider 接缝；LendFlow 不可用时标记检查失败，不生成假异常
- 加固项：并发结案竞态（行版本令牌或条件更新）、审计操作人字段（需登录体系）、响应 DTO、结案逻辑抽服务层、Console 升级批处理、formatCents 抽 pipe、详情页 404 显示
- LendFlow compose 的 external 网络/卷待改（去掉 external 让 compose 自建，对外发布更标准）
- 公网部署未定：VPS 仅 1G 内存跑不了 SQL Server，SQLite 演示版方案搁置再议

## 11. 面试表述（两分钟版）

"I built a loan reconciliation exception-handling app: an ASP.NET Core Web API with EF Core and SQL Server, plus an Angular frontend using NgRx for list state. Amounts are stored as integer cents with signed differences. Users filter exceptions by status, open a detail view, and resolve with a mandatory note; the status change and audit record commit in a single transaction, and duplicate resolves return 409 without writing extra audit rows. Twenty-one automated tests cover the calculation, queries, state transitions, HTTP integration, and the frontend. The whole stack runs with one docker compose command: SQL Server, the API, and an nginx-served Angular build."
