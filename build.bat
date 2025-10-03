REM This batch file must be executed from within the following console:
REM   Visual Studio 2022 "Command Prompt, VS 2022"
REM Later I may make this trivial batch file more robust...
csc.exe network-iface-routing-survey.cs /t:exe /out:network-iface-routing-survey.exe
