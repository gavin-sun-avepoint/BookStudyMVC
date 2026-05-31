# BookSystemMVC

基于 ASP.NET Core MVC 的图书管理系统示例项目，采用单体 MVC 架构，页面与 API 运行在同一工程中。项目使用 JWT 做身份认证，使用 SQLite 做数据持久化，并通过自定义中间件记录请求日志。

## 技术栈

- .NET 8 / ASP.NET Core MVC
- Entity Framework Core 8
- SQLite
- JWT Bearer Authentication
- HTML / CSS / JavaScript

## 项目特点

- 前台页面和后端接口在同一工程内，便于教学演示和本地部署
- 支持管理员和学生两种角色登录
- 管理员可以管理学生、图书和借阅记录
- 学生可以查看并修改个人资料、查看借阅记录和馆藏
- 应用启动时自动创建数据库并初始化演示数据
- 内置请求日志中间件，日志落盘到本地目录

## 运行环境

- Windows、macOS 或 Linux
- .NET SDK 8.0+

## 快速开始

```bash
dotnet restore
dotnet build
dotnet run
```

默认启动后可通过以下地址访问：

- `http://localhost:5094`
- `https://localhost:7144`

如果你希望显式指定地址，也可以使用：

```bash
dotnet run --urls http://localhost:5056
```

## 默认账号

系统首次启动时会自动写入演示数据。

### 管理员

- 账号：`admin`
- 密码：`Admin123!`

### 学生

- 账号：`S1001`
- 密码：`Student123!`

也内置了第二个学生账号：`S1002 / Student123!`

## 页面入口

- 首页：`/`
- 管理员工作台：`/Dashboard/Admin`
- 学生中心：`/Dashboard/Student`

## 主要 API

### 认证接口

- `POST /api/auth/login`：登录并获取 JWT
- `POST /api/auth/logout`：退出登录

登录请求示例：

```json
{
  "account": "admin",
  "password": "Admin123!",
  "role": "Admin"
}
```

### 管理员接口

- `GET /api/admin/overview`：获取工作台概览数据
- `GET /api/admin/students`：获取学生列表
- `POST /api/admin/students`：新增学生
- `PUT /api/admin/students/{id}`：更新学生
- `GET /api/admin/books`：获取图书列表
- `POST /api/admin/books`：新增图书
- `GET /api/admin/borrow-records`：获取借阅记录
- `POST /api/admin/borrow-records`：新增借阅记录
- `POST /api/admin/borrow-records/{recordId}/return`：办理归还

### 学生接口

- `GET /api/student/profile`：获取个人资料
- `PUT /api/student/profile`：更新个人资料
- `GET /api/student/borrow-records`：获取当前学生借阅记录
- `GET /api/student/books`：获取馆藏图书列表

## 配置说明

项目核心配置位于 `appsettings.json`。

### JWT 配置

- `Jwt:Issuer`：令牌签发者
- `Jwt:Audience`：令牌接收者
- `Jwt:SigningKey`：签名密钥
- `Jwt:ExpirationMinutes`：令牌过期时间（分钟）

### 存储配置

- `Storage:DatabaseDirectory`：SQLite 数据库目录
- `Storage:DatabaseFileName`：数据库文件名
- `Storage:LogDirectory`：请求日志目录

## 数据与日志目录

- 数据库文件：`runtime-data/db/booksystem.db`
- 请求日志：`runtime-data/logs/requests-yyyyMMdd.log`

应用启动时会自动创建这些目录。

## 目录结构

```text
BookSystemMVC/
├─ Authorization/      角色常量
├─ Contracts/          DTO 和接口请求/响应模型
├─ Controllers/        MVC 控制器与 Web API 控制器
├─ Data/               DbContext 与初始化种子数据
├─ Middleware/         自定义中间件
├─ Models/             实体模型
├─ Options/            配置绑定类
├─ Services/           业务服务与令牌服务
├─ Views/              Razor 视图
├─ wwwroot/            静态资源
└─ runtime-data/       运行期数据库与日志文件
```

## 认证与授权说明

- 登录成功后，后端返回 JWT 令牌
- 前端脚本会将令牌保存到浏览器本地存储
- 后续 API 请求通过 `Authorization: Bearer <token>` 发送身份信息
- 管理员接口要求 `Admin` 角色
- 学生接口要求 `Student` 角色

## 初始化行为

应用启动时会执行以下动作：

- 创建数据库目录和日志目录
- 确保 SQLite 数据库已创建
- 写入管理员、学生、图书和借阅记录示例数据

## 注意事项

- 当前 `appsettings.json` 中的 JWT 密钥适合本地开发，不适合生产环境
- 若要重新生成演示数据，可删除 `runtime-data/db/booksystem.db` 后重新启动应用
- 若启用 HTTPS 重定向但本地未正确配置 HTTPS 端口，控制台可能出现一条开发期警告，不影响 HTTP 访问

## 后续可扩展方向

- 增加 Swagger/OpenAPI 文档
- 接入前端组件库或完善响应式页面
- 增加图书搜索、分页和筛选功能
- 增加单元测试与集成测试
