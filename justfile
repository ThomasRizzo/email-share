set windows-shell := ["powershell.exe", "-NoLogo", "-Command"]

# Publish a self-contained exe into releases/EmailShare-<version>-<sha256>.exe.
# The name uses the project version and the first 12 hex digits of the file's SHA-256.
# A single file is used when publish leaves no extra dlls or exes beside EmailShare.exe.
deploy:
    #!powershell.exe
    $ErrorActionPreference = "Stop"
    $root = (Get-Location).Path
    $csproj = Join-Path $root "src\EmailShare\EmailShare.csproj"
    $proj = [xml](Get-Content -Raw -Path $csproj)
    $version = @(
        $proj.Project.PropertyGroup |
            ForEach-Object { $_.Version } |
            Where-Object { $_ -and "$_".Trim() }
    ) | Select-Object -First 1
    if (-not $version) { throw "Version is missing from $csproj" }
    $version = "$version".Trim()
    if ($version -notmatch "^[0-9A-Za-z][0-9A-Za-z\.\-+]*$") {
        throw "Version '$version' cannot be used in a file name"
    }

    $rid = switch ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture) {
        "X64" { "win-x64" }
        "Arm64" { "win-arm64" }
        "X86" { "win-x86" }
        default { throw "This operating system architecture is not supported" }
    }

    $stage = Join-Path $env:TEMP ("email-share-publish-" + [guid]::NewGuid().ToString("n"))
    New-Item -ItemType Directory -Path $stage | Out-Null
    try {
        $publishArgs = @(
            "publish", $csproj,
            "-c", "Release",
            "-r", $rid,
            "--self-contained", "true",
            "-o", $stage,
            "-p:PublishSingleFile=true",
            "-p:IncludeNativeLibrariesForSelfExtract=true",
            "-p:IncludeAllContentForSelfExtract=true",
            "-p:EnableCompressionInSingleFile=true",
            "-p:DebugType=none",
            "-p:DebugSymbols=false",
            "--nologo"
        )
        & dotnet @publishArgs
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed with exit code $LASTEXITCODE" }

        $exe = Join-Path $stage "EmailShare.exe"
        if (-not (Test-Path -LiteralPath $exe)) { throw "Publish did not produce EmailShare.exe" }

        $needsCompany = Get-ChildItem -LiteralPath $stage -File | Where-Object {
            $_.Name -ne "EmailShare.exe" -and $_.Extension -in ".dll", ".exe"
        }
        $releases = Join-Path $root "releases"
        New-Item -ItemType Directory -Force -Path $releases | Out-Null

        if ($needsCompany) {
            $bundle = Join-Path $env:TEMP ("email-share-" + [guid]::NewGuid().ToString("n") + ".zip")
            Compress-Archive -Path (Join-Path $stage "*") -DestinationPath $bundle -Force
            $hashed = $bundle
            $extension = "zip"
        } else {
            $hashed = $exe
            $extension = "exe"
        }

        $hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $hashed).Hash.Substring(0, 12).ToLower()
        $dest = Join-Path $releases "EmailShare-$version-$hash.$extension"
        Copy-Item -LiteralPath $hashed -Destination $dest -Force
        if ($extension -eq "zip") {
            Remove-Item -LiteralPath $hashed -Force
        }
        Write-Output $dest
    } finally {
        if (Test-Path -LiteralPath $stage) {
            Remove-Item -LiteralPath $stage -Recurse -Force
        }
    }
