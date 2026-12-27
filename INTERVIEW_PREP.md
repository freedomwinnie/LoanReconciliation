# 面试问题预测与应对

> 2026-12-19 整理。原则：面试不考代码细节默写，考四件事——项目讲得清不清楚、设计决策说不说得出理由、基础概念有没有、经历真不真实。所有英文答案控制在 30–60 秒能说完，诚实标注练习项目规模。

## 1. 开场与项目介绍

**Tell me about yourself.**
结构：现在身份 → 过去五年做什么 → 正在往哪走。
> "I'm an application developer with five years in mortgage lending systems at Nesto, working on the LMS360 platform used by Canadian lenders — both origination and servicing. My core language was JADE, a niche platform, so I've been modernizing my stack: I built a Python loan-repayment backend with FastAPI and PostgreSQL, and a full-stack reconciliation app with ASP.NET Core, EF Core, SQL Server, and Angular. I'm looking for a full-stack role where my lending domain knowledge is an asset."

**Walk me through your project.**（两分钟版，见 PROJECT_SUMMARY 第 11 节）
讲法顺序：解决什么问题 → 架构分层 → 一个核心业务规则（结案+审计+409）→ 测试 → 容器化一键演示。不要逐文件介绍。

**Why did you build this?**
> "Reconciliation was a real part of my job — I once reconciled 13 payments to quantify a prepayment-allowance discrepancy. I rebuilt that workflow with a modern stack to prove the skills transfer."
把项目和真实工作经历挂钩，这是你的差异化。

## 2. 设计决策类（最可能深挖）

**Why integer cents instead of decimal or float?**
> "Floats can't represent decimal money exactly — 0.1 plus 0.2 isn't 0.3. Integer cents make every operation exact, and the field name carries the unit so nobody mistakes it for dollars. Decimal is also valid; I chose cents for simplicity at this scale."
追问分以下精度：中间利息计算用 decimal，入账边界按明确舍入规则转分，不静默截断。

**Why is DifferenceCents not a database column?**
> "It's derivable from the two balances. Storing it creates a third copy that can disagree — single source of truth. It's a computed property, so the API still returns it, but EF Core ignores it in mapping. If I needed to filter by difference at scale, I'd add a computed column then."

**Why a separate audit table?**
> "Current state and history are different things. The exception row answers 'what is it now', the audit table answers 'what happened'. Audit rows are append-only, and the foreign key restricts deletion so history can't be orphaned."
注意别说成防删除——Restrict 是让有审计的异常删不掉，是副作用不是目的。

**What happens if two users resolve the same exception at the same time?**
诚实答现状 + 知道解法：
> "Sequential duplicates return 409. True concurrency isn't handled yet — both requests could read Open before either saves. The fix is optimistic concurrency: a rowversion token, or a conditional update that only succeeds where status is still Open. It's on my list."
知道短板在哪、解法是什么，比假装完美强。

**Why 409 and not 400 for duplicate resolve?**
> "The request itself is valid — the note is fine. It conflicts with the current state of the resource. 400 means the input is malformed; 409 means the state doesn't allow it."

**Why a DTO instead of accepting the entity?**
> "Over-posting protection. The client should only supply the note, not set Status or ResolvedAtUtc directly. The DTO is the contract; the entity is internal."

## 3. 后端基础概念

**Explain dependency injection / DbContext lifetime.**
> "DbContext is scoped — one per request. It's not thread-safe, so it can't be a singleton; the framework creates and disposes it."

**What does AsNoTracking do?**
> "Turns off change tracking for read-only queries — less overhead. But if you fetch to modify, you must not use it, or SaveChanges silently persists nothing."（与锁表无关，别答错）

**How do migrations work?**
改模型 → 生成迁移 → 审查生成代码 → 应用；已应用的只能写新迁移修正。容器启动自动 Migrate 是单机演示取舍，生产多实例有竞态，大公司用独立迁移步骤。

