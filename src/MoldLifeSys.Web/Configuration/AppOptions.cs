namespace MoldLifeSys.Web.Configuration;

/// <summary>JWT 配置。</summary>
public class JwtOptions
{
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "MoldLifeSys";
    public string Audience { get; set; } = "MoldLifeSys.User";
    public int ExpireMinutes { get; set; } = 720;
}

/// <summary>二维码配置。</summary>
public class QrCodeOptions
{
    public string UrlPrefix { get; set; } = "https://your-domain.com/mold/life?code=";
    public int PixelSize { get; set; } = 512;
    public string EccLevel { get; set; } = "H";
    public string SavePath { get; set; } = @"C:\模具二维码";
}

/// <summary>业务规则配置（运行时可覆盖）。</summary>
public class BusinessRuleOptions
{
    public int SingleUsageLimit { get; set; } = 100;
    public int TotalUsageLimit { get; set; } = 1200;
    public int WarningThreshold { get; set; } = 80;
}

/// <summary>CORS 配置。</summary>
public class CorsOptions
{
    public string[] AllowedOrigins { get; set; } = Array.Empty<string>();
}

/// <summary>Platform single sign-on configuration. Values are supplied through environment variables in production.</summary>
public class PlatformSsoOptions
{
    public string SharedSecret { get; set; } = string.Empty;
    /// <summary>公网/手机端使用的平台 SSO 地址。</summary>
    public string PlatformSsoUrl { get; set; } = string.Empty;
    /// <summary>内网电脑主动发起钉钉登录时使用的平台 SSO 地址。</summary>
    public string InternalPlatformSsoUrl { get; set; } = string.Empty;
}
