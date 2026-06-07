# 按钮级别权限控制实现说明

## 架构概述

本系统使用 ASP.NET Core Authorization Policy 实现按钮级别的权限控制，支持动态策略生成。

### 核心组件

1. **PermissionRequirement.cs** - 权限要求定义
2. **PermissionPolicyProvider.cs** - 动态策略提供者
3. **PermissionAuthorizationHandler.cs** - 权限验证处理器
4. **PermissionAttribute.cs** - 权限特性标记

## 使用方式

### 1. Controller 中标记权限

支持两种策略命名方式：

#### 方式一：基于 ActionCode（推荐）

```csharp
[HttpPost]
[Permission("users:create")]  // ActionCode = "users:create"
public async Task<IActionResult> Create(UserDto dto)
{
    // ...
}

[HttpPut("{id}")]
[Permission("users:update")]  // ActionCode = "users:update"
public async Task<IActionResult> Update(int id, UserDto dto)
{
    // ...
}

[HttpDelete("{id}")]
[Permission("users:delete")]  // ActionCode = "users:delete"
public async Task<IActionResult> Delete(int id)
{
    // ...
}
```

#### 方式二：基于 ActionId

```csharp
[HttpPost]
[Permission("action:3")]  // ActionId = 3
public async Task<IActionResult> Create(UserDto dto)
{
    // ...
}
```

### 2. 数据库结构

确保数据库中的 `ActionPermission` 表包含正确的 ActionCode：

```json
{
  "id": 3,
  "menuId": 6,
  "actionCode": "users:create",
  "actionName": "Create User"
}
```

### 3. 验证流程

1. 用户登录后，JWT Token 中包含 `roleId` claim
2. 请求受保护的接口时，从 Token 中提取 `roleId`
3. 在 `RoleActions` 表中查询该角色是否具有对应的 ActionPermission
4. 验证通过则允许访问，否则返回 403 Forbidden

## 配置说明

### Program.cs 中的注册

```csharp
// 动态策略生成
builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();
```

### 中间件顺序（重要）

```csharp
app.UseAuthentication();  // 必须在前
app.UseAuthorization();   // 必须在后
app.MapControllers();     // 最后
```

## 优势

1. **动态策略**：无需预先注册所有策略，支持运行时动态添加权限
2. **灵活命名**：支持 ActionCode 和 ActionId 两种方式
3. **数据库驱动**：权限配置完全由数据库控制，便于运维管理
4. **性能优化**：验证逻辑简洁高效，使用 EF Core 异步查询

## 安全注意事项

1. 确保 JWT Token 安全传输（使用 HTTPS）
2. roleId claim 必须在登录时正确设置
3. 定期审计 RoleActions 表的权限配置
4. 使用强密码策略和 Token 过期机制

## 扩展建议

1. 添加权限缓存机制（Redis）减少数据库查询
2. 实现权限变更实时通知机制
3. 添加权限审计日志
4. 支持资源级别权限控制（如只能编辑自己创建的数据）
