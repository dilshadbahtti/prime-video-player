# Prime Video Player
Video and DVR player for Windows: Dahua .dav and raw H.264/H.265 recordings, live RTSP cameras (Dahua, Hikvision, others), DVR recordings by date and time, up to 8K.

Engines (not in the repository; put them in `engine\` before building): VLC's libvlc with plugins in `engine\vlc` (LGPL/GPL, videolan.org) and `engine\ffmpeg.exe` (GPL build, ffmpeg.org). Anyone distributing the setup must follow those licences.

Build: `build.ps1`. Tests: `dotnet test tests` (needs VLC installed for the test camera).

See THIRD-PARTY.txt for the engines shipped with the setup.
