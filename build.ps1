# Build script for XML Anonymizer
# Publishes a self-contained Windows executable

param(
    [string]$Configuration = "Release",
    [string]$Runtime = "win-x64"
)

Write-Host "Building XML Anonymizer for $Runtime in $Configuration mode..." -ForegroundColor Green

# Clean previous builds
Write-Host "Cleaning previous builds..." -ForegroundColor Yellow
dotnet clean -c $Configuration

# Restore dependencies
Write-Host "Restoring dependencies..." -ForegroundColor Yellow
dotnet restore

# Run tests
Write-Host "Running tests..." -ForegroundColor Yellow
$testResult = dotnet test --configuration $Configuration --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "Tests failed! Aborting build." -ForegroundColor Red
    exit 1
}

# Publish self-contained executable
Write-Host "Publishing self-contained executable..." -ForegroundColor Yellow
dotnet publish XmlAnonymizer.CLI `
    -c $Configuration `
    -r $Runtime `
    --self-contained `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true

$outputPath = "XmlAnonymizer.CLI\bin\$Configuration\net8.0\$Runtime\publish"
Write-Host "`nBuild completed successfully!" -ForegroundColor Green
Write-Host "Executable location: $outputPath\XmlAnonymizer.exe" -ForegroundColor Cyan
Write-Host "`nTo run the application:" -ForegroundColor Yellow
Write-Host "  $outputPath\XmlAnonymizer.exe --help" -ForegroundColor White



