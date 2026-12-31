<#
.SYNOPSIS
Packs a build into the zip that players get, with what they have to read and the licenses. It works on any computer, and
the workflow "Release" uses it too.
.EXAMPLE
./release/pack.ps1 -Build builds/Overdue -Version 1.0.120
#>
param(
    # The folder with Overdue.exe.
    [Parameter(Mandatory)] [string] $Build,
    # It has to be the one that the build was made with.
    [Parameter(Mandatory)] [string] $Version,
    # Where the zip goes.
    [string] $To = "builds/Overdue-$Version-windows.zip"
)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$build = (Resolve-Path $Build).Path
$zip = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($To)

# Unity writes the version of the program in here.
$settings = [IO.File]::ReadAllBytes("$build/Overdue_Data/globalgamemanagers")
if (-not [Text.Encoding]::Latin1.GetString($settings).Contains($Version)) {
    throw "The build in $build is not of version $Version."
}

$work = Join-Path ([IO.Path]::GetTempPath()) "overdue-$([Guid]::NewGuid().ToString('N'))"
$folder = Join-Path $work "Overdue-$Version"
try {
    New-Item -ItemType Directory $folder | Out-Null

    # Unity makes a folder of its own with every build, whose name says that it is not for players.
    Get-ChildItem $build | Where-Object Name -NotLike '*DontShipIt*' | Copy-Item -Destination $folder -Recurse

    # Nothing of the game, and nothing for finding faults, may get out.
    $strangers = Get-ChildItem $folder -Recurse -File |
        Where-Object Extension -In '.dat', '.bsp', '.ape', '.sav', '.md2', '.mda', '.gdb', '.scn', '.pak', '.wav', '.mp3', '.pdb'
    if ($strangers) {
        throw "These do not belong into a release: $($strangers.Name -join ', ')"
    }

    # With the ends of lines that every editor on Windows knows.
    foreach ($text in @{ From = "$PSScriptRoot/README.txt"; As = 'README.txt' },
            @{ From = "$PSScriptRoot/THIRD-PARTY-NOTICES.txt"; As = 'THIRD-PARTY-NOTICES.txt' },
            @{ From = "$root/LICENSE"; As = 'LICENSE.txt' }) {
        $words = (Get-Content $text.From -Raw).Replace("`r`n", "`n").Replace('{VERSION}', $Version)
        [IO.File]::WriteAllText("$folder/$($text.As)", $words.Replace("`n", "`r`n"))
    }

    New-Item -ItemType Directory (Split-Path $zip) -Force | Out-Null
    Remove-Item $zip -ErrorAction Ignore
    [IO.Compression.ZipFile]::CreateFromDirectory($folder, $zip, [IO.Compression.CompressionLevel]::SmallestSize, $true)
}
finally {
    Remove-Item $work -Recurse -Force -ErrorAction Ignore
}

"{0}, {1:0.0} MB, SHA-256 {2}" -f $zip, ((Get-Item $zip).Length / 1MB), (Get-FileHash $zip).Hash.ToLower()
