$path = "OUTPUT_READY\Portable\1MoreClick.exe"
if (-not (Test-Path $path)) {
    Write-Host "ERROR: File not found: $path"
    exit 1
}
$bytes = [System.IO.File]::ReadAllBytes($path)

function RvaToFileOffset([int]$rva) {
    $peOff = [System.BitConverter]::ToInt32($bytes, 0x3C)
    $coff = $peOff + 4
    $nbSec = [System.BitConverter]::ToUInt16($bytes, $coff+2)
    $optHdr = $coff + 20
    $optMagic = [System.BitConverter]::ToUInt16($bytes, $optHdr)
    $szOpt = if ($optMagic -eq 0x10b) { 224 } else { 240 }
    $sectOff = $coff + 20 + $szOpt
    for ($i = 0; $i -lt $nbSec; $i++) {
        $sOff = $sectOff + $i * 40
        $vSize = [System.BitConverter]::ToUInt32($bytes, $sOff + 8)
        $vAddr = [System.BitConverter]::ToUInt32($bytes, $sOff + 12)
        $rOff = [System.BitConverter]::ToInt32($bytes, $sOff + 20)
        if ($rva -ge $vAddr -and $rva -lt ($vAddr + $vSize)) {
            $delta = ($vAddr - $rOff)
            return $rva - $delta
        }
    }
    return $rva
}

$peOff = [System.BitConverter]::ToInt32($bytes, 0x3C)
$coff = $peOff + 4
$machine = [System.BitConverter]::ToUInt16($bytes, $coff)
$nbSec = [System.BitConverter]::ToUInt16($bytes, $coff+2)
$optHdr = $coff + 20
$optMagic = [System.BitConverter]::ToUInt16($bytes, $optHdr)
$char = [System.BitConverter]::ToUInt16($bytes, $optHdr + 22)
$dd = if($optMagic -eq 0x10b){ $optHdr + 96 } else { $optHdr +112 }
$comEntry = $dd + 14*8
$comRva = [System.BitConverter]::ToInt32($bytes, $comEntry)
$comOffset = RvaToFileOffset $comRva
$flags = [System.BitConverter]::ToUInt32($bytes, $comOffset + 0x10)

$machineStr = if($machine -eq 0x014c){"x86/AnyCPU"}elseif($machine -eq 0x8664){"AMD64"}else{"Unknown"}
$optMagicStr = if($optMagic -eq 0x10b){"PE32"}elseif($optMagic -eq 0x20b){"PE32+"}else{"Unknown"}

Write-Host ('File: ' + $path)
Write-Host ('Machine = 0x{0:X4} ({1})' -f $machine, $machineStr)
Write-Host ('OptMagic = 0x{0:X4} ({1})' -f $optMagic, $optMagicStr)
Write-Host ('Characteristics = 0x{0:X4}' -f $char)
Write-Host ('COM descriptor RVA = 0x{0:X8} FileOffset = 0x{1:X8}' -f $comRva, $comOffset)
Write-Host ('COM Flags = 0x{0:X8}' -f $flags)
Write-Host ('ILONLY (0x1) = {0}' -f (($flags -band 0x1) -ne 0))
Write-Host ('32BITREQUIRED (0x2) = {0}' -f (($flags -band 0x2) -ne 0))
Write-Host ('32BITPREFERRED (0x20000) = {0}' -f (($flags -band 0x20000) -ne 0))