**Unit tests vs integration tests in your project?**
> "Controller tests call methods directly with an in-memory database — fast, but they bypass routing, model binding, and JSON. Integration tests use WebApplicationFactory to go through the real HTTP pipeline; that's how I verified a blank note returns 400 from DTO validation. The in-memory provider doesn't run real SQL or enforce foreign keys, so container runs against real SQL Server cover that gap."

**Is this TDD?**
> "Test-accompanied, not strict TDD. I defined acceptance criteria, implemented, verified manually, then locked the behavior in with automated tests."
不如实贴 TDD 标签。

## 4. 前端与 Angular

**Signals vs NgRx — when each?**
> "Component-local state: signals. Shared across components: a service with signals. Large app-wide state with complex async flows: NgRx — actions, reducers, effects, selectors. My list page uses NgRx; the detail page stays on signals because its state is local."
分层答，不站队。

**What is an Observable / why subscribe?**
冷的，subscribe 才发请求；next/error 两分支都要重置 loading。effect 里用 switchMap 取消旧请求防筛选乱序。

**How did you handle CORS?**
> "The API allowlists the frontend origin, localhost:4200 — not AllowAnyOrigin. In production it would be the real domain from configuration, or same-domain behind a reverse proxy, which removes CORS entirely."

**Trickiest frontend bug?**
前端报 500 最后是 SQL Server 容器没启动。教训：先查后端依赖和 API 日志，不要先在前端代码里找。真实、具体、有排查顺序，面试官喜欢。

## 5. 容器与部署

**Dockerfile vs compose?**
Dockerfile 造单个镜像，compose 编排一组容器：网络、环境变量、端口、卷、启动顺序。服务名即主机名。

**Why multi-stage builds?**
构建镜像带 SDK 很大，运行镜像只带运行时和 dll；前端同理，node 构建、nginx 托管，最终镜像没有源码和 node_modules。

**How do secrets work?**
本地 user-secrets、容器 .env、生产环境变量或 Key Vault；不进 Git、不硬编码。

## 6. 经历与转栈（必问）

**What is JADE? Why move away?**
一句话解释 + 立刻转回可迁移经验：事务、数据复制、接口集成、生产支持、房贷业务规则。平台小众、岗位少，技能本身通用。不要陷在 JADE 细节里，不要贬低前雇主。

**Your C# experience level?**
诚实分层：工作中做过 Blazor 借款人门户功能（支付通知、条件显示）；系统性的 ASP.NET Core/EF Core 是这个项目练的。不要把练习项目说成生产经验。

**Tell me about a production issue you solved.**（STAR）
13 笔还款对账定位 prepayment allowance 计算缺陷；或 PowerShell 脚本改 Base64 XML 里贷款利率，准备时间从每笔约 10 分钟压到秒级。结构：背景一句 → 你做了什么 → 量化结果。

**Why this company / Why Strive?**
具体化：支持过 Strive 作为 LMS360 客户、了解他们的业务、前同事在那里、岗位技术栈（.NET + Angular）与正在补的方向一致。不要说空话。

## 7. 可能的现场环节

- **看代码讲代码**：打开 ExceptionsController 或 reducer，讲数据流。提前自己过一遍每个文件能说什么。
- **小改动现场做**：比如加个筛选条件、改个校验。先复述需求、说思路再动手；不会的 API 现查是正常的。
- **SQL 现场题**：JOIN、GROUP BY 聚合、找重复、最近一条记录。已复习过，练手写不查资料。
- **系统设计轻量版**："异常量变成每天十万条怎么办"——分页、索引、批处理生成异常、队列。答方向不答细节。

## 8. 应对原则

1. 先结论后展开，每答控制在一分钟内，等追问再深入
2. 不会的诚实说没做过 + 说知道方向（并发题就是范例）
3. 每个技术选择准备一句"为什么"和一句"代价是什么"
4. 数字具体：21 个测试、13 笔还款、10 分钟到秒级
5. 练习项目就说练习项目，规模小但规则真实；生产经验讲 LMS360
6. 反问环节准备两个：团队技术栈现状、这个岗位前三个月最重要的事
