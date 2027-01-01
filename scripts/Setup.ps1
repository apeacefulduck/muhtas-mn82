# Windows PowerShell 5.1 / PowerShell 7. No uploads, no port access.
[CmdletBinding()]
param([switch]$Install, [switch]$Firmware, [string]$Zig, [string]$ArduinoCli)
$ErrorActionPreference='Stop'
Push-Location (Split-Path -Parent $PSScriptRoot)
function Assert-Exit([string]$Step) {
    if($LASTEXITCODE -ne 0){throw "$Step failed ($LASTEXITCODE)"}
}
function Find-Arduino {
    if($ArduinoCli){return (Resolve-Path $ArduinoCli).Path}
    $cmd=Get-Command arduino-cli.exe -ErrorAction SilentlyContinue
    if($cmd){return $cmd.Source}
    $roots=@("$env:LOCALAPPDATA\Programs\Arduino IDE","$env:ProgramFiles\Arduino IDE")
    $roots+=@(Get-ChildItem "$env:LOCALAPPDATA\Microsoft\WinGet\Packages\ArduinoSA.IDE.stable*" -Directory -ErrorAction SilentlyContinue | ForEach-Object FullName)
    foreach($root in $roots){
        $exe=Join-Path $root 'resources\app\lib\backend\resources\arduino-cli.exe'
        if(Test-Path $exe){return $exe}
    }
}
try{
    & .\Baslat.cmd test
    Assert-Exit 'Windows app'
    if($Zig){
        # Exercise the real sketch functions without attaching the serial port or MCU.
        $src=Get-Content firmware/Muhtas_Drive/Muhtas_Drive.ino -Raw
        $start=$src.IndexOf('constexpr uint32_t gate')
        $end=$src.IndexOf('bool putReg')
        if($start -lt 0 -or $end -lt $start){throw 'Update firmware test extraction markers'}
        Set-Content work/drive_logic.hpp $src.Substring($start,$end-$start) -Encoding ASCII
        & $Zig cc -x c++ -nostdlib++ -Iwork tests/drive.cpp -o work/sim.exe
        Assert-Exit 'Simulation build'
        & .\work\sim.exe
        Assert-Exit 'Simulation'
    }
    if($Firmware -or $Install){
        $cli=Find-Arduino
        if(!$cli -and $Install){
            & winget install --id ArduinoSA.IDE.stable --exact --source winget --scope user --accept-package-agreements --accept-source-agreements
            Assert-Exit 'Arduino IDE install'
            $cli=Find-Arduino
        }
        if(!$cli){throw 'Install Arduino IDE 2 or specify -ArduinoCli <path to arduino-cli.exe>.'}
        $cfg=Join-Path $HOME '.arduinoIDE\arduino-cli.yaml'
        $index='https://raw.githubusercontent.com/stm32duino/BoardManagerFiles/main/package_stmicroelectronics_index.json'
        $opt=@()
        if($Install){
            if(!(Test-Path $cfg)){
                & $cli config init --dest-file $cfg
                Assert-Exit 'Arduino config'
            }
            if(!(Select-String -LiteralPath $cfg -SimpleMatch $index -Quiet)){
                & $cli config add board_manager.additional_urls $index --config-file $cfg
                Assert-Exit 'Board manager'
            }
        }
        if(Test-Path $cfg){$opt=@('--config-file',$cfg)}
        if($Install){
            & $cli core update-index @opt
            Assert-Exit 'Board index'
        }
        $cores= & $cli core list @opt
        Assert-Exit 'Core list'
        $rows=@($cores | Where-Object {$_ -match '^STMicroelectronics:stm32\s+'})
        if(!$rows -and $Install){
            & $cli core install STMicroelectronics:stm32@3.1.0 @opt
            Assert-Exit 'STM32 core install'
        }elseif(!$rows){throw 'Run with -Install to install STM32 core.'}
        elseif($rows[0] -notmatch '^STMicroelectronics:stm32\s+3\.1\.0\s'){throw 'Different STM32 core detected. Preserve it and use a separate environment for 3.1.0.'}
        & $cli compile @opt --jobs 4 --fqbn 'STMicroelectronics:stm32:GenF1:pnum=GENERIC_F103C8TX,upload_method=swdMethod' --output-dir work/firmware firmware/Muhtas_Drive
        Assert-Exit 'Firmware compile'
        Write-Host 'OK: firmware build only. No device programmed.'
    }
}finally{Pop-Location}
