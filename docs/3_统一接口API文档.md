# 模具切刀全生命周期寿命管控系统 - 统一接口 API 文档

> 版本：v1.0 ｜ 最后更新：2026-08-21 ｜ BaseURL: `/api`

---

## 1. 通用约定

### 1.1 鉴权方式
- 除 `/api/auth/login` 外，所有接口均需 JWT 鉴权
- Token 传递方式（按优先级）：
  1. HTTP Header：`Authorization: Bearer {token}`
  2. URL Query：`?token={token}`（钉钉跳转手机端使用）
  3. Cookie：`mls_token={token}`（浏览器登录后持续会话）

### 1.2 统一响应格式
```json
{
  "code": 0,
  "message": "操作成功",
  "data": { /* 业务数据 */ },
  "serverTime": "2026-08-21T10:00:00.0000000Z"
}
```

| 字段 | 类型 | 说明 |
|---|---|---|
| code | int | 状态码：0=成功，401=未授权，403=权限不足，404=资源不存在，400=参数错误，1=业务错误，1001=需二次确认 |
| message | string | 提示信息 |
| data | object/null | 业务数据（类型由接口决定） |
| serverTime | datetime | 服务器 UTC 时间（ISO 8601） |

### 1.3 分页响应
```json
{
  "code": 0,
  "message": "操作成功",
  "data": {
    "pageIndex": 1,
    "pageSize": 20,
    "total": 100,
    "items": [ /* 列表项 */ ]
  }
}
```

### 1.4 错误处理
- 全局异常处理中间件捕获所有异常并返回标准化错误
- 业务异常（`AppException`）：HTTP 200，body 内 `code != 0`
- 系统异常：HTTP 500，body 内 `code = 1`，`message = "服务器内部错误"`
- 验证异常：HTTP 400，body 内 `code = 400`，`message = "请求参数无效"`

---

## 2. 鉴权接口 `/api/auth`

### 2.1 POST `/api/auth/login` 登录
**请求体**：
```json
{
  "account": "admin",
  "password": "admin@123",
  "captcha": null,
  "captchaKey": null
}
```

**响应**：
```json
{
  "code": 0,
  "message": "操作成功",
  "data": {
    "token": "eyJ...",
    "expiresAt": "2026-08-22T10:00:00Z",
    "user": {
      "id": 1,
      "account": "admin",
      "userName": "系统管理员",
      "role": 1,
      "roleName": "管理员",
      "isAdmin": true
    }
  }
}
```

### 2.2 POST `/api/auth/logout` 退出登录
**鉴权**：需登录

**响应**：`{ "code": 0, "message": "已退出" }`

### 2.3 POST `/api/auth/change-password` 修改密码
**鉴权**：需登录

**请求体**：
```json
{
  "oldPassword": "旧密码",
  "newPassword": "新密码"
}
```

### 2.4 GET `/api/auth/me` 获取当前用户信息
**鉴权**：需登录

**响应**：当前用户基本信息（含角色、权限标志）

---

## 3. 模具接口 `/api/mold`

### 3.1 POST `/api/mold/save` 建档/修改
**鉴权**：管理员/授权账号

**请求体**：
```json
{
  "projectCode": "MOLD-0001",
  "moldName": "外壳切刀模具",
  "factoryDate": "2024-01-15",
  "manufacturerId": 1,
  "polarityId": 2,
  "categoryId": 1,
  "remark": "首次建档"
}
```

### 3.2 GET `/api/mold/by-code/{code}` 按工程编号查询
**鉴权**：需登录

**路径参数**：`code` = 工程编号

### 3.3 GET `/api/mold/{id}` 按 Id 查询
**鉴权**：需登录

### 3.4 GET `/api/mold/query` 综合查询
**鉴权**：需登录

**Query 参数**：
- ProjectCode（可选）
- MoldName（可选）
- ManufacturerId, PolarityId, CategoryId（可选）
- CurrentStatus（可选）
- FactoryDateFrom, FactoryDateTo（可选，格式 yyyy-MM-dd）
- PageIndex, PageSize（默认 1/20，最大 200/200）

### 3.5 GET `/api/mold/export` 导出 Excel
**鉴权**：需登录

**Query 参数**：同 3.4

**响应**：`application/vnd.openxmlformats-officedocument.spreadsheetml.sheet` 二进制流

### 3.6 POST `/api/mold/{id}/on-machine` 上机
**鉴权**：需登录

**请求体**：
```json
{
  "machineNo": "M01",
  "warningConfirmed": false,
  "remark": "上机备注"
}
```

**特殊响应（code=1001，需二次确认）**：
```json
{
  "code": 1001,
  "message": "该模具前次使用已达 XX 万次，寿命即将到期，确认上机？",
  "data": { "needsWarning": true, "lastUsageCount": 85 }
}
```

前端收到 1001 时应弹窗提示，用户确认后重新提交（`WarningConfirmed=true`）。

### 3.7 POST `/api/mold/{id}/off-machine` 下机
**鉴权**：需登录

**请求体**：
```json
{
  "usageCount": 50,
  "reason": "正常下机",
  "reasonKey": "NormalWear",
  "machineNo": "M01",
  "remark": "下机备注"
}
```

### 3.8 POST `/api/mold/{id}/repair` 返厂/维修
**鉴权**：需登录

**请求体**：
```json
{
  "optionKey": "Supplier",  // Supplier/Self/Store
  "remark": "寄发供应商"
}
```

### 3.9 POST `/api/mold/{id}/confirm-repair` 维修结果确认/出库
**鉴权**：需登录

