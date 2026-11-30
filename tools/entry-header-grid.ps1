# tools\entry-header-grid.ps1 - convert Entry header to a Grid, then build and deploy.
$ErrorActionPreference = 'Continue'
$root  = 'C:\Users\Walter\source\repos\QCFood'
$adb   = 'C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$page  = Join-Path $root 'Pages\EntryPage.xaml'
$code  = Join-Path $root 'Pages\EntryPage.xaml.cs'
$prof  = Join-Path $root 'Pages\ProfilePage.xaml'

$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$back  = Join-Path $env:USERPROFILE "qcfood-backup\entry-header-$stamp"
New-Item -ItemType Directory -Path $back -Force | Out-Null

# ---------- preflight: does ProfilePage still contain the icon elements? ----------
Write-Host '--- preflight ---' -ForegroundColor Cyan
if (Test-Path $prof) {
    $profText = Get-Content $prof -Raw -Encoding UTF8
    $iconHits = ([regex]::Matches($profText, 'IconOpt[1-5]')).Count
    Write-Host "ProfilePage.xaml IconOpt matches: $iconHits"
    if ($iconHits -eq 0) {
        Write-Host 'MISSING: code-behind references IconOpt1..5 but the XAML has none.' -ForegroundColor Yellow
        Write-Host 'The build will fail on ProfilePage. Continuing so the error is recorded.' -ForegroundColor Yellow
    }
} else {
    Write-Host 'ProfilePage.xaml not found where expected.' -ForegroundColor Yellow
}

# ---------- header replacement ----------
if (-not (Test-Path $page)) { Write-Host "Missing $page" -ForegroundColor Red; exit 1 }
Copy-Item $page (Join-Path $back 'EntryPage.xaml') -Force
Write-Host "Backup: $back" -ForegroundColor DarkGray

$original = Get-Content $page -Raw -Encoding UTF8
Write-Host ("AbsoluteLayout before: " + ([regex]::Matches($original,'AbsoluteLayout')).Count)

$header = @'
                <CollectionView.Header>
                    <Grid HeightRequest="82" RowDefinitions="36,46" ColumnDefinitions="194,*">

                        <Label x:Name="DayTitleLabel"
                               Grid.Row="0" Grid.Column="0"
                               Text="{Binding DayTitle}"
                               FontSize="21" FontAttributes="Bold"
                               MaxLines="1" LineBreakMode="TailTruncation"
                               VerticalTextAlignment="Center"
                               HeightRequest="30" Margin="16,6,8,0"
                               TextColor="{StaticResource QC_TextPrimary}">
                            <Label.GestureRecognizers>
                                <TapGestureRecognizer Tapped="OnOpenCalendar" />
                            </Label.GestureRecognizers>
                        </Label>

                        <Grid Grid.Row="1" Grid.Column="0"
                              ColumnDefinitions="34,2,112,2,34" Padding="8,0,0,0">

                            <Border x:Name="PrevDayTap" Grid.Column="0"
                                    WidthRequest="34" HeightRequest="34" Margin="0,3,0,0"
                                    BackgroundColor="Transparent" StrokeThickness="0" Padding="0"
                                    VerticalOptions="Start">
                                <Border.GestureRecognizers>
                                    <TapGestureRecognizer Tapped="OnPrevDayTapped" />
                                </Border.GestureRecognizers>
                                <Label Text="&#x2039;" FontSize="28"
                                       HorizontalOptions="Center" VerticalOptions="Center"
                                       TextColor="{StaticResource QC_Accent}" />
                            </Border>

                            <Label x:Name="DateLineLabel" Grid.Column="2"
                                   Text="{Binding DateLine}"
                                   Style="{StaticResource QC_Caption}"
                                   HorizontalTextAlignment="Center" VerticalTextAlignment="Center"
                                   LineBreakMode="TailTruncation"
                                   HeightRequest="20" Margin="0,10,0,0" VerticalOptions="Start">
                                <Label.GestureRecognizers>
                                    <SwipeGestureRecognizer Direction="Left" Swiped="OnSwipePreviousDay" />
                                    <SwipeGestureRecognizer Direction="Right" Swiped="OnSwipeNextDay" />
                                    <TapGestureRecognizer Tapped="OnOpenCalendar" />
                                </Label.GestureRecognizers>
                            </Label>

                            <Border x:Name="NextDayTap" Grid.Column="4"
                                    IsVisible="{Binding CanGoForward}"
                                    WidthRequest="34" HeightRequest="34" Margin="0,3,0,0"
                                    BackgroundColor="Transparent" StrokeThickness="0" Padding="0"
                                    VerticalOptions="Start">
                                <Border.GestureRecognizers>
                                    <TapGestureRecognizer Tapped="OnNextDayTapped" />
                                </Border.GestureRecognizers>
                                <Label Text="&#x203A;" FontSize="28"
                                       HorizontalOptions="Center" VerticalOptions="Center"
                                       TextColor="{StaticResource QC_Accent}" />
                            </Border>
                        </Grid>

                        <VerticalStackLayout Grid.Row="0" Grid.RowSpan="2" Grid.Column="1"
                                             Spacing="0" VerticalOptions="Start">

                            <Label x:Name="EnergyLineLabel"
                                   Text="{Binding EnergyLine}"
                                   Style="{StaticResource QC_Caption}"
                                   HorizontalTextAlignment="End" VerticalTextAlignment="Center"
                                   MaxLines="1" LineBreakMode="TailTruncation"
                                   HeightRequest="18" Margin="0,0,16,4" />

                            <GraphicsView x:Name="EnergyBar" HeightRequest="6" Margin="0,0,17,3" />

                            <Label x:Name="ProteinLineLabel"
                                   Text="{Binding ProteinLine}"
                                   Style="{StaticResource QC_Caption}"
                                   HorizontalTextAlignment="End" VerticalTextAlignment="Center"
                                   MaxLines="1" LineBreakMode="TailTruncation"
                                   HeightRequest="18" Margin="0,0,16,4" />

                            <GraphicsView x:Name="ProteinBar" HeightRequest="6" Margin="0,0,17,0" />
                        </VerticalStackLayout>

                    </Grid>
                </CollectionView.Header>
