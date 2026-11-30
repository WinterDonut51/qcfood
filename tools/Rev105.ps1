$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'

Write-Host '[Rev105-1] local state' -ForegroundColor Cyan
$x=Get-Content "$r\Pages\LibraryPage.xaml" -Raw
$c=Get-Content "$r\Pages\LibraryPage.xaml.cs" -Raw
Write-Host "  FoodsToggle      : $($x -match 'FoodsToggle')"
Write-Host "  FoodsSeg         : $($x -match 'FoodsSeg')"
Write-Host "  OnAddLabelTapped : $($x -match 'OnAddLabelTapped')"
Write-Host "  OnAddLabelClicked: $($x -match 'OnAddLabelClicked')"
Write-Host "  640              : $($x -match 'MaximumHeightRequest=\"640\"')"
Write-Host "  SetLabels library: $($c -match 'FoodsToggle\.SetLabels')"
$e=Get-Content "$r\Pages\EntryPage.xaml.cs" -Raw
Write-Host "  SetLabels entry  : $($e -match 'EditMealToggle\.SetLabels')"

Write-Host '[Rev105-2] git status' -ForegroundColor Cyan
cmd /c "cd /d $r && git status -sb"

Write-Host '[Rev105-3] committing everything pending' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev105: commit control work from Rev101-104"" "
cmd /c "cd /d $r && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"
cmd /c "cd /d $r && git status -sb"
