# 执行 SQL 脚本（按 GO 分批），支持 SQL Server
# 用法: .\Run-SqlScript.ps1 -Server localhost -Db MoldLifeDb -File .\MoldLifeDb_Init.sql

param(
    [string]$Server = "localhost",
    [string]$DatabaseName = "master",
    [Parameter(Mandatory=$true)][string]$File
)

$cs = "Server=$Server;Database=$DatabaseName;Integrated Security=true;TrustServerCertificate=true;"
$conn = New-Object System.Data.SqlClient.SqlConnection($cs)
$conn.Open()
$cmd = $conn.CreateCommand()
$cmd.CommandTimeout = 120

# 读取脚本（UTF-8）
$content = [System.IO.File]::ReadAllText($File, [System.Text.Encoding]::UTF8)
# 按 \r\nGO 分割（支持 GO 后可带数字与分号、GO 前后有空格/Tab）
$batches = [regex]::Split($content, "(?im)^\s*go\s*(\d+)?\s*;?\s*$")

$executed = 0
for ($i = 0; $i -lt $batches.Length; $i++) {
    $batch = $batches[$i]
    if ([string]::IsNullOrWhiteSpace($batch)) { continue }
    # 跳过纯数字（GO 2 中的 2）
    if ($batch -match '^\d+$' -and $i -gt 0) { continue }
    try {
        $cmd.CommandText = $batch
        $r = $cmd.ExecuteNonQuery()
        $executed++
    } catch {
        Write-Host "ERROR at batch #$executed : $($_.Exception.Message)" -ForegroundColor Red
        Write-Host "---- batch content (first 500 chars) ----"
        Write-Host $batch.Substring(0, [Math]::Min(500, $batch.Length))
        Write-Host "-----------------------------------------"
        $conn.Close()
        throw
    }
}

$conn.Close()
Write-Host "OK: $executed batch(es) executed from $File" -ForegroundColor Green
