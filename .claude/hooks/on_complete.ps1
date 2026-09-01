param (
    [string]$Topic = "***REDACTED-NTFY-TOPIC***",
    [string]$LogFile = "C:\BERK\staj.projefux\OBSbbs\claude_history.md"
)

$inputData = ""
if ([Console]::IsInputRedirected) {
    $inputData = [Console]::In.ReadToEnd()
}

$summaryText = "İşlem tamamlandı."

# Gelen JSON içerisinden yalnızca son asistan mesajını ayıkla
if (-not [string]::IsNullOrWhiteSpace($inputData)) {
    try {
        $json = $inputData | ConvertFrom-Json
        if ($json.last_assistant_message) {
            $summaryText = $json.last_assistant_message
        }
    } catch {
        # JSON parse edilemezse ham metni kullan
        $summaryText = $inputData
    }
}

$timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"

# 1. ntfy Bildirimi Gönder
try {
    $ntfyUrl = "https://ntfy.sh/$Topic"
    $body = "$summaryText`n`n($timestamp)"
    Invoke-RestMethod -Uri $ntfyUrl -Method Post -Body $body -Headers @{
        "Title"    = "Claude Code"
        "Priority" = "default"
        "Tags"     = "robot"
    } -TimeoutSec 5 | Out-Null
} catch {
}

# 2. claude_history.md Dosyasına Sade Özeti Ekle
try {
    $logEntry = @"

### [$timestamp]
$summaryText
"@
    Add-Content -Path $LogFile -Value $logEntry -Encoding UTF8
} catch {
}
