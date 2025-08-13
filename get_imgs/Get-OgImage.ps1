param(
    [Parameter(Mandatory = $true, Position = 0)]
    [string]$Url
)

# Ensure TLS 1.2 on older Windows PowerShell
try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12 } catch {}

# Be a little browser-y to avoid basic bot blocks
$headers = @{
    'User-Agent' = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome Safari'
}

# 1) Fetch HTML
$resp = Invoke-WebRequest -Uri $Url -Headers $headers -MaximumRedirection 5 -ErrorAction Stop
$html = $resp.Content

if ([string]::IsNullOrWhiteSpace($html)) {
    throw "No HTML content retrieved from $Url"
}

# 2) Find the meta tag (handles attributes in any order)
$regexA = '<meta\b[^>]*\bproperty=["'']og:image:secure_url["''][^>]*\bcontent=["'']([^"'']+)["''][^>]*\/?>'
$regexB = '<meta\b[^>]*\bcontent=["'']([^"'']+)["''][^>]*\bproperty=["'']og:image:secure_url["''][^>]*\/?>'
$match = [regex]::Match($html, $regexA, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)
if (-not $match.Success) { $match = [regex]::Match($html, $regexB, [System.Text.RegularExpressions.RegexOptions]::IgnoreCase) }

if (-not $match.Success) {
    throw 'Could not find <meta property="og:image:secure_url" ...> on the page.'
}

# 3) Extract and normalize the image URL (HTML-decoding in case of &amp;)
$imageUrl = $match.Groups[1].Value
try { $imageUrl = [System.Net.WebUtility]::HtmlDecode($imageUrl) } catch {}

# If the image URL is not absolute, make it absolute using the page origin
if (-not [Uri]::IsWellFormedUriString($imageUrl, [UriKind]::Absolute)) {
    $base = [Uri]$Url
    $imageUrl = (New-Object System.Uri($base, $imageUrl)).AbsoluteUri
}

# 4) Decide output filename (from the URL path)
$uri = [Uri]$imageUrl
$filename = [System.IO.Path]::GetFileName($uri.LocalPath)
if ([string]::IsNullOrWhiteSpace($filename)) { $filename = 'downloaded-og-image' }

# 5) Download the image
Write-Host "Downloading:`n  $imageUrl`n-> $((Join-Path (Get-Location) $filename))"
Invoke-WebRequest -Uri $imageUrl -OutFile $filename -Headers $headers -MaximumRedirection 5 -ErrorAction Stop

Write-Host "Saved: $filename"
