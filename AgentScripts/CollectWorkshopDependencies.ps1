$ErrorActionPreference = 'Stop'
$projectRoot = (Get-Location).Path
$guidMap = @{}
Get-ChildItem Assets -Recurse -File -Filter *.meta | ForEach-Object {
    $m = [regex]::Match([IO.File]::ReadAllText($_.FullName), '(?m)^guid: ([a-f0-9]{32})')
    if ($m.Success) { $guidMap[$m.Groups[1].Value] = $_.FullName.Substring($projectRoot.Length + 1).Replace('\','/').Substring(0, $_.FullName.Length - $projectRoot.Length - 6) }
}
$queue = [Collections.Generic.Queue[string]]::new()
$queue.Enqueue('Assets/Scenes/Zone01_Taller.unity')
if (Test-Path -LiteralPath 'Assets/Scenes/Zone02_Ensamblaje.unity') {
    $queue.Enqueue('Assets/Scenes/Zone02_Ensamblaje.unity')
}
if (Test-Path -LiteralPath 'Assets/Scenes/Zone03_Reciclaje.unity') {
    $queue.Enqueue('Assets/Scenes/Zone03_Reciclaje.unity')
}
if (Test-Path -LiteralPath 'Assets/Scenes/Zone04_NucleoEnergetico.unity') {
    $queue.Enqueue('Assets/Scenes/Zone04_NucleoEnergetico.unity')
}
# Combine Editor dependency exports with GUID and shader-include traversal.
foreach ($manifestName in @('zone01-remodel-dependencies.txt', 'zone02-remodel-dependencies.txt', 'zone03-remodel-dependencies.txt', 'zone04-dependencies.txt')) {
    $manifestPath = Join-Path 'AgentScripts' $manifestName
    if (Test-Path -LiteralPath $manifestPath) {
        foreach ($dependency in Get-Content -LiteralPath $manifestPath) {
            if ($dependency.StartsWith('Assets/')) { $queue.Enqueue($dependency) }
        }
    }
}
$queue.Enqueue('ProjectSettings/GraphicsSettings.asset')
$queue.Enqueue('ProjectSettings/QualitySettings.asset')
$queue.Enqueue('Assets/Scripts/ImmersiveTraining/Management/EventManager.cs')
$queue.Enqueue('Assets/Scripts/ImmersiveTraining/Management/Singleton.cs')
$keep = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
$unresolved = [Collections.Generic.HashSet[string]]::new()
$binary = @('.png','.jpg','.jpeg','.tga','.tif','.tiff','.exr','.hdr','.fbx','.blend','.wav','.mp3','.ogg','.dll','.ttf','.otf','.pdf','.mp4')
while($queue.Count) {
    $path = $queue.Dequeue()
    if (!$keep.Add($path)) { continue }
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { continue }
    $scan = @()
    if ($binary -notcontains [IO.Path]::GetExtension($path).ToLowerInvariant()) { $scan += $path }
    if (Test-Path -LiteralPath ($path+'.meta')) { [void]$keep.Add($path+'.meta'); $scan += $path+'.meta' }
    foreach($file in $scan) {
        $fileContent = [IO.File]::ReadAllText((Join-Path $projectRoot $file))
        foreach($m in [regex]::Matches($fileContent, '(?i)guid[\\\"\s]*:[\\\"\s]*([a-f0-9]{32})')) {
            $guid=$m.Groups[1].Value
            if($guidMap.ContainsKey($guid)){ $queue.Enqueue($guidMap[$guid]) }
            elseif($guid -notmatch '^0{16}') { [void]$unresolved.Add($guid) }
        }
        foreach($include in [regex]::Matches($fileContent, '#include\s+["<]([^">]+)[">]')) {
            $relative = Join-Path ([IO.Path]::GetDirectoryName($file)) $include.Groups[1].Value
            $candidate = if (Test-Path -LiteralPath $relative -PathType Leaf) { $relative } elseif (Test-Path -LiteralPath $include.Groups[1].Value -PathType Leaf) { $include.Groups[1].Value } else { $null }
            if ($candidate) {
                $absolute = [IO.Path]::GetFullPath((Join-Path $projectRoot $candidate))
                if ($absolute.StartsWith($projectRoot + [IO.Path]::DirectorySeparatorChar)) {
                    $queue.Enqueue($absolute.Substring($projectRoot.Length + 1).Replace('\','/'))
                }
            }
        }
    }
    $dir=[IO.Path]::GetDirectoryName($path).Replace('\','/')
    while($dir -and $dir -ne 'Assets'){ if(Test-Path -LiteralPath ($dir+'.meta')){[void]$keep.Add($dir+'.meta')};$parent=[IO.Path]::GetDirectoryName($dir);if(!$parent){break};$dir=$parent.Replace('\','/') }
}
$paths=@($keep | Sort-Object)
[IO.File]::WriteAllLines((Join-Path $projectRoot 'AgentScripts/workshop-dependencies.txt'),$paths)
$bytes=0L
foreach($path in $paths){if(Test-Path -LiteralPath $path -PathType Leaf){$bytes+=(Get-Item -LiteralPath $path).Length}}
Write-Output ('Dependencies: {0} files, {1:N1} MiB' -f $paths.Count, ($bytes/1MB))
Write-Output ('Unresolved GUIDs (may be package assets): '+$unresolved.Count)
[IO.File]::WriteAllLines((Join-Path $projectRoot 'AgentScripts/workshop-unresolved-guids.txt'),@($unresolved))
