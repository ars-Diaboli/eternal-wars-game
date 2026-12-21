# Return diagnostics for the smoke and timing runners. Never turn a driver fallback
# or a rendered frame with swap-chain errors into a passing hardware check.
param([string]$Log, [string[]]$Adapter)

$device = [regex]::Match($Log, '(?m)^\S+ .* - Using Device #\d+: [^\r\n]+').Value
foreach ($option in '--rendering-driver','--gpu-index') {
    $i = [array]::IndexOf($Adapter, $option)
    if ($i -lt 0) { continue }
    $value = $Adapter[$i+1]
    $pattern = if ($option -eq '--gpu-index') { "Device #${value}:" } else { "^$value " }
    if ($device -notmatch $pattern) { "Requested $option $value. Godot reported '$device'." }
}
$surfaces = [regex]::Matches($Log, "(?m)^ERROR: Couldn't get Vulkan surface capabilities[^\r\n]*")
if ($surfaces.Count) {
    "$($surfaces.Count) Vulkan surface failures on '$device'. $($surfaces[0].Value) Check the display session and compare another driver or adapter."
}
