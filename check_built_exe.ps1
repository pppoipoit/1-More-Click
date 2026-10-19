$path = "src\1MoreClick.App\bin\Release\net48\net48\1MoreClick.exe"
if (-not (Test-Path $path)) {
    Write-Host "ERROR: File not found: $path"
    exit 1
}
$bytes = [System.IO.File]::ReadAllBytes($path)
$peOff = [System.BitConverter]::ToInt32($bytes, 0x3C)
$coff = $peOff + 4
$machine = [System.BitConverter]::ToUInt16($bytes, $coff)
$optHdr = $coff + 20
$optMagic = [System.BitConverter]::ToUInt16($bytes, $optHdr)
$dd = if($optMagic -eq 0x10b){ $optHdr + 96 } else { $optHdr +112 }
$comEntry = $dd + 14*8
$comRva = [System.BitConverter]::ToInt32($bytes, $comEntry)
$comSize = [System.BitConverter]::ToInt32($bytes, $comEntry+4)
$rvaToOff = $comRva - 0x400 + 0x200
$flags = [System.BitConverter]::ToUInt32($bytes, $rvaToOff + 0x10)
Write-Host ('Machine = 0x{0:X4}' -f $machine)
Write-Host ('OptMagic = 0x{0:X4}' -f $optMagic)
Write-Host ('COM descriptor RVA = 0x{0:X8} Size = 0x{1:X8}' -f $comRva, $comSize)
Write-Host ('COM Flags = 0x{0:X8}' -f $flags)
Write-Host ('ILONLY = {0} 32BITREQUIRED = {1} 32BITPREFERRED = {2}' -f (($flags -band 0x1) -ne 0), (($flags -band 0x2) -ne 0), (($flags -band 0x20000) -ne 0))