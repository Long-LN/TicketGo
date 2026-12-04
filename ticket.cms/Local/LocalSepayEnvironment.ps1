function Get-LocalSepayEnvironment {
    param([Parameter(Mandatory=$true)][string]$LocalDirectory)

    $path = Join-Path $LocalDirectory 'Database/.runtime/sepay-live.settings.json'
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) {
        throw 'Run Local/Set-LocalSepay.ps1 under the Windows account that launches the local stack.'
    }
    $settings = Get-Content -LiteralPath $path -Raw -Encoding UTF8 | ConvertFrom-Json
    $vaIdentifier = [Guid]::Empty
    if ($settings.AccountId -cnotmatch '\A[A-Za-z0-9_-]{1,100}\z' -or
        ![Guid]::TryParseExact([string]$settings.VirtualAccountId, 'D', [ref]$vaIdentifier) -or
        $vaIdentifier -eq [Guid]::Empty -or
        $settings.Payee -cnotmatch '\A[A-Z0-9]{6,25}\z') {
        throw 'Invalid local SePay account settings. The VA ID must be the SePay API UUID.'
    }
    $secure = ConvertTo-SecureString -String $settings.ProtectedToken
    $buffer = [IntPtr]::Zero
    try {
        $buffer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
        $token = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($buffer)
        if ($token -cnotmatch '\A[!-~]+\z') { throw 'Invalid local SePay token format.' }
        return @{
            'Ticket__Local__Sepay__AccountId' = $settings.AccountId
            'Ticket__Local__Sepay__VirtualAccountId' = $settings.VirtualAccountId
            'Ticket__Local__Sepay__Payee' = $settings.Payee
            'Ticket__Local__Sepay__Token' = $token
        }
    }
    finally {
        if ($buffer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($buffer) }
        $secure.Dispose()
    }
}
