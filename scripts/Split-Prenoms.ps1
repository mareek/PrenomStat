param([string] $dataDir, [string] $sourceFile)

$dataDir = Join-Path $PSScriptRoot ".." "data" -Resolve
$sourceFile = "$PSScriptRoot\..\data\nat2022.csv"
$indexfilePath = Join-Path $dataDir "index-prenoms.csv"

$hasher = [System.Security.Cryptography.SHA1]::Create()

function New-Directory-If-Not-Exist {
    [CmdletBinding(SupportsShouldProcess = $true)]
    param ([string]$directory)
    if (-not (Test-Path $directory)) {
        New-Item $directory -ItemType Directory | Out-Null
    }
}

function Get-Prenom-Hash {
    param ([string] $sexe, [string] $prenom)
    $prenomBytes = [System.Text.Encoding]::UTF8.GetBytes("$sexe;$prenom")
    $prenomHash = $hasher.ComputeHash($prenomBytes)
    [System.Convert]::ToHexString($prenomHash)
}

$csvHeader = ""
$previousPrenom = ""
$indexFileContent = [System.Collections.Generic.List[string]]@{} 
$indexFileContent.Add("sexe;prenom;nombre;hash")
foreach ($csvLine in [System.IO.File]::ReadLines($sourceFile, [System.Text.Encoding]::UTF8)) {
    if ($csvHeader -eq "") {
        $csvHeader = $csvLine
        $totalPrenom = 0
    }
    elseif (-not $csvLine.Contains("Æ")) { # Le prénom LÆTICIA est inséré de manière aléatoire dans le fichier source, on l'ignore car il ne concerne qu'une vingtaine de personnes
        # sexe;preusuel;annais;nombre
        $splitedLine = $csvLine.Split(';')
        $sexe = $splitedLine[0]
        $prenom = $splitedLine[1]
        if ($prenom -ne $previousPrenom) {
            if ($totalPrenom -gt 0) {
                $prenomHashStr = Get-Prenom-Hash -sexe $previousSexe -prenom $previousPrenom
                $indexFileContent.Add("$previousSexe;$previousPrenom;$totalPrenom;$prenomHashStr")
                
                $baseDir = $dataDir
                for ($i = 0; $i -lt 2; $i++) {
                    $baseDir = Join-Path $baseDir $prenomHashStr[$i]
                    New-Directory-If-Not-Exist -directory $baseDir
                }
                $prenomFilePath = Join-Path $baseDir "$prenomHashStr.csv"
                [System.IO.File]::WriteAllLines($prenomFilePath, $prenomFileContent, [System.Text.Encoding]::UTF8)
            }
            $previousPrenom = $prenom
            $previousSexe = $sexe
            $prenomFileContent = [System.Collections.Generic.List[string]]@{} 
            $prenomFileContent.Add($csvHeader)
            $totalPrenom = 0
        }
        $totalPrenom += [System.Convert]::ToInt32($splitedLine[3])
        $prenomFileContent.Add($csvLine)
    }
}

if (Test-Path $indexfilePath) {
    Remove-Item -Path $indexfilePath 
}

[System.IO.File]::WriteAllLines($indexfilePath, $indexFileContent, [System.Text.Encoding]::UTF8)
