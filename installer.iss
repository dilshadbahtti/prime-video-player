[Setup]
AppId={{5C1D7A90-8B44-4E2A-9F1D-2A6C0B7E4D33}
AppName=Prime Video Player
AppVersion=1.0.0
AppPublisher=Dilshad
DefaultDirName={autopf}\Prime Video Player
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=release
OutputBaseFilename=PrimeVideoPlayer-Setup-1.0.0
SetupIconFile=src\app.ico
UninstallDisplayIcon={app}\PrimeVideoPlayer.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ChangesAssociations=yes

[Tasks]
Name: "desktopicon"; Description: "Desktop shortcut"
Name: "assoc"; Description: "Open video and DVR files with Prime Video Player"

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Prime Video Player"; Filename: "{app}\PrimeVideoPlayer.exe"
Name: "{autodesktop}\Prime Video Player"; Filename: "{app}\PrimeVideoPlayer.exe"; Tasks: desktopicon

[Registry]
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "Prime Video Player"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\DefaultIcon"; ValueType: string; ValueData: "{app}\PrimeVideoPlayer.exe,0"
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\shell\open\command"; ValueType: string; ValueData: """{app}\PrimeVideoPlayer.exe"" ""%1"""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".dav"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".264"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".h264"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".265"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".h265"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".hevc"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".ifv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".mp4"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".mkv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".avi"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".mov"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".ts"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".m2ts"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".mpg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".mpeg"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".ps"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".vob"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".flv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".wmv"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".webm"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".asf"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\PrimeVideoPlayer.exe\SupportedTypes"; ValueType: string; ValueName: ".3gp"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\PrimeVideoPlayer.Video"; ValueType: string; ValueData: "Video"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\PrimeVideoPlayer.Video\DefaultIcon"; ValueType: string; ValueData: "{app}\PrimeVideoPlayer.exe,0"
Root: HKA; Subkey: "Software\Classes\PrimeVideoPlayer.Video\shell\open\command"; ValueType: string; ValueData: """{app}\PrimeVideoPlayer.exe"" ""%1"""
Root: HKA; Subkey: "Software\PrimeVideoPlayer"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities"; ValueType: string; ValueName: "ApplicationName"; ValueData: "Prime Video Player"
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities"; ValueType: string; ValueName: "ApplicationDescription"; ValueData: "Video and DVR player"
Root: HKA; Subkey: "Software\RegisteredApplications"; ValueType: string; ValueName: "Prime Video Player"; ValueData: "Software\PrimeVideoPlayer\Capabilities"; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".dav"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.dav\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.dav"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".264"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.264\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.264"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".h264"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.h264\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.h264"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".265"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.265\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.265"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".h265"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.h265\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.h265"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".hevc"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.hevc\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.hevc"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ifv"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.ifv\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.ifv"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mp4"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.mp4\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.mp4"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mkv"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.mkv\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.mkv"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".avi"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.avi\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.avi"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mov"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.mov\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.mov"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ts"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.ts\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.ts"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".m2ts"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.m2ts\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.m2ts"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mpg"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.mpg\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.mpg"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".mpeg"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.mpeg\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.mpeg"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".ps"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.ps\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.ps"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".vob"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.vob\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.vob"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".flv"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.flv\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.flv"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".wmv"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.wmv\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.wmv"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".webm"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.webm\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.webm"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".asf"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.asf\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.asf"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc
Root: HKA; Subkey: "Software\PrimeVideoPlayer\Capabilities\FileAssociations"; ValueType: string; ValueName: ".3gp"; ValueData: "PrimeVideoPlayer.Video"
Root: HKA; Subkey: "Software\Classes\.3gp\OpenWithProgids"; ValueType: string; ValueName: "PrimeVideoPlayer.Video"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.3gp"; ValueType: string; ValueData: "PrimeVideoPlayer.Video"; Flags: uninsdeletevalue; Tasks: assoc

[Run]
Filename: "{app}\PrimeVideoPlayer.exe"; Description: "Open Prime Video Player"; Flags: postinstall nowait skipifsilent
; Windows lets only the person change a choice already made, so take them straight to that page.
Filename: "ms-settings:defaultapps?registeredAppUser=Prime%20Video%20Player"; Description: "Play MP4 files with Prime Video Player (choose it on the Windows page that opens)"; Flags: shellexec postinstall skipifsilent nowait; Tasks: assoc; Check: Mp4ChosenElsewhere

[Code]
function Mp4ChosenElsewhere: Boolean;
var id: String;
begin
  Result := RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\.mp4\UserChoice', 'ProgId', id) and (id <> 'PrimeVideoPlayer.Video');
end;