'@

$pattern = '(?s)<CollectionView\.Header>.*?</CollectionView\.Header>'
$hits = [regex]::Matches($original, $pattern)
if ($hits.Count -ne 1) {
    Write-Host "Expected 1 header block, found $($hits.Count). Nothing written." -ForegroundColor Red
    exit 1
}

$m = $hits[0]
$updated = $original.Substring(0, $m.Index) + $header.TrimEnd() + $original.Substring($m.Index + $m.Length)

$parsed = $null
try { $parsed = [xml]$updated } catch {
    Write-Host "Result is not valid XML: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}
Write-Host 'XML parses.' -ForegroundColor Green

$codeText = Get-Content $code -Raw -Encoding UTF8
$clash = 0
foreach ($n in @('DayTitleLabel','EnergyLineLabel','ProteinLineLabel','DateLineLabel','PrevDayTap','NextDayTap')) {
    if ($codeText -match "public\s+\S+\s+$n\b") { Write-Host "COLLISION: $n" -ForegroundColor Red; $clash++ }
}
if ($clash -gt 0) { Write-Host 'Name collisions found. Nothing written.' -ForegroundColor Red; exit 1 }
Write-Host 'No x:Name collisions.' -ForegroundColor Green

[System.IO.File]::WriteAllText($page, $updated, (New-Object System.Text.UTF8Encoding($false)))
$final = Get-Content $page -Raw -Encoding UTF8
Write-Host ("AbsoluteLayout after: " + ([regex]::Matches($final,'AbsoluteLayout')).Count)
Write-Host ("DayTitleLabel present: " + ($final -match 'DayTitleLabel')) -ForegroundColor Green

# ---------- build ----------
Write-Host '--- build, expect 70 to 110 seconds ---' -ForegroundColor Cyan
$log = Join-Path $back 'build.log'
Push-Location $root
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$log`" 2>&1"
$rc = $LASTEXITCODE
Pop-Location
Write-Host "build exit code: $rc"
$errs = Select-String -Path $log -Pattern 'error [A-Z]{2}\d+' -SimpleMatch:$false
if ($errs) {
    Write-Host '--- errors ---' -ForegroundColor Red
    $errs | Select-Object -First 12 | ForEach-Object { Write-Host $_.Line.Trim() -ForegroundColor Red }
    Write-Host "Full log: $log" -ForegroundColor Yellow
    exit 1
}

# ---------- deploy ----------
$apk = Get-ChildItem (Join-Path $root 'bin\Debug\net10.0-android') -Filter '*Signed*.apk' -ErrorAction SilentlyContinue |
       Sort-Object LastWriteTime -Descending | Select-Object -First 1
if (-not $apk) {
    $apk = Get-ChildItem (Join-Path $root 'bin\Debug\net10.0-android') -Filter '*.apk' -ErrorAction SilentlyContinue |
           Sort-Object LastWriteTime -Descending | Select-Object -First 1
}
if (-not $apk) { Write-Host 'No APK produced.' -ForegroundColor Red; exit 1 }
Write-Host ("APK: " + $apk.Name + "  " + [math]::Round($apk.Length/1MB,1) + " MB")

cmd /c "`"$adb`" shell run-as com.qcfood.tracker rm -rf files/.__override__"
cmd /c "`"$adb`" install -r `"$($apk.FullName)`""
cmd /c "`"$adb`" shell monkey -p com.qcfood.tracker -c android.intent.category.LAUNCHER 1 > nul 2>&1"

Write-Host '--- waiting for the page ---' -ForegroundColor Cyan
Start-Sleep -Seconds 7

$layoutOut = Join-Path $back 'layout.txt'
$crashOut  = Join-Path $back 'crash.log'
cmd /c "`"$adb`" exec-out run-as com.qcfood.tracker cat files/layout.txt > `"$layoutOut`" 2>&1"
cmd /c "`"$adb`" exec-out run-as com.qcfood.tracker cat files/crash.log > `"$crashOut`" 2>&1"

Write-Host ''
Write-Host '--- layout.txt, header lines ---' -ForegroundColor Cyan
if (Test-Path $layoutOut) {
    Get-Content $layoutOut | Select-Object -First 24
} else {
    Write-Host 'layout.txt not retrieved.' -ForegroundColor Yellow
}

Write-Host ''
Write-Host '--- crash.log tail ---' -ForegroundColor Cyan
if (Test-Path $crashOut) {
    Get-Content $crashOut -Tail 6
} else {
    Write-Host 'crash.log not retrieved.' -ForegroundColor Yellow
}

Write-Host ''
Write-Host "Everything saved to $back" -ForegroundColor Green
