Put real recordings here to replace the synthesised placeholder sounds.
Use the audio tool to bring them in (it converts, trims, levels and records where each file came from):
  dotnet run --project tools\SilentCity.AudioTool -- import <folder> --source "..." --license "..."
  dotnet run --project tools\SilentCity.AudioTool -- import <folder> --voice th
  dotnet run --project tools\SilentCity.AudioTool -- check
Sound names and voice line keys: production\sound_cues.csv and production\voice_script_th.csv.
Voice lines go in voice\th\ and voice\en\ (file name = text key, e.g. m1.briefing.wav).

วางไฟล์เสียงจริงที่นี่เพื่อแทนเสียงสังเคราะห์ ใช้เครื่องมือ tools\SilentCity.AudioTool นำเข้า (แปลงไฟล์ ตัดเงียบ ปรับระดับ และบันทึกที่มา)
รายชื่อเสียงและบทพากย์อยู่ใน production\sound_cues.csv และ production\voice_script_th.csv
