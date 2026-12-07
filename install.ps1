# yoink installer: compile the popup, register .yoink for this user, add the Stop hook.
# Safe to re-run. Use -Uninstall to remove the file association and the hook.
param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'

$root     = $PSScriptRoot
$exe      = Join-Path $root 'bin\yoink.exe'
$hookPy   = Join-Path $root 'src\yoink_hook.py'
$settings = Join-Path $HOME '.claude\settings.json'
$classes  = 'HKCU:\Software\Classes'

function Edit-Hook([bool]$add) {
    Copy-Item $settings "$settings.bak-yoink" -Force
    python -I (Join-Path $root 'src\edit_settings.py') $settings $hookPy ($(if ($add) {'add'} else {'remove'}))
    if ($LASTEXITCODE -ne 0) { throw 'settings edit failed' }
}

if ($Uninstall) {
    Remove-Item "$classes\.yoink" -Recurse -ErrorAction SilentlyContinue
    Remove-Item "$classes\yoink.block" -Recurse -ErrorAction SilentlyContinue
    Edit-Hook $false
    Write-Host 'yoink uninstalled (bin and stored blocks left in place).'
    return
}

# 1. compile
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
New-Item -ItemType Directory -Force (Join-Path $root 'bin') | Out-Null
& $csc /nologo /target:winexe /optimize+ /out:$exe `
    /r:System.Windows.Forms.dll /r:System.Drawing.dll (Join-Path $root 'src\yoink.cs')
if ($LASTEXITCODE -ne 0) { throw 'compile failed' }

# 2. file association (per-user, no admin)
New-Item -Force "$classes\.yoink" -Value 'yoink.block' | Out-Null
New-Item -Force "$classes\yoink.block" -Value 'Claude copy block' | Out-Null
New-Item -Force "$classes\yoink.block\DefaultIcon" -Value "`"$exe`",0" | Out-Null
New-Item -Force "$classes\yoink.block\shell\open\command" -Value "`"$exe`" `"%1`"" | Out-Null
Add-Type -Namespace W -Name S -MemberDefinition '[DllImport("shell32.dll")] public static extern void SHChangeNotify(int e,int f,System.IntPtr a,System.IntPtr b);'
[W.S]::SHChangeNotify(0x08000000, 0, [IntPtr]::Zero, [IntPtr]::Zero)

# 3. hook
Edit-Hook $true
Write-Host "yoink installed: $exe"
