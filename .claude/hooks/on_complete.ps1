param (
    [string]$Topic = "***REDACTED-NTFY-TOPIC***",
    [string]$LogFile = "C:\BERK\staj.projefux\OBSbbs\claude_history.md"
)

# 1. PowerShell ortamını her yönden UTF-8'e kilitle
$OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8

# 2. stdin akışını doğrudan UTF-8 olarak oku
$inputData = ""
try {
    $stdinStream = [System.Console]::OpenStandardInput()
    $reader = New-Object System.IO.StreamReader($stdinStream, [System.Text.Encoding]::UTF8)
    $inputData = $reader.ReadToEnd()
} catch {
    $inputData = ""
}

$summaryText = "İşlem tamamlandı."

# 3. JSON'dan sadece son asistan mesajını al (Sıfır Ek Token)
if (-not [string]::IsNullOrWhiteSpace($inputData)) {
    try {
        $json = $inputData | ConvertFrom-Json
        if ($json.last_assistant_message) {
            $summaryText = $json.last_assistant_message
        }
    } catch {
        $summaryText = $inputData
    }
}

# 4. Terminal ANSI renk kodlarını temizle
$summaryText = $summaryText -replace "\x1b\[[0-9;]*[a-zA-Z]", ""

$timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"

# 5. ntfy Bildirimi Gönder (Kompakt ve UTF-8)
try {
    $ntfyUrl = "https://ntfy.sh/$Topic"
    $shortSummary = if ($summaryText.Length -gt 250) { $summaryText.Substring(0, 250) + "..." } else { $summaryText }
    $bodyBytes = [System.Text.Encoding]::UTF8.GetBytes("$shortSummary`n`n($timestamp)")
    
    Invoke-RestMethod -Uri $ntfyUrl -Method Post -Body $bodyBytes -Headers @{
        "Title"        = "Claude Code"
        "Priority"     = "default"
        "Tags"         = "robot"
        "Content-Type" = "text/plain; charset=utf-8"
    } -TimeoutSec 5 | Out-Null
} catch {
}

# 6. claude_history.md Dosyasına Doğrudan UTF-8 Olarak Ekle
try {
    $logEntry = "`n### [$timestamp]`n$summaryText`n"
    [System.IO.File]::AppendAllText($LogFile, $logEntry, [System.Text.Encoding]::UTF8)
} catch {
}