**请求体**：
```json
{
  "toolIntact": true,
  "moldShapeGood": true,
  "remark": "已检查完好"
}
```

### 3.10 POST `/api/mold/{id}/change-blade` 换刀
**鉴权**：管理员/授权账号

**请求体**：
```json
{
  "password": "管理员密码",
  "remark": "换刀登记"
}
```

### 3.11 POST `/api/mold/{id}/scrap` 报废
**鉴权**：管理员/授权账号

**请求体**：同 3.10（含密码校验）

### 3.12 GET `/api/mold/machine-in-use` 机台在位查询
**鉴权**：需登录

**Query 参数**：`machineNo`（可选，留空返回所有）

### 3.13 GET `/api/mold/machine-by-mold/{code}` 按模具号查询所在机台
**鉴权**：需登录

---

## 4. 用户接口 `/api/user`

### 4.1 GET `/api/user/list` 用户列表
**鉴权**：需登录（管理员才能管理用户，普通用户仅能查看）

**Query 参数**：keyword, role, isEnabled, pageIndex, pageSize

### 4.2 POST `/api/user/save` 新增/编辑用户
**鉴权**：仅管理员

**请求体**：见 `UserSaveRequest`

### 4.3 POST `/api/user/{id}/delete` 删除用户
**鉴权**：仅管理员

### 4.4 POST `/api/user/{id}/reset-password` 重置密码
**鉴权**：仅管理员

**请求体**：
```json
{ "userId": 5, "newPassword": "new@123" }
```

---

## 5. 字典接口 `/api/dictionary`

### 5.1 GET `/api/dictionary/by-type/{type}` 按类型查询
**鉴权**：需登录

### 5.2 GET `/api/dictionary/{id:int}` 按 Id 查询
**鉴权**：需登录

### 5.3 GET `/api/dictionary/all-grouped` 按类型分组查询
**鉴权**：需登录

### 5.4 POST `/api/dictionary/save` 保存字典项
**鉴权**：仅管理员

### 5.5 POST `/api/dictionary/{id:int}/delete` 删除字典项
**鉴权**：仅管理员

---

## 6. 操作日志接口 `/api/operation-log`

### 6.1 GET `/api/operation-log/query` 履历查询
**鉴权**：需登录

**Query 参数**：ProjectCode, OperationType, DateFrom, DateTo, PageIndex, PageSize

### 6.2 GET `/api/operation-log/export` 导出 Excel
**鉴权**：需登录

---

## 7. 登录审计接口 `/api/login-log`

### 7.1 GET `/api/login-log/query` 登录日志查询
**鉴权**：需登录

**Query 参数**：account, dateFrom, dateTo, pageIndex, pageSize

### 7.2 GET `/api/login-log/export` 导出 Excel
**鉴权**：需登录

---

## 8. 机台接口 `/api/machine`

### 8.1 GET `/api/machine/in-use` 所有在用模具
**鉴权**：需登录

### 8.2 GET `/api/machine/find-by-mold/{code}` 按模具号查询所在机台
**鉴权**：需登录

---

## 9. 系统配置接口 `/api/config`

### 9.1 GET `/api/config/all` 全部配置
**鉴权**：仅管理员

### 9.2 GET `/api/config/get/{key}` 按键查询
**鉴权**：仅管理员

### 9.3 POST `/api/config/set` 保存配置
**鉴权**：仅管理员

### 9.4 GET `/api/config/business-rules` 业务规则
**鉴权**：需登录

### 9.5 GET `/api/config/qrcode` 二维码配置
**鉴权**：需登录

---

## 10. 业务错误码速查表

| Code | HTTP | 说明 | 触发场景 |
|---|---|---|---|
| 0 | 200 | 成功 | 正常响应 |
| 1 | 200 | 业务错误 | 通用业务异常 |
| 1001 | 200 | 需二次确认 | 上机时寿命预警 |
| 400 | 200 | 参数错误 | 入参校验失败 |
| 401 | 200 | 未授权 | 未登录或 Token 过期 |
| 403 | 200 | 权限不足 | 普通用户访问管理员接口 |
| 404 | 200 | 资源不存在 | 模具/用户不存在 |
| 500 | 500 | 服务器内部错误 | 未捕获异常 |

> 注：业务异常均返回 HTTP 200，仅系统级异常返回 HTTP 5xx，便于前端统一处理。

---

## 11. 调用示例

### 11.1 钉钉扫码跳转手机端
钉钉识别二维码内容 `https://your-domain.com/mold/life?code=MOLD-0001` 后，会在钉钉内置浏览器打开该 URL。

手机端 Area 接收到 `?code=MOLD-0001` 后自动跳转至 `/mobile/mold/detail?code=MOLD-0001`。

若未登录，自动重定向至 `/mobile/account/login?returnUrl=/mobile/mold/detail?code=MOLD-0001`。

### 11.2 cURL 调用上机接口
```bash
curl -X POST "https://your-domain.com/api/mold/123/on-machine" \
  -H "Authorization: Bearer eyJhbGciOi..." \
  -H "Content-Type: application/json" \
  -d '{"machineNo":"M01","warningConfirmed":false,"remark":"常规上机"}'
```

### 11.3 钉钉跳转手机端使用 URL Token
```
https://your-domain.com/mobile/mold/detail?code=MOLD-0001&token=eyJhbGciOi...
```

后端 `OnMessageReceived` 中间件自动从 `?token=` 读取并完成鉴权。
