Native DLLs (64-bit). They are copied next to SilentCity.exe on build.

  soft_oal.dll              OpenAL Soft 1.25.2, Win64 (required)      LGPL 2 or later - https://openal-soft.org/
                            from https://openal-soft.org/openal-binaries/openal-soft-1.25.2-bin.zip  (bin\Win64\soft_oal.dll)
                            sha256 3963b06e319180700be0bcc0d027336664bb3a4975876b4a5442f10746fab5b4
  nvdaControllerClient.dll  NVDA Controller Client from NVDA 2026.3, x64   LGPL 2.1 - https://github.com/nvaccess/nvda
                            from https://download.nvaccess.org/releases/stable/nvda_2026.3_controllerClient.zip  (x64\nvdaControllerClient.dll)
                            sha256 7ef3aaa056c8b3b37db9f8cd82da94ad6254f1726184f5fc17d8c90510f54908

Both are the official downloads (replacing the earlier copies from a third-party DLL site).
Their licences are in licenses\ and must be shipped with the game.
Note: in OpenAL Soft 1.25.2 the Win64 DLL's file properties say 1.25.1; the code is 1.25.2
(https://github.com/kcat/openal-soft/issues/1284).

To update: download a newer release from the same places, take the 64-bit DLL, put it here with
the same name, and rebuild.

ไฟล์ทั้งสองเป็นไฟล์ทางการ (แทนไฟล์เดิมจาก dllme.com แล้ว) สัญญาอนุญาตอยู่ในโฟลเดอร์ licenses ต้องแจกไปพร้อมเกม
