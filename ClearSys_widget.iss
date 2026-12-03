[Setup]
AppId={{B7E3C1A4-5D2F-4E8B-9A61-3F0C7D2E8B15}
AppName=ClearSys_widget
AppVersion=1.1
AppPublisher=XxReSlayerxX
AppPublisherURL=https://github.com/XxReSlayerxX/ClearSys_widget
DefaultDirName={autopf}\ClearSys_widget
DefaultGroupName=ClearSys_widget
DisableProgramGroupPage=yes
OutputDir=C:\Users\ReSlayer\Desktop\actualizacion-widgets\ClearSys_widget\installer
OutputBaseFilename=ClearSys_widget_install
SetupIconFile=C:\Users\ReSlayer\Desktop\actualizacion-widgets\ClearSys_widget\icono.ico
UninstallDisplayIcon={app}\ClearSys_widget.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=admin

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startup"; Description: "Start ClearSys_widget with Windows"; GroupDescription: "Startup:"

[Files]
Source: "C:\Users\ReSlayer\Desktop\actualizacion-widgets\ClearSys_widget\bin\Release\net10.0\win-x64\publish\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\ClearSys_widget"; Filename: "{app}\ClearSys_widget.exe"
Name: "{group}\{cm:UninstallProgram,ClearSys_widget}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\ClearSys_widget"; Filename: "{app}\ClearSys_widget.exe"; Tasks: desktopicon

[Run]
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -Command ""$a=New-ScheduledTaskAction -Execute '{app}\ClearSys_widget.exe' -WorkingDirectory '{app}'; $t=New-ScheduledTaskTrigger -AtLogOn; $p=New-ScheduledTaskPrincipal -UserId $env:USERNAME -RunLevel Highest; $s=New-ScheduledTaskSettingsSet -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries -ExecutionTimeLimit 0; Register-ScheduledTask -TaskName 'ClearSys_widget' -Action $a -Trigger $t -Principal $p -Settings $s -Force"""; Flags: runhidden; Tasks: startup
Filename: "{app}\ClearSys_widget.exe"; Description: "{cm:LaunchProgram,ClearSys_widget}"; Flags: nowait postinstall skipifsilent runascurrentuser
[UninstallRun]
Filename: "powershell.exe"; Parameters: "-NoProfile -Command ""Unregister-ScheduledTask -TaskName 'ClearSys_widget' -Confirm:$false -ErrorAction SilentlyContinue"""; Flags: runhidden; RunOnceId: "RemoveStartupTask"