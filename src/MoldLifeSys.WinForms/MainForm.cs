using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using MoldLifeSys.Shared.Constants;
using MoldLifeSys.Shared.Data;
using MoldLifeSys.Shared.Entities;
using MoldLifeSys.Shared.QrCode;
using MoldLifeSys.Shared.Security;
using QRCoder;

namespace MoldLifeSys.WinForms;

public partial class MainForm : Form
{
    private readonly IConfiguration _config;
    private readonly string _connectionString;
    private readonly string _qrUrlPrefix;
    private readonly string _qrSavePath;
    private readonly int _qrPixelSize;
    private readonly string _qrEccLevel;

    public MainForm()
    {
        InitializeComponent();
        _config = LoadConfiguration(out var cfgPath);
        var rawConn = _config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("appsettings.json 缺少 ConnectionStrings:DefaultConnection");
        // 若为明文,首次运行时加密并写回 appsettings.json
        if (!ConnectionProtector.IsEncrypted(rawConn))
        {
            TryEncryptConnectionInSettings(cfgPath, rawConn);
        }
        _connectionString = ConnectionProtector.Decrypt(rawConn);
        _qrUrlPrefix = _config["QrCode:UrlPrefix"] ?? BusinessRules.DefaultQrCodeUrlPrefix;
        _qrSavePath = _config["QrCode:SavePath"] ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "资产二维码");
        _qrPixelSize = int.TryParse(_config["QrCode:PixelSize"], out var ps) ? ps : BusinessRules.DefaultQrCodePixelSize;
        _qrEccLevel = _config["QrCode:EccLevel"] ?? BusinessRules.DefaultQrCodeEccLevel;

