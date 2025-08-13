$overlay = "$env:TEMP\overlay-1000.png"

magick -size 1000x1000 canvas:none `
  -fill white `
  -draw "rectangle 0,0 999,49" `
  -draw "rectangle 0,950 999,999" `
  -draw "rectangle 0,50 35,949" `
  -draw "rectangle 964,50 999,949" `
  "$overlay"

$src  = "C:\Users\Danijel.Wynyard\Downloads\ALIBARBAR-Ingot-9000-Blueberry-Mint-1.jpg"
$out  = "C:\Users\Danijel.Wynyard\Downloads\ALIBARBAR-Ingot-9000-Blueberry-Mint-1-FRAMED.jpg"

if (Test-Path -Path $out) { Remove-Item -Path $out }

magick "$src" "$overlay" -gravity center -compose over -composite "$out"
