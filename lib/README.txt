Native DLLs (64-bit). They are copied next to SilentCity.exe on build.

  soft_oal.dll              OpenAL Soft 1.23.1 (required)   LGPL 2 - https://openal-soft.org/
  nvdaControllerClient.dll  NVDA Controller Client          LGPL 2.1 - https://github.com/nvaccess/nvda

Source of the copies included here: downloaded from dllme.com (a third-party DLL site),
not from the official projects. Both files are unsigned.
  soft_oal.dll              sha256 4e2d830d2a3aa85bf17033aa50745e7c1a8bb11ae350fe14fedd2a1292a6e0e8
  nvdaControllerClient.dll  sha256 41c1f5df5997e798fcfbf7c8f2589de811e768b069a60710600cf57cb23a0b09
Replace them with the official downloads before giving the game to testers:

  OpenAL Soft: https://github.com/kcat/openal-soft/releases (or https://openal-soft.org/ -> Download)
    take openal-soft-<version>-bin.zip, use bin\Win64\soft_oal.dll (64-bit). Any 1.23 or newer works.
  NVDA Controller Client: https://download.nvaccess.org/releases/stable/
    take nvda_<version>_controllerClient.zip, use x64\nvdaControllerClient.dll
    (example that exists: https://download.nvaccess.org/releases/2024.4/nvda_2024.4_controllerClient.zip)
  Put both files here (lib\), same names, then rebuild. Keep the zip's license files with the game.

ไฟล์ทั้งสองในโฟลเดอร์นี้ดาวน์โหลดจาก dllme.com ไม่ใช่เว็บต้นทาง
ควรเปลี่ยนเป็นไฟล์จากเว็บทางการก่อนแจกให้ผู้ทดสอบ (ลิงก์ด้านบน ใช้ไฟล์ 64 บิต: bin\Win64 และ x64)
