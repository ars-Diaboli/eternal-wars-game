# Examples in memory-bank/README.md
param([Parameter(Mandatory,Position=0)][ValidateSet('adr','search','topic','open-work','section')][string]$Action,
      [Parameter(Position=1)][string]$Query='', [Parameter(Position=2)][string]$Heading='',
      [string]$Category='', [string]$Status='', [switch]$Body, [switch]$Follow)
. "$PSScriptRoot/project-python.ps1"
$options = @($Action,$Query,$Heading,'--category',$Category,'--status',$Status)
if ($Body) { $options += '--body' }
if ($Follow) { $options += '--follow' }
Invoke-ProjectPython "$PSScriptRoot/memory.py" @options
