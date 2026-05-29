# API Connection Diagnostic Script
# Run this to diagnose why tests can't connect to your API

Write-Host ""
Write-Host "========================================" -ForegroundColor Yellow
Write-Host " API Connection Diagnostic Tool" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Yellow
Write-Host ""

# Step 1: Check Environment Variable
Write-Host "1. Checking Environment Variable..." -ForegroundColor Cyan
$apiUrl = $env:API_BASE_URL
if ($apiUrl) {
    Write-Host "   ✅ API_BASE_URL is set to: $apiUrl" -ForegroundColor Green
} else {
    Write-Host "   ⚠️  API_BASE_URL is NOT set. Using default: https://localhost:7123" -ForegroundColor Yellow
    $apiUrl = "https://localhost:7123"
}
Write-Host ""

# Step 2: Check Common Ports
Write-Host "2. Checking Common API Ports..." -ForegroundColor Cyan

$portsToCheck = @(5000, 5001, 7123, 7124)
$openPorts = @()

foreach ($port in $portsToCheck) {
    Write-Host "   Testing port $port..." -NoNewline
    $result = Test-NetConnection -ComputerName localhost -Port $port -WarningAction SilentlyContinue -InformationLevel Quiet
    if ($result) {
        Write-Host " ✅ OPEN" -ForegroundColor Green
        $openPorts += $port
    } else {
        Write-Host " ❌ Closed" -ForegroundColor DarkGray
    }
}
Write-Host ""

if ($openPorts.Count -eq 0) {
    Write-Host "   ❌ No API ports are open! Is the API running?" -ForegroundColor Red
    Write-Host ""
    Write-Host "   TO FIX:" -ForegroundColor Yellow
    Write-Host "   1. Open a new terminal" -ForegroundColor White
    Write-Host "   2. cd DavesShopAPI" -ForegroundColor White
    Write-Host "   3. dotnet run" -ForegroundColor White
    Write-Host ""
    Write-Host "   Then run this diagnostic script again." -ForegroundColor White
    Write-Host ""
    exit
}

Write-Host "   Found $($openPorts.Count) open port(s): $($openPorts -join ', ')" -ForegroundColor Green
Write-Host ""

# Step 3: Test HTTP Endpoints
Write-Host "3. Testing HTTP Endpoints..." -ForegroundColor Cyan

$urlsToTest = @()
foreach ($port in $openPorts) {
    $urlsToTest += "http://localhost:$port"
    if ($port -in @(7123, 7124)) {
        $urlsToTest += "https://localhost:$port"
    }
}

$workingUrls = @()

foreach ($url in $urlsToTest) {
    Write-Host "   Testing $url/api/product..." -NoNewline
    try {
        $response = Invoke-WebRequest -Uri "$url/api/product" -TimeoutSec 3 -SkipCertificateCheck -ErrorAction Stop
        Write-Host " ✅ $($response.StatusCode)" -ForegroundColor Green
        $workingUrls += $url
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        if ($statusCode -eq 401 -or $statusCode -eq 403) {
            Write-Host " ✅ $statusCode (Auth required - API is working!)" -ForegroundColor Green
            $workingUrls += $url
        } else {
            Write-Host " ❌ Failed: $($_.Exception.Message)" -ForegroundColor Red
        }
    }
}
Write-Host ""

# Step 4: Recommendations
if ($workingUrls.Count -eq 0) {
    Write-Host "❌ No working API endpoints found!" -ForegroundColor Red
    Write-Host ""
    Write-Host "The API might be running but not responding to /api/product" -ForegroundColor Yellow
    Write-Host "Check the API console output for errors." -ForegroundColor Yellow
} else {
    Write-Host "========================================" -ForegroundColor Green
    Write-Host " ✅ API IS WORKING!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Working URL(s):" -ForegroundColor Cyan
    foreach ($url in $workingUrls) {
        Write-Host "  • $url" -ForegroundColor White
    }
    Write-Host ""
    
    $recommendedUrl = $workingUrls[0]
    
    if ($apiUrl -ne $recommendedUrl) {
        Write-Host "⚠️  CONFIGURATION ISSUE FOUND!" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "Your tests are configured to use:" -ForegroundColor Yellow
        Write-Host "  $apiUrl" -ForegroundColor White
        Write-Host ""
        Write-Host "But your API is actually running at:" -ForegroundColor Yellow
        Write-Host "  $recommendedUrl" -ForegroundColor White
        Write-Host ""
        Write-Host "TO FIX:" -ForegroundColor Green
        Write-Host ""
        Write-Host "Run this command before running tests:" -ForegroundColor Cyan
        Write-Host "  `$env:API_BASE_URL=`"$recommendedUrl`"" -ForegroundColor White
        Write-Host ""
        Write-Host "Or add it to your PowerShell profile:" -ForegroundColor Cyan
        Write-Host "  notepad `$PROFILE" -ForegroundColor White
        Write-Host "  # Add this line:" -ForegroundColor DarkGray
        Write-Host "  `$env:API_BASE_URL=`"$recommendedUrl`"" -ForegroundColor White
        Write-Host ""
    } else {
        Write-Host "✅ Configuration is correct!" -ForegroundColor Green
        Write-Host ""
        Write-Host "You can now run tests:" -ForegroundColor Cyan
        Write-Host "  dotnet test" -ForegroundColor White
        Write-Host ""
    }
}

Write-Host "========================================" -ForegroundColor Yellow
Write-Host ""
