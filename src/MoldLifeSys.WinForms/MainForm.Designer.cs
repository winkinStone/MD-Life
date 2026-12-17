namespace MoldLifeSys.WinForms;

partial class MainForm
{
    /// <summary>
    /// Required designer variable.
    /// </summary>
    private System.ComponentModel.IContainer components = null;

    /// <summary>
    /// Clean up any resources being used.
    /// </summary>
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    private Label lblProjectCode;
    private TextBox txtProjectCode;
    private Label lblMoldName;
    private TextBox txtMoldName;
    private Label lblFactoryDate;
    private DateTimePicker dtpFactoryDate;
    private Label lblManufacturer;
    private ComboBox cmbManufacturer;
    private Label lblPolarity;
    private ComboBox cmbPolarity;
    private Label lblCategory;
    private ComboBox cmbCategory;
    private Label lblRemark;
    private TextBox txtRemark;
    private Button btnGenerate;
    private Button btnSave;
    private PictureBox picQrPreview;
    private Label lblPreview;
    private StatusStrip statusStrip;
    private ToolStripStatusLabel statusLabel;

    private void InitializeComponent()
    {
        this.components = new System.ComponentModel.Container();
        this.lblProjectCode = new Label();
        this.txtProjectCode = new TextBox();
        this.lblMoldName = new Label();
        this.txtMoldName = new TextBox();
        this.lblFactoryDate = new Label();
        this.dtpFactoryDate = new DateTimePicker();
        this.lblManufacturer = new Label();
        this.cmbManufacturer = new ComboBox();
        this.lblPolarity = new Label();
        this.cmbPolarity = new ComboBox();
        this.lblCategory = new Label();
        this.cmbCategory = new ComboBox();
        this.lblRemark = new Label();
        this.txtRemark = new TextBox();
        this.btnGenerate = new Button();
        this.btnSave = new Button();
        this.picQrPreview = new PictureBox();
        this.lblPreview = new Label();
        this.statusStrip = new StatusStrip();
        this.statusLabel = new ToolStripStatusLabel();

        ((System.ComponentModel.ISupportInitialize)(this.picQrPreview)).BeginInit();
        this.statusStrip.SuspendLayout();
        this.SuspendLayout();

        // ============ Labels ============
        var lblFont = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
        int labelX = 20;
        int inputX = 110;
        int rowH = 32;
        int y = 20;

        this.lblProjectCode.Text = "资产编号 *";
        this.lblProjectCode.Location = new Point(labelX, y + 3);
        this.lblProjectCode.Size = new Size(85, 20);
        this.lblProjectCode.Font = lblFont;

        this.lblMoldName.Text = "资产名称 *";
        this.lblMoldName.Location = new Point(labelX, y + rowH + 3);
        this.lblMoldName.Size = new Size(85, 20);
        this.lblMoldName.Font = lblFont;

        this.lblFactoryDate.Text = "出厂日期 *";
        this.lblFactoryDate.Location = new Point(labelX, y + rowH * 2 + 3);
        this.lblFactoryDate.Size = new Size(85, 20);
        this.lblFactoryDate.Font = lblFont;

        this.lblManufacturer.Text = "制造公司";
        this.lblManufacturer.Location = new Point(labelX, y + rowH * 3 + 3);
        this.lblManufacturer.Size = new Size(85, 20);
        this.lblManufacturer.Font = lblFont;

        this.lblPolarity.Text = "正负极";
        this.lblPolarity.Location = new Point(labelX, y + rowH * 4 + 3);
        this.lblPolarity.Size = new Size(85, 20);
        this.lblPolarity.Font = lblFont;

        this.lblCategory.Text = "资产分类";
        this.lblCategory.Location = new Point(labelX, y + rowH * 5 + 3);
        this.lblCategory.Size = new Size(85, 20);
        this.lblCategory.Font = lblFont;

        this.lblRemark.Text = "备注";
        this.lblRemark.Location = new Point(labelX, y + rowH * 6 + 3);
        this.lblRemark.Size = new Size(85, 20);
        this.lblRemark.Font = lblFont;

        // ============ Inputs ============
        this.txtProjectCode.Location = new Point(inputX, y);
        this.txtProjectCode.Size = new Size(280, 25);
        this.txtProjectCode.Font = new Font("Consolas", 10F);
        this.txtProjectCode.CharacterCasing = CharacterCasing.Normal;
        this.txtProjectCode.TextChanged += TxtProjectCode_TextChanged;

        this.txtMoldName.Location = new Point(inputX, y + rowH);
        this.txtMoldName.Size = new Size(280, 25);
        this.txtMoldName.Font = lblFont;
        this.txtMoldName.TextChanged += InputField_Changed;

        this.dtpFactoryDate.Location = new Point(inputX, y + rowH * 2);
        this.dtpFactoryDate.Size = new Size(280, 25);
        this.dtpFactoryDate.Format = DateTimePickerFormat.Short;
        this.dtpFactoryDate.Value = DateTime.Today;
        this.dtpFactoryDate.ValueChanged += InputField_Changed;

        this.cmbManufacturer.Location = new Point(inputX, y + rowH * 3);
        this.cmbManufacturer.Size = new Size(280, 25);
        this.cmbManufacturer.DropDownStyle = ComboBoxStyle.DropDown;
        this.cmbManufacturer.Font = lblFont;
        this.cmbManufacturer.SelectedIndexChanged += InputField_Changed;
        this.cmbManufacturer.TextChanged += InputField_Changed;

        this.cmbPolarity.Location = new Point(inputX, y + rowH * 4);
        this.cmbPolarity.Size = new Size(280, 25);
        this.cmbPolarity.DropDownStyle = ComboBoxStyle.DropDown;
        this.cmbPolarity.Font = lblFont;
        this.cmbPolarity.SelectedIndexChanged += InputField_Changed;
        this.cmbPolarity.TextChanged += InputField_Changed;

        this.cmbCategory.Location = new Point(inputX, y + rowH * 5);
        this.cmbCategory.Size = new Size(280, 25);
        this.cmbCategory.DropDownStyle = ComboBoxStyle.DropDown;
        this.cmbCategory.Font = lblFont;
        this.cmbCategory.SelectedIndexChanged += InputField_Changed;
        this.cmbCategory.TextChanged += InputField_Changed;

        this.txtRemark.Location = new Point(inputX, y + rowH * 6);
        this.txtRemark.Size = new Size(280, 60);
        this.txtRemark.Multiline = true;
        this.txtRemark.Font = lblFont;
        this.txtRemark.TextChanged += InputField_Changed;

        // ============ Buttons ============
        this.btnGenerate.Text = "1. 生成二维码预览";
        this.btnGenerate.Location = new Point(inputX, y + rowH * 6 + 70);
        this.btnGenerate.Size = new Size(180, 38);
        this.btnGenerate.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        this.btnGenerate.BackColor = Color.FromArgb(13, 110, 253);
        this.btnGenerate.ForeColor = Color.White;
        this.btnGenerate.FlatStyle = FlatStyle.Flat;
        this.btnGenerate.FlatAppearance.BorderSize = 0;
        this.btnGenerate.UseVisualStyleBackColor = false;
        this.btnGenerate.Click += BtnGenerate_Click;

        this.btnSave.Text = "2. 保存二维码";
        this.btnSave.Location = new Point(inputX + 190, y + rowH * 6 + 70);
        this.btnSave.Size = new Size(180, 38);
        this.btnSave.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        this.btnSave.BackColor = Color.FromArgb(25, 135, 84);
        this.btnSave.ForeColor = Color.White;
        this.btnSave.FlatStyle = FlatStyle.Flat;
        this.btnSave.FlatAppearance.BorderSize = 0;
        this.btnSave.UseVisualStyleBackColor = false;
        this.btnSave.Click += BtnSave_Click;

        // ============ Preview ============
        this.lblPreview.Text = "二维码预览";
        this.lblPreview.Location = new Point(450, y);
        this.lblPreview.Size = new Size(220, 20);
        this.lblPreview.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
        this.lblPreview.TextAlign = ContentAlignment.MiddleCenter;

        this.picQrPreview.Location = new Point(450, y + 25);
        this.picQrPreview.Size = new Size(220, 220);
        this.picQrPreview.SizeMode = PictureBoxSizeMode.Zoom;
        this.picQrPreview.BackColor = Color.White;
        this.picQrPreview.BorderStyle = BorderStyle.FixedSingle;

        // ============ Status ============
        this.statusLabel.Text = "就绪";
        this.statusStrip.Items.AddRange(new ToolStripItem[] { this.statusLabel });
        this.statusStrip.Location = new Point(0, 460);
        this.statusStrip.Size = new Size(700, 22);
        this.statusStrip.Font = lblFont;

        // ============ MainForm ============
        this.AutoScaleMode = AutoScaleMode.Font;
        this.ClientSize = new Size(700, 490);
        this.Controls.Add(this.lblProjectCode);
        this.Controls.Add(this.txtProjectCode);
        this.Controls.Add(this.lblMoldName);
        this.Controls.Add(this.txtMoldName);
        this.Controls.Add(this.lblFactoryDate);
        this.Controls.Add(this.dtpFactoryDate);
        this.Controls.Add(this.lblManufacturer);
        this.Controls.Add(this.cmbManufacturer);
        this.Controls.Add(this.lblPolarity);
        this.Controls.Add(this.cmbPolarity);
        this.Controls.Add(this.lblCategory);
        this.Controls.Add(this.cmbCategory);
        this.Controls.Add(this.lblRemark);
        this.Controls.Add(this.txtRemark);
        this.Controls.Add(this.btnGenerate);
        this.Controls.Add(this.btnSave);
        this.Controls.Add(this.lblPreview);
        this.Controls.Add(this.picQrPreview);
        this.Controls.Add(this.statusStrip);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.Text = "资产二维码生成 - 模具及易损件寿命管控系统";
        this.Font = new Font("Microsoft YaHei UI", 9F);
        this.BackColor = Color.FromArgb(245, 247, 250);

        ((System.ComponentModel.ISupportInitialize)(this.picQrPreview)).EndInit();
        this.statusStrip.ResumeLayout(false);
        this.statusStrip.PerformLayout();
        this.ResumeLayout(false);
        this.PerformLayout();
    }

    #endregion
}
