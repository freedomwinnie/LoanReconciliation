# LoanReconciliation 前端笔记（阶段 5 · Angular）

> 日期：2026-12-18
> 状态：阶段 5 完成。Angular 22 前端 localhost:4200，列表/详情/结案全链路打通，Vitest 5 个测试全过。

## 1. 做了什么

独立 Angular 前端经 HTTP 调后端 API（localhost:5140）：

- 列表页 `/`：异常表格，All/Open/Resolved 筛选，加载/空/错误三状态，点 ID 进详情
- 详情页 `/exceptions/:id`：余额与差额，Open 时填备注结案（409 单独提示），Resolved 时显示结案时间和备注
- 金额 Intl.NumberFormat 千分位格式化，时间 DatePipe 格式化，极简 CSS

推进顺序（先打通管道，再填内容，每步一个新变量）：环境脚手架 → CORS → 数据层 → 列表页 → 详情结案 → 测试 → 样式。

## 2. 环境与项目结构

- Node v24.16.0，npm 11.13.0，Angular CLI 22.3.2
- PowerShell 执行策略拦 npm.ps1，用 `npm.cmd` / `ng.cmd`
- 生成：`ng.cmd new frontend --routing --style=css --ssr=false`，与 src 平级
- 启动：frontend 目录 `ng.cmd serve` → http://localhost:4200；测试 `ng.cmd test`（Vitest watch，q 退出）

```text
frontend/src/app/
├── app.ts / app.html          # 根组件：标题 + router-outlet 占位
├── app.routes.ts              # 路由表：'' 列表，'exceptions/:id' 详情
├── app.config.ts              # 应用级 provider（类比后端 Program.cs）
├── reconciliation-exception.ts  # 数据形状 interface
├── exception-api.ts           # 服务层：getAll / getById / resolve
├── exception-api.spec.ts      # 服务层测试 3 个
├── exception-list/            # 列表组件 ts/html/css/spec
└── exception-details/         # 详情组件（注意复数名）
```

组件三件套：ts 管状态和逻辑，html 管显示，css 管样式。数据流：ts 的 signal → 模板显示；用户点击 → 模板调 ts 方法 → 更新 signal → 模板自动刷新。router-outlet 是占位符，Angular 按 URL 把匹配组件渲染进去，SPA 不刷新整页。

## 3. CORS

前端 4200、API 5140，端口不同即跨源，浏览器默认拦截。白名单加在 **API 侧**，写**前端的来源**：

```csharp
policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()
```

- 机制：浏览器先发预检请求问 API，响应头核对通过才放行真请求；拦截方是浏览器，curl 调 API 无 CORS 问题
- 报错在前端、解法在后端，所以先配好再写页面，排查不跑偏
- 生产：白名单换前端真实域名，走配置不硬编码；同域名部署（反向代理 /api）则同源无 CORS；禁止 AllowAnyOrigin

## 4. 数据层

**interface 对齐 JSON**：字段名与后端 JSON 逐字一致（loanId 不是 loanID）。TS 类型编译后擦除，运行时不验证形状，拼错字段静默 undefined。

**服务层是唯一通道**：组件不拼 URL，全走 ExceptionApi。三个方法与后端接口一一对应。

- `getAll(status?)`：HttpParams 拼查询参数。HttpParams 不可变，必须 `params = params.set('status', status)` 接住返回值
- `getById(id)`：模板字符串拼路径，id 已是 number 不用转；路由参数 string 转 number 在组件做
- `resolve(id, note)`：POST，body 必须是 `{ note }` 对象不是纯字符串，URL 用正斜杠

**Observable**：http.get 返回的不是数据，是「将来会有数据」的冷流。subscribe 同时做两件事：登记 next/error 回调 + 触发请求发出。同一 Observable 订阅两次发两次请求。类比 LINQ 延迟执行：Where 拼查询，ToListAsync 才发 SQL。

## 5. Signal（页面状态）

新版 Angular 默认 zoneless，普通字段赋值页面不刷新，状态放 signal。signal 是 2023 年 Angular 16 引入的，读书时的老 Angular 没有。

```typescript
loading = signal(false);                       // 创建
this.loading();                                // 读，带括号
this.loading.set(true);                        // 写
this.count.update(n => n + 1);                 // 基于旧值算新值
openCount = computed(() => ...);               // 派生只读，类比 DifferenceCents
```

规则：一个 signal 一件事；数组/对象整体替换不原地改（push 不刷新）；模板读哪个框架盯哪个，细粒度更新。update 函数只看返回值，写 n + 1 不写 n++（后置自增返回旧值）。

React 对应物 useState：声明多写一个 setter 名，读不带括号；状态变化重跑整个组件，signal 只更新读它的位置。