        Load += MainForm_Load;
    }

    private static IConfiguration LoadConfiguration(out string cfgPath)
    {
        var exeDir = AppContext.BaseDirectory;
        cfgPath = Path.Combine(exeDir, "appsettings.json");
        if (!File.Exists(cfgPath))
            cfgPath = Path.Combine(exeDir, "..", "..", "..", "appsettings.json");

        var baseDir = Path.GetDirectoryName(cfgPath) ?? exeDir;
        var builder = new ConfigurationBuilder().SetBasePath(baseDir);
        if (File.Exists(cfgPath))
        {
            // 优先读取程序目录下的外部配置，便于现场按站点调整连接串/二维码参数
            builder.AddJsonFile(Path.GetFileName(cfgPath), optional: false, reloadOnChange: false);
        }
        else
        {
            // 绿色版单文件分发：外部没有 appsettings.json 时回退到编译期内置的默认配置
            using var stream = typeof(MainForm).Assembly
                .GetManifestResourceStream("appsettings.json");
            if (stream is null)
                throw new InvalidOperationException(
                    "未找到配置文件 appsettings.json（外部文件与内置资源均缺失），请重新获取完整的程序包。");
            builder.AddJsonStream(stream);
        }

        // 本地敏感配置（不纳入版本库），存在时覆盖基础配置
        var localPath = Path.Combine(baseDir, "appsettings.Local.json");
        if (File.Exists(localPath))
        {
            builder.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);
            cfgPath = localPath;
        }
        return builder.Build();
    }

    /// <summary>
    /// 首次运行检测到明文连接字符串时,加密后写回 appsettings.json,避免明文长期留存。
    /// 写回失败不影响本次启动,下次启动仍会重试。
    /// </summary>
    private static void TryEncryptConnectionInSettings(string cfgPath, string plainConn)
    {
        try
        {
            if (!File.Exists(cfgPath)) return;
            var text = File.ReadAllText(cfgPath);
            var node = JsonNode.Parse(text);
            if (node?["ConnectionStrings"] is not JsonObject connSection) return;
            if (!connSection.ContainsKey("DefaultConnection")) return;
            connSection["DefaultConnection"] = ConnectionProtector.Encrypt(plainConn);
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                // 防止中文等非 ASCII 字符被转义为 \uXXXX
                Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            };
            File.WriteAllText(cfgPath, node!.ToJsonString(options));
        }
        catch
        {
            // 写回失败不影响本次启动,下次启动仍会重试
        }
    }

    // ============ 窗体加载 ============
    private async void MainForm_Load(object? sender, EventArgs e)
    {
        try
        {
            await LoadDictionariesAsync();
            statusLabel.Text = "就绪 - 已加载字典数据";
        }
        catch (Exception ex)
        {
            statusLabel.Text = "字典加载失败：" + ex.Message;
            MessageBox.Show(this, "无法连接数据库或加载字典数据，请检查连接字符串。\n\n错误：" + ex.Message,
                "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private async Task LoadDictionariesAsync()
    {
        using var db = new MoldLifeDbContext(_connectionString);
        // 主动触发数据库存在性检查，缺失则尝试创建
        await EnsureDatabaseCreatedAsync(db);

        var manufacturers = await db.Dictionaries.AsNoTracking()
            .Where(x => x.DictType == DictTypes.Manufacturer && x.IsEnabled)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync();
        var polarities = await db.Dictionaries.AsNoTracking()
            .Where(x => x.DictType == DictTypes.Polarity && x.IsEnabled)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync();
        var categories = await db.Dictionaries.AsNoTracking()
            .Where(x => x.DictType == DictTypes.Category && x.IsEnabled)
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id).ToListAsync();

        FillCombo(cmbManufacturer, manufacturers);
        FillCombo(cmbPolarity, polarities);
        FillCombo(cmbCategory, categories);
    }

    private static void FillCombo(ComboBox combo, List<Dictionary> list)
    {
        combo.Items.Clear();
        combo.Items.Add(new ComboItem(0, "（不选择）"));
        foreach (var d in list)
            combo.Items.Add(new ComboItem(d.Id, d.DictValue));
        combo.DisplayMember = nameof(ComboItem.Display);
        combo.ValueMember = nameof(ComboItem.Id);
        combo.SelectedIndex = 0;
    }

    private static async Task EnsureDatabaseCreatedAsync(MoldLifeDbContext db)
    {
        bool canConnect = await db.Database.CanConnectAsync();
        if (!canConnect)
        {
            await db.Database.EnsureCreatedAsync();
            // 若初始化脚本未自带字典数据，则补充几条基础字典
            if (!await db.Dictionaries.AnyAsync())
            {
                await db.Dictionaries.AddRangeAsync(
                    new Dictionary { DictType = DictTypes.Manufacturer, DictKey = "M01", DictValue = "示例制造公司A", SortOrder = 1, IsEnabled = true },
                    new Dictionary { DictType = DictTypes.Polarity, DictKey = "P+", DictValue = "正极", SortOrder = 1, IsEnabled = true },
                    new Dictionary { DictType = DictTypes.Polarity, DictKey = "P-", DictValue = "负极", SortOrder = 2, IsEnabled = true },
                    new Dictionary { DictType = DictTypes.Category, DictKey = "C01", DictValue = "切刀模具", SortOrder = 1, IsEnabled = true }
                );
                await db.SaveChangesAsync();
            }
        }
    }

    // ============ 实时校验资产编号（按已有数据预填）============
    private async void TxtProjectCode_TextChanged(object? sender, EventArgs e)
    {
        ClearQrPreview();
        var code = txtProjectCode.Text.Trim();
        if (code.Length < 3) return;
        // 防抖：简单异步轮询
        try
        {
            using var db = new MoldLifeDbContext(_connectionString);
            var existing = await db.Molds.AsNoTracking().FirstOrDefaultAsync(x => x.ProjectCode == code);
            if (existing != null)
            {
                if (txtMoldName.Text == "")
                    txtMoldName.Text = existing.MoldName;
                if (dtpFactoryDate.Value == DateTime.Today)
                    dtpFactoryDate.Value = existing.FactoryDate;
                if (existing.ManufacturerId.HasValue)
                    SelectCombo(cmbManufacturer, existing.ManufacturerId.Value);
                if (existing.PolarityId.HasValue)
                    SelectCombo(cmbPolarity, existing.PolarityId.Value);
                if (existing.CategoryId.HasValue)
                    SelectCombo(cmbCategory, existing.CategoryId.Value);
                if (string.IsNullOrEmpty(txtRemark.Text) && !string.IsNullOrEmpty(existing.Remark))
                    txtRemark.Text = existing.Remark;
                statusLabel.Text = $"已检测到资产编号 [{code}]，自动填充上次数据，可修改后重新保存。";
            }
        }
        catch { /* 忽略实时校验失败 */ }
    }

    // ============ 文本/选项变更时清空二维码预览 ============
    private void ClearQrPreview()
    {
        var old = picQrPreview.Image;
        picQrPreview.Image = null;
        old?.Dispose();
        statusLabel.Text = "表单已修改，请重新生成二维码";
    }

    private void InputField_Changed(object? sender, EventArgs e) => ClearQrPreview();

    private static void SelectCombo(ComboBox combo, int id)
    {
        foreach (ComboItem item in combo.Items)
        {
            if (item.Id == id) { combo.SelectedItem = item; return; }
        }
    }

    // ============ 按钮 1：生成二维码预览 ============
    private void BtnGenerate_Click(object? sender, EventArgs e)
    {
        if (!ValidateForm(out var code)) return;
        try
        {
            var content = QrCodeGenerator.BuildContent(_qrUrlPrefix, code);
            var png = QrCodeGenerator.GeneratePngBySize(content, _qrPixelSize, _qrEccLevel, drawQuietZones: false);
            using var ms = new MemoryStream(png);
            using var bmp = new Bitmap(ms);
            bmp.SetResolution(300, 300);
            var labeled = AddLabelBelow(bmp, code, 300f);
            try
            {
                var old = picQrPreview.Image;
                picQrPreview.Image = labeled;
                old?.Dispose();
            }
            catch
            {
                labeled.Dispose();
                throw;
            }
            statusLabel.Text = $"二维码已生成，内容：{content}";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "二维码生成失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            statusLabel.Text = "生成失败";
        }
    }

    // ============ 按钮 2：保存二维码 + 同步数据库 ============
    private async void BtnSave_Click(object? sender, EventArgs e)
    {
        if (!ValidateForm(out var code)) return;

        // 自动检测桌面是否存在中文命名文件夹「资产二维码」，不存在则自动创建
        var saveDir = string.IsNullOrWhiteSpace(_qrSavePath)
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "资产二维码")
            : _qrSavePath;
        // 若 SavePath 配置为非绝对路径，则相对桌面拼接
        if (!Path.IsPathRooted(saveDir))
            saveDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), saveDir);
        try
        {
            if (!Directory.Exists(saveDir))
                Directory.CreateDirectory(saveDir);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "无法创建保存目录：" + saveDir + "\n" + ex.Message,
                "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var filePath = Path.Combine(saveDir, code + ".jpg");
        // 若该文件名已存在，弹出确认框
        if (File.Exists(filePath))
        {
            var dlg = MessageBox.Show(this,
                $"该唯一码对应二维码已存在：\n{filePath}\n\n是否覆盖为最新版本？",
                "确认覆盖", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (dlg != DialogResult.Yes)
            {
                statusLabel.Text = "已取消保存";
                return;
            }
        }

        // 生成二维码（jpg 格式，分辨率 ≥300dpi）
        try
        {
            var content = QrCodeGenerator.BuildContent(_qrUrlPrefix, code);
            var png = QrCodeGenerator.GeneratePngBySize(content, _qrPixelSize, _qrEccLevel, drawQuietZones: false);
            using var ms = new MemoryStream(png);
            using var bmp = new Bitmap(ms);
            // 放大到 ≥1024 像素并设置 300 DPI，保证远距离低光环境扫码识别率
            using var hi = new Bitmap(Math.Max(1024, bmp.Width), Math.Max(1024, bmp.Height), PixelFormat.Format24bppRgb);
            hi.SetResolution(300, 300);
            using (var g = Graphics.FromImage(hi))
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.HighQuality;
                g.DrawImage(bmp, 0, 0, hi.Width, hi.Height);
            }
            // 在二维码下方添加工程编码明文
            using var labeled = AddLabelBelow(hi, code, 300f);
            var jpgEncoder = GetJpegEncoder() ?? ImageFormat.Jpeg;
            var encoderParams = new EncoderParameters(1);
            encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, 95L);
            labeled.Save(filePath, GetJpegEncoderInfo(), encoderParams);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "二维码保存失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            statusLabel.Text = "保存失败";
            return;
        }

        // 同步至 SQL Server 数据库
        try
        {
            await SyncMoldToDatabaseAsync(code);
            statusLabel.Text = $"保存成功：{filePath}";
            MessageBox.Show(this,
                $"二维码已保存：\n{filePath}\n\n基础信息已同步至数据库。",
                "成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                "二维码已保存，但数据库同步失败：\n" + ex.Message + "\n\n请检查网络或数据库连接。",
                "警告", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            statusLabel.Text = "数据库同步失败";
        }
    }

    // ============ 校验必填项 ============
    private bool ValidateForm(out string code)
    {
        code = txtProjectCode.Text.Trim();
        if (string.IsNullOrWhiteSpace(code))
        {
            MessageBox.Show(this, "请填写资产编号（唯一码）", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtProjectCode.Focus();
            return false;
        }
        if (string.IsNullOrWhiteSpace(txtMoldName.Text))
        {
            MessageBox.Show(this, "请填写资产名称", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            txtMoldName.Focus();
            return false;
        }
        return true;
    }

    // ============ 同步数据库（UPDATE 或 INSERT）============
    private async Task SyncMoldToDatabaseAsync(string projectCode)
    {
        using var db = new MoldLifeDbContext(_connectionString);
        await EnsureDatabaseCreatedAsync(db);

        var entity = await db.Molds.FirstOrDefaultAsync(x => x.ProjectCode == projectCode);
        var isNew = entity == null;
        entity ??= new Mold { ProjectCode = projectCode, CreatedAt = DateTime.UtcNow };

        entity.MoldName = txtMoldName.Text.Trim();
        entity.FactoryDate = dtpFactoryDate.Value.Date;
        // 用户输入的文本若不在字典内，则自动新增字典项，并以新字典项 Id 入库
        entity.ManufacturerId = await ResolveDictIdAsync(db, cmbManufacturer, DictTypes.Manufacturer);
        entity.PolarityId     = await ResolveDictIdAsync(db, cmbPolarity,     DictTypes.Polarity);
        entity.CategoryId     = await ResolveDictIdAsync(db, cmbCategory,     DictTypes.Category);
        entity.Remark = string.IsNullOrWhiteSpace(txtRemark.Text) ? null : txtRemark.Text.Trim();
        entity.UpdatedAt = DateTime.UtcNow;

        if (isNew)
        {
            entity.CurrentStatus = MoldStatus.InStock;
            entity.TotalUsageCount = 0;
            entity.LastUsageCount = 0;
            entity.TotalOnMachineCount = 0;
            entity.TotalOffMachineCount = 0;
            entity.TotalRepairCount = 0;
            db.Molds.Add(entity);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// 解析 ComboBox 当前输入文本到字典 Id：
    /// 1) 文本为空 → null；
    /// 2) SelectedItem 是字典 ComboItem 且显示值与文本一致 → 直接用其 Id；
    /// 3) 在 dbo.Dictionary 中按 DictValue 精确匹配 → 用现有 Id；
    /// 4) 用户输入的是新内容 → 自动新增字典项（DictKey=DictValue=用户输入），返回新 Id。
    /// 同时把新增项追加到 ComboBox，便于后续选择。
    /// </summary>
    private async Task<int?> ResolveDictIdAsync(MoldLifeDbContext db, ComboBox combo, string dictType)
    {
        var text = (combo.Text ?? string.Empty).Trim();
        if (text.Length == 0) return null;

        // 1) 已选中现有字典项且显示值与文本一致
        if (combo.SelectedItem is ComboItem selected && selected.Id > 0
            && string.Equals(selected.Display, text, StringComparison.Ordinal))
        {
            return selected.Id;
        }

        // 2) 在数据库按 DictValue 精确匹配（不区分大小写便于用户体验）
        var existing = await db.Dictionaries.AsTracking()
            .FirstOrDefaultAsync(x => x.DictType == dictType && x.DictValue == text);
        if (existing != null)
        {
            // 同步选中状态，避免后续重复新增
            SelectOrAppendCombo(combo, existing.Id, existing.DictValue);
            return existing.Id;
        }

        // 3) 用户输入的是新内容：自动新增字典项，DictKey 复用 DictValue
        var newItem = new Dictionary
        {
            DictType  = dictType,
            DictKey   = text,
            DictValue = text,
            SortOrder = 999,
            IsEnabled = true,
            Remark    = "WinForm 自动新增",
            CreatedAt = DateTime.UtcNow,
        };
        await db.Dictionaries.AddAsync(newItem);
        await db.SaveChangesAsync(); // 立即保存以拿到自增 Id

        // 把新字典项追加到下拉列表并选中，便于用户后续直接选择
        SelectOrAppendCombo(combo, newItem.Id, newItem.DictValue);
        return newItem.Id;
    }

    /// <summary>若 ComboBox 已存在该 Id 则选中，否则追加并选中。</summary>
    private static void SelectOrAppendCombo(ComboBox combo, int id, string display)
    {
        foreach (ComboItem item in combo.Items)
        {
            if (item.Id == id) { combo.SelectedItem = item; return; }
        }
        var newItem = new ComboItem(id, display);
        combo.Items.Add(newItem);
        combo.SelectedItem = newItem;
    }

    // ============ 在二维码下方绘制工程编码明文 ============
    /// <summary>
    /// 在二维码位图下方居中绘制一段文字标签（工程编码），返回带标签的新位图。
    /// 原始位图不会被修改，调用方负责 Dispose 返回值。
    /// </summary>
    /// <param name="qrBmp">原始二维码位图</param>
    /// <param name="label">要显示的文字（工程编码）</param>
    /// <param name="dpi">输出 DPI，默认 300</param>
    private static Bitmap AddLabelBelow(Bitmap qrBmp, string label, float dpi = 300f)
    {
        string fontName = PickChineseFont();

        // 字号按位图宽度自适应：初始为宽度的 1/10，最小 12px
        int fontSizePx = Math.Max(12, qrBmp.Width / 10);

        // 用字体 CellAscent+CellDescent 计算可见文字高度（消除 MeasureString 的内部 leading）
        // 加 4px 抗锯齿缓冲防止边缘裁剪
        float textHeight;
        using (var testFont = new Font(fontName, fontSizePx, FontStyle.Regular, GraphicsUnit.Pixel))
        {
            var family = testFont.FontFamily;
            int ascent = family.GetCellAscent(testFont.Style);
            int descent = family.GetCellDescent(testFont.Style);
            float emHeight = ascent + descent;
            float scale = fontSizePx / emHeight;
            textHeight = (ascent + descent) * scale;
        }

        // 验证宽度，超出则逐步缩小字号
        using (var tmpBmp = new Bitmap(1, 1))
        using (var tmp = Graphics.FromImage(tmpBmp))
        {
            while (fontSizePx >= 8)
            {
                using var measureFont = new Font(fontName, fontSizePx, FontStyle.Regular, GraphicsUnit.Pixel);
                var size = tmp.MeasureString(label, measureFont);
                if (size.Width <= qrBmp.Width - 4)
                {
                    var family = measureFont.FontFamily;
                    int ascent = family.GetCellAscent(measureFont.Style);
                    int descent = family.GetCellDescent(measureFont.Style);
                    float emHeight = ascent + descent;
                    float scale = fontSizePx / emHeight;
                    textHeight = (ascent + descent) * scale;
                    break;
                }
                fontSizePx -= 2;
            }
        }

        const int antiAliasBuffer = 5;
        const int gap = 2;
        float totalTextArea = textHeight + antiAliasBuffer;

        int newHeight = qrBmp.Height + gap + (int)Math.Ceiling(totalTextArea);
        var result = new Bitmap(qrBmp.Width, newHeight, PixelFormat.Format24bppRgb);
        result.SetResolution(dpi, dpi);

        using var g = Graphics.FromImage(result);
        g.Clear(Color.White);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.SmoothingMode = SmoothingMode.HighQuality;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // 绘制二维码本体
        g.DrawImage(qrBmp, 0, 0, qrBmp.Width, qrBmp.Height);

        // 在二维码下方紧贴绘制工程编码
        using var drawFont = new Font(fontName, fontSizePx, FontStyle.Regular, GraphicsUnit.Pixel);
        using var brush = new SolidBrush(Color.Black);
        using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Near };
        var textArea = new RectangleF(0, qrBmp.Height + gap, qrBmp.Width, totalTextArea);
        g.DrawString(label, drawFont, brush, textArea, sf);

        return result;
    }

    /// <summary>选择一个支持中文的字体，找不到则返回通用字体名。</summary>
    private static string PickChineseFont()
    {
        string[] candidates = { "Microsoft YaHei", "SimSun", "SimHei", "KaiTi", "Arial Unicode MS", "Tahoma" };
        var installed = new InstalledFontCollection();
        foreach (var name in candidates)
        {
            foreach (var family in installed.Families)
            {
                if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase))
                    return name;
            }
        }
        return "Tahoma";
    }

    // ============ JPEG 编码器 ============
    private static ImageFormat? GetJpegEncoder() => ImageFormat.Jpeg;
    private static ImageCodecInfo GetJpegEncoderInfo()
    {
        var codecs = ImageCodecInfo.GetImageEncoders();
        return codecs.FirstOrDefault(c => c.MimeType == "image/jpeg")
            ?? throw new InvalidOperationException("未找到 JPEG 编码器");
    }

    private sealed class ComboItem
    {
        public int Id { get; }
        public string Display { get; }
        public ComboItem(int id, string display) { Id = id; Display = display; }
        public override string ToString() => Display;
    }
}
