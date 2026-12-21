param([Parameter(Mandatory,Position=0)][ValidateSet('new','reindex','check')][string]$Action,
      [string]$Category, [string]$Title, [string]$Status='proposed')
. "$PSScriptRoot/project-python.ps1"
if ($Action -eq 'new') {
    if (!$Category -or !$Title) { throw 'Supply -Category and -Title.' }
    Invoke-ProjectPython "$PSScriptRoot/memory.py" new $Title --category $Category --status $Status
} else {
    Invoke-ProjectPython "$PSScriptRoot/memory.py" $Action
}
