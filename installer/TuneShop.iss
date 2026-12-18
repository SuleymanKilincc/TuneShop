; TuneShop kurulum dosyası. Derlemek için (SourceDir = dotnet publish çıktısı):
;   ISCC.exe /DSourceDir="C:\yol\publish" installer\TuneShop.iss
#ifndef SourceDir
  #error SourceDir verilmedi. Örnek: ISCC.exe /DSourceDir="C:\yol\publish" installer\TuneShop.iss
#endif

#define AppName "TuneShop"
#define AppVersion "1.0"

[Setup]
AppId={{6C1D4F52-3B1E-4E0A-9B8A-7E5D2A91C0F3}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Suleyman Kilinc
DefaultDirName={autopf}\{#AppName}
DefaultGroupName={#AppName}
; Yönetici izni istemez: program kullanıcının kendi klasörüne kurulur.
PrivilegesRequired=lowest
OutputDir=Output
OutputBaseFilename=TuneShop_Kurulum
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
InfoBeforeFile=Once_Oku.txt
UninstallDisplayIcon={app}\TuneShop.WinForms.exe

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "Masaüstüne kısayol oluştur"; GroupDescription: "Kısayollar:"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#AppName}"; Filename: "{app}\TuneShop.WinForms.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\TuneShop.WinForms.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\TuneShop.WinForms.exe"; Description: "TuneShop'u şimdi aç"; Flags: nowait postinstall skipifsilent