## 6. 列表页与详情页要点

- 模板插值 `{{ }}` 输出数据；`@if/@else if` 处理 loading/error/empty；`@for (e of exceptions(); track e.id)` 循环，track 给每行稳定身份
- loading 在 next 和 error 两分支都要 set(false)，只执行一个分支
- routerLink 用在模板，组件 imports 必须声明 RouterLink（standalone 组件），否则 NG8002
- 路由路径单复数必须与链接一致（exceptions/:id）
- 详情页读路由参数：`Number(this.route.snapshot.paramMap.get('id'))`
- 输入框绑 signal：`[ngModel]="note()" (ngModelChange)="note.set($event)"`，需 FormsModule
- 结案：先本地校验空备注；submitting 防重复点击；error 按 status 区分 409 与其他；两分支都关 submitting
- 比较用 === 不用 ==；错误参数标 HttpErrorResponse 类型

## 7. 路由参数

- 路径参数 `:id` 必填，无可选路径段语法
- 可选参数放查询字符串 `/?status=Open`，路由表不用改
- 链接带参：`[queryParams]="{ status: 'Open' }"`
- 读取：`queryParamMap.get('status')` 返回 string | null（没传是 null 不是 undefined）
- 外部输入先校验再用：

```typescript
const raw = this.route.snapshot.queryParamMap.get('status');
const status = raw === 'Open' || raw === 'Resolved' ? raw : undefined;
```

raw = 未校验原始值，校验后才叫正式名。筛选进 URL 的好处：可分享、刷新不丢。

## 8. TypeScript 要点

- 类型编译时存在、运行时擦除；interface 运行时不存在
- 运行时判断：typeof（基本类型）、instanceof（类）、Array.isArray（数组）、查字段（对象形状）
- 类成员访问必须 this.，模板里不用
- null = 明确没有值，undefined = 没赋值/不存在；看类型签名决定判哪个
- 三元表达式 `条件 ? a : b` 是二选一赋值简写，C# 同款
- VS Code 装 Angular Language Service 扩展，模板才有字段补全和标红

## 9. 前端测试（Vitest）

共 5 个：服务层 3 + 组件创建 2。

- describe ≈ 测试类，it ≈ [Fact]，expect(实际).toBe(期望)（与 Assert.Equal 顺序相反），beforeEach/afterEach ≈ setup/收尾
- HttpTestingController 隔离网络：请求被拦截挂起，expectOne(url) 本身是断言（恰好一个匹配请求），flush 喂假响应，verify 查遗漏
- 假数据自己造自己断言，不连真 API 不碰数据库；API 没启动测试照样跑。类比后端 InMemory provider 隔离数据库
- 测的是前端契约：URL、参数、方法、body 拼对没有；后端返回什么不归它管
- 组件 spec 要补 provider：provideRouter([]) + provideHttpClient() + provideHttpClientTesting()，否则 NG0201
- 回调里断言失败报 unhandled error，看堆栈行号定位
- 空 spec 文件判 failed suite，删掉或补测试

## 10. 踩过的坑

- loanID 大小写、resolve URL 反斜杠、body 传纯字符串：数据层三连，审查抓的
- 模板单元格漏 {{ }}、数据行用 th：页面显示纯文字
- 前端报 500：真因 SQL Server 容器未启动。先查后端依赖和 API 日志，不要先在前端找
- 路由单复数不一致：点击不跳转
- 测试 req 写到 it 外面、URL 拼错、flush 形状错（对象 vs 数组）、断言缺 toBe

## 11. 现代 Angular vs 老 Angular

- signal（16+，2023）替代 Zone 全量变更检测，22 默认 zoneless
- standalone 组件 + imports 声明，替代 NgModule
- @if/@for 内置控制流，替代 *ngIf/*ngFor
- inject() 函数，替代构造函数注入
- AngularJS 是 1.x（2010，2021 停维护），与现代 Angular 不兼容；岗位写 AngularJS 是老系统维护

市场：React 岗位量最大（约 66%），Angular 约 27% 集中在银行保险政府企业系统。主攻 Angular 对齐 .NET + 金融细分，React/TypeScript 副线。

## 12. 部署备忘（再议）

- 阶段 6 容器化是本机 compose 演示，非公网部署
- VPS 只有 1G，SQL Server 上不了（最低 2G）
- 变通：演示版换 SQLite provider，业务代码不动，占用几 MB；主线保持 SQL Server

## 13. 面试表述补充

"The frontend is Angular with signal-based state and a typed API service layer. I configured CORS on the API for the frontend origin, handled loading, empty, and error states, and covered the service layer with HttpTestingController tests that verify URLs, query parameters, and request bodies without hitting the real API."
