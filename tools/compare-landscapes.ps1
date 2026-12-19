# Compare registered views on a coarse grid so individual blades and ripples may move.
param([Parameter(Mandatory)][string]$Out, [string]$Reference, [string[]]$Labels)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$Out = (Resolve-Path $Out).Path
if ($Reference) { $Reference = (Resolve-Path $Reference).Path }
function Read-LandscapeSamples($path) {
    $source = [Drawing.Bitmap]::new($path)
    try {
        $small = [Drawing.Bitmap]::new(64,36)
        $canvas = [Drawing.Graphics]::FromImage($small)
        try {
            $canvas.InterpolationMode = [Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
            $canvas.DrawImage($source,0,0,64,36)
            for ($y=0; $y -lt 36; $y++) {
                for ($x=0; $x -lt 64; $x++) { $small.GetPixel($x,$y) }
            }
        } finally { $canvas.Dispose(); $small.Dispose() }
    } finally { $source.Dispose() }
}

function Measure-Landscape($image,$baseline,$label,$tier,$against,$limit) {
    $errorSum = $sum = $sumSq = $refSum = $refSq = 0.0
    for ($i=0; $i -lt $image.Length; $i++) {
        $a = $image[$i]
        $b = $baseline[$i]
        $errorSum += [Math]::Abs([int]$a.R-$b.R) + [Math]::Abs([int]$a.G-$b.G) + [Math]::Abs([int]$a.B-$b.B)
        $l = 0.213*$a.R + 0.715*$a.G + 0.072*$a.B
        $r = 0.213*$b.R + 0.715*$b.G + 0.072*$b.B
        $sum += $l
        $sumSq += $l*$l
        $refSum += $r
        $refSq += $r*$r
    }
    $n = $image.Length
    $mae = $errorSum/(765*$n)
    $contrast = [Math]::Sqrt([Math]::Max(0.0,$sumSq/$n-($sum/$n)*($sum/$n)))
    $expected = [Math]::Sqrt([Math]::Max(0.0,$refSq/$n-($refSum/$n)*($refSum/$n)))
    [pscustomobject]@{
        Scene=$label; Quality=$tier; Against=$against; RGBError=[Math]::Round($mae,4)
        Contrast=[Math]::Round($contrast,2); ReferenceContrast=[Math]::Round($expected,2)
        Pass=($mae -le $limit -and $contrast -ge [Math]::Max(2.0,0.55*$expected))
    }
}

if (!$Labels) { $Labels = (Get-ChildItem "$Out/High/*.png").BaseName }
if (!$Labels) { throw 'No landscape images found.' }
$results = foreach ($label in $Labels) {
    $high = Read-LandscapeSamples "$Out/High/$label.png"
    foreach ($tier in 'High','Medium','Low') {
        $image = if ($tier -eq 'High') { $high } else { Read-LandscapeSamples "$Out/$tier/$label.png" }
        if ($tier -ne 'High') { Measure-Landscape $image $high $label $tier 'High' 0.12 }
        if ($Reference) {
            $saved = Read-LandscapeSamples "$Reference/$tier/$label.png"
            Measure-Landscape $image $saved $label $tier 'Previous' 0.035
        }
    }
}
$results | Export-Csv "$Out/comparison.csv"
$issues = $results | Where-Object { !$_.Pass }
if ($issues) { $issues | Format-Table; throw 'Review landscape differences in comparison.csv' }
Write-Host "$($results.Count) landscape comparisons passed."
