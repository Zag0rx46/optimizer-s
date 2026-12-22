# Build only. Never install or remove software on the development computer.
param([Parameter(Mandatory)][string]$Publish,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath($Output)
$artifacts=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\artifacts'))+'\'
if(!$root.StartsWith($artifacts,[StringComparison]::OrdinalIgnoreCase) -or (Test-Path $root)){throw 'Fresh staging directory required'}
$source=(Resolve-Path -LiteralPath $Publish).Path
if(!$source.StartsWith($artifacts,[StringComparison]::OrdinalIgnoreCase) -or
   (Get-Item -LiteralPath "$source\OptimizerS.exe").VersionInfo.ProductVersion -ne '1.0.0-rc.1'){throw 'Unexpected input'}
New-Item $root -ItemType Directory | Out-Null
$payload="$root\payload"
Copy-Item -LiteralPath $source -Destination $payload -Recurse
$files=Get-ChildItem $payload -Recurse -File | Sort-Object FullName
if($files.Count -lt 200 -or ($files | Where-Object { $_.Name -match '\.pdb$|OptimizerS\.(Preview|WindowFixture|Tests|WindowsTests)' })){throw 'Invalid package'}
$msi="$root\OptimizerS-1.0.0-rc.1-Setup.msi"
function Invoke-InstallerMethod($obj,$method,[object[]]$params) {
    $obj.GetType().InvokeMember([string]$method,'InvokeMethod',$null,$obj,$params)
}
function New-Identifier { [guid]::NewGuid().ToString('B').ToUpperInvariant() }
function Invoke-MsiSql([string]$sql){
    $view=Invoke-InstallerMethod $db 'OpenView' @($sql.Replace('~',[char]96))
    Invoke-InstallerMethod $view 'Execute' @($null)
    Invoke-InstallerMethod $view 'Close' $null
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
}
function Add-MsiRow([string]$table,[string]$columns,[string]$values) {
    $names=(($columns.Split(',') | ForEach-Object {"~$_~"}) -join ',')
    Invoke-MsiSql "INSERT INTO ~$table~ ($names) VALUES ($values)"
}
    $i=New-Object -ComObject WindowsInstaller.Installer
    $db=Invoke-InstallerMethod $i 'OpenDatabase' @([string]$msi,[int]3)
    $si=$db.GetType().InvokeMember('SummaryInformation','GetProperty',$null,$db,@(20))
    foreach($pair in @(@(1,1252),@(2,'Installation Database'),@(7,'x64;1033'),@(9,(New-Identifier)),@(14,500),@(15,10))) {
        $si.GetType().InvokeMember('Property','SetProperty',$null,$si,@($pair[0],$pair[1]))
    }
    Invoke-InstallerMethod $si 'Persist' $null
    Invoke-MsiSql 'CREATE TABLE ~Property~ (~Property~ CHAR(72) NOT NULL, ~Value~ CHAR(0) NOT NULL LOCALIZABLE PRIMARY KEY ~Property~)'
    Invoke-MsiSql 'CREATE TABLE ~Directory~ (~Directory~ CHAR(72) NOT NULL, ~Directory_Parent~ CHAR(72), ~DefaultDir~ CHAR(255) NOT NULL LOCALIZABLE PRIMARY KEY ~Directory~)'
    Invoke-MsiSql 'CREATE TABLE ~Component~ (~Component~ CHAR(72) NOT NULL, ~ComponentId~ CHAR(38), ~Directory_~ CHAR(72) NOT NULL, ~Attributes~ SHORT NOT NULL, ~Condition~ CHAR(255), ~KeyPath~ CHAR(72) PRIMARY KEY ~Component~)'
    Invoke-MsiSql 'CREATE TABLE ~File~ (~File~ CHAR(72) NOT NULL, ~Component_~ CHAR(72) NOT NULL, ~FileName~ CHAR(255) NOT NULL LOCALIZABLE, ~FileSize~ LONG NOT NULL, ~Version~ CHAR(72), ~Language~ CHAR(20), ~Attributes~ SHORT, ~Sequence~ SHORT NOT NULL PRIMARY KEY ~File~)'
    Invoke-MsiSql 'CREATE TABLE ~Feature~ (~Feature~ CHAR(38) NOT NULL, ~Feature_Parent~ CHAR(38), ~Title~ CHAR(64) LOCALIZABLE, ~Description~ CHAR(255) LOCALIZABLE, ~Display~ SHORT, ~Level~ SHORT NOT NULL, ~Directory_~ CHAR(72), ~Attributes~ SHORT NOT NULL PRIMARY KEY ~Feature~)'
    Invoke-MsiSql 'CREATE TABLE ~FeatureComponents~ (~Feature_~ CHAR(38) NOT NULL, ~Component_~ CHAR(72) NOT NULL PRIMARY KEY ~Feature_~, ~Component_~)'
    Invoke-MsiSql 'CREATE TABLE ~Media~ (~DiskId~ SHORT NOT NULL, ~LastSequence~ SHORT NOT NULL, ~DiskPrompt~ CHAR(64) LOCALIZABLE, ~Cabinet~ CHAR(255), ~VolumeLabel~ CHAR(32), ~Source~ CHAR(72) PRIMARY KEY ~DiskId~)'
    Invoke-MsiSql 'CREATE TABLE ~InstallExecuteSequence~ (~Action~ CHAR(72) NOT NULL, ~Condition~ CHAR(255), ~Sequence~ SHORT PRIMARY KEY ~Action~)'
    $props=@{ProductName='Optimizer S 1.0 RC 1';ProductVersion='1.0.0';ProductLanguage='1033';ProductCode=(New-Identifier);Manufacturer='Optimizer S';ARPNOMODIFY='1';ARPNOREPAIR='1'}
    foreach($p in $props.GetEnumerator()){Add-MsiRow Property 'Property,Value' "'$($p.Key)','$($p.Value)'"}
    Add-MsiRow Directory 'Directory,DefaultDir' "'TARGETDIR','SourceDir'"
    Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'LocalAppDataFolder','TARGETDIR','.'"
    Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'AppDir','LocalAppDataFolder','OPTSRC1|OptimizerS-1.0.0-rc.1'"
    Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'LangDir','AppDir','tr'"
    Add-MsiRow Feature 'Feature,Level,Attributes' "'Main',1,0"
    Add-MsiRow Directory 'Directory,Directory_Parent,DefaultDir' "'ProgramMenuFolder','TARGETDIR','.'"
    Invoke-MsiSql 'CREATE TABLE ~Shortcut~ (~Shortcut~ CHAR(72) NOT NULL, ~Directory_~ CHAR(72) NOT NULL, ~Name~ CHAR(128) NOT NULL LOCALIZABLE, ~Component_~ CHAR(72) NOT NULL, ~Target~ CHAR(72) NOT NULL, ~Arguments~ CHAR(255), ~Description~ CHAR(255) LOCALIZABLE, ~Hotkey~ SHORT, ~Icon_~ CHAR(72), ~IconIndex~ SHORT, ~ShowCmd~ SHORT, ~WkDir~ CHAR(72) PRIMARY KEY ~Shortcut~)'
    $n=0
    $ddf=@('.OPTION EXPLICIT','.Set Cabinet=ON','.Set Compress=ON','.Set CompressionType=MSZIP','.Set CabinetNameTemplate=payload.cab','.Set MaxDiskSize=0','.Set DiskDirectoryTemplate=.','.Set UniqueFiles=ON')
    foreach($f in $files){
        if ($f.Name -cnotmatch '^[a-zA-Z0-9_.-]+$' -or $f.Attributes -band 1024) {exit 117}
        $folder=if($f.DirectoryName -eq "$payload"){'AppDir'}elseif($f.DirectoryName -eq "$payload\tr"){'LangDir'}else{exit 118}
        $n++
        $rel=$f.FullName.Substring($payload.Length+1)
        $ddf+='"payload\'+$rel+'" F'+$n
        if($rel -eq 'OptimizerS.exe'){
            Add-MsiRow Shortcut 'Shortcut,Directory_,Name,Component_,Target,WkDir' "'StartLink','ProgramMenuFolder','OSRC1|Optimizer S RC 1','C$n','[#F$n]','AppDir'"
        }
        Add-MsiRow Component 'Component,ComponentId,Directory_,Attributes,KeyPath' "'C$n','$(New-Identifier)','$folder',256,'F$n'"
        Add-MsiRow FeatureComponents 'Feature_,Component_' "'Main','C$n'"
        Add-MsiRow File 'File,Component_,FileName,FileSize,Attributes,Sequence' "'F$n','C$n','F$n|$($f.Name)',$($f.Length),16384,$n"
    }
    Add-MsiRow Media 'DiskId,LastSequence,Cabinet' "1,$n,'#payload.cab'"
    $ddf | Set-Content -LiteralPath "$root\payload.ddf" -Encoding Ascii
    Push-Location -LiteralPath $root
    try {
        & "$env:SystemRoot\System32\makecab.exe" /F payload.ddf | Out-Null
        if ($LASTEXITCODE -ne 0 -or !(Test-Path .\payload.cab)) {throw 'Cabinet failed'}
    } finally { Pop-Location }
    $stream=Invoke-InstallerMethod $db 'OpenView' @('INSERT INTO | _Streams | (|Name|, |Data|) VALUES (?, ?)'.Replace('| _Streams |','|_Streams|').Replace('|',[char]96))
    $record=Invoke-InstallerMethod $i 'CreateRecord' @(2)
    $record.GetType().InvokeMember('StringData','SetProperty',$null,$record,@(1,'payload.cab'))
    Invoke-InstallerMethod $record 'SetStream' @(2,"$root\payload.cab")
    Invoke-InstallerMethod $stream 'Execute' @($record)
    Invoke-InstallerMethod $stream 'Close' $null
    $seq=0
    foreach ($a in 'CostInitialize','FileCost','CostFinalize','InstallValidate','InstallInitialize','ProcessComponents','RemoveShortcuts','RemoveFiles','InstallFiles','CreateShortcuts','RegisterUser','RegisterProduct','PublishFeatures','PublishProduct','InstallFinalize') {
        $seq+=100
        Add-MsiRow InstallExecuteSequence 'Action,Sequence' "'$a',$seq"
    }
    Invoke-InstallerMethod $db 'Commit' $null
    foreach($com in @($stream,$record,$si,$db,$i)){[void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($com)}
    [GC]::Collect()
    [GC]::WaitForPendingFinalizers()
    
Get-FileHash -LiteralPath $msi | Select-Object -ExpandProperty Hash
