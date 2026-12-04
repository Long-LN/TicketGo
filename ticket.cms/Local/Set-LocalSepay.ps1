[CmdletBinding()]
param([switch]$LookupMbAccountId)
$ErrorActionPreference = 'Stop'

if ($LookupMbAccountId) {
    $mbNumber = (Read-Host 'So tai khoan MB chinh (tren the MBBank)').Trim()
    if ($mbNumber -cnotmatch '\A[0-9]{1,25}\z') {
        throw 'Nhap so tai khoan tren the MBBank, tai muc Ngan hang trong SePay.'
    }
}
else {
    $accountId = (Read-Host 'ID API cua tai khoan MB tren SePay').Trim()
    if ($accountId -cnotmatch '\A[A-Za-z0-9_-]{1,100}\z') {
        throw 'ID API tai khoan MB khong hop le.'
    }
}
$vaId = (Read-Host 'UUID cua VA Long1 tu SePay API v2').Trim()
$payee = (Read-Host 'So VA Long1').Trim().ToUpperInvariant()
$vaIdentifier = [Guid]::Empty
if (![Guid]::TryParseExact($vaId, 'D', [ref]$vaIdentifier) -or $vaIdentifier -eq [Guid]::Empty -or
    $payee -cnotmatch '\A[A-Z0-9]{6,25}\z') {
    throw 'Nhap UUID SePay API v2 va so VA Long1. ID so tren dashboard khong dung cho API.'
}
$token = Read-Host 'API Token SePay v2 (khong hien tren man hinh)' -AsSecureString
try {
    if ($token.Length -eq 0) { throw 'The token is required.' }
    $credential = [Net.NetworkCredential]::new('', $token)
    if ($LookupMbAccountId) {
        $query = [Uri]::EscapeDataString($mbNumber)
        $uri = 'https://userapi.sepay.vn/v2/bank-accounts?q=' + $query + '&per_page=100'
        try {
            $reply = Invoke-RestMethod -Method Get -Uri $uri -Headers @{ Authorization = 'Bearer ' + $credential.Password } -MaximumRedirection 0 -TimeoutSec 15 -ErrorAction Stop
        }
        catch {
            $status = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
            if ($status -eq 401 -or $status -eq 403) {
                throw 'SePay tu choi token. Kiem tra token dang Hoat dong trong API Access o che do Live tai cung cong ty.'
            }
            throw 'Khong tra cuu duoc ID tai khoan MB qua SePay. Cau hinh cu van duoc giu.'
        }
        $bankRows = @($reply.data | Where-Object { $_.account_number -ceq $mbNumber -and $_.bank_bin -eq '970422' })
        if ($reply.status -cne 'success' -or $reply.meta.pagination.has_more -eq $true -or
            $bankRows.Count -ne 1 -or $bankRows[0].id -cnotmatch '\A[A-Za-z0-9_-]{1,100}\z') {
            throw 'Khong tim thay duy nhat mot tai khoan MB khop. Kiem tra so tai khoan chinh va cong ty dang chon tren SePay.'
        }
        $accountId = $bankRows[0].id
    }
    $vaUri = 'https://userapi.sepay.vn/v2/bank-accounts/' + [Uri]::EscapeDataString($accountId) + '/va/' + [Uri]::EscapeDataString($vaId)
    try {
        $vaReply = Invoke-RestMethod -Method Get -Uri $vaUri -Headers @{ Authorization = 'Bearer ' + $credential.Password } -MaximumRedirection 0 -TimeoutSec 15 -ErrorAction Stop
    }
    catch {
        throw 'Khong xac minh duoc VA qua SePay API v2. Cau hinh cu van duoc giu.'
    }
    if ($vaReply.status -cne 'success' -or $vaReply.data.id -ine $vaId -or
        $vaReply.data.bank_account_id -cne $accountId -or $vaReply.data.va -cne $payee -or $vaReply.data.active -ne 1) {
        throw 'UUID khong khop so VA dang hoat dong tai tai khoan MB. Cau hinh cu van duoc giu.'
    }
    $vaId = $vaReply.data.id
    $encrypted = ConvertFrom-SecureString -SecureString $token
    $configuration = @{
        AccountId = $accountId
        VirtualAccountId = $vaId
        Payee = $payee
        ProtectedToken = $encrypted
    }
    $target = Join-Path $PSScriptRoot 'Database/.runtime/sepay-live.settings.json'
    $pending = $target + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
    try {
        [IO.File]::WriteAllText($pending, ($configuration | ConvertTo-Json), [Text.UTF8Encoding]::new($false))
        if ([IO.File]::Exists($target)) { [IO.File]::Replace($pending, $target, [NullString]::Value) }
        else { [IO.File]::Move($pending, $target) }
    }
    finally { if ([IO.File]::Exists($pending)) { [IO.File]::Delete($pending) } }
}
finally {
    $credential = $null
    $token.Dispose()
}
Write-Output 'Saved local SePay settings. Windows protects the token for this user.'
