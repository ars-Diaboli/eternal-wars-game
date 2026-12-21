#requires -Version 7.0
# Windows System.Drawing. Pair smoke frames by relative scenario and frame number.
param([Parameter(Mandatory)][string]$Before, [Parameter(Mandatory)][string]$After,
      [string]$Only='*', [int[]]$Frames, [int[]]$Crop,
      [string]$Out=".shots/compare-$(Get-Date -Format yyyyMMdd-HHmmss-fff)")
$ErrorActionPreference = 'Stop'
if (!$IsWindows) { throw 'This comparison uses Windows System.Drawing.' }
Add-Type -AssemblyName System.Drawing
if (Test-Path -LiteralPath $Out) { throw 'Choose a new comparison output directory.' }
if ($Crop -and ($Crop.Count -ne 4 -or $Crop[0] -lt 0 -or $Crop[1] -lt 0 -or $Crop[2] -lt 1 -or $Crop[3] -lt 1)) {
    throw 'Crop requires x,y,width,height in pixels.'
}
function Get-FrameIndex($folder) {
    $dir = (Resolve-Path -LiteralPath $folder).Path
    $index = @{}
    foreach ($item in Get-ChildItem -LiteralPath $dir -File -Recurse -Filter 'frame*') {
        if ($item.Name -notmatch '^frame(\d+)\.(png|jpe?g)$') { continue }
        $id = [int]$Matches[1]
        $name = [IO.Path]::GetRelativePath($dir,$item.DirectoryName)
        if ($name -eq '.') { $name = $item.Directory.Name }
        if ($name -notlike $Only -or ($Frames -and $id -notin $Frames)) { continue }
        if ($index.ContainsKey($name) -and $index[$name].ContainsKey($id)) { throw "Duplicate $name frame $id" }
        if (!$index.ContainsKey($name)) { $index[$name] = @{} }
        $index[$name][$id] = $item.FullName
    }
    return $index
}
function Read-Pixels($bitmap, $rect) {
    $data = $bitmap.LockBits($rect,'ReadOnly','Format32bppArgb')
    try {
        $bytes = [byte[]]::new($data.Stride * $data.Height)
        [Runtime.InteropServices.Marshal]::Copy($data.Scan0,$bytes,0,$bytes.Length)
        return ,$bytes
    } finally { $bitmap.UnlockBits($data) }
}
if (!('ShotPixels' -as [type])) {
    Add-Type -TypeDefinition @'
public static class ShotPixels {
    public static int Difference(byte[] a, byte[] b) {
        int changed = 0;
        for (int i = 0; i < a.Length; i += 4) {
            int sum = 0;
            for (int j = i; j < i + 3; j++) {
                a[j] = (byte)System.Math.Abs(a[j] - b[j]);
                sum += a[j];
            }
            a[i + 3] = 255;
            if (sum != 0) changed++;
        }
        return changed;
    }
}
'@
}
function Write-Comparison($left,$right,$label,$prefix) {
    $dispose = [Collections.Generic.List[IDisposable]]::new()
    try {
        $a = [Drawing.Bitmap]::new($left); $dispose.Add($a)
        $b = [Drawing.Bitmap]::new($right); $dispose.Add($b)
        if ($a.Size -ne $b.Size) { throw "Size mismatch for $label" }
        $rect = [Drawing.Rectangle]::new(0,0,$a.Width,$a.Height)
        if ($Crop) {
            $region = [Drawing.Rectangle]::new($Crop[0],$Crop[1],$Crop[2],$Crop[3])
            if (!$rect.Contains($region)) { throw "Crop outside $label" }
            $rect = $region
        }
        $pixels = Read-Pixels $a $rect
        $count = [ShotPixels]::Difference($pixels,(Read-Pixels $b $rect))
        $diff = [Drawing.Bitmap]::new($rect.Width,$rect.Height); $dispose.Add($diff)
        $bounds = [Drawing.Rectangle]::new(0,0,$rect.Width,$rect.Height)
        $data = $diff.LockBits($bounds,'WriteOnly','Format32bppArgb')
        try { [Runtime.InteropServices.Marshal]::Copy($pixels,0,$data.Scan0,$pixels.Length) }
        finally { $diff.UnlockBits($data) }
        $diff.Save("$prefix-diff.png",[Drawing.Imaging.ImageFormat]::Png)
        $w = 560
        $h = [Math]::Clamp([int]($w*$rect.Height/$rect.Width),64,720)
        $sheet = [Drawing.Bitmap]::new(3*$w,$h+40); $dispose.Add($sheet)
        $g = [Drawing.Graphics]::FromImage($sheet); $dispose.Add($g)
        $font = [Drawing.Font]::new('Segoe UI',11); $dispose.Add($font)
        $g.Clear([Drawing.Color]::FromArgb(24,28,34))
        $scale = [Math]::Min($w/$rect.Width,$h/$rect.Height)
        for ($i=0;$i -lt 3;$i++) {
            $title = @("Before   $label",'After',"Absolute RGB difference   $count changed pixels")[$i]
            $g.DrawString($title,$font,[Drawing.Brushes]::White,$w*$i+8,8)
            $dst = [Drawing.Rectangle]::new($w*$i,40,[int]($rect.Width*$scale),[int]($rect.Height*$scale))
            $src = if ($i -eq 2) { $bounds } else { $rect }
            $g.DrawImage(@($a,$b,$diff)[$i],$dst,$src,[Drawing.GraphicsUnit]::Pixel)
        }
        $sheet.Save("$prefix.png",[Drawing.Imaging.ImageFormat]::Png)
        return $count
    } finally {
        $dispose.Reverse()
        foreach ($resource in $dispose) { $resource.Dispose() }
    }
}
function Get-BudgetLines($file) {
    $log = Join-Path (Split-Path -Parent $file) 'godot.log'
    if (Test-Path -LiteralPath $log) {
        ((Select-String -LiteralPath $log -Pattern 'budget|draw calls|video memory|recording took|recorded in|render time:' | Select-Object -Last 6).Line -join ' / ')
    }
}
$old = Get-FrameIndex $Before
$new = Get-FrameIndex $After
$folder = (New-Item -ItemType Directory -Path $Out).FullName
$rows = @(
    foreach ($name in @($old.Keys + $new.Keys | Sort-Object -Unique)) {
        if (!$old[$name] -or !$new[$name]) { Write-Warning "Unpaired scenario $name"; continue }
        $ids = @($old[$name].Keys | Where-Object { $new[$name].ContainsKey($_) } | Sort-Object)
        if ($ids.Count -ne $old[$name].Count -or $ids.Count -ne $new[$name].Count) { Write-Warning "Unpaired frames in $name" }
        if (!$ids.Count) { continue }
        if (!$Frames) { $ids = @($ids[0],$ids[[int][Math]::Floor($ids.Count/2)],$ids[-1] | Sort-Object -Unique) }
        foreach ($id in $ids) {
            $left = $old[$name][$id]; $right = $new[$name][$id]
            $prefix = Join-Path $folder "$($name -replace '[^\w-]','_')-$id"
            if (Test-Path -LiteralPath "$prefix.png") { throw "Duplicate output $prefix" }
            $changed = Write-Comparison $left $right "$name  #$id" $prefix
            [pscustomobject]@{Scenario=$name; Frame=$id; ChangedPixels=$changed; Sheet="$prefix.png"
                Before=$left; After=$right; BeforeLog=Get-BudgetLines $left; AfterLog=Get-BudgetLines $right}
        }
    }
)
if (!$rows.Count) { throw 'No matching frames.' }
$rows | Export-Csv -LiteralPath "$folder/summary.csv"
$rows
