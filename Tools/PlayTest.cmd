@echo off
rem Starts the built game at any part of the Pharmacy scenario, to play it by hand.
setlocal
set "GAME=%~dp0..\Builds\Windows\Stilargo.exe"
if not exist "%GAME%" (
    echo There is no build yet at %GAME%
    pause
    exit /b 1
)

echo.
echo  Where do you want to start?
echo.
echo   1  The beginning: hurt in the dark house
echo   2  At the boat, on the way to the pharmacy
echo   3  In front of the pharmacy
echo   4  In the storeroom, beside the medicine
echo   5  At the boat with the medicine, on the way back
echo   6  At home with the medicine, just before the attack
echo.
choice /c 123456 /n /m "Press 1 to 6: "
set PICK=%errorlevel%
if %PICK%==0 exit /b 1
if %PICK%==1 set PLACE=House
if %PICK%==2 set PLACE=Boat
if %PICK%==3 set PLACE=Pharmacy
if %PICK%==4 set PLACE=Storeroom
if %PICK%==5 set PLACE=WayBack
if %PICK%==6 set PLACE=Home

echo.
choice /c 123 /n /m "How many soldiers, 1 to 3? "
set SOLDIERS=%errorlevel%
if %SOLDIERS%==0 exit /b 1

start "" "%GAME%" -start %PLACE% -soldiers %SOLDIERS%
