# Installs the app's bundled Open Sans face for the current user so that
# Illustrator (and any other desktop app) renders images/entrypage.svg with the
# same typeface the app uses. Per-user install needs no administrator rights.
#
#   powershell -ExecutionPolicy Bypass -File tools\install-fonts.ps1
#
# Install ONLY OpenSans-Regular.ttf.
#
# The app never uses a real bold face: MAUI synthesises bold by emboldening the
# Regular outline. If OpenSans-Semibold.ttf is also installed, Windows exposes it
# as a second family ("Open Sans SemiBold") and font matching then resolves
# font-weight="700" to that face instead of synthesising. Semibold is ~3% wider,
# so "Yesterday" grows from 309 px to 320 px and the bold headings drift out of
# alignment with the rest of the mockup.
#
# Verified: with Regular alone the SVG rasterises pixel-identically to the
# @font-face reference (0 differing pixels over 1080x2340).

$ErrorActionPreference = 'Stop'

$src = Join-Path $PSScriptRoot '..\Resources\Images\Fonts'
$dst = Join-Path $env:LOCALAPPDATA 'Microsoft\Windows\Fonts'
$reg = 'HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Fonts'

$file = 'OpenSans-Regular.ttf'
$name = 'Open Sans (TrueType)'

if (-not (Test-Path $dst)) {
  New-Item -ItemType Directory -Path $dst -Force | Out-Null
}

# Remove the Semibold face if a previous run installed it, otherwise bold
# headings render ~3% too wide.
$stale = Join-Path $dst 'OpenSans-Semibold.ttf'
if (Test-Path $stale) {
  Remove-ItemProperty -Path $reg -Name 'Open Sans SemiBold (TrueType)' -ErrorAction SilentlyContinue
  Remove-Item $stale -Force
  Write-Host 'removed    Open Sans SemiBold (would widen bold text)' -ForegroundColor Yellow
}

$from = Join-Path $src $file
$to   = Join-Path $dst $file

if (-not (Test-Path $from)) {
  Write-Host "MISSING  $from" -ForegroundColor Red
  exit 1
}

# The font file is memory-mapped by the font cache once installed, so it cannot
# be overwritten while any app is running. Skip the copy when it is already in
# place and registered.
$registered = (Get-ItemProperty -Path $reg -Name $name -ErrorAction SilentlyContinue).$name
if ((Test-Path $to) -and $registered -eq $to) {
  Write-Host "present    $name (already installed)" -ForegroundColor Green
} else {
  Copy-Item -Path $from -Destination $to -Force
  New-ItemProperty -Path $reg -Name $name -Value $to -PropertyType String -Force | Out-Null
  Write-Host "installed  $name" -ForegroundColor Green
}

# Broadcast WM_FONTCHANGE so already-running apps pick the font up without a restart.
$sig = @'
[DllImport("user32.dll", CharSet = CharSet.Auto)]
public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam,
    IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);
'@
try {
  $u32 = Add-Type -MemberDefinition $sig -Name Win32Font -Namespace QcFont -PassThru
  $result = [IntPtr]::Zero
  [void]$u32::SendMessageTimeout([IntPtr]0xffff, 0x001D, [IntPtr]::Zero, [IntPtr]::Zero, 2, 1000, [ref]$result)
  Write-Host 'broadcast   WM_FONTCHANGE'
} catch {
  Write-Host 'broadcast   skipped (restart Illustrator to pick up the font)' -ForegroundColor Yellow
}

Write-Host ''
Write-Host 'Verify with:'
Write-Host '  Get-ItemProperty "HKCU:\Software\Microsoft\Windows NT\CurrentVersion\Fonts" | Select-Object -Property "Open Sans*"'
