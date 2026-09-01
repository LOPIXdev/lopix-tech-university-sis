param (
    [string]$Topic = "***REDACTED-NTFY-TOPIC***",
    [string]$LogFile = "C:\BERK\staj.projefux\OBSbbs\claude_history.md"
)

$inputData = ""
if ([Console]::IsInputRedirected) {
    $inputData = [Console]::In.ReadToEnd()
}

if ([string]::IsNullOrWhiteSpace($inputData)) {
    $inputData = "Islem tamamlandi."
}

$timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"

# 1. ntfy Bildirimi Gönder
try {
    $ntfyUrl = "https://ntfy.sh/$Topic"
    $body = "Claude Code islemi tamamlandi! ($timestamp)"
    Invoke-RestMethod -Uri $ntfyUrl -Method Post -Body $body -Headers @{
        "Title" = "Claude Code Tamamlandi"
        "Priority" = "default"
        "Tags" = "white_check_mark,robot"
    } -TimeoutSec 5 | Out-Null
} catch {
}

# 2. claude_history.md Dosyasına Ekle
try {
    $logEntry = @"

## [$timestamp] Claude Code Islem Ozeti
$inputData
----------------------------------------
"@
    Add-Content -Path $LogFile -Value $logEntry -Encoding UTF8
} catch {
}
