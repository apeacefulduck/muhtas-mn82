@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework 4.8 gerekli. Windows bilesenlerini kontrol edin.
  goto fail
)
if not exist bin mkdir bin
"%CSC%" /nologo /optimize+ /target:winexe /out:bin\Muhtas.exe app\Muhtas.cs app\TurnTrial.cs
if errorlevel 1 goto fail
start "" /wait "bin\Muhtas.exe" test
if errorlevel 1 goto fail
echo OK: bin\Muhtas.exe - kumanda testleri gecti.
if /i not "%~1"=="test" start "" "bin\Muhtas.exe"
popd
exit /b 0
:fail
echo Derleme veya test basarisiz. Acik Muhtas uygulamasini kapatip tekrar deneyin.
if /i not "%~1"=="test" pause
popd
exit /b 1
