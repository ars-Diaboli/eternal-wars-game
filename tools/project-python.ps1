# Run repository utilities with Python 3.10+ without depending on the Windows Store alias.
function Invoke-ProjectPython {
    $choices = @($env:EW_PYTHON)
    foreach ($name in 'python3','python','py') {
        $choices += @(Get-Command $name -CommandType Application -All -ErrorAction SilentlyContinue |
            Where-Object Source -NotLike '*\WindowsApps\*' | Select-Object -ExpandProperty Source)
    }
    if ($IsWindows) {
        $choices += @(Get-Item "$env:ProgramFiles/Blender Foundation/Blender */*/python/bin/python.exe" -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending | Select-Object -ExpandProperty FullName)
    }
    foreach ($exe in $choices) {
        if (!$exe -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { continue }
        & $exe -c 'import sys; sys.exit(sys.version_info < (3,10))' 2>$null
        if (!$LASTEXITCODE) {
            & $exe -X utf8 -B @args
            if ($LASTEXITCODE) { throw "Python utility exited with code $LASTEXITCODE" }
            return
        }
    }
    throw 'Set EW_PYTHON to the full path of a Python 3.10+ executable.'
}
