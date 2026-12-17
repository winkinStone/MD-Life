using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Web.Common;
using MoldLifeSys.Web.Configuration;
using MoldLifeSys.Web.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration
    .AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true)
    .AddEnvironmentVariables();

// ============== 配置绑定 ==============
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
builder.Services.Configure<QrCodeOptions>(builder.Configuration.GetSection("QrCode"));
builder.Services.Configure<BusinessRuleOptions>(builder.Configuration.GetSection("BusinessRules"));
builder.Services.Configure<CorsOptions>(builder.Configuration.GetSection("Cors"));
builder.Services.Configure<PlatformSsoOptions>(builder.Configuration.GetSection("Sso"));

// ============== DbContext ==============
builder.Services.AddDbContext<MoldLifeDbContext>(opt =>
    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("缺少 ConnectionStrings:DefaultConnection 配置"),
        sql => sql.CommandTimeout(60)));

builder.Services.AddHttpContextAccessor();

// ============== 依赖注入 ==============
builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IPlatformSsoService, PlatformSsoService>();
builder.Services.AddScoped<IMoldService, MoldService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IDictionaryService, DictionaryService>();
builder.Services.AddScoped<IOperationLogService, OperationLogService>();
builder.Services.AddScoped<ILoginLogService, LoginLogService>();
builder.Services.AddScoped<IMachineService, MachineService>();
builder.Services.AddScoped<ISystemConfigService, SystemConfigService>();
builder.Services.AddScoped<IAssetCategoryConfigService, AssetCategoryConfigService>();
builder.Services.AddScoped<IExcelExporter, ExcelExporter>();

// ============== MVC + Areas ==============
builder.Services.AddControllersWithViews()
.AddJsonOptions(opt =>
{
    opt.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
    opt.JsonSerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});

builder.Services.AddMemoryCache();

// ============== JWT 鉴权 ==============
// 关键：禁用 JWT Claim 类型自动映射，避免 "role" / "account" / "name"
// 被自动替换为 ClaimTypes.Role / ClaimTypes.NameIdentifier 等长 URI，
// 导致 FindFirst("role") 找不到值。
System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
var jwtOpts = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
var ssoOpts = builder.Configuration.GetSection("Sso").Get<PlatformSsoOptions>() ?? new PlatformSsoOptions();
var keyBytes = Encoding.UTF8.GetBytes(jwtOpts.Secret);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOpts.Issuer,
            ValidAudience = jwtOpts.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "account",
            RoleClaimType = "role",
        };
        // 允许通过 URL 查询参数 ?token= 或 Cookie mls_token 传递
        // 钉钉扫码跳转手机端时使用 ?token=，浏览器登录后写入 Cookie 持续会话
        opt.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                var token = ctx.Request.Query["token"].FirstOrDefault();
                if (string.IsNullOrEmpty(token))
                    token = ctx.Request.Cookies["mls_token"];
                if (!string.IsNullOrEmpty(token))
                    ctx.Token = token;
                return Task.CompletedTask;
            },
            OnChallenge = ctx =>
            {
                // API 请求直接返回 401 JSON
                var isApi = ctx.Request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase);
                var isAjax = ctx.Request.Headers["X-Requested-With"] == "XMLHttpRequest";

                if (isApi || isAjax)
                {
                    ctx.Response.Headers["WWW-Authenticate"] = $"Bearer realm=\"{jwtOpts.Issuer}\"";
                    ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return ctx.Response.WriteAsync("{\"error\":\"unauthorized\",\"message\":\"请先登录\"}");
                }

                var returnUrl = ctx.Request.Path + ctx.Request.QueryString.Value;
                var isMobilePage = ctx.Request.Path.StartsWithSegments("/mobile", StringComparison.OrdinalIgnoreCase);
                // 电脑端直接访问内网地址时，先展示模具系统自己的双入口登录页；
                // 手机端继续走公网平台 SSO，保持钉钉扫码进入的现有流程。
                var loginPath = !isMobilePage
                    ? $"/Account/Login?ReturnUrl={Uri.EscapeDataString(returnUrl)}"
                    : string.IsNullOrWhiteSpace(ssoOpts.PlatformSsoUrl)
                      ? $"/mobile/account/login?returnUrl={Uri.EscapeDataString(returnUrl)}"
                      : ssoOpts.PlatformSsoUrl
                        + (ssoOpts.PlatformSsoUrl.Contains('?') ? "&" : "?")
                        + "returnUrl=" + Uri.EscapeDataString(returnUrl);
                ctx.Response.Redirect(loginPath);
                ctx.HandleResponse();
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

// ============== CORS ==============
var corsOpt = builder.Configuration.GetSection("Cors").Get<CorsOptions>() ?? new CorsOptions();
builder.Services.AddCors(opt =>
{
    opt.AddDefaultPolicy(p =>
    {
        if (corsOpt.AllowedOrigins.Length > 0)
            p.WithOrigins(corsOpt.AllowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        else
            p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

// ============== 反向代理 IP（IIS 部署需保留真实客户端 IP）==============
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

// ============== 全局异常处理 ==============
app.UseMiddleware<GlobalExceptionHandlerMiddleware>();

// ============== 静态文件 ==============
app.UseStaticFiles();

// ============== 路由 ==============
app.UseRouting();

// ============== CORS ==============
app.UseCors();

// ============== 鉴权 ==============
app.UseAuthentication();
app.UseAuthorization();

// ============== Area 路由（手机端 Mobile）==============
app.MapControllerRoute(
    name: "mobile",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// ============== 默认路由（PC 端台账）==============
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// ============== API 路由 ==============
app.MapControllers();

// ============== 数据库迁移 & 默认管理员初始化 ==============
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    try
    {
        var db = sp.GetRequiredService<MoldLifeDbContext>();
        // 不自动迁移（数据库已用 SQL 脚本初始化），仅校验可连接
        if (db.Database.CanConnect())
        {
            var auth = sp.GetRequiredService<IAuthService>();
            await auth.EnsureDefaultAdminAsync();
            app.Logger.LogInformation("数据库连接正常，默认管理员账号已就绪");
        }
        else
        {
            app.Logger.LogWarning("数据库连接失败，请检查 ConnectionStrings:DefaultConnection 配置");
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "启动时数据库检查失败");
    }
}

app.Run();
