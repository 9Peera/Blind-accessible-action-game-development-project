# Source of truth for data/lang/th.json and data/lang/en.json.
# Run: python3 tools/strings.py   (writes both files, keys always in sync)
import json, os

S = {}
def t(key, th, en): S[key] = (th, en)

# ---------------------------------------------------------------- game
t("lang.name", "ภาษาไทย", "English")
t("game.title", "คืนที่เมืองดับ", "Silent City")
t("game.welcome", "คืนที่เมืองดับ บทที่ 1 โรงพยาบาลร้าง. ใส่หูฟัง. ในเมนูใช้ลูกศรขึ้นลงและ Enter", "Silent City, chapter 1, the abandoned hospital. Wear headphones. In menus use the arrow keys and Enter")
t("game.intro", "โหมดเอาชีวิตรอด. เอาชีวิตรอดจากพวกกลวง {0} คลื่น. กด F1 เพื่อฟังปุ่มลัด", "Survival mode. Survive {0} waves of the Hollow. Press F1 for keys")
t("help", "ปุ่มลัดในภารกิจ. ลูกศรขึ้นลง เดินหน้าถอยหลัง. ลูกศรซ้ายขวา หมุนตัว. Shift กับลูกศรซ้ายขวา หมุนทีละ 45 องศา. Alt กับลูกศรซ้ายขวา ก้าวเบี่ยงข้าง. Shift ค้าง วิ่ง เร็วแต่เสียงดัง. Control ค้าง ย่อง. Space ใช้อาวุธ. R บรรจุกระสุน. 1 ถึง 0 เลือกอาวุธ: 1 มีด 2 ไม้เบสบอล 3 ปืนพก 4 ปืนลูกซอง 5 หน้าไม้ 6 ไรเฟิล 7 ปืนกล 8 เครื่องพ่นไฟ 9 ปืนช็อต 0 ปืนคลื่นเสียง กด Space ค้างเพื่อยิงรัว. L วางลำโพงล่อ. K วางระเบิดเสียง. U สาดน้ำมนต์. Y วงสายสิญจน์. N วางทุ่นระเบิดไฟฟ้า. Q หันหาศัตรูใกล้สุด. F โซนาร์. C สิ่งรอบตัว. T ตำแหน่ง. A สถานะ. J เป้าหมาย. B เปิดปิดบีคอนนำทาง. E เก็บของ คุย หรือใช้. H รักษา. Tab กระเป๋า. Page Up Page Down อ่านข้อความย้อนหลัง. Backspace หยุดเสียงพูด. F4 ทดสอบทิศทางเสียง. Escape หยุดเกม",
  "Mission keys. Up and Down move. Left and Right turn. Shift with Left or Right snaps 45 degrees. Alt with Left or Right strafes. Hold Shift to run, fast but loud. Hold Control to sneak. Space uses your weapon. R reloads. 1 to 0 pick a weapon: 1 knife, 2 bat, 3 pistol, 4 shotgun, 5 crossbow, 6 rifle, 7 submachine gun, 8 flamethrower, 9 arc gun, 0 sonic gun; hold Space to keep firing. L puts down a lure speaker. K puts down a sound bomb. U throws holy water. Y ties a sacred thread ring. N lays a shock mine. Q faces the nearest enemy. F sonar. C surroundings. T position. A status. J objective. B toggles the guide beacon. E picks up, talks or uses. H heals. Tab opens your bag. Page Up and Page Down review messages. Backspace stops speech. F4 audio direction test. Escape pauses")
t("help.menu", "ในเมนู ลูกศรขึ้นลงเลือก Enter ยืนยัน Escape ย้อนกลับ Home และ End ไปต้นและท้ายรายการ ลูกศรซ้ายขวาปรับค่าในหน้าตั้งค่า. Page Up Page Down อ่านข้อความย้อนหลัง. ใช้เมาส์ได้ ลูกกลิ้งเลื่อนรายการ คลิกซ้ายเลือก คลิกขวาย้อนกลับ",
  "In menus, Up and Down choose, Enter confirms, Escape goes back, Home and End jump to the ends, Left and Right change settings. Page Up and Page Down review messages. With a mouse, the wheel moves through the list, left click selects and right click goes back")
t("restart", "เริ่มใหม่", "Restarting")
t("wave.start", "คลื่นที่ {0}. ศัตรู {1} ตัว", "Wave {0}. {1} enemies")
t("wave.cleared", "เคลียร์คลื่นที่ {0} แล้ว. พัก {1} วินาที", "Wave {0} cleared. Rest for {1} seconds")
t("victory", "รอดแล้ว. ผ่านครบ {0} คลื่น กำจัดศัตรู {1} ตัว. กด Enter เพื่อเล่นใหม่ หรือ Escape กลับเมนู", "You survived all {0} waves and killed {1}. Press Enter to play again or Escape for the menu")
t("died", "คุณตายแล้ว ในคลื่นที่ {0}. กำจัดได้ {1} ตัว. กด Enter เพื่อเริ่มใหม่ หรือ Escape กลับเมนู", "You died on wave {0} after {1} kills. Press Enter to restart or Escape for the menu")
t("lowHealth", "เลือดต่ำ", "Health low")

# ---------------------------------------------------------------- weapons, mods, enemies
t("weapon.knife", "มีดพก", "Knife")
t("weapon.bat", "ไม้เบสบอล", "Baseball bat")
t("weapon.pistol", "ปืนพก", "Pistol")
t("weapon.shotgun", "ปืนลูกซอง", "Shotgun")
t("weapon.crossbow", "หน้าไม้", "Crossbow")
t("weapon.rifle", "ปืนไรเฟิล", "Rifle")
t("weapon.smg", "ปืนกล", "Submachine gun")
t("weapon.flamethrower", "เครื่องพ่นไฟ", "Flamethrower")
t("weapon.arcgun", "ปืนช็อต", "Arc gun")
t("weapon.sonic", "ปืนคลื่นเสียง", "Sonic gun")
t("weapon.withLevel", "{0} ระดับ {1}", "{0} level {1}")
t("weapon.notOwned", "ยังไม่มีอาวุธช่อง {0}", "No weapon in slot {0} yet")
t("mod.silencer", "ท่อเก็บเสียง", "Silencer")
t("mod.extmag", "แม็กขยาย", "Extended magazine")
t("enemy.hollow", "พวกกลวง", "Hollow")
t("enemy.screamer", "ตัวกรีดร้อง", "Screamer")
t("enemy.crawler", "ตัวคลาน", "Crawler")
t("enemy.pob", "ปอบ", "Pob")
t("enemy.nurse", "พยาบาลเงา", "Shadow Nurse")
t("enemy.stalker", "ตัวเงียบ", "Stalker")
t("enemy.giant", "ยักษ์", "Giant")
t("enemy.rat", "หนู", "Rat")
t("enemy.taihong", "ผีตายโหง", "Tai hong ghost")
t("enemy.tunnelking", "ราชาอุโมงค์", "Tunnel King")
t("enemy.prai", "พราย", "Prai")
t("enemy.krasue", "กระสือ", "Krasue")
t("enemy.mimic", "ตัวเลียนเสียง", "Mimic")
t("enemy.nangkhlong", "นางคลอง", "Nang Khlong")
t("state.wander", "เร่ร่อน", "wandering")
t("state.suspicious", "ระแวง", "suspicious")
t("state.chase", "ไล่ล่า", "hunting")
t("state.eating", "กำลังกิน", "eating")
t("state.stunned", "มึน", "stunned")

# ---------------------------------------------------------------- items
items = {
 "scrap": ("เศษโลหะ", "Scrap"), "spring": ("สปริง", "Spring"), "wire": ("ลวดทองแดง", "Copper wire"),
 "gunpowder": ("ดินปืน", "Gunpowder"), "cloth": ("ผ้า", "Cloth"), "chemical": ("สารเคมี", "Chemicals"),
 "pipe": ("ท่อเหล็ก", "Steel pipe"), "circuit": ("แผงวงจร", "Circuit board"), "magnet": ("แกนแม่เหล็ก", "Magnet core"),
 "speaker": ("ลำโพงเก่า", "Old speaker"), "ammo_pistol": ("กระสุนปืนพก", "Pistol rounds"),
 "ammo_shell": ("กระสุนลูกซอง", "Shotgun shells"), "ammo_bolt": ("ลูกดอกหน้าไม้", "Crossbow bolts"),
 "bandage": ("ผ้าพันแผล", "Bandage"), "medkit": ("ชุดปฐมพยาบาล", "Medkit"), "stim": ("ยากระตุ้น", "Stimulant"),
 "battery": ("แบตเตอรี่", "Battery"), "medsupply": ("กล่องเวชภัณฑ์", "Medical supply box"),
 "receiver_part": ("ชิ้นส่วนเครื่องรับสัญญาณ", "Receiver part"), "keycard": ("คีย์การ์ด", "Keycard"),
 "blueprint_shotgun": ("แบบแปลนปืนลูกซอง", "Shotgun blueprint"), "blueprint_crossbow": ("แบบแปลนหน้าไม้", "Crossbow blueprint"),
 "blueprint_silencer": ("แบบแปลนท่อเก็บเสียง", "Silencer blueprint"),
 "tape_1": ("เทปที่ 1 คำเตือน", "Tape 1, the warning"), "tape_2": ("เทปที่ 2 ห้องพักพยาบาล", "Tape 2, the nurses' room"),
 "tape_3": ("เทปที่ 3 ชั้นใต้ดิน", "Tape 3, the basement"), "tape_4": ("เทปที่ 4 คำสั่ง", "Tape 4, the order"),
 "amulet_old": ("ตะกรุดโบราณ", "Old amulet"),
 "ammo_rifle": ("กระสุนไรเฟิล", "Rifle rounds"), "relay": ("รีเลย์สัญญาณราง", "Signal relay"), "fuse": ("ฟิวส์ใหญ่", "Heavy fuse"),
 "lure": ("ลำโพงล่อ", "Lure speaker"), "sound_bomb": ("ระเบิดเสียง", "Sound bomb"),
 "blueprint_rifle": ("แบบแปลนปืนไรเฟิล", "Rifle blueprint"), "blueprint_smg": ("แบบแปลนปืนกล", "Submachine gun blueprint"),
 "tape_5": ("เทปที่ 5 ประกาศสถานี", "Tape 5, the station announcement"), "tape_6": ("เทปที่ 6 คนงานอุโมงค์", "Tape 6, the tunnel workers"),
 "tape_7": ("เทปที่ 7 คนขับรถไฟ", "Tape 7, the driver"), "tape_8": ("เทปที่ 8 สายใต้น้ำ", "Tape 8, the underwater line"),
 "fuel": ("น้ำมันเชื้อเพลิง", "Fuel"), "boat_part": ("ชิ้นส่วนเรือ", "Boat part"), "house_key": ("กุญแจบ้านยายจันทร์", "Grandma Chan's house key"),
 "holy_water": ("น้ำมนต์", "Holy water"), "saisin": ("สายสิญจน์", "Sacred thread"), "blueprint_flamethrower": ("แบบแปลนเครื่องพ่นไฟ", "Flamethrower blueprint"),
 "pha_yant": ("ผ้ายันต์นางคลอง", "Nang Khlong's yantra cloth"),
 "cell": ("เซลล์พลังงาน", "Power cells"), "control_board": ("แผงวงจรควบคุม", "Control board"), "factory_key": ("กุญแจห้องเย็น", "Cold store key"),
 "blueprint_arcgun": ("แบบแปลนปืนช็อต", "Arc gun blueprint"), "shock_mine": ("ทุ่นระเบิดไฟฟ้า", "Shock mine"), "som_coin": ("เหรียญปู่โสม", "Pu Som's coin"),
 "studio_key": ("กุญแจห้องควบคุมหลัก", "Master control key"), "blueprint_sonic": ("แบบแปลนปืนคลื่นเสียง", "Sonic gun blueprint"),
 "tape_17": ("เทปที่ 17 ผู้ฟัง", "Tape 17, the listener"), "tape_18": ("เทปที่ 18 ต่าย", "Tape 18, Tai"),
 "tape_19": ("เทปที่ 19 วิศวกรหอ", "Tape 19, the tower engineer"), "tape_20": ("เทปที่ 20 ประธาน", "Tape 20, the chairman"),
 "tape_13": ("เทปที่ 13 หัวหน้ากะ", "Tape 13, the shift leader"), "tape_14": ("เทปที่ 14 สาวโรงทอ", "Tape 14, the mill girl"),
 "tape_15": ("เทปที่ 15 วิศวกรโรงไฟฟ้า", "Tape 15, the plant engineer"), "tape_16": ("เทปที่ 16 คณะกรรมการ", "Tape 16, the committee"),
 "tape_9": ("เทปที่ 9 หลวงตา", "Tape 9, the old monk"), "tape_10": ("เทปที่ 10 แม่ค้า", "Tape 10, the vendor"),
 "tape_11": ("เทปที่ 11 ประตูน้ำ", "Tape 11, the lock keeper"), "tape_12": ("เทปที่ 12 สถานีทวนสัญญาณ", "Tape 12, the repeater station"), "lost_bag": ("ถุงของคุณ", "Your bag"),
}
for k, (th, en) in items.items(): t("item." + k, th, en)
t("item.lostBag", "ถุงของคุณที่ตกไว้", "your lost bag")
t("item.none", "ไม่มีของชิ้นนี้", "You don't have that")
t("item.cantUse", "ใช้ของชิ้นนี้ตอนนี้ไม่ได้", "You can't use that here")

t("tape_1.text", "เสียงผู้ชายพูดเร็ว. วันที่สิบสาม ผมเป็นช่างเทคนิคหอกระจายเสียง. พวกเขาสั่งให้ทดสอบความถี่ใหม่คืนนี้ ตอนเที่ยงคืน. ผมถามว่าทดสอบอะไร ไม่มีใครตอบ. ถ้าใครได้ฟังเทปนี้ อย่าเปิดวิทยุคืนนั้น",
  "A man speaking fast. The thirteenth. I'm a technician at the broadcast tower. They told us to test a new frequency tonight, at midnight. I asked what for. Nobody answered. If anyone hears this, don't turn on a radio that night")
t("tape_2.text", "เสียงพยาบาลกระซิบ. คนไข้ที่ได้ยินสัญญาณเต็มๆ ตาของเขา หายไป. แต่เขายังได้ยิน ได้ยินทุกอย่าง. หัวหน้าพยาบาลไม่ยอมทิ้งห้องผ่าตัด เธอบอกว่าคนไข้ยังต้องการเธอ",
  "A nurse whispering. The patients who heard the signal in full, their eyes, they're gone. But they still hear. They hear everything. The head nurse won't leave the operating theatre. She says the patients still need her")
t("tape_3.text", "เสียงชายแก่. ศพในห้องเก็บศพหายไปทีละศพ มีเสียงเคี้ยวทุกคืน. คนแถวนี้รู้ว่ามันคืออะไร ปอบ. สัญญาณไม่ได้แค่ทำให้คนกลวง มันปลุกของเก่าในเมืองนี้ขึ้นมาด้วย",
  "An old man. The bodies in the morgue go missing one by one, and every night there is chewing. People round here know what it is. A pob. The signal didn't just hollow people out. It woke the old things in this city too")
t("tape_4.text", "เสียงทางการอ่านเรียบๆ. การทดสอบความถี่ผ่านตามแผน. พื้นที่นำร่องโรงพยาบาลยืนยันผล. ขั้นต่อไป กระจายสัญญาณเต็มกำลังจากหอกลาง. ลงนาม. แล้วเสียงก็ขาดหายไป",
  "A flat official voice. The frequency test went to plan. The hospital pilot area confirms the result. Next step: full-power broadcast from the central tower. Signed. Then the tape cuts out")
t("tape_5.text", "เสียงประกาศสถานี. ขอความกรุณาผู้โดยสารทุกท่าน อยู่ใต้ดินต่อไป อย่าขึ้นไปบนถนน. สัญญาณไม่สามารถลงมาถึงใต้ดินได้. ซ้ำ อยู่ใต้ดินต่อไป. แล้วลำโพงทุกตัวในสถานีก็เริ่มส่งเสียงหวีดเดียวกัน",
  "A station announcement. All passengers, please remain underground. Do not go up to the street. The signal cannot reach below ground. Repeat, remain underground. Then every speaker in the station starts to whistle the same note")
t("tape_6.text", "เสียงหัวหน้าคนงานแหบๆ. อุโมงค์ถล่มตอนสร้าง มีคนงานติดอยู่สิบเจ็ดคน ไม่มีใครได้ทำบุญให้ บริษัทบอกให้เทคอนกรีตทับ. ตายโหงแบบนั้น วิญญาณไม่ไปไหน. คืนสัญญาณ ผมได้ยินพวกเขาเรียกชื่อผม",
  "A hoarse foreman. The tunnel caved in while we built it. Seventeen men were trapped and no one ever made merit for them; the company told us to pour concrete over them. Die like that and the spirit stays. The night of the signal I heard them calling my name")
t("tape_7.text", "เสียงคนขับรถไฟ. ผมลุงเปี๊ยก ขับขบวนนี้มายี่สิบปี. คนบนรถผมยังอยู่ครบ ผมไม่ทิ้งพวกเขา. หูผมอื้อ เสียงหวีดไม่หยุด. ตัวผมหนักขึ้นทุกวัน แต่ผมจะขับต่อ ผมจะขับไปเรื่อยๆ",
  "A train driver. I'm Piak, I've driven this line twenty years. My passengers are all still aboard and I won't leave them. My ears ring; the whistle won't stop. I get heavier every day, but I'll keep driving. I'll keep on driving")
t("tape_8.text", "เสียงทางการ. ระยะที่สองเริ่มได้. สัญญาณจะส่งผ่านสายเคเบิลใต้น้ำตามคลองใหญ่ เพื่อครอบคลุมพื้นที่ที่คลื่นวิทยุเข้าไม่ถึง. สถานีทวนสัญญาณตั้งอยู่ใต้ตลาดน้ำ. ลงนาม คณะกรรมการกระจายเสียง",
  "An official voice. Phase two may begin. The signal will be carried by the underwater cable along the great canal, to cover areas radio cannot reach. The repeater station sits beneath the floating market. Signed, the Broadcasting Committee")
t("tape_9.text", "เสียงหลวงตาสวดแผ่วๆ แล้วพูด. คลองนี้มีคนจมมามาก พรายไม่เคยหายไปไหน เมื่อก่อนมันแค่รอ. ตั้งแต่คืนนั้นมันขึ้นมาจับคนบนตลิ่ง. ใครจะลงน้ำ ให้พกน้ำมนต์ไปด้วย",
  "An old monk chanting softly, then speaking. Many have drowned in this canal; the prai never left. They used to wait. Since that night they come up and take people from the bank. Whoever goes into the water, take holy water with you")
t("tape_10.text", "เสียงแม่ค้าพูดเร็ว. ยายจันทร์ขังตัวเองในบ้าน เพราะได้ยินเสียงลูกสาวเรียกจากข้างนอกทุกคืน. ลูกสาวยายตายไปตั้งแต่ปีที่แล้ว. ถ้าได้ยินใครเรียกช่วยด้วย อย่าเพิ่งเข้าไป ฟังให้ดีก่อน",
  "A market vendor talking fast. Grandma Chan locked herself in her house, because every night she hears her daughter calling from outside. Her daughter died last year. If you hear someone calling for help, don't rush in. Listen first")
t("tape_11.text", "เสียงคนเฝ้าประตูน้ำ. กระสือลอยมาตามแสงไฟทุกคืน ได้ยินมันหัวเราะเหนือหัว. ผมปิดประตูน้ำไม่ได้ ต้องหมุนกว้านให้ครบ. ถ้าประตูปิด น้ำในแอ่งจะลด แล้วจะเห็นสายเคเบิลใต้น้ำ",
  "A lock keeper. The krasue drift in toward the lights every night; you hear them laughing over your head. I can't close the lock: the winch has to be wound all the way. Close it and the basin drains enough to show the underwater cable")
t("tape_12.text", "เสียงทางการ. สถานีทวนสัญญาณใต้ตลาดน้ำทำงานปกติ. มีรายงานว่าสิ่งที่อยู่ในแอ่งน้ำวนปกป้องสายเคเบิล. ไม่ต้องดำเนินการ. ระยะที่สาม เชื่อมนิคมอุตสาหกรรมเข้ากับหอกลาง. ลงนาม คณะกรรมการกระจายเสียง",
  "An official voice. The repeater station beneath the floating market is working normally. Reports say something in the whirlpool basin guards the cable. No action required. Phase three: connect the industrial estate to the central tower. Signed, the Broadcasting Committee")

# ---------------------------------------------------------------- pickups and gear
t("pickup.item", "เก็บ{0}", "Picked up {0}")
t("pickup.items", "เก็บ{0} {1}", "Picked up {0}, {1}")
t("pickup.none", "ไม่มีของใกล้ตัว", "Nothing within reach")
t("pickup.tooHeavy", "กระเป๋าหนักเกินไป เก็บ{0}ไม่ได้", "Your bag is too heavy for {0}")
t("pickup.tapeHint", "ฟังได้ที่ครูวิทย์เมื่อกลับถึงศูนย์", "Listen to it with Teacher Wit back at the shelter")
t("pickup.blueprintHint", "เอาไปให้ช่างต้นสร้างให้", "Take it to Ton the mechanic")
t("pickup.charmHint", "ลดความเสียหายจากผีลงสามสิบเปอร์เซ็นต์", "Ghosts hurt you thirty percent less")
t("pickup.legendary", "ของระดับตำนาน", "Legendary")
t("bag.recovered", "เก็บถุงของคุณคืนมาแล้ว", "You got your bag back")
t("ammo.none", "ไม่มีกระสุนสำรอง", "No spare ammo")
t("reload.full", "แม็กเต็มแล้ว", "Magazine full")
t("battery.empty", "แบตเตอรี่หมด ใช้โซนาร์ไม่ได้", "Battery empty, no sonar")
t("battery.swapped", "เปลี่ยนแบตเตอรี่ เหลือ {0} เปอร์เซ็นต์", "New battery, {0} percent")
t("battery.full", "แบตเตอรี่เต็มอยู่แล้ว", "Battery already full")
t("medkit.none", "ไม่มีของรักษา", "Nothing to heal with")
t("medkit.full", "เลือดเต็มแล้ว", "Health is full")
t("medkit.used", "รักษาแล้ว เลือด {0}", "Healed, health {0}")
t("stim.start", "ยากระตุ้นออกฤทธิ์ {0} วินาที", "Stimulant for {0} seconds")
t("stim.end", "ยากระตุ้นหมดฤทธิ์", "Stimulant wore off")
t("face.none", "ไม่มีศัตรูในระยะ", "No enemy in range")
t("face.done", "หันไปหา{0} {1} เมตร", "Facing {0}, {1} metres")
t("door.locked", "ประตูล็อก ต้องใช้คีย์การ์ด", "Locked. You need a keycard")
t("door.unlocked", "ใช้คีย์การ์ดเปิดประตูแล้ว", "The keycard opens the door")
t("door.open", "ประตูเปิด", "open door")
t("door.closed", "ประตูปิด", "closed door")
t("door.lockedState", "ประตูล็อก", "locked door")
t("beacon.on", "เปิดบีคอนนำทาง", "Guide beacon on")
t("beacon.off", "ปิดบีคอนนำทาง", "Guide beacon off")

# ---------------------------------------------------------------- radar, status, position
t("radar.enemyCount", "ศัตรู {0} ตัว", "{0} enemies")
t("radar.enemy", "{0} {1} {2} เมตร {3}", "{0} {1} {2} metres {3}")
t("radar.behindWall", "หลังกำแพง", "behind a wall")
t("radar.item", "{0} {1} {2} เมตร", "{0} {1} {2} metres")
t("radar.nothing", "ไม่มีอะไรใกล้ตัว", "Nothing nearby")
t("radar.presence", "มีบางอย่างเคลื่อนไหวอยู่ใกล้ๆ แต่เรดาร์จับไม่ได้ ฟังให้ดี", "Something is moving nearby that the radar can't place. Listen")
t("radar.survivor", "ลุงชม {0} {1} เมตร", "Uncle Chom {0} {1} metres")
t("radar.survivorFollowing", "ลุงชมเดินตามอยู่ {0} {1} เมตร", "Uncle Chom following, {0} {1} metres")
t("radar.generator", "เครื่องปั่นไฟ {0} {1} เมตร", "Generator {0} {1} metres")
t("radar.door", "{0} {1} {2} เมตร", "{0} {1} {2} metres")
t("radar.exit", "จุดอพยพ {0} {1} เมตร", "Exit {0} {1} metres")
t("position", "ตำแหน่ง {0} {1}. หัน{2}. พื้น{3}", "Position {0} {1}. Facing {2}. Floor: {3}")
t("status", "เลือด {0}. {1}. แบตเตอรี่ {2}. ชุดปฐมพยาบาล {3}. ผ้าพันแผล {4}. {5}", "Health {0}. {1}. Battery {2}. Medkits {3}. Bandages {4}. {5}")
t("status.gun", "{0} {1} นัดในแม็ก {2} นัดสำรอง", "{0}, {1} in magazine, {2} spare")
t("status.wave", "คลื่นที่ {0} เหลือศัตรู {1} ตัว", "Wave {0}, {1} enemies left")
t("status.break", "รอคลื่นที่ {0}", "Waiting for wave {0}")
t("status.weight", "กระเป๋า {0} จาก {1} กิโลกรัม", "Bag {0} of {1} kilograms")
for k, th, en in [("floor","กระเบื้อง","tiles"),("wood","ไม้","wood"),("water","น้ำขัง","water"),("glass","เศษแก้ว","broken glass"),("metal","ตะแกรงเหล็ก","metal grate"),("wall","กำแพง","wall"),("door","ประตู","door"),("lockeddoor","ประตูล็อก","locked door")]:
    t("tile." + k, th, en)
for k, th, en in [("front","ด้านหน้า","ahead"),("frontRight","หน้าขวา","front right"),("right","ด้านขวา","right"),("backRight","หลังขวา","back right"),("back","ด้านหลัง","behind"),("backLeft","หลังซ้าย","back left"),("left","ด้านซ้าย","left"),("frontLeft","หน้าซ้าย","front left")]:
    t("dir." + k, th, en)
for k, th, en in [("n","ทิศเหนือ","north"),("ne","ทิศตะวันออกเฉียงเหนือ","north east"),("e","ทิศตะวันออก","east"),("se","ทิศตะวันออกเฉียงใต้","south east"),("s","ทิศใต้","south"),("sw","ทิศตะวันตกเฉียงใต้","south west"),("w","ทิศตะวันตก","west"),("nw","ทิศตะวันตกเฉียงเหนือ","north west")]:
    t("compass." + k, th, en)

# ---------------------------------------------------------------- boss
t("boss.intro", "เสียงล้อรถเข็นหยุดลง. พยาบาลเงาตื่นแล้ว", "The cart wheels stop. The Shadow Nurse is awake")
t("boss.stunned", "มันชนกำแพง มึนอยู่ ยิงเลย", "She hit the wall. She's stunned, shoot now")
t("boss.cartLeft", "มันทิ้งรถเข็น ฟังเสียงกระซิบ", "She left the cart. Listen for the whisper")
t("boss.summon", "พยาบาลเงากรีดร้อง พวกกลวงกำลังมา", "The Shadow Nurse screams. The Hollow are coming")
t("boss.summon2", "มีบางอย่างหิวโหยตอบเสียงเรียกของมัน ปอบมาแล้ว", "Something hungry answers her call. A pob is coming")
t("boss.spoils", "คุณเก็บของที่มันทิ้งไว้ {0}. ตะกรุดโบราณลดความเสียหายจากผีลงสามสิบเปอร์เซ็นต์", "You take what she left behind: {0}. The old amulet makes ghosts hurt you thirty percent less")
t("boss.dead", "พยาบาลเงาสลายไปพร้อมเสียงล้อรถเข็นครั้งสุดท้าย", "The Shadow Nurse fades with one last turn of the wheels")

# ---------------------------------------------------------------- missions
t("mission.start", "{0}", "{0}")
t("mission.failed", "คุณล้มลง. ภารกิจล้มเหลว. ของที่เก็บได้รอบนี้ตกอยู่ที่นี่ กลับมาเก็บได้รอบหน้า. กด Enter", "You fall. Mission failed. What you picked up this run stays here; come back for it next time. Press Enter")
t("mission.scavengeDone", "กลับถึงจุดอพยพ. ออกจากพื้นที่แล้ว. กด Enter", "Back at the exit. You got out. Press Enter")
t("m1.title", "ภารกิจที่ 1 ห้องฉุกเฉิน", "Mission 1, the emergency room")
t("m1.briefing", "ครูวิทย์. ห้องฉุกเฉินอยู่ชั้นล่างของโรงพยาบาล. เก็บกล่องเวชภัณฑ์สามกล่อง กล่องมีเสียงสัญญาณดังเป็นจังหวะให้ตามไป. บีคอนนำทางจะดังจากเป้าหมายต่อไป กด B เปิดปิดได้ กด J ฟังเป้าหมาย. เก็บของด้วย E. เดินชนประตูเพื่อเปิด. ครบแล้วกลับมาที่จุดอพยพตรงจุดเริ่มต้น",
  "Teacher Wit. The emergency room is on the hospital's ground floor. Bring back three medical supply boxes; each one pings so you can follow it. The guide beacon sounds from your next target; B turns it on and off, J repeats the objective. E picks things up. Walk into a door to open it. Then come back to the exit where you started")
t("m1.complete", "ได้เวชภัณฑ์ครบแล้ว. หมอนิดจะดีใจมาก. กด Enter", "You have all the supplies. Doctor Nid will be so glad. Press Enter")
t("m2.title", "ภารกิจที่ 2 ตึกผู้ป่วยใน", "Mission 2, the inpatient ward")
t("m2.briefing", "ครูวิทย์. ลุงชมภารโรงติดอยู่ในห้องที่ล็อกด้วยคีย์การ์ด สุดทางเดินฝั่งตะวันออกเฉียงใต้. คีย์การ์ดน่าจะอยู่ในห้องฝั่งตะวันตกเฉียงใต้. เดินชนประตูล็อกเพื่อใช้คีย์การ์ด แล้วกด E ข้างลุงชมให้เขาเดินตาม. ระวังตัวกรีดร้อง ถ้ามันร้อง ทุกตัวในโซนจะแห่มา ฆ่ามันให้เร็ว",
  "Teacher Wit. Uncle Chom the janitor is stuck in a keycard room at the far south east of the corridor. The keycard should be in the south west rooms. Walk into the locked door to use it, then press E next to Chom so he follows you. Watch out for screamers: when one cries, everything nearby comes. Kill them fast")
t("m2.complete", "ลุงชมปลอดภัยแล้ว. กด Enter", "Uncle Chom is safe. Press Enter")
t("m3.title", "ภารกิจที่ 3 ชั้นใต้ดิน", "Mission 3, the basement")
t("m3.briefing", "ครูวิทย์. เก็บชิ้นส่วนเครื่องรับสัญญาณสามชิ้น แล้วไปห้องเครื่องปั่นไฟตรงกลาง กด E เพื่อเปิดเครื่อง. เสียงเครื่องจะเรียกพวกมันมา ยันไว้หกสิบวินาที. ระวังตัวคลานที่นอนนิ่งในมุมมืด เสียงมันมาจากพื้น. และปอบ ถ้าได้ยินเสียงเคี้ยว มันกำลังกินศพ นั่นคือโอกาสแทงจากด้านหลัง",
  "Teacher Wit. Collect three receiver parts, then go to the generator room in the middle and press E to start it. The noise will draw them in; hold out for sixty seconds. Watch for crawlers lying still in dark corners; their sounds come from the floor. And the pob: if you hear chewing, it is eating a body. That is your chance to stab it from behind")
t("m3.complete", "เครื่องรับสัญญาณทำงานแล้ว ครูวิทย์กำลังฟัง. กด Enter", "The receiver works. Teacher Wit is listening. Press Enter")
t("m4.title", "ภารกิจที่ 4 ห้องผ่าตัด", "Mission 4, the operating theatre")
t("m4.briefing", "ครูวิทย์. พยาบาลเงาอยู่ในโถงผ่าตัดใหญ่ทางตะวันออก. เรดาร์จับมันไม่ได้ ฟังเสียงล้อรถเข็นที่มันลาก. เมื่อรถเข็นสั่นถี่ขึ้น มันกำลังจะพุ่ง ก้าวหลบด้านข้างด้วย Alt กับลูกศร. ตอนมันเคลื่อนที่ กระสุนทำอะไรมันได้น้อย. แต่ถ้ามันพุ่งชนกำแพงหรือเสา มันจะมึนสามวินาที รับความเสียหายสองเท่า. ยิงตอนนั้น",
  "Teacher Wit. The Shadow Nurse is in the big operating hall to the east. The radar can't see her; listen for the cart she drags. When the cart rattles faster she is about to charge: step aside with Alt and an arrow. Bullets barely hurt her while she moves, but if she charges into a wall or pillar she is stunned for three seconds and takes double damage. Shoot then")
t("m4.complete", "พยาบาลเงาสลายไปแล้ว. บทที่ 1 จบ. กด Enter", "The Shadow Nurse is gone. Chapter 1 complete. Press Enter")
t("stage.m1.collect", "เก็บกล่องเวชภัณฑ์ ได้ {0} จาก {1} กล่อง", "Collect medical supply boxes, {0} of {1}")
t("stage.extract", "กลับไปที่จุดอพยพ", "Go back to the exit")
t("stage.m2.rescue", "หาลุงชมในห้องที่ล็อกอยู่ ต้องมีคีย์การ์ด", "Find Uncle Chom in the locked room. You need the keycard")
t("stage.m2.extract", "พาลุงชมกลับไปที่จุดอพยพ", "Lead Uncle Chom back to the exit")
t("stage.m3.collect", "เก็บชิ้นส่วนเครื่องรับสัญญาณ ได้ {0} จาก {1} ชิ้น", "Collect receiver parts, {0} of {1}")
t("stage.m3.defend", "ไปที่เครื่องปั่นไฟ แล้วกด E เพื่อเปิด", "Go to the generator and press E to start it")
t("stage.m4.boss", "ปราบพยาบาลเงาในโถงผ่าตัด", "Defeat the Shadow Nurse in the operating hall")
t("stage.scavenge", "หาของ แล้วกลับไปที่จุดอพยพเมื่อพร้อม", "Scavenge, then return to the exit when you're ready")
t("objective.progress", "ได้ {0} จาก {1}", "{0} of {1}")
t("objective.done", "ทำภารกิจครบแล้ว", "All objectives done")
t("objective.defending", "ยันไว้อีก {0} วินาที", "Hold for {0} more seconds")
t("objective.where", "{0} {1} เมตร", "{0} {1} metres")
t("extract.waitSurvivor", "รอลุงชมก่อน เขายังตามมาไม่ถึง", "Wait for Uncle Chom, he hasn't caught up")
t("survivor.found", "ลุงชม: หนูมาช่วยลุงเหรอ ขอบใจมาก ลุงจะเดินตามหลังไป อย่าทิ้งลุงไว้นะ", "Uncle Chom: You came for me? Thank you. I'll stay right behind you. Don't leave me")
t("survivor.wait", "ลุงชม: รอด้วย ลุงตามไม่ทัน", "Uncle Chom: Wait for me, I can't keep up")
t("generator.start", "เครื่องปั่นไฟติดแล้ว เสียงดังมาก พวกมันกำลังมา ยันไว้ {0} วินาที", "The generator roars to life. They are coming. Hold for {0} seconds")
t("generator.left", "อีก {0} วินาที", "{0} seconds left")
t("generator.done", "เครื่องปั่นไฟทำงานเต็มที่แล้ว ครูวิทย์รับสัญญาณได้", "The generator is running steady. Teacher Wit has a signal")

# ---------------------------------------------------------------- shelter (hub)
t("hub.title", "ศูนย์พักพิง", "The shelter")
t("hub.welcome", "ศูนย์พักพิง สถานีวิทยุบนดาดฟ้า. เศษโลหะ {0}. กระเป๋า {1} จาก {2} กิโลกรัม", "The shelter, the rooftop radio station. Scrap {0}. Bag {1} of {2} kilograms")
t("hub.menu.mission", "ออกภารกิจ", "Go on a mission")
t("hub.menu.red", "ป้าแดง พ่อค้า", "Auntie Daeng, the trader")
t("hub.menu.ton", "ช่างต้น ช่างซ่อม", "Ton, the mechanic")
t("hub.menu.nid", "หมอนิด", "Doctor Nid")
t("hub.menu.wit", "ครูวิทย์ ผู้ประกาศวิทยุ", "Teacher Wit, the radio host")
t("hub.menu.locker", "ตู้เก็บของ และกระเป๋า", "Locker and bag")
t("hub.menu.status", "สถานะและอาวุธของคุณ", "Your status and weapons")
t("hub.menu.save", "บันทึกและกลับเมนูหลัก", "Save and return to the main menu")
t("hub.talk", "คุย", "Talk")
t("hub.buy", "ซื้อของ", "Buy")
t("hub.sell", "ขายของ", "Sell")
t("hub.craft", "สร้างและผลิต", "Build and make")
t("hub.upgrade", "อัปเกรดอาวุธ", "Upgrade weapons")
t("hub.medicine", "ทำยา", "Make medicine")
t("hub.tapes", "ฟังเทปบันทึกเสียง", "Listen to tapes")
t("hub.noTapes", "ยังไม่มีเทป", "No tapes yet")
t("hub.amount", "{0} {1}", "{0} {1}")
t("hub.recipeItem", "{0} {1} ชิ้น. ใช้ {2}", "{0}, {1}. Costs {2}")
t("hub.recipeWeapon", "{0}. ใช้ {1}", "{0}. Costs {1}")
t("hub.recipeMod", "{0} สำหรับ{1}. ใช้ {2}", "{0} for the {1}. Costs {2}")
t("hub.short", "ของไม่พอ", "not enough")
t("hub.sellItem", "{0}, มี {1}, ชิ้นละ {2} เศษโลหะ", "{0}, have {1}, {2} scrap each")
t("hub.sellOne", "ขาย 1 ชิ้น", "Sell one")
t("hub.sellAll", "ขายทั้งหมด", "Sell all")
t("hub.upgradeItem", "{0} ระดับ {1}. อัปเกรดใช้ {2}", "{0} level {1}. Upgrade costs {2}")
t("hub.upgradeMax", "{0} ระดับสูงสุดแล้ว", "{0} is at the top level")
t("hub.weaponInfo", "{0} ระดับ {1}. ความแรง {2}. แม็ก {3}. บรรจุ {4} วินาที. ได้ยินไกล {5} เมตร. {6}", "{0} level {1}. Damage {2}. Magazine {3}. Reload {4} seconds. Heard {5} metres away. {6}")
t("hub.mods", "ติดตั้ง {0}", "Fitted: {0}")
t("hub.noMods", "", "")
t("hub.statusText", "ภารกิจที่ผ่าน {0} จาก {1}. ฆ่าศัตรู {2} ตัว. ตาย {3} ครั้ง. เศษโลหะ {4}. ตะกรุด {5}", "Missions done {0} of {1}. Kills {2}. Deaths {3}. Scrap {4}. Amulet: {5}")
t("hub.charmNone", "ยังไม่มี", "none yet")
t("hub.lockerBackpack", "ในกระเป๋า, {0} จาก {1} กิโลกรัม", "In your bag, {0} of {1} kilograms")
t("hub.lockerStash", "ในตู้เก็บของ", "In the locker")
t("hub.lockerItem", "{0} {1}", "{0}, {1}")
t("hub.take1", "หยิบใส่กระเป๋า 1 ชิ้น", "Take one")
t("hub.takeAll", "หยิบใส่กระเป๋าเท่าที่ใส่ได้", "Take as many as fit")
t("hub.put1", "เก็บเข้าตู้ 1 ชิ้น", "Store one")
t("hub.putAll", "เก็บเข้าตู้ทั้งหมด", "Store all")
t("hub.depositLoot", "เก็บวัตถุดิบทั้งหมดเข้าตู้", "Store all materials")
t("hub.missionStory", "ภารกิจหลัก. {0}", "Story. {0}")
t("hub.missionReplay", "เล่นซ้ำเพื่อหาของ. {0}", "Scavenge run. {0}")
t("hub.missionBag", "ถุงของคุณตกอยู่ที่นี่", "your lost bag is here")
t("hub.go", "ออกเดินทาง", "Set off")
t("hub.briefAgain", "ฟังคำสั่งอีกครั้ง", "Hear the briefing again")
t("hub.chapterDone", "ภารกิจที่มีตอนนี้จบครบแล้ว. บทที่ 4 นิคมอุตสาหกรรม จะมาในเฟสถัดไป. คุณยังเล่นซ้ำเพื่อหาของและอัปเกรดอาวุธได้", "You have finished every mission there is for now. Chapter 4, the industrial estate, arrives in a later phase. You can still go on scavenge runs and upgrade your weapons")
t("hub.saved", "บันทึกแล้ว", "Saved")
# results from Core.Hub
t("hub.nothing", "ไม่มีของ", "Nothing to do")
t("hub.deposited", "เก็บเข้าตู้ {0} ชิ้น", "Stored {0}")
t("hub.withdrew", "หยิบใส่กระเป๋า {0} ชิ้น", "Took {0}")
t("hub.tooHeavy", "กระเป๋าเต็มแล้ว", "Your bag is full")
t("hub.needItem", "ต้องมี{0}ก่อน", "Needs the {0}")
t("hub.needWeapon", "ต้องมี{0}ก่อน", "Needs the {0}")
t("hub.needMission", "ต้องผ่าน{0}ก่อน", "Finish {0} first")
t("hub.cantAfford", "ของไม่พอ", "You can't afford that")
t("hub.owned", "มีแล้ว", "Already have it")
t("hub.gotWeapon", "ได้{0}แล้ว", "You now have the {0}")
t("hub.gotMod", "ติดตั้ง{0}บน{1}แล้ว", "{0} fitted to the {1}")
t("hub.gotItem", "ได้{0} {1} ชิ้น", "Got {0}, {1}")
t("hub.sold", "ขาย {0} ชิ้น {1} ได้เศษโลหะ {2}", "Sold {0} {1} for {2} scrap")
t("hub.maxLevel", "ระดับสูงสุดแล้ว", "Already at the top level")
t("hub.upgraded", "{0} ขึ้นเป็นระดับ {1}", "{0} is now level {1}")
t("hub.reward", "รางวัล {0}", "Reward: {0}")
t("hub.oldBagLost", "ถุงของเก่าที่ตกไว้หายไปแล้ว", "Your older lost bag is gone")
t("hub.bagDropped", "ของที่เก็บได้รอบนี้ตกอยู่ในด่าน", "What you found this run was left behind in the level")
t("hub.newTape", "ได้{0} ฟังได้ที่ครูวิทย์", "New tape: {0}. Listen with Teacher Wit")
t("hub.newCharm", "ได้{0} ติดตัวไว้แล้ว ผีทำร้ายคุณได้น้อยลง", "{0} is yours. Ghosts hurt you less")
t("hub.lootStored", "เก็บวัตถุดิบที่ได้มาเข้าตู้แล้ว", "Your loot is in the locker")

# NPC lines by story progress (0 = no missions done ... 4 = chapter done)
npc = {
 "wit": [
  ("ฟังนะ. หมอนิดต้องการเวชภัณฑ์ด่วน ห้องฉุกเฉินชั้นล่างยังมีกล่องยาเหลืออยู่. ไปเอามาสามกล่อง แล้วกลับมาให้ได้. ใช้หูนำทาง อย่ายิงถ้าไม่จำเป็น เสียงปืนเรียกพวกมัน",
   "Listen. Doctor Nid needs medical supplies badly. The emergency room downstairs still has boxes. Bring three back, and come back alive. Lead with your ears, and don't shoot unless you must; gunfire calls them"),
  ("เทปที่เธอเจอ มีคนรู้เรื่องสัญญาณก่อนคืนนั้น. ลุงชมภารโรงยังติดอยู่ในตึกผู้ป่วยใน เขารู้ทางลงชั้นใต้ดิน. พาเขากลับมา",
   "That tape: someone knew about the signal before that night. Uncle Chom the janitor is still stuck in the inpatient ward, and he knows the way to the basement. Bring him back"),
  ("ลุงชมบอกว่าเครื่องรับสัญญาณของโรงพยาบาลอยู่ชั้นใต้ดิน. ถ้าประกอบได้ เราจะรู้ว่าสัญญาณมาจากไหน. ระวังนะ ข้างล่างมีของที่ไม่ใช่พวกกลวง",
   "Chom says the hospital's receiver is in the basement. If we rebuild it, we can find where the signal comes from. Careful: down there are things that aren't Hollow"),
  ("เครื่องรับจับเสียงได้แล้ว มันมาจากห้องผ่าตัดชั้นบน. มีบางอย่างเฝ้าอยู่ คนเก่าที่นี่เรียกมันว่าพยาบาลเงา. ฟังล้อรถเข็นของมันให้ดี",
   "The receiver picked something up, from the operating theatre upstairs. Something guards it; the old staff call her the Shadow Nurse. Listen for the wheels of her cart"),
  ("เธอทำได้. เทปสุดท้ายยืนยันแล้ว สัญญาณถูกปล่อยโดยตั้งใจ จากหอกระจายเสียงกลางเมือง. ทางต่อไปของเราอยู่ใต้ดิน ในอุโมงค์รถไฟ. พักก่อนเถอะ",
   "You did it. The last tape confirms it: the signal was sent on purpose, from the central broadcast tower. Our way there runs underground, through the subway. Rest now"),
  ('รีเลย์ทั้งสามตัวทำงาน ไฟสัญญาณรางกลับมาแล้ว. แต่มีข่าวร้าย ป้าสาย แม่บ้านรถไฟ ส่งวิทยุมาจากตู้รถไฟปลายอุโมงค์สาย 2 เธอติดอยู่หลังประตูซ่อมบำรุง. ในอุโมงค์นั้นมีผีตายโหง ฟังเสียงโหยหวนให้ดี',
   "All three relays work and the track signals are back. Bad news, though: Auntie Sai, a train cleaner, radioed from a car at the end of the Line 2 tunnel. She's stuck behind a maintenance door. That tunnel has tai hong ghosts. Listen for the wailing"),
  ('ป้าสายบอกว่าทางไปหอกระจายเสียงถูกปิดด้วยประตูกั้นน้ำที่ลานซ่อมบำรุง ต้องมีไฟเลี้ยง. เอาฟิวส์สองตัวไปใส่เครื่องปั่นไฟของวงเลี้ยว แล้วยันไว้จนประตูเปิด',
   'Sai says the way to the tower is shut by a flood gate in the depot, and it needs power. Take two fuses to the turntable generator and hold on until the gate opens'),
  ('ประตูกั้นน้ำเปิดแล้ว. หลังประตูคืออุโมงค์ราชา ป้าสายเล่าว่าลุงเปี๊ยก คนขับรถไฟ ไม่ยอมทิ้งขบวนของเขาตั้งแต่คืนนั้น สิ่งที่อยู่ในนั้นตอนนี้ตัวใหญ่กว่าคน. เมื่อรางสั่น หลบเข้าซอก',
   "The flood gate is open. Behind it is the King's tunnel. Sai says Uncle Piak, the driver, never left his train after that night, and what is in there now is bigger than a man. When the rails rumble, get into a refuge"),
  ('ราชาอุโมงค์ล้มแล้ว. เทปสุดท้ายบอกว่าสัญญาณวิ่งผ่านสายเคเบิลใต้น้ำ ตามคลองใหญ่ไปถึงหอกระจายเสียง. ทางต่อไปคือตลาดน้ำ บทที่ 3. พักก่อน เธอสมควรได้พัก',
   "The Tunnel King is down. The last tape says the signal runs through an underwater cable, along the great canal to the tower. Our way on is the floating market, chapter 3. Rest. You've earned it"),
  ('ได้เรือแล้ว. ต่อไปป้าแดงบอกว่ายายจันทร์ แม่ค้าเก่าในตลาดน้ำ รู้ว่าสายเคเบิลลงน้ำตรงไหน. ยายขังตัวเองในบ้านใต้ถุนสูง กุญแจอยู่ที่สำนักงานตลาด. ระวังเสียงที่เรียกช่วยด้วย บางเสียงไม่ใช่คน',
   "We have a boat. Daeng says Grandma Chan, an old vendor in the floating market, knows where the cable goes into the water. She's locked herself in her stilt house; the key is in the market office. Careful with voices calling for help. Some of them aren't people"),
  ('ยายจันทร์บอกว่าต้องปิดประตูน้ำ น้ำในแอ่งจะลดลงจนเห็นสายเคเบิล. ที่ประตูน้ำมีกว้านต้องหมุนเก้าสิบวินาที กระสือจะมาตามเสียง',
   "Grandma Chan says we must close the canal lock so the basin drains and the cable shows. There's a winch to wind for ninety seconds, and the krasue will come to the noise"),
  ('น้ำลดแล้ว. สายเคเบิลลงไปที่แอ่งน้ำวน มีเรือข้าวเก่าจอดอยู่กลางแอ่ง. สิ่งที่เฝ้าอยู่คือนางคลอง พรายที่เก่าที่สุดในคลองนี้. ฟังเสียงฟองอากาศ มันวนรอบเรือ แล้วจะโผล่ขึ้นฝั่งที่ใกล้เธอที่สุด',
   "The water's down. The cable runs into the whirlpool basin, where an old rice barge is moored in the middle. What guards it is Nang Khlong, the oldest prai in the canal. Listen for the bubbles: she circles the barge and rises on the side nearest you"),
  ('นางคลองสงบแล้ว และสายเคเบิลถูกตัด. เทปสุดท้ายบอกว่าสัญญาณถูกต่อไปที่นิคมอุตสาหกรรม บทที่ 4. เราเข้าใกล้หอกลางทุกที. พักก่อน',
   "Nang Khlong is at peace and the cable is cut. The last tape says the signal was routed through the industrial estate: chapter 4. We're getting closer to the tower. Rest now"),
 ],
 "red": [
  ("มาแล้วเหรอหนู. ป้าแดงรับแลกทุกอย่าง เศษโลหะคือเงินของที่นี่. เอาของมาขาย แล้วซื้อกระสุนไปซะ",
   "There you are, dear. Auntie Daeng trades in everything; scrap is money here. Sell me what you find and buy some bullets"),
  ("ได้ยินว่าในตึกผู้ป่วยในมีตัวที่ร้องเสียงแหลม. ถ้ามันร้อง ทุกตัวจะแห่มา ฆ่ามันก่อนนะหนู. ป้ามีไม้เบสบอลขาย ตีทีเดียวมึน",
   "I hear the ward has ones that shriek. When they cry, the rest come running, so kill them first. I've got a baseball bat for sale; one hit and they're dazed"),
  ("ลุงชมกลับมาแล้ว ป้าดีใจ. ชั้นใต้ดินน้ำท่วม เดินลุยน้ำเสียงดังนะ ระวัง",
   "Chom is back, bless you. The basement is flooded, and wading is loud. Be careful"),
  ("คนเก่าแก่บอกว่าในโรงพยาบาลมีปอบ มันกินศพ. ถ้าได้ยินเสียงเคี้ยว ย่องเข้าไปแทงตอนมันกินอยู่ นั่นแหละโอกาส",
   "The old folks say there's a pob in that hospital, and it eats the dead. If you hear chewing, sneak up and stab it while it eats. That's your chance"),
  ("หนูคือคนที่ปราบพยาบาลเงาได้ ทั้งศูนย์พูดถึงหนูกันหมด. ของในร้านเอาไปใช้ได้ตามสบาย แต่ยังต้องจ่ายนะ",
   "You're the one who beat the Shadow Nurse; the whole shelter is talking. Help yourself to the shop. You still have to pay, mind"),
  ('ได้ยินว่าหนูเจอตัวที่ไม่มีเสียง. ป้าว่าตัวที่เงียบคือตัวที่น่ากลัวที่สุด. ป้ามีกระสุนไรเฟิลขายแล้วนะ ถ้าหนูมีปืน',
   "I hear you met one that makes no sound. The quiet ones scare me most. I sell rifle rounds now, if you've got the gun"),
  ('ผีตายโหงในอุโมงค์ คนตายไม่ดีมันวนอยู่ที่เดิม. ป้าจุดธูปให้หนูทุกคืน. ลำโพงล่อของช่างต้นใช้ได้ดีนะ วางไว้แล้วถอยออกมา',
   "Tai hong ghosts in the tunnels; those who died badly stay where they died. I light incense for you every night. Ton's lure speakers work well: put one down and back away"),
  ('ป้าสายเป็นเพื่อนเก่าป้า ขอบใจที่พาเธอกลับมานะหนู. ฝูงหนูในลานซ่อมกินทุกอย่าง ยิงปืนลูกซองเข้ากลางฝูงเลย',
   'Sai is an old friend of mine. Thank you for bringing her home. The rats in the depot eat everything; put a shotgun blast into the middle of the pack'),
  ('หนูผ่านอุโมงค์มาได้ทั้งสาย. ตลาดน้ำบ้านป้าอยู่แถวนั้น ป้ารู้จักทุกคลอง ถ้าจะไป มาถามป้าก่อนนะ',
   'You made it through every tunnel. My old home is by the floating market and I know every canal. Ask me before you go'),
  ('ตลาดน้ำบ้านป้า ป้าจำทุกคลองได้. พรายมันอยู่ในน้ำ ไม่ขึ้นบก ถ้าไม่จำเป็นอย่าลงน้ำ. ป้ามีน้ำมนต์กับสายสิญจน์ขายแล้ว ป้าไปขอวัดมาเอง',
   "The floating market was my home and I remember every canal. The prai stay in the water and never come on land, so don't wade unless you must. I've got holy water and sacred thread for sale now; I begged them from the temple myself"),
  ('ยายจันทร์เป็นคนเลี้ยงป้าตอนเด็ก ขอบใจที่พายายกลับมานะหนู. เสียงที่เรียกยายทุกคืน ป้าว่าตัวเลียนเสียงนั่นแหละ',
   "Grandma Chan raised me when I was small. Thank you for bringing her home. The voice that called her every night? A mimic, I'd say"),
  ('กระสือกลัวไฟกับน้ำมนต์ ป้าแถมให้ฟรีไม่ได้นะ แต่ลดให้ได้',
   "Krasue fear fire and holy water. I can't give it away free, mind, but I'll give you a discount"),
  ('หนูทำให้คลองบ้านป้าเงียบลงได้. ป้าไม่รู้จะขอบใจยังไง',
   "You made the canals of my home quiet again. I don't know how to thank you"),
 ],
 "ton": [
  ("ผมซ่อมได้ทุกอย่างที่มีลวดกับสปริง. อัปเกรดอาวุธได้ห้าระดับ. ถ้าเจอแบบแปลนอาวุธ เอามาให้ผม ผมสร้างให้",
   "I can fix anything with wire and springs. I upgrade weapons up to level five. Find me a blueprint and I'll build it"),
  ("ตึกผู้ป่วยในเคยมีห้องเก็บของ รปภ. แบบแปลนปืนลูกซองน่าจะอยู่ในห้องฝั่งเหนือ หาดูนะ",
   "The ward had a security store room. The shotgun blueprint should be in one of the north rooms. Have a look"),
  ("ชั้นใต้ดินมีโรงซ่อมเก่า แบบแปลนหน้าไม้อาจยังอยู่. หน้าไม้เงียบมาก เหมาะกับคนที่ฟังเก่งอย่างเธอ",
   "There's an old workshop in the basement; the crossbow blueprint may still be there. A crossbow is nearly silent. Perfect for someone with your ears"),
  ("บอสแบบนั้น ปืนลูกซองตอนมันมึนจะเจ็บที่สุด. ถ้าได้ยินมันชนกำแพง ยิงเลย",
   "Against something like that, a shotgun while she's stunned hurts most. When you hear her hit a wall, fire"),
  ("อาวุธเธอผ่านมาเยอะแล้ว เอามาให้ผมอัปเกรดต่อเถอะ บทหน้าคงหนักกว่านี้",
   "Your weapons have been through a lot. Let me keep upgrading them; what's next will be worse"),
  ('แบบแปลนไรเฟิลจากห้องตำรวจรถไฟ เอามาให้ผม ผมสร้างให้. ยิงไกล แรง ทะลุได้สองตัว แต่ดังมาก. ระเบิดเสียงก็ทำให้ได้แล้วนะ ใช้ดินปืนกับแผงวงจร',
   "The rifle blueprint from the railway police box: bring it and I'll build it. Long range, hard hitting, goes through two, but very loud. I can make sound bombs now too, from gunpowder and a circuit board"),
  ('ปืนกลจากห้องเคเบิล กดยิงค้างไว้ได้เลย ใช้กระสุนปืนพก. เปลืองกระสุนแต่หยุดฝูงหนูได้',
   'The submachine gun from the cable room: just hold the trigger. It takes pistol rounds. It eats ammo, but it stops a rat swarm'),
  ('ยักษ์ตัวนั้นถ้ามันพุ่งชนกำแพง มันจะมึนแล้วรับความเสียหายสองเท่า. ราชาอุโมงค์ก็คงเหมือนกัน แค่ใหญ่กว่า',
   "That giant: if it charges into a wall it's stunned and takes double damage. The Tunnel King will be the same, only bigger"),
  ('เอาปืนมาอัปเกรดเถอะ ตลาดน้ำมีแต่น้ำ ทุกก้าวมีเสียง เธอต้องยิงให้แม่นขึ้น',
   "Bring your guns in for upgrades. The floating market is all water; every step makes noise. You'll need to shoot straighter"),
  ('แบบแปลนเครื่องพ่นไฟน่าจะอยู่ในตลาดน้ำ สำนักงานใหญ่ทางตะวันออกเฉียงใต้. ไฟจะลุกค้างที่พื้น ศัตรูที่มีชีวิตไม่กล้าเดินผ่าน',
   "The flamethrower blueprint should be in the floating market, in the big office in the south east. The fire stays burning on the ground, and living things won't walk through it"),
  ('เครื่องพ่นไฟใช้น้ำมันเชื้อเพลิง หมอนิดกลั่นให้ได้จากสารเคมี. กดค้างไว้ อย่าพ่นใส่ตัวเอง',
   "The flamethrower runs on fuel; Nid can distil it from chemicals. Hold the trigger, and don't burn yourself"),
  ('นางคลองโผล่มาจับคนบนเรือ. ถ้ายิงแรงพอตอนมันกำลังโผล่ มันจะปล่อยแล้วค้างอยู่ตรงนั้น ยิงต่อเลย',
   "Nang Khlong rises to drag people off the barge. Hit her hard enough while she's coming up and she lets go and hangs there. Keep shooting"),
  ('อาวุธเธอผ่านน้ำมาเยอะ ผมจะเช็ดสนิมให้. นิคมอุตสาหกรรมมีแต่เหล็ก เสียงจะก้องไปหมด',
   'Your weapons have been through a lot of water; let me clean off the rust. The industrial estate is all steel. Everything will echo'),
 ],
 "nid": [
  ("ฉันหมอนิด ที่นี่ยาหมดแล้ว. ช่วยเอาเวชภัณฑ์จากห้องฉุกเฉินมาให้ทีนะ. ถ้ามีผ้ากับสารเคมี ฉันทำผ้าพันแผลกับชุดปฐมพยาบาลให้ได้",
   "I'm Doctor Nid, and we're out of medicine. Please bring supplies from the emergency room. Bring me cloth and chemicals and I'll make bandages and medkits"),
  ("ขอบคุณสำหรับยา ช่วยคนได้อีกหลายคนเลย. ยากระตุ้นของฉันทำให้วิ่งเร็วขึ้นชั่วครู่ ใช้ตอนหนี",
   "Thank you for the medicine; it will save lives. My stimulant makes you faster for a short while. Use it to escape"),
  ("ลุงชมขาเจ็บแต่ไม่เป็นไรมาก. เขาบอกว่าได้ยินเสียงเคี้ยวในชั้นใต้ดิน ฉันไม่อยากคิดเลย",
   "Chom hurt his leg but he'll be fine. He says he heard chewing in the basement. I'd rather not think about it"),
  ("ถ้าเธอจะขึ้นไปห้องผ่าตัด พกชุดปฐมพยาบาลไปเยอะๆ ฉันขอร้อง",
   "If you're going up to the operating theatre, take plenty of medkits. Please"),
  ("ตะกรุดที่เธอได้มา ยายฉันเคยบอกว่าตะกรุดโบราณกันผีได้. เก็บไว้ติดตัวนะ",
   "That amulet you brought back: my grandmother said old amulets keep ghosts at bay. Keep it on you"),
  ('ใต้ดินอากาศไม่ดี ถ้าหายใจไม่ออกให้ถอยกลับมาก่อน. ฉันทำยาเพิ่มไว้ให้แล้ว',
   "The air underground is bad. If you can't breathe, come back up. I've made extra medicine for you"),
  ('ป้าสายขาดน้ำ แต่ปลอดภัยแล้ว. เธอบอกว่าในอุโมงค์ได้ยินเสียงคนร้องไห้ทั้งคืน ฉันเชื่อเธอนะ',
   "Sai was dehydrated, but she's safe now. She says she heard people crying in the tunnel all night. I believe her"),
  ('ถ้าจะไปเจอราชาอุโมงค์ พกชุดปฐมพยาบาลไปอย่างน้อยสามชุด. ฉันขอร้องอีกแล้ว',
   "If you're going to face the Tunnel King, take three medkits at least. Yes, I'm begging again"),
  ('เธอกลับมาทุกครั้ง ทั้งที่ไม่ควรจะรอด. พักเถอะ บทต่อไปเราจะไปด้วยกันอีก',
   "You keep coming back when you shouldn't have survived. Rest. Next time we go on together"),
  ('ถ้าโดนพรายจับลงน้ำ อย่าตกใจ ว่ายกลับขึ้นฝั่งให้เร็ว. น้ำในคลองสกปรก ฉันทำผ้าพันแผลเพิ่มให้',
   "If a prai drags you in, don't panic: get back to the bank fast. The canal water is filthy; I've made extra bandages"),
  ('ยายจันทร์ร้องไห้ทั้งคืน แต่ปลอดภัยแล้ว. ฉันกลั่นน้ำมันเชื้อเพลิงจากสารเคมีให้ได้นะ ถ้าเธอมีเครื่องพ่นไฟ',
   "Grandma Chan cried all night, but she's safe. I can distil fuel from chemicals for you, if you have the flamethrower"),
  ('แอ่งน้ำวนลึกมาก ถ้าจะไป พกชุดปฐมพยาบาลไปหลายชุด แล้วอยู่ในวงสายสิญจน์ไว้',
   'The whirlpool basin is deep. If you go, take plenty of medkits, and stay inside the sacred thread'),
  ('สามบทแล้วที่เธอกลับมาได้. ฉันเริ่มเชื่อว่าเราจะชนะ',
   "Three chapters, and you keep coming back. I'm starting to believe we'll win"),
 ],
}
# ---- chapter 4: what they say after missions 13 to 16
npc["wit"] += [
 ("แผงวงจรสามแผงนี้คือแผงควบคุมของเครือข่ายในนิคม. คนงานที่นี่หายไปทั้งกะในคืนเดียว. ในโรงทอผ้ามีคนรอดอยู่คนหนึ่ง ชื่อแก้ว เธอส่งสัญญาณวิทยุมาจากห้องเย็น",
  "These three boards control the estate's network. The whole night shift vanished in one night. Someone survived in the textile mill: Kaew. She's been radioing from the cold store"),
 ("แก้วบอกว่าเห็นคนงานถูกพาไปที่โรงไฟฟ้า แล้วไม่มีใครกลับมา. ถ้าเราเดินกังหันได้ เราจะตัดไฟจากหอกลางได้ชั่วคราว",
  "Kaew says she saw the workers led to the power plant, and none came back. If we can run the turbine, we can cut the central tower's power for a while"),
 ("กังหันหมุนแล้ว แต่ไฟไม่ได้ไปที่เรา มันไหลไปที่ลานหม้อแปลง. คนเฒ่าคนแก่ว่าลานนั้นมีปู่โสมเฝ้า. เสาไฟสี่ต้นเลี้ยงมันอยู่ ตัดให้หมดก่อน",
  "The turbine turns, but the power doesn't come to us; it runs to the transformer yard. The old folk say Pu Som guards that yard. Four pylons feed him. Cut them all first"),
 ("ปู่โสมสงบแล้ว ไฟในนิคมดับหมด. เทปสุดท้ายบอกทางไปหอกระจายเสียงกลาง บทที่ 5 บทสุดท้าย. เราใกล้ความจริงแล้ว พักให้เต็มที่",
  "Pu Som is at rest and the estate has gone dark. The last tape shows the way to the central broadcast tower: chapter 5, the last. We're close to the truth now. Rest well"),
]
npc["red"] += [
 ("นิคมนั่นป้าเคยไปขายข้าวแกงหน้าโรงงานทุกเช้า. คนงานใจดีทุกคน ป้าไม่อยากเชื่อว่าเขาจะเป็นแบบนั้น",
  "I used to sell curry and rice outside those factories every morning. Every worker was kind. I can't believe what became of them"),
 ("แก้วกินข้าวป้าได้สามจานแล้ว. ป้ามีเซลล์พลังงานขายแล้วนะ ถ้าหนูมีปืนช็อต",
  "Kaew has had three plates of my rice already. I sell power cells now, if you have the arc gun"),
 ("ไฟฟ้าดับทั้งนิคม ป้าได้ยินเสียงฮัมจากทางนั้นทุกคืน. ระวังตัวด้วยนะหนู",
  "The whole estate's power is out, but I hear humming from over there every night. Be careful"),
 ("หนูกลับมาได้อีกแล้ว. บทหน้าคือหอกลาง ป้าจะทำกับข้าวรอ",
  "You came back again. Next is the central tower. I'll have food waiting"),
]
npc["ton"] += [
 ("ช่างหมุดย้ำยิงจากไกล. ฟังเสียงแกร๊กแกร๊กตอนมันเล็ง แล้วก้าวหลบด้านข้าง หมุดวิ่งเป็นเส้นตรง. ผมทำทุ่นระเบิดไฟฟ้าให้ได้แล้วด้วย กด N วางไว้ทางที่มันจะเดินมา",
  "Riveters shoot from a distance. Listen for the clack-clack as they aim, then step to the side: a rivet flies straight. I can make shock mines now too. Press N and lay one where they'll walk"),
 ("แบบแปลนปืนช็อตจากห้องช่าง เอามาให้ผม. ไฟฟ้ากระโดดไปหาศัตรูที่อยู่ใกล้กันได้อีกสองตัว ถ้ายืนในน้ำยิ่งกระโดดไกล",
  "The arc gun blueprint from the maintenance shop: bring it here. The arc leaps to two more enemies close together, and further if they stand in water"),
 ("ช่องไอน้ำในโรงไฟฟ้ามีจังหวะ เงียบ ฟู่ แล้วพ่น. ล่อศัตรูไปยืนตรงนั้นตอนมันพ่น สบายเลย",
  "The steam vents in the plant keep a rhythm: quiet, hiss, blast. Lure enemies onto one as it blows. Easy"),
 ("อาวุธเธอผ่านไฟฟ้ามาแล้ว ไม่ไหม้ก็ดีแล้ว. หอกลางคงมีของที่เราไม่เคยเห็น เตรียมให้พร้อม",
  "Your weapons have been through lightning and didn't melt. The central tower will have things we've never seen. Get ready"),
]
npc["nid"] += [
 ("ไอน้ำในโรงงานลวกผิวได้ ถ้าได้ยินเสียงฟู่ดังขึ้นเรื่อยๆ ให้ถอยออกมา. ฉันทำยาเพิ่มไว้ให้",
  "Factory steam scalds. If you hear a hiss getting louder, step back. I've made more medicine"),
 ("แก้วตัวเย็นเฉียบ แต่ปลอดภัยแล้ว. กระหังที่บินอยู่ข้างบน ฟังเสียงหวีดตอนมันดิ่งลงมา แล้วหลบ",
  "Kaew was frozen through, but she's safe. The kahang flying overhead: listen for the whistle as it dives, then get out of the way"),
 ("ปู่โสมถ้ายังมีไฟเลี้ยงอยู่ ยิงยังไงก็ไม่เข้า. ฉันขอร้อง ตัดเสาไฟก่อน แล้วค่อยสู้",
  "While Pu Som has power, nothing you fire will touch him. Please: cut the pylons first, then fight"),
 ("สี่บทแล้ว. ฉันไม่เคยเห็นใครกลับมาบ่อยเท่าเธอ. บทสุดท้ายแล้วนะ",
  "Four chapters. I've never seen anyone come back as often as you. One chapter left"),
]
# ---- chapter 5: what they say after missions 17 to 20
npc["wit"] += [
 ("ลำโพงทั้งลานเงียบแล้ว. ช่างเทคนิคกะดึกของหอ ชื่อต่าย ยังรอดอยู่ในห้องควบคุมหลักบนชั้นสตูดิโอ เขารู้ทางขึ้นยอดหอ",
  "Every speaker in the plaza is silent. The tower's night technician, Tai, is alive in master control on the studio floor. He knows the way to the top"),
 ("ต่ายบอกว่าทางเดียวขึ้นห้องออกอากาศคือลิฟต์ขนของ ต้องเดินเครื่องจากห้องเครื่องลิฟต์ แล้วยันไว้จนลิฟต์ขึ้นถึง. เทปของเขาบอกบางอย่างที่ครูไม่เคยรู้ เรื่องที่เธอรอดมาได้",
  "Tai says the only way up to the broadcast hall is the freight lift: it has to be run from the machine room and held until it reaches the top. His tape says something I never knew, about why you survived"),
 ("ลิฟต์ถึงยอดแล้ว. ข้างบนคือห้องออกอากาศ ผู้ประกาศอยู่ในลำโพงทุกตัว ฟังให้ดี เสียงจริงมาก่อน เสียงสะท้อนตามมาทีหลัง. นี่คือคืนสุดท้าย",
  "The lift is at the top. Up there is the broadcast hall. The Announcer is in every speaker. Listen carefully: the real voice comes first, the echoes after. This is the last night"),
 ("เธอทำได้แล้ว. เมืองเงียบจริงๆ ครั้งแรกตั้งแต่คืนนั้น. ภารกิจทุกภารกิจยังเล่นซ้ำได้ และเอาชีวิตรอดออนไลน์ยังรออยู่ ถ้าเธออยากกลับไป. ขอบคุณที่ฟังครูมาตลอด",
  "You did it. The city is truly quiet for the first time since that night. Every mission can still be played again, and online survival is waiting, if you want to go back. Thank you for listening to me all this way"),
]
npc["red"] += [
 ("ลำโพงพวกนั้นป้าได้ยินมาทุกคืน ป้าปิดหูนอน. ขอบใจนะหนูที่ทำให้มันเงียบ",
  "I've heard those speakers every night; I slept with my hands over my ears. Thank you for shutting them up"),
 ("ต่ายกินเก่งกว่าแก้วอีก. ป้าดีใจที่บ้านเรามีคนเพิ่ม",
  "Tai eats even more than Kaew. I'm glad our home has more people in it"),
 ("ป้าจะห่อข้าวให้ไปกินบนยอดหอ. กลับมาให้ได้นะหนู ป้ารออยู่",
  "I'll pack you rice to eat at the top of the tower. Come back. I'll be waiting"),
 ("ได้ยินไหมหนู นกร้องแล้ว. ป้าทำกับข้าวรอทุกคนเลย วันนี้ไม่ต้องจ่ายสักบาท",
  "Do you hear that? Birds. I've cooked for everyone. Today nobody pays a thing"),
]
npc["ton"] += [
 ("พวกผู้ฟังตาบอดเหมือนเธอ แต่มันฟังเป็นอย่างเดียว. ย่องแล้วมันหาไม่เจอ ลำโพงล่อหลอกมันได้ดีที่สุด",
  "The listeners are blind like you, but listening is all they can do. Sneak and they can't find you. A lure speaker fools them best"),
 ("แบบแปลนปืนคลื่นเสียงจากห้องเก็บของ เอามาให้ผม. ยิงเป็นวงกว้าง โดนได้หลายตัว ทำให้ชะงัก ใช้เซลล์พลังงานเหมือนปืนช็อต กดเลขศูนย์",
  "The sonic gun blueprint from the props store: bring it here. It fires a wide cone, hits several at once and staggers them. It runs on cells like the arc gun. Press zero"),
 ("ผู้ประกาศตัวจริงเป็นแค่เสียง. ยิงได้เฉพาะตอนมันอยู่ในลำโพงตัวนั้น หาตัวที่ดังก่อน",
  "The Announcer is only a voice. You can only hit it while it's in that one speaker. Find the one that sounds first"),
 ("ผมกำลังซ่อมวิทยุให้ทุกบ้าน. ต่อไปนี้ทุกคนจะได้ยินเสียงเรา ไม่ใช่เสียงมัน",
  "I'm fixing a radio for every home. From now on everyone will hear our voice, not that one"),
]
npc["nid"] += [
 ("ผู้ฟังพวกนั้นเคยเป็นคน ฉันเห็นหูฟังติดอยู่ที่หัวพวกเขา. ระวังตัวด้วย",
  "Those listeners were people. I saw the headphones grown into their heads. Be careful"),
 ("เปรตตัวสูงมาก แขนยาว. ได้ยินเสียงหวีดจากข้างบน ถอยออกมาให้ห่าง น้ำมนต์ทำให้มันเซได้",
  "The pret is so tall, with such long arms. When you hear the whistle from above, back away. Holy water makes it reel"),
 ("ฉันเตรียมยาไว้ให้ทั้งกระเป๋า. ไม่ต้องรีบ ขึ้นไปแล้วกลับลงมาให้ได้",
  "I've packed a whole bag of medicine for you. Don't rush. Go up, and come back down"),
 ("คนที่ตื่นขึ้นมาจำอะไรไม่ได้ แต่พวกเขาหายใจได้ กินข้าวได้. ฉันจะดูแลทุกคนเอง",
  "Those who woke remember nothing, but they're breathing, and eating. I'll look after every one of them"),
]
for who, lines in npc.items():
    for i, (th, en) in enumerate(lines): t(f"npc.{who}.{i}", th, en)

# ---------------------------------------------------------------- team play
t("radar.downed", "{0} ล้มอยู่ {1} {2} เมตร", "{0} is down, {1} {2} metres")
t("team.youDowned", "คุณล้มลง เพื่อนต้องมาชุบภายใน {0} วินาที", "You're down. A teammate has {0} seconds to revive you")
t("team.downed", "{0} ล้มลง {1} {2} เมตร ไปกด E ข้างๆ เพื่อชุบ", "{0} is down, {1} {2} metres. Go and press E next to them")
t("team.youBledOut", "คุณเลือดหมด ออกจากภารกิจนี้แล้ว ถ้าทีมทำสำเร็จ คุณยังได้รางวัล", "You bled out and are out of this mission. If the team makes it, you still share the reward")
t("team.bledOut", "{0} เลือดหมด ออกจากภารกิจนี้แล้ว", "{0} bled out and is out of this mission")
t("team.reviving", "กำลังชุบ{0} อยู่ข้างๆ {1} วินาที", "Reviving {0}. Stay close for {1} seconds")
t("team.beingRevived", "{0} กำลังชุบคุณ", "{0} is reviving you")
t("team.reviveStopped", "หยุดชุบ{0}แล้ว", "Stopped reviving {0}")
t("team.youRevived", "{0} ชุบคุณแล้ว ลุกขึ้นได้", "{0} got you back on your feet")
t("team.revived", "{0} ลุกขึ้นมาแล้ว", "{0} is back up")
t("team.left", "{0} ออกจากเกมแล้ว", "{0} left the game")
t("team.pinDropped", "ปักหมุดแล้ว", "Marker dropped")
t("team.pin", "{0} ปักหมุด {1} {2} เมตร", "{0} dropped a marker, {1} {2} metres")
t("team.alone", "ไม่มีเพื่อนร่วมทีม", "No teammates")
t("team.stateOut", "ออกจากภารกิจแล้ว", "out")
t("team.stateDown", "ล้มอยู่ เหลือ {0} วินาที", "down, {0} seconds left")
t("team.stateHp", "เลือด {0}", "health {0}")
t("team.member", "{0} {1} {2} {3} เมตร", "{0}, {1}, {2} {3} metres")
t("team.youAreDown", "คุณล้มอยู่ เหลือ {0} วินาที", "You are down, {0} seconds left")
t("objective.progressBy", "{2} เก็บได้ ทีมมี {0} จาก {1}", "{2} found one. The team has {0} of {1}")
t("extract.waitDowned", "มีเพื่อนล้มอยู่ ต้องชุบก่อนอพยพ", "Someone is down. Revive them before you leave")
t("extract.waitTeam", "รอ {0} มาที่จุดอพยพ", "Waiting for {0} to reach the exit")

# ---------------------------------------------------------------- menus
t("menu.position", "{0}, {1} จาก {2}", "{0}, {1} of {2}")
t("menu.empty", "ไม่มีรายการ", "Empty")
t("menu.back", "กลับ", "Back")
t("menu.main", "เมนูหลัก", "Main menu")
t("menu.continue", "เล่นต่อ", "Continue")
t("menu.newGame", "เริ่มเกมใหม่", "New game")
t("menu.newGameConfirm", "เริ่มเกมใหม่จะลบความคืบหน้าเดิม แน่ใจไหม", "A new game erases your progress. Are you sure?")
t("menu.yes", "ใช่", "Yes")
t("menu.no", "ไม่", "No")
t("menu.survival", "โหมดเอาชีวิตรอด ห้องทดสอบ", "Survival mode, the test ward")
t("menu.settings", "ตั้งค่า", "Settings")
t("menu.help", "ปุ่มลัดและวิธีเล่น", "Keys and how to play")
t("menu.quit", "ออกจากเกม", "Quit")
t("menu.quitting", "ออกจากเกม", "Quitting")
t("settings.language", "ภาษา {0}", "Language: {0}")
t("settings.aim", "ระบบช่วยเล็ง {0}", "Aim assist: {0}")
t("settings.volume", "เสียงรวม {0} เปอร์เซ็นต์", "Master volume {0} percent")
t("settings.ambience", "เสียงบรรยากาศ {0} เปอร์เซ็นต์", "Ambience {0} percent")
t("settings.beacon", "บีคอนนำทาง {0}", "Guide beacon: {0}")
t("settings.mouse", "เมาส์ในภารกิจ {0}", "Mouse in missions: {0}")
t("settings.sensitivity", "ความไวเมาส์ {0}", "Mouse sensitivity {0}")
t("settings.turning", "การหมุนด้วยเมาส์ {0}", "Mouse turning: {0}")
t("turning.smooth", "ลื่นไหล", "smooth")
t("turning.stepped", "ทีละ 15 องศา", "15 degree steps")
t("settings.lockTone", "เสียงล็อกเป้า {0}", "Lock-on tone: {0}")
t("settings.compass", "เสียงเข็มทิศ {0}", "Compass clicks: {0}")
t("settings.layout", "รูปแบบปุ่ม {0}", "Key layout: {0}")
t("layout.arrows", "ลูกศร", "arrow keys")
t("layout.wasd", "W A S D", "W A S D")
t("settings.invertWheel", "กลับทิศลูกกลิ้ง {0}", "Invert mouse wheel: {0}")
t("settings.listen", "ห้องฟังเสียง สำหรับทีมอัดเสียง", "Listening room, for the sound team")
t("listen.help", "ฟังเสียงพากย์และเสียงประกอบทุกเสียงในเกม. Enter เล่น. ในเสียงประกอบ ลูกศรซ้ายขวาเลือกแบบ. ไฟล์ที่เพิ่งใส่จะได้ยินหลังปิดแล้วเปิดเกมใหม่", "Hear every voice line and sound in the game. Enter plays. In the sound effects, Left and Right pick a version. New files are heard after restarting the game")
t("listen.voice", "เสียงพากย์ อัดแล้ว {0} จาก {1} บรรทัด", "Voice lines, {0} of {1} recorded")
t("listen.sfx", "เสียงประกอบ ไฟล์จริง {0} จาก {1} เสียง", "Sound effects, {0} of {1} recorded")
t("listen.voiceTitle", "เสียงพากย์", "Voice lines")
t("listen.sfxTitle", "เสียงประกอบ", "Sound effects")
t("listen.group", "{0} อัดแล้ว {1} จาก {2}", "{0}, {1} of {2} recorded")
t("listen.recorded", "{0} อัดแล้ว", "{0}, recorded")
t("listen.missing", "{0} ยังไม่อัด", "{0}, not recorded")
t("listen.real", "{0} ไฟล์จริง แบบที่ {1} จาก {2}", "{0}, recorded, version {1} of {2}")
t("listen.synth", "{0} เสียงสังเคราะห์ แบบที่ {1} จาก {2}", "{0}, placeholder, version {1} of {2}")
t("listen.g.briefing", "บรีฟภารกิจ ครูวิทย์", "Mission briefings, Teacher Wit")
t("listen.g.wit", "คุยกับครูวิทย์", "Talking to Teacher Wit")
t("listen.g.red", "คุยกับป้าแดง", "Talking to Aunt Daeng")
t("listen.g.ton", "คุยกับช่างต้น", "Talking to Ton")
t("listen.g.nid", "คุยกับหมอนิด", "Talking to Dr Nid")
t("listen.g.tape", "เทปบันทึกเสียง", "Tapes")
t("listen.g.mission", "ชื่อภารกิจ ภารกิจสำเร็จ และจบบท", "Mission names, mission complete and chapter ends")
t("listen.g.boss", "ระหว่างสู้บอส", "Boss fights")
t("listen.g.survivor", "ลุงชม", "Uncle Chom")
t("listen.g.ending", "ฉากจบและเครดิต", "Ending and credits")
t("mouse.grabbed", "จับเมาส์แล้ว", "Mouse captured")
t("mouse.released", "ปล่อยเมาส์แล้ว กด F5 เพื่อจับอีกครั้ง", "Mouse released. Press F5 to capture it again")
t("help.mouse", "เมาส์. เลื่อนซ้ายขวา หมุนตัว. คลิกซ้าย ใช้อาวุธ. คลิกขวาค้าง เดินหน้า กด Shift ค้างร่วมด้วยเพื่อวิ่ง กด Control ค้างร่วมด้วยเพื่อย่อง. ลูกกลิ้ง เปลี่ยนอาวุธ. คลิกกลาง โซนาร์. ปุ่มข้างหน้า หันหาศัตรูใกล้สุด. ปุ่มข้างหลัง บรรจุกระสุน. เสียงติ๊กสองครั้งคือมีศัตรูอยู่ในแนวยิง. F5 ปล่อยหรือจับเมาส์",
  "Mouse. Move left and right to turn. Left click uses your weapon. Hold the right button to walk forward, with Shift to run, with Control to sneak. The wheel changes weapon. Middle click is sonar. The forward side button faces the nearest enemy, the back side button reloads. A double tick means an enemy is in your line of fire. F5 releases or captures the mouse")
t("help.wasd", "รูปแบบ W A S D. W เดินหน้า. S ถอยหลัง. A และ D ก้าวเบี่ยงข้าง. X สถานะ", "W A S D layout. W forward. S back. A and D strafe. X status")
t("settings.on", "เปิด", "on")
t("settings.off", "ปิด", "off")
t("aim.0", "แคบ", "narrow")
t("aim.1", "ปกติ", "normal")
t("aim.2", "กว้าง", "wide")
t("pause.title", "หยุดเกม", "Paused")
t("pause.resume", "เล่นต่อ", "Resume")
t("pause.abandon", "ทิ้งภารกิจ ของที่เก็บได้รอบนี้จะตกอยู่ที่นี่", "Abandon the mission; what you found this run stays here")
t("pause.toMenu", "กลับเมนูหลัก", "Back to the main menu")
t("bag.title", "กระเป๋า", "Bag")
t("bag.item", "{0} {1}", "{0}, {1}")
t("bag.weight", "น้ำหนัก {0} จาก {1} กิโลกรัม", "Weight {0} of {1} kilograms")
t("result.success", "ภารกิจสำเร็จ", "Mission complete")
t("result.failed", "ภารกิจล้มเหลว", "Mission failed")
t("result.toShelter", "กลับศูนย์พักพิง", "Back to the shelter")
t("result.continue", "กด Enter เพื่อกลับศูนย์พักพิง", "Press Enter to return to the shelter")
t("log.empty", "ยังไม่มีข้อความ", "No messages yet")
t("audio.test", "ทดสอบทิศทาง. หน้า. ขวา. หลัง. ซ้าย", "Direction test. Front. Right. Back. Left")
t("audio.hrtf.on", "เสียงสามมิติ HRTF ทำงาน", "3D HRTF audio is on")
t("audio.hrtf.off", "HRTF ไม่ทำงาน ใช้เสียงสเตอริโอแทน ควรใช้หูฟัง", "HRTF is off, using stereo. Headphones recommended")
t("error.openal", "ไม่พบไลบรารีเสียง OpenAL Soft. กรุณาวางไฟล์ soft_oal.dll ไว้ในโฟลเดอร์เดียวกับเกม", "OpenAL Soft was not found. Put soft_oal.dll in the game folder")

# ---------------------------------------------------------------- online (phase 2)
t("hub.menu.online", "เล่นออนไลน์กับเพื่อน", "Play online with friends")
t("hub.gainsLost", "ของที่เก็บได้รอบนี้หายไปหมด", "Everything you found this run is lost")
t("settings.voice", "เสียงพูดของเพื่อน {0} เปอร์เซ็นต์", "Teammates' voices {0} percent")
t("result.toRoom", "กลับห้องรอ", "Back to the room")
t("net.title", "เล่นออนไลน์", "Online")
t("net.intro", "เล่นภารกิจกับเพื่อนได้สูงสุด 4 คน ใช้อาวุธและกระเป๋าของคุณเอง", "Play missions with up to 4 friends, with your own weapons and backpack")
t("net.connect", "เชื่อมต่อ {0}", "Connect to {0}")
t("net.address", "ที่อยู่เซิร์ฟเวอร์ {0}", "Server address {0}")
t("net.addressPrompt", "พิมพ์ที่อยู่เซิร์ฟเวอร์ เช่น play.example.com หรือ 1.2.3.4:27015", "Type the server address, for example play.example.com or 1.2.3.4:27015")
t("net.name", "ชื่อของคุณ {0}", "Your name {0}")
t("net.namePrompt", "พิมพ์ชื่อที่เพื่อนจะได้ยิน ไม่เกิน 24 ตัวอักษร", "Type the name your teammates will hear, up to 24 characters")
t("net.help", "วิธีเล่นออนไลน์", "How online play works")
t("help.online", "เล่นออนไลน์. เชื่อมต่อเซิร์ฟเวอร์ แล้วสร้างห้องหรือเข้าห้องของเพื่อน. ทุกคนกดพร้อม แล้วหัวหน้าห้องกดเริ่ม. ศัตรูจะมากขึ้นตามจำนวนคน. เลือดหมดจะล้มลง เพื่อนต้องมากด E ข้างๆ 3 วินาทีเพื่อชุบภายใน 30 วินาที. ทุกคนต้องไปถึงทางออกด้วยกัน. ถ้าภารกิจล้มเหลวหรือออกกลางคัน ของที่เก็บได้รอบนั้นจะหายไป. ในภารกิจ. P สถานะทีม. G ปักหมุดเสียงให้เพื่อน. V ค้างไว้ พูดเสียงดัง ศัตรูใกล้ๆ ได้ยิน. Z ค้างไว้ พูดทางวิทยุ ได้ยินทั้งทีม. Enter พิมพ์ข้อความ. F6 ถึง F9 ข้อความด่วน: ช่วยด้วย ตามมา ถอย กระสุนหมด",
  "Online play. Connect to a server, then create a room or join a friend's. Everyone presses ready, then the host starts. More players means more enemies. At zero health you go down; a teammate must hold E next to you for 3 seconds within 30 seconds. Everyone has to reach the exit together. If the mission fails or you leave, what you found that run is lost. In a mission: P team status. G drop a sound marker for the team. Hold V to talk out loud; nearby enemies hear it. Hold Z to talk on the radio, heard by the whole team. Enter types a message. F6 to F9 quick messages: help, follow me, fall back, out of ammo")
t("help.team", "ทีม. P สถานะทีม. G ปักหมุด. V ค้าง พูดเสียงดัง. Z ค้าง วิทยุ. Enter พิมพ์ข้อความ. F6 ถึง F9 ข้อความด่วน. E ข้างเพื่อนที่ล้ม ชุบ", "Team. P team status. G drop a marker. Hold V to talk out loud. Hold Z for the radio. Enter types a message. F6 to F9 quick messages. E next to a downed teammate revives them")
t("help.room", "กดพร้อมเมื่อเตรียมตัวเสร็จ. F6 ถึง F9 ข้อความด่วน", "Press ready when you're set. F6 to F9 send quick messages")
t("net.connecting", "กำลังเชื่อมต่อ {0}", "Connecting to {0}")
t("net.connectFailed", "เชื่อมต่อ {0} ไม่ได้ ตรวจที่อยู่และอินเทอร์เน็ต", "Could not connect to {0}. Check the address and your internet")
t("net.connected", "เชื่อมต่อแล้ว ในชื่อ {0}", "Connected as {0}")
t("net.lost", "การเชื่อมต่อหลุด", "Connection lost")
t("net.disconnected", "ตัดการเชื่อมต่อแล้ว", "Disconnected")
t("net.disconnect", "ตัดการเชื่อมต่อ", "Disconnect")
t("net.disconnectConfirm", "ตัดการเชื่อมต่อหรือไม่", "Disconnect?")
t("net.version", "เวอร์ชันเกมไม่ตรงกับเซิร์ฟเวอร์ (เซิร์ฟเวอร์ใช้โปรโตคอล {0}) กรุณาอัปเดตเกม", "Your game version does not match the server (protocol {0}). Please update the game")
t("net.lobby", "ล็อบบี้", "Lobby")
t("net.create", "สร้างห้อง", "Create a room")
t("net.noRooms", "ยังไม่มีห้อง", "No rooms yet")
t("net.room", "{0} {1} จาก {2} คน หัวหน้าห้อง {3}", "{0}, {1} of {2} players, host {3}")
t("net.playing", "กำลังเล่นอยู่", "playing")
t("net.full", "เต็ม", "full")
t("net.refresh", "โหลดรายการห้องใหม่", "Refresh the list")
t("net.roomCount", "มี {0} ห้อง", "{0} rooms")
t("net.noMission", "ไม่มีภารกิจนี้บนเซิร์ฟเวอร์", "The server doesn't have this mission")
t("net.noRoom", "ห้องนี้ปิดไปแล้ว", "That room is gone")
t("net.roomPlaying", "ห้องนี้กำลังเล่นอยู่ รอให้จบก่อน", "That room is playing; wait until they finish")
t("net.roomFull", "ห้องเต็มแล้ว", "That room is full")
t("net.leftRoom", "ออกจากห้องแล้ว", "You left the room")
t("net.roomTitle", "ห้อง {0}", "Room: {0}")
t("net.roomCreated", "สร้างห้องแล้ว คุณเป็นหัวหน้าห้อง", "Room created. You are the host")
t("net.roomJoined", "เข้าห้องแล้ว", "You joined the room")
t("net.readyItem", "พร้อม {0}", "Ready: {0}")
t("net.tooHeavy", "กระเป๋าหนักเกินไป ไปจัดของที่ตู้ล็อกเกอร์ก่อน", "Your backpack is too heavy; sort it out at the locker first")
t("net.start", "เริ่มภารกิจ", "Start the mission")
t("net.notReady", "ยังมีคนไม่พร้อม", "Not everyone is ready")
t("net.host", "หัวหน้าห้อง", "host")
t("net.you", "คุณ", "you")
t("net.isReady", "พร้อม", "ready")
t("net.isNotReady", "ยังไม่พร้อม", "not ready")
t("net.leave", "ออกจากห้อง", "Leave the room")
t("net.joined", "{0} เข้าห้องมา", "{0} joined")
t("net.leftPlayer", "{0} ออกจากห้อง", "{0} left")
t("net.becameReady", "{0} พร้อมแล้ว", "{0} ready")
t("net.becameNotReady", "{0} ยังไม่พร้อม", "{0} not ready")
t("net.youHost", "ตอนนี้คุณเป็นหัวหน้าห้อง", "You are now the host")
t("net.allReady", "ทุกคนพร้อมแล้ว รอหัวหน้าห้องเริ่ม", "Everyone is ready; waiting for the host")
t("net.allReadyHost", "ทุกคนพร้อมแล้ว เริ่มภารกิจได้เลย", "Everyone is ready. You can start")
t("net.lag", "เซิร์ฟเวอร์ตอบช้า", "The server is slow to respond")
t("net.waitResult", "รอผลจากเซิร์ฟเวอร์", "Waiting for the result from the server")
t("net.aimFixed", "ระหว่างเล่นออนไลน์เปลี่ยนตัวช่วยเล็งไม่ได้ ตอนนี้ {0}", "Aim assist can't change during an online mission; it is {0}")
t("net.offlineOnly", "ข้อความด่วนใช้ได้เฉพาะตอนเล่นออนไลน์", "Quick messages are for online play")
t("chat.send", "พิมพ์ข้อความ", "Send a message")
t("chat.prompt", "พิมพ์ข้อความถึงทีม แล้วกด Enter", "Type a message to the team, then press Enter")
t("chat.line", "{0}: {1}", "{0}: {1}")
t("quick.help", "ช่วยด้วย", "Help!")
t("quick.follow", "ตามมา", "Follow me")
t("quick.retreat", "ถอย", "Fall back")
t("quick.ammo", "กระสุนหมด", "Out of ammo")
t("text.current", "ตอนนี้ {0}", "now {0}")
t("text.help", "พิมพ์แล้วกด Enter. Escape ยกเลิก", "Type, then press Enter. Escape cancels")
t("text.space", "ช่องว่าง", "space")
t("text.empty", "ว่าง", "empty")
t("text.cancelled", "ยกเลิก", "Cancelled")
t("voice.noMic", "ไม่พบไมโครโฟน", "No microphone found")

# ---------------------------------------------------------------- the open city (phase 3a)
t("zone.shelter", "สถานีวิทยุ ศูนย์พักพิง", "the radio station shelter")
t("zone.arena", "ลานประลอง", "the arena")
t("zone.glassworks", "โรงงานแก้ว", "the glassworks")
t("zone.houses", "ห้องแถวริมถนน", "the row houses")
t("zone.canal", "ริมคลอง", "the canal")
t("zone.garage", "อู่ซ่อมรถ", "the garage")
t("zone.mainroad", "ถนนใหญ่", "the main road")
t("zone.southroad", "ถนนเส้นใต้", "the south road")
t("zone.flats", "แฟลตเก่า", "the old flats")
t("zone.market", "ตลาด", "the market")
t("zone.temple", "ศาลาวัด", "the temple hall")
t("zone.offices", "ตึกสำนักงาน", "the office block")
t("zone.warehouse", "โกดัง", "the warehouse")
t("zone.depot", "ลานขนส่ง", "the depot")
t("zone.templeyard", "ลานวัด", "the temple yard")
t("zone.enter", "{0}", "{0}")
t("zone.enterSafe", "{0} ปลอดภัย", "{0}, safe")
t("zone.enterArena", "{0} ที่นี่ผู้เล่นสู้กันได้ ล้มแล้วกลับมาใน 3 วินาที ไม่เสียของ", "{0}. Players can fight here. Knocked out, you're back in 3 seconds and lose nothing")
t("city.welcome", "เข้าเมืองแล้ว มีผู้เล่น {0} คน. ศูนย์พักพิงปลอดภัย เดินไปหาคนในศูนย์แล้วกด E. ป้ายภารกิจอยู่ข้างประตู", "You're in the city, {0} players here. The shelter is safe: walk up to people and press E. The mission board is by the gate")
t("city.arrived", "{0} มาถึงศูนย์พักพิง", "{0} arrived at the shelter")
t("city.left", "{0} ออกจากเมือง", "{0} left the city")
t("city.respawned", "คุณฟื้นที่ศูนย์พักพิง ของที่เก็บได้รอบนี้ตกอยู่ตรงที่ล้ม", "You came to in the shelter. What you found this run lies where you fell")
t("city.youDowned", "คุณล้มลง ถ้าไม่มีใครมาชุบใน {0} วินาที จะฟื้นที่ศูนย์พักพิง", "You're down. If nobody revives you within {0} seconds, you come to in the shelter")
t("city.online", "ในเมืองมี {0} คน", "{0} in the city")
t("city.nobodyNear", "ไม่มีใครอยู่ใกล้", "nobody near you")
t("city.stored", "เก็บของ {0} ชิ้นเข้าตู้แล้ว", "{0} items put in your locker")
t("city.notInShelter", "เปลี่ยนอุปกรณ์ได้เฉพาะในศูนย์พักพิง", "You can only change gear in the shelter")
t("city.none", "เซิร์ฟเวอร์นี้ไม่มีเมืองเปิด", "This server has no open city")
t("city.full", "เมืองเต็มแล้ว ({0} คน)", "The city is full ({0} players)")
t("arena.hit", "{0} ยิงโดน เลือดเหลือ {1}", "{0} hit you, health {1}")
t("arena.youKo", "{0} ล้มคุณได้ กลับมาใน {1} วินาที", "{0} knocked you out. Back in {1} seconds")
t("arena.ko", "ล้ม {0} ได้ รวม {1} ครั้ง", "You knocked out {0}. {1} so far")
t("arena.back", "กลับเข้าลานประลอง", "Back in the arena")
t("arena.board", "ตารางคะแนนลานประลอง", "Arena scores")
t("arena.score", "{0} ล้มคนอื่น {1} ล้มเอง {2}", "{0}: {1} knockouts, {2} falls")
t("radar.player", "{0} {1} {2} เมตร", "{0}, {1} {2} metres")
t("radar.spot", "{0} {1} {2} เมตร", "{0}, {1} {2} metres")
t("spot.red", "ป้าแดง ร้านค้า", "Aunt Daeng's shop")
t("spot.ton", "ช่างต้น", "Ton the mechanic")
t("spot.nid", "หมอนิด", "Dr Nid")
t("spot.wit", "ครูวิทย์", "Teacher Wit")
t("spot.locker", "ตู้เก็บของ", "your locker")
t("spot.board", "ป้ายภารกิจ", "the mission board")
t("contract.kill_hollow", "กำจัดพวกกลวง 8 ตัว", "Put down 8 hollows")
t("contract.kill_any", "กำจัดอะไรก็ได้ 15 ตัว", "Put down any 15")
t("contract.kill_screamer", "กำจัดตัวกรีดร้อง 2 ตัว", "Put down 2 screamers")
t("contract.kill_crawler", "กำจัดตัวคลาน 3 ตัว", "Put down 3 crawlers")
t("contract.kill_pob", "กำจัดปอบ 1 ตัว", "Put down a pob")
t("contract.collect_scrap", "เก็บเศษโลหะ 100", "Collect 100 scrap")
t("contract.collect_cloth", "เก็บผ้า 3 ชิ้น", "Collect 3 cloth")
t("contract.collect_wire", "เก็บสายไฟ 2 ม้วน", "Collect 2 wire")
t("contract.revive", "ชุบผู้เล่นคนอื่นในเมือง 1 ครั้ง", "Revive another player in the city")
t("contract.arena_ko", "ล้มผู้เล่นในลานประลอง 3 ครั้ง", "Knock out 3 players in the arena")
t("contract.line", "{0} ได้ {1} จาก {2}", "{0}: {1} of {2}")
t("contract.lineDone", "{0} เสร็จแล้ว", "{0}: done")
t("contract.done", "สัญญาเสร็จ {0}. ได้ {1} เข้าตู้แล้ว", "Contract done: {0}. {1} went to your locker")
t("net.enterCity", "เข้าเมือง ตอนนี้มี {0} คน", "Enter the city ({0} there now)")
t("net.enteringCity", "กำลังเข้าเมือง", "Entering the city")
t("city.leftCity", "ออกจากเมืองแล้ว", "You left the city")
t("city.boardIntro", "ไปห้องรอเพื่อเล่นภารกิจกับเพื่อน ของในกระเป๋าเก็บไว้ครบ", "Go to the rooms to play a mission with friends. Your bag is kept")
t("city.toRooms", "ไปห้องรอภารกิจ", "Go to the mission rooms")
t("pause.leaveCity", "ออกจากเมือง", "Leave the city")
t("pause.leaveCityConfirm", "ออกจากเมือง ของในกระเป๋าเก็บไว้ครบ", "Leave the city? Your bag is kept")
t("pause.leaveCityStreet", "ออกจากเมืองตรงนี้ ของที่เก็บได้ตั้งแต่ออกจากศูนย์พักพิงจะตกอยู่ที่นี่ ออกหรือไม่", "Leave here? What you found since leaving the shelter stays on the street. Leave?")
t("help.city", "เมืองเปิด. ศูนย์พักพิงปลอดภัย เดินไปหาคนที่มีเสียงเคาะแล้วกด E เพื่อซื้อขาย อัปเกรด หรือเปิดตู้. ป้ายภารกิจข้างประตูพาไปห้องรอ. ออกไปถนนแล้วของที่เก็บได้จะเข้าตู้เมื่อกลับเข้าศูนย์. ล้มแล้วไม่มีใครชุบ จะฟื้นที่ศูนย์แต่ของรอบนั้นตกอยู่ตรงที่ล้ม ใครก็เก็บได้. ลานประลองทางตะวันออกเฉียงใต้ สู้กับผู้เล่นได้ ไม่เสียของ. J สัญญาประจำวัน. P คนรอบตัว หรือคะแนนในลานประลอง. B บีคอนนำกลับศูนย์พักพิง",
  "The open city. The shelter is safe: walk to the tapping sounds and press E to trade, upgrade or open your locker. The mission board by the gate takes you to the rooms. Out on the streets, what you find goes to your locker when you get back to the shelter. Go down with nobody to help and you come to in the shelter, but that run's finds lie where you fell for anyone to take. The arena is in the south east: fight other players there and lose nothing. J today's contracts. P who is near, or the arena scores. B the beacon leads back to the shelter")
t("contract.today", "สัญญาวันนี้", "Today's contracts")
t("contract.none", "ยังไม่มีสัญญา", "No contracts yet")

# ---------------------------------------------------------------- chapter 2: the subway (phase 3b)
t("chapter.1.done", "บทที่ 1 โรงพยาบาลร้าง จบแล้ว. บทที่ 2 อุโมงค์รถไฟใต้ดิน เปิดแล้ว ไปคุยกับครูวิทย์", "Chapter 1, the abandoned hospital, is complete. Chapter 2, the subway, is open: talk to Teacher Wit")
t("m5.title", "บทที่ 2 ภารกิจที่ 5 สถานีวารีกลาง", "Chapter 2, mission 5, Waree Central station")
t("m5.briefing", "ครูวิทย์. ทางลงอุโมงค์ต้องผ่านสถานีวารีกลาง แต่ระบบสัญญาณรางดับหมด. หารีเลย์สัญญาณสามตัว ตัวหนึ่งในห้องสัญญาณใต้โถงขายตั๋วฝั่งตะวันตก อีกสองตัวอยู่ปลายชานชาลาทั้งสองฝั่ง. ระวังตัวเงียบ มันไม่มีเสียงเท้า ไม่ร้อง ได้ยินแค่เสียงหายใจตอนมันอยู่ข้างหลังเธอแล้ว ใช้โซนาร์บ่อยๆ. ห้องตำรวจรถไฟฝั่งตะวันออกอาจมีแบบแปลนปืนไรเฟิล",
  "Teacher Wit. The way into the tunnels runs through Waree Central station, but the track signals are dead. Find three signal relays: one in the signal room under the west side of the ticket hall, two at the far ends of the platforms. Watch for stalkers: no footsteps, no cries. You'll only hear them breathing when they're already behind you, so use your sonar often. The railway police box on the east side may hold a rifle blueprint")
t("m5.complete", "รีเลย์ครบสามตัว ไฟสัญญาณกลับมาแล้ว. กด Enter", "All three relays. The signals are back. Press Enter")
t("m6.title", "บทที่ 2 ภารกิจที่ 6 อุโมงค์สาย 2", "Chapter 2, mission 6, the Line 2 tunnel")
t("m6.briefing", "ครูวิทย์. ป้าสายติดอยู่ในตู้รถไฟปลายอุโมงค์ฝั่งตะวันออก ประตูซ่อมบำรุงล็อก คีย์การ์ดอยู่ในห้องพนักงานทางเหนือของอุโมงค์. คนงานที่ตายตอนสร้างอุโมงค์ยังวนอยู่ คนเรียกว่าผีตายโหง มองไม่เห็นและไม่มีเสียง จนกว่ามันจะโหยหวน. ได้ยินเสียงโหยหวนตรงไหน มันจะพุ่งมาจากตรงนั้น หันไปยิงทันที. ช่วงกลางอุโมงค์น้ำท่วม ลุยน้ำแล้วเสียงดัง",
  "Teacher Wit. Auntie Sai is stuck in a train car at the east end of the tunnel, behind a locked maintenance door. The keycard is in the staff room north of the tracks. The workers who died building the tunnel still walk it; people call them tai hong ghosts. You can't see or hear them until they wail. Where you hear the wail is where the rush comes from: turn and fire at once. The middle of the tunnel is flooded and wading is loud")
t("m6.complete", "ป้าสายปลอดภัยแล้ว. กด Enter", "Auntie Sai is safe. Press Enter")
t("m7.title", "บทที่ 2 ภารกิจที่ 7 ลานซ่อมบำรุง", "Chapter 2, mission 7, the depot")
t("m7.briefing", "ครูวิทย์. ประตูกั้นน้ำไปหอกระจายเสียงอยู่ที่ลานซ่อมบำรุง ต้องมีไฟ. หาฟิวส์ใหญ่สองตัวในโรงเก็บ ตัวหนึ่งทางตะวันออกเฉียงเหนือ อีกตัวทางตะวันตกเฉียงใต้. แล้วไปเปิดเครื่องปั่นไฟกลางวงเลี้ยวรถไฟ ยันไว้เจ็ดสิบห้าวินาทีจนประตูเปิด. เสียงเครื่องจะเรียกฝูงหนู และมียักษ์อยู่ในลาน ได้ยินมันคำรามเมื่อไหร่ ก้าวหลบด้านข้าง",
  "Teacher Wit. The flood gate to the tower is in the depot and it needs power. Find two heavy fuses in the sheds, one to the north east and one to the south west. Then start the generator on the turntable in the middle and hold for seventy-five seconds until the gate opens. The noise will bring rat swarms, and there is a giant in the yard. When you hear it roar, step aside")
t("m7.complete", "ประตูกั้นน้ำเปิดแล้ว. กด Enter", "The flood gate is open. Press Enter")
t("m8.title", "บทที่ 2 ภารกิจที่ 8 อุโมงค์ราชา", "Chapter 2, mission 8, the King's tunnel")
t("m8.briefing", "ครูวิทย์. ราชาอุโมงค์อยู่ปลายรางฝั่งตะวันออก. มันเดินตามราง ถ้าเธออยู่แนวเดียวกับมัน รางจะเริ่มสั่นดังขึ้นเรื่อยๆ แปลว่ามันกำลังจะพุ่งมาตามราง. ก้าวเข้าซอกหลบภัยข้างราง มีทุกห้าเมตร. ถ้ามันพุ่งไปชนกำแพงสุดราง มันจะมึนสี่วินาที ยิงตอนนั้นได้ความเสียหายสองเท่า. อย่ายืนใกล้มัน มันกระทืบพื้น",
  "Teacher Wit. The Tunnel King is at the east end of the track. It walks the rails, and when you're in line with it the rails start to rumble, louder and louder: it's about to charge down the track. Step into a refuge beside the rails; there's one every five metres. If it charges into the buffer wall at the end of the track it's stunned for four seconds, and shots then do double damage. Don't stand close: it stamps")
t("m8.complete", "ราชาอุโมงค์ล้มแล้ว. บทที่ 2 จบ. กด Enter", "The Tunnel King is down. Chapter 2 complete. Press Enter")
t("stage.m5.collect", "เก็บรีเลย์สัญญาณราง ได้ {0} จาก {1} ตัว", "Collect signal relays, {0} of {1}")
t("stage.m6.rescue", "หาป้าสายในตู้รถไฟที่ล็อกอยู่ ต้องมีคีย์การ์ด", "Find Auntie Sai in the locked train car. You need the keycard")
t("stage.m6.extract", "พาป้าสายกลับไปที่จุดอพยพ", "Lead Auntie Sai back to the exit")
t("stage.m7.collect", "เก็บฟิวส์ใหญ่ ได้ {0} จาก {1} ตัว", "Collect heavy fuses, {0} of {1}")
t("stage.m7.defend", "ไปที่เครื่องปั่นไฟกลางวงเลี้ยว แล้วกด E เพื่อเปิด", "Go to the generator on the turntable and press E to start it")
t("stage.m8.boss", "ปราบราชาอุโมงค์", "Defeat the Tunnel King")
t("king.intro", "เหล็กครูดกับเหล็ก ราชาอุโมงค์ตื่นแล้ว", "Steel scrapes on steel. The Tunnel King is awake")
t("king.stunned", "มันชนกำแพงสุดราง มึนอยู่ ยิงเลย", "It hit the buffer wall. It's stunned, shoot now")
t("king.summon", "ราชาอุโมงค์คำราม ฝูงหนูทะลักออกมาจากราง", "The Tunnel King roars and rats pour out of the tracks")
t("king.summon2", "มันเรียกอีก ฝูงหนูกับยักษ์กำลังมา", "It calls again. Rats, and a giant, are coming")
t("king.spoils", "คุณเก็บของที่มันทิ้งไว้ {0}", "You take what it left behind: {0}")
t("king.dead", "ราชาอุโมงค์ทรุดลงบนราง เสียงแตรรถไฟดังเป็นครั้งสุดท้าย", "The Tunnel King sinks onto the rails. A train horn sounds one last time")
t("lure.placed", "วางลำโพงล่อแล้ว ดัง {0} วินาที", "Lure speaker down, sounding for {0} seconds")
t("bomb.placed", "วางระเบิดเสียงแล้ว อีก {0} วินาที ถอยออกมา", "Sound bomb down, {0} seconds. Get back")
t("radar.ghostCold", "อากาศเย็นวาบ", "a sudden chill")

# ---------------------------------------------------------------- chapter 3: the floating market (phase 3c)
t("chapter.2.done", "บทที่ 2 อุโมงค์รถไฟใต้ดิน จบแล้ว. บทที่ 3 ตลาดน้ำ เปิดแล้ว ไปคุยกับครูวิทย์", "Chapter 2, the subway, is complete. Chapter 3, the floating market, is open: talk to Teacher Wit")
t("chapter.3.done", "บทที่ 3 ตลาดน้ำ จบแล้ว. บทที่ 4 นิคมอุตสาหกรรม เปิดแล้ว ไปคุยกับครูวิทย์", "Chapter 3, the floating market, is complete. Chapter 4, the industrial estate, is open: talk to Teacher Wit")
t("m9.title", "บทที่ 3 ภารกิจที่ 9 ท่าน้ำวัด", "Chapter 3, mission 9, the temple pier")
t("m9.briefing", "ครูวิทย์. เราต้องมีเรือเพื่อไปตามสายเคเบิลในคลอง. ที่ท่าน้ำวัดมีเรือเก่าจอดอยู่ แต่ขาดชิ้นส่วนสามชิ้น: เครื่องยนต์ในโรงเก็บเรือฝั่งตะวันออก ใบพัดที่จมอยู่ในน้ำตื้นกลางคลอง และถังน้ำมันบนเรือที่จอดทางใต้. ในคลองมีพราย มันอยู่ใต้น้ำ ได้ยินแค่เสียงฟองอากาศ. ถ้าเธอลงน้ำหรือยืนริมตลิ่ง มันจะโผล่ขึ้นมาจับ ยิงตอนมันโผล่ แล้วรีบขึ้นจากน้ำ",
  "Teacher Wit. We need a boat to follow the cable down the canal. There's an old one at the temple pier, missing three parts: the motor, in a boat shed on the east bank; the propeller, sunk in the shallows in the middle of the canal; and the fuel can, on the boat moored to the south. The canal has prai. They stay under the water and all you hear is bubbles. Wade in or stand at the edge and one will rise to grab you. Shoot it while it's up, and get out of the water")
t("m9.complete", "ได้ชิ้นส่วนเรือครบแล้ว. กด Enter", "You have all the boat parts. Press Enter")
t("m10.title", "บทที่ 3 ภารกิจที่ 10 ตลาดน้ำร้าง", "Chapter 3, mission 10, the abandoned floating market")
t("m10.briefing", "ครูวิทย์. ยายจันทร์ขังตัวเองในบ้านใต้ถุนสูงทางตะวันออกของตลาด กุญแจบ้านอยู่ในสำนักงานตลาดทางใต้. ระวัง ในตลาดมีตัวเลียนเสียง มันเลียนเสียงยายเรียกช่วยด้วย เสียงจริงอยู่ตรงที่บีคอนชี้ ถ้าไม่แน่ใจ ใช้โซนาร์ ตัวเลียนเสียงจะสะท้อนเหมือนศัตรู. กระสือลอยอยู่เหนือหัว ฟังเสียงจากข้างบน",
  "Teacher Wit. Grandma Chan has locked herself in her stilt house on the east side of the market; the house key is in the market office to the south. Careful: there are mimics in the market and they copy her calling for help. The real voice is where the beacon points. If you're not sure, use the sonar: a mimic echoes like an enemy. Krasue float overhead, so listen above you")
t("m10.complete", "ยายจันทร์ปลอดภัยแล้ว. กด Enter", "Grandma Chan is safe. Press Enter")
t("m11.title", "บทที่ 3 ภารกิจที่ 11 ประตูน้ำ", "Chapter 3, mission 11, the canal lock")
t("m11.briefing", "ครูวิทย์. ไปที่บ้านประตูน้ำกลางคลอง เดินตามทางไม้ไป กด E ที่กว้านเพื่อเริ่มหมุน แล้วยันไว้เก้าสิบวินาทีจนประตูปิด. กระสือจะลอยมาตามเสียงจากทุกทิศ พรายรออยู่ในน้ำรอบบ้าน อย่าออกไปไกล",
  "Teacher Wit. Get to the lock house in the middle of the canal along the walkways and press E at the winch to start winding, then hold for ninety seconds until the gate shuts. Krasue will float in to the noise from every direction, and prai wait in the water round the house. Don't stray")
t("m11.complete", "ประตูน้ำปิดแล้ว น้ำในแอ่งลดลง. กด Enter", "The lock is shut and the basin is draining. Press Enter")
t("m12.title", "บทที่ 3 ภารกิจที่ 12 แอ่งน้ำวน", "Chapter 3, mission 12, the whirlpool basin")
t("m12.briefing", "ครูวิทย์. เดินไปตามสะพานไม้จนถึงเรือข้าวกลางแอ่ง. นางคลองว่ายวนรอบเรืออยู่ใต้น้ำ ฟังเสียงฟองอากาศ. เมื่อได้ยินเสียงกรีดร้อง มันโผล่ขึ้นข้างเรือฝั่งที่ใกล้เธอที่สุด อีกอึดใจมันจะลากทุกคนที่อยู่ใกล้ลงน้ำ หันไปยิงให้แรงที่สุด ถ้าแรงพอมันจะปล่อยแล้วค้างอยู่ตรงนั้น. ในวงสายสิญจน์มันจับใครไม่ได้ และน้ำมนต์ที่สาดใส่ฟองอากาศจะลากมันขึ้นมา",
  "Teacher Wit. Follow the gangplank to the rice barge in the middle of the basin. Nang Khlong circles the barge under the water: listen for the bubbles. When you hear her scream, she has risen beside the barge on the side nearest you, and in a moment she'll drag everyone close into the water. Turn and hit her as hard as you can; hard enough and she lets go and hangs there. Inside a sacred thread ring she can't take anyone, and holy water splashed on the bubbles drags her up")
t("m12.complete", "นางคลองสงบแล้ว. บทที่ 3 จบ. กด Enter", "Nang Khlong is at peace. Chapter 3 complete. Press Enter")
t("stage.m9.collect", "เก็บชิ้นส่วนเรือ ได้ {0} จาก {1} ชิ้น", "Collect boat parts, {0} of {1}")
t("stage.m10.rescue", "หายายจันทร์ในบ้านใต้ถุนสูง ต้องมีกุญแจบ้าน", "Find Grandma Chan in the stilt house. You need the house key")
t("stage.m10.extract", "พายายจันทร์กลับไปที่จุดอพยพ", "Lead Grandma Chan back to the exit")
t("stage.m11.defend", "ไปที่กว้านในบ้านประตูน้ำ แล้วกด E เพื่อเริ่มหมุน", "Go to the winch in the lock house and press E to start winding")
t("stage.m12.boss", "สงบนางคลองที่แอ่งน้ำวน", "Lay Nang Khlong to rest in the whirlpool basin")
t("khlong.intro", "น้ำรอบเรือเริ่มเดือดเป็นฟอง นางคลองตื่นแล้ว", "The water round the barge starts to bubble. Nang Khlong is awake")
t("khlong.stunned", "มันค้างอยู่เหนือน้ำ ยิงเลย", "She's hanging above the water. Shoot now")
t("khlong.flinch", "มันสะดุ้งปล่อยมือ ค้างอยู่ ยิงต่อ", "She recoils and lets go. She's open, keep shooting")
t("khlong.summon", "นางคลองร้องเรียก พรายในแอ่งตื่นขึ้นมา", "Nang Khlong calls out, and the prai in the basin wake")
t("khlong.summon2", "เสียงหัวเราะเหนือน้ำ กระสือกำลังมา", "Laughter over the water. Krasue are coming")
t("khlong.spoils", "คุณได้ {0}. ผ้ายันต์ลดความเสียหายจากผีลงสามสิบเปอร์เซ็นต์", "You receive {0}. The yantra cloth makes ghosts hurt you thirty percent less")
t("khlong.dead", "เสียงกรีดร้องจางหายไปใต้น้ำ น้ำในแอ่งนิ่งสนิท", "The scream fades under the water, and the basin goes still")
t("holy.hit", "สาดน้ำมนต์ โดนผี {0} ตน", "Holy water. {0} spirits hit")
t("holy.miss", "สาดน้ำมนต์ ไม่โดนอะไร", "Holy water. Nothing there")
t("saisin.placed", "ผูกวงสายสิญจน์แล้ว ผีเข้ามาไม่ได้ {0} วินาที", "Sacred thread ring tied. No spirit can enter for {0} seconds")

# ---- Phase 3c: online survival and the weekly leaderboard
t("survival.title", "เอาชีวิตรอด ลานตลาดกลางคืน", "Survival: the night market square")
t("survival.brief", "ลานตลาดกลางคืน ถูกล้อมจากสี่ทาง. ศัตรูจะมาเป็นคลื่น แต่ละคลื่นมากและแข็งแรงขึ้น ทุกห้าคลื่นจะมีตัวใหญ่มาด้วย. พักระหว่างคลื่น คนที่ล้มจะลุกขึ้น ของใช้จะกลับมาที่เดิม. รอบนี้จบเมื่อไม่เหลือใครยืนอยู่. เคลียร์ได้กี่คลื่นก็ได้รางวัลเท่านั้น และขึ้นตารางคะแนนประจำสัปดาห์",
  "The night market square, surrounded on four sides. Enemies come in waves, more and tougher each time, and every fifth wave brings a big one. Between waves the fallen get back up and supplies return. The run ends when nobody is left standing. Every wave cleared earns a reward and counts on the weekly leaderboard")
t("survival.wave", "คลื่นที่ {0} มา {1} ตัว", "Wave {0}. {1} coming")
t("survival.elite", "มี{0}มาด้วย", "A {0} is with them")
t("survival.cleared", "ผ่านคลื่นที่ {0}. พัก {1} วินาที ของใช้กลับมาแล้ว", "Wave {0} cleared. {1} seconds to rest; supplies are back")
t("survival.stragglers", "ศัตรูที่เหลืออยู่ไม่กี่ตัวหนีหายไปในความมืด", "The last few slip away into the dark")
t("survival.backUp", "คุณลุกขึ้นมาอีกครั้ง", "You get back up")
t("survival.over", "จบรอบ ผ่านไป {0} คลื่น. ทีมฆ่าได้ {1} คุณฆ่าได้ {2}", "Run over. {0} waves cleared. The team killed {1}, you killed {2}")
t("survival.reward", "รางวัล {0}", "Reward: {0}")
t("survival.rankSolo", "ได้อันดับ {0} ของตารางเล่นคนเดียว สัปดาห์นี้", "Number {0} on this week's solo board")
t("survival.rankTeam", "ทีมได้อันดับ {0} ของตารางเล่นเป็นทีม สัปดาห์นี้", "Your team is number {0} on this week's team board")
t("survival.noRank", "รอบนี้ยังไม่ติดตารางคะแนน", "This run didn't make the board")
t("objective.survive", "รอดให้นานที่สุด", "Stay alive as long as you can")
t("objective.surviveBreak", "พักอยู่ คลื่นที่ {0} มาใน {1} วินาที. ผ่านมาแล้ว {2} คลื่น", "Resting. Wave {0} in {1} seconds. {2} waves cleared")
t("objective.surviveWave", "คลื่นที่ {0} เหลือ {1} ตัว. ทีมฆ่าได้ {2}", "Wave {0}. {1} left. The team has {2} kills")
t("net.survival", "เอาชีวิตรอด สร้างห้อง", "Survival: create a room")
t("net.survivalHelp", "เอาชีวิตรอดคืออะไร", "What is survival?")
t("help.survival", "เอาชีวิตรอด. เล่นคนเดียวหรือเป็นทีมถึงสี่คน ศัตรูมาเป็นคลื่นไม่รู้จบ. พักระหว่างคลื่น คนที่ล้มลุกขึ้นเอง ของใช้กลับมา กระสุนที่ได้จะตรงกับปืนที่ทีมพกอยู่. จบเมื่อทุกคนล้ม ได้เศษโลหะตามจำนวนคลื่น ทุกห้าคลื่นได้ของพิเศษ ของที่เก็บได้ไม่หาย แต่ถ้าออกกลางคันจะเสียของรอบนั้น. คะแนนเรียงตามคลื่น แล้วตามจำนวนที่ฆ่า. ตารางแยกเล่นคนเดียวกับเล่นเป็นทีม และเริ่มใหม่ทุกวันจันทร์ เที่ยงคืน เวลาไทย",
  "Survival. Alone or as a team of up to four, against endless waves. Between waves the fallen get up by themselves, supplies return, and the ammo matches the guns the team carries. The run ends when everyone is down: you earn scrap for each wave and something extra every fifth wave, and keep what you picked up; leave in the middle and you lose that run's finds. Runs are ranked by waves, then kills. Solo and team runs have their own boards, and both start over every Monday at midnight, Thai time")
t("net.leaderboard", "ตารางคะแนนประจำสัปดาห์", "Weekly leaderboard")
t("board.loading", "กำลังโหลดตารางคะแนน", "Loading the leaderboard")
t("board.title", "ตารางคะแนน สัปดาห์ {0}", "Leaderboard, week {0}")
t("board.lastTitle", "ตารางคะแนนสัปดาห์ที่แล้ว {0}", "Last week's leaderboard, {0}")
t("board.solo", "เล่นคนเดียว", "Solo")
t("board.team", "เล่นเป็นทีม", "Teams")
t("board.empty", "ยังไม่มีใครติดอันดับ", "Nobody on it yet")
t("board.entry", "อันดับ {0}. {1}. {2} คลื่น ฆ่า {3} เวลา {4}", "{0}. {1}. {2} waves, {3} kills, {4}")
t("board.lastWeek", "ดูสัปดาห์ที่แล้ว", "Show last week")
t("board.thisWeek", "ดูสัปดาห์นี้", "Show this week")
t("board.resets", "ตารางเริ่มใหม่ทุกวันจันทร์ เที่ยงคืน เวลาไทย", "The boards start over every Monday at midnight, Thai time")
t("time.minSec", "{0} นาที {1} วินาที", "{0} min {1} s")

# ---- Phase 3d: chapter 4, the industrial estate
t("enemy.riveter", "ช่างหมุดย้ำ", "Riveter")
t("enemy.kahang", "กระหัง", "Kahang")
t("enemy.pusom", "ปู่โสม", "Pu Som")
t("m13.title", "บทที่ 4 ภารกิจที่ 13 ลานโกดัง", "Chapter 4, mission 13, the warehouse")
t("m13.briefing", "ครูวิทย์. สัญญาณจากใต้ตลาดน้ำถูกต่อมาที่นิคมอุตสาหกรรม. เราต้องการแผงวงจรควบคุมสามแผง: แผงหนึ่งอยู่สุดชั้นวางในโกดังใหญ่ แผงหนึ่งอยู่ปลายทางเดินหม้อไอน้ำทางเหนือ แผงสุดท้ายในห้องควบคุมท่าขนของทางตะวันออก. ทางเดินหม้อไอน้ำมีช่องไอน้ำ ฟังจังหวะ เงียบ ฟู่ แล้วพ่น อย่ายืนบนช่องตอนมันพ่น. ช่างหมุดย้ำยิงจากไกล ได้ยินเสียงแกร๊กแกร๊กเมื่อไหร่ ก้าวหลบด้านข้าง",
  "Teacher Wit. The signal from under the floating market has been routed to the industrial estate. We need three control boards: one at the far end of the shelving in the great warehouse, one at the end of the boiler corridor to the north, the last in the dock control room to the east. The boiler corridor has steam vents. Listen for the rhythm: quiet, hiss, blast. Don't stand on one when it blows. Riveters shoot from a distance: when you hear clack-clack, step to the side")
t("m13.complete", "ได้แผงวงจรครบแล้ว. กด Enter", "You have all the boards. Press Enter")
t("stage.m13.collect", "เก็บแผงวงจรควบคุม ได้ {0} จาก {1} แผง", "Collect the control boards: {0} of {1}")
t("m14.title", "บทที่ 4 ภารกิจที่ 14 โรงทอผ้า", "Chapter 4, mission 14, the textile mill")
t("m14.briefing", "ครูวิทย์. แก้ว คนงานกะดึก ขังตัวเองอยู่ในห้องเย็นทางตะวันออกเฉียงใต้. กุญแจห้องเย็นอยู่ในห้องหัวหน้าคนงานทางตะวันตกเฉียงใต้. ในโรงทอมีกระหังบินอยู่ใต้หลังคา ได้ยินเสียงกระด้งตีลม. เมื่อมันส่งเสียงหวีดแหลมแล้วต่ำลง มันกำลังดิ่งมาตรงที่เธอยืน ก้าวหลบ แล้วตีมันตอนมันลงพื้น",
  "Teacher Wit. Kaew, from the night shift, has locked herself in the cold store to the south east. The key is in the foreman's office to the south west. Kahang fly under the roof of the weaving hall: you'll hear their winnowing-basket wings. When one whistles high and falling, it's diving at where you stand. Step aside, and hit it while it's on the ground")
t("m14.complete", "แก้วปลอดภัยแล้ว. กด Enter", "Kaew is safe. Press Enter")
t("stage.m14.rescue", "หาแก้วในห้องเย็น ต้องมีกุญแจห้องเย็น", "Find Kaew in the cold store; you need the cold store key")
t("stage.m14.extract", "พาแก้วกลับไปที่จุดอพยพ", "Lead Kaew back to the exit")
t("m15.title", "บทที่ 4 ภารกิจที่ 15 โรงไฟฟ้า", "Chapter 4, mission 15, the power plant")
t("m15.briefing", "ครูวิทย์. กังหันอยู่กลางห้องโถงกังหัน. กด E เพื่อเดินเครื่อง แล้วยันไว้หนึ่งร้อยวินาทีจนไฟเต็ม. เสียงเครื่องจะเรียกทุกอย่างในโรงไฟฟ้ามาหาเธอ. ปั๊มน้ำสี่ตัวรอบกังหันใช้บังหมุดย้ำได้",
  "Teacher Wit. The turbine is in the middle of the turbine hall. Press E to start it, then hold for one hundred seconds until it's at full power. The noise will bring everything in the plant to you. The four pumps around the turbine will shield you from rivets")
t("m15.complete", "กังหันเดินเต็มกำลังแล้ว. กด Enter", "The turbine is at full power. Press Enter")
t("stage.m15.defend", "ไปที่กังหันกลางห้องโถง แล้วกด E เพื่อเดินเครื่อง", "Go to the turbine in the middle of the hall and press E to start it")
t("m16.title", "บทที่ 4 ภารกิจที่ 16 ลานหม้อแปลง", "Chapter 4, mission 16, the transformer yard")
t("m16.briefing", "ครูวิทย์. ปู่โสมเฝ้าลานหม้อแปลง. ตราบใดที่เสาไฟสี่ต้นรอบลานยังฮัมอยู่ อาวุธแทบทำอะไรมันไม่ได้. เดินไปที่เสา กด E แล้วอยู่ใกล้เสาสามวินาทีเพื่อตัดไฟ บีคอนจะพาไปเสาที่ยังมีไฟ. เมื่อได้ยินเสียงไฟฟ้าประจุดังขึ้น มันจะปล่อยสายฟ้าใส่คนที่ใกล้ที่สุดในระยะเก้าเมตรที่มองเห็นกัน ให้หลบหลังตู้หม้อแปลง. ตัดครบสี่ต้น มันจะชะงัก ยิงตอนนั้น. แต่มันจะเดินไปจุดไฟเสากลับ ถ้าได้ยินว่ามันเดิน ตามไปตัดใหม่",
  "Teacher Wit. Pu Som guards the transformer yard. As long as any of the four pylons around the yard hums, your weapons can barely touch him. Go to a pylon, press E and stay close for three seconds to cut it; the beacon leads to the pylons that still have power. When you hear the crackle of a charge building, he will strike the nearest person within nine metres he can see: get behind a transformer box. Cut all four and he staggers: shoot then. He will walk to a pylon to wake it again. When you hear him walking, follow and cut it again")
t("m16.complete", "ปู่โสมสงบแล้ว. บทที่ 4 จบ. กด Enter", "Pu Som is at rest. Chapter 4 complete. Press Enter")
t("stage.m16.boss", "ตัดเสาไฟแล้วสงบปู่โสมที่ลานหม้อแปลง", "Cut the pylons and lay Pu Som to rest in the transformer yard")
t("chapter.4.done", "บทที่ 4 นิคมอุตสาหกรรม จบแล้ว. บทที่ 5 หอกระจายเสียง บทสุดท้าย เปิดแล้ว ไปคุยกับครูวิทย์", "Chapter 4, the industrial estate, is complete. Chapter 5, the broadcast tower, the last chapter, is open: talk to Teacher Wit")
t("tape_13.text", "เสียงหัวหน้ากะ. ประกาศเสียงตามสายบอกให้ทุกคนอยู่ในโรงงานต่อ ห้ามกลับบ้าน. คนงานยืนฟังลำโพงนิ่งๆ ทั้งกะ แล้วเดินออกไปพร้อมกันเหมือนถูกเรียก. ผมไม่ได้ยินอะไรเลยเพราะหูผมเสียข้างหนึ่ง",
  "The shift leader. The PA said everyone must stay in the factory, nobody goes home. The workers stood still listening to the speakers all shift, then walked out together as if called. I heard nothing; I'm deaf in one ear")
t("tape_14.text", "เสียงแก้วกระซิบ. หนูซ่อนในห้องเย็นเพราะลำโพงไม่มีในนี้. ข้างนอกมีอะไรบินอยู่ใต้หลังคา เสียงเหมือนกระด้งตีลม. ยายหนูเรียกมันว่ากระหัง",
  "Kaew whispering. I hid in the cold store because there are no speakers in here. Something flies about under the roof, like winnowing baskets beating the air. My grandmother called it a kahang")
t("tape_15.text", "เสียงวิศวกร. ไฟจากกังหันไม่ได้ไปที่เมือง มันถูกส่งไปที่ลานหม้อแปลงแล้วขึ้นสายส่งไปหอกลางโดยตรง. คนแก่แถวนี้บอกว่าลานนั้นสร้างทับที่ของปู่โสม และปู่โสมไม่เคยยอมให้ใครเอาอะไรไป",
  "The engineer. The turbine's power doesn't go to the city: it's sent to the transformer yard and straight up the line to the central tower. The old folk say the yard was built on Pu Som's ground, and Pu Som never lets anyone take anything away")
t("tape_16.text", "เสียงทางการ. ระยะที่สามเสร็จสมบูรณ์. นิคมอุตสาหกรรมจ่ายไฟให้หอกลางเต็มกำลัง. ผู้ปกปักษ์ในลานหม้อแปลงทำหน้าที่ได้ดี. ระยะสุดท้าย การกระจายเสียงทั่วประเทศ จะเริ่มจากหอกลางในคืนเดือนดับถัดไป. ลงนาม คณะกรรมการกระจายเสียง",
  "An official voice. Phase three is complete. The industrial estate supplies the central tower at full power. The guardian in the transformer yard is performing well. The final phase, the nationwide broadcast, begins from the central tower on the next moonless night. Signed, the Broadcasting Committee")
t("pusom.intro", "เสาไฟทั้งสี่ฮัมดังขึ้น ปู่โสมลุกขึ้นกลางลาน", "All four pylons hum louder. Pu Som rises in the middle of the yard")
t("pusom.stunned", "ไฟดับหมด ปู่โสมชะงัก ยิงเลย", "The power's gone. Pu Som staggers: shoot now")
t("pusom.dead", "เสียงฮัมเงียบลง ปู่โสมทรุดลงกับพื้นแล้วสลายไป", "The hum dies away. Pu Som sinks to the ground and fades")
t("pusom.spoils", "คุณได้ {0}. เหรียญปู่โสมลดความเสียหายจากผี", "You receive {0}. Pu Som's coin softens ghosts' blows")
t("pusom.summon", "ปู่โสมเรียกคนงานของมัน ช่างหมุดย้ำกำลังมา", "Pu Som calls his workers. Riveters are coming")
t("pusom.summon2", "เสียงกระด้งตีลมเหนือหัว กระหังกำลังมา", "Winnowing baskets beat the air overhead. Kahang are coming")
t("pusom.repower", "ปู่โสมจุดไฟเสากลับแล้ว เหลือเสาที่มีไฟ {0} ต้น", "Pu Som has woken a pylon. {0} pylons have power")
t("pusom.walks", "ปู่โสมเดินไปที่เสาที่ดับ", "Pu Som is walking to a dead pylon")
t("pylon.cutting", "กำลังตัดไฟ อยู่ใกล้เสา {0} วินาที", "Cutting the power. Stay by the pylon for {0} seconds")
t("pylon.stopped", "หยุดตัดไฟแล้ว", "Stopped cutting")
t("pylon.off", "ตัดไฟเสาแล้ว เหลือ {0} ต้น", "Pylon cut. {0} left")
t("pylon.allOff", "ตัดไฟครบทุกต้นแล้ว", "Every pylon is cut")
t("radar.pylonOn", "เสาไฟที่ยังมีไฟ {0} {1} เมตร", "a live pylon, {0} {1} metres")
t("radar.pylonOff", "เสาไฟที่ดับแล้ว {0} {1} เมตร", "a dead pylon, {0} {1} metres")
t("radar.vent", "ช่องไอน้ำ {0} {1} เมตร", "a steam vent, {0} {1} metres")
t("radar.overhead", "มีบางอย่างบินอยู่ข้างบน {0} {1} เมตร", "something flying overhead, {0} {1} metres")
t("mine.placed", "วางทุ่นระเบิดไฟฟ้าแล้ว พร้อมใช้ในอึดใจ", "Shock mine down. Armed in a moment")

# ---- Phase 3e: chapter 5, the broadcast tower, and the ending
t("enemy.listener", "ผู้ฟัง", "Listener")
t("enemy.pret", "เปรต", "Pret")
t("enemy.announcer", "ผู้ประกาศ", "The Announcer")
t("m17.title", "บทที่ 5 ภารกิจที่ 17 ลานหน้าหอ", "Chapter 5, mission 17, the tower plaza")
t("m17.briefing", "ครูวิทย์. ลานหน้าหอกระจายเสียงมีลำโพงบนเสาสี่ต้น ทุกสิบสองวินาทีมันจะประกาศ ศัตรูรอบๆ จะถูกเสียงประกาศไล่มาหาเธอ. ไปที่ลำโพง กด E แล้วอยู่ใกล้สองวินาทีเพื่อดึงสายออก ลำโพงที่ยังเปิดอยู่มีเสียงซ่าเบาๆ บีคอนจะพาไป. ระวังผู้ฟัง พวกมันตาบอด หาเราด้วยเสียงอย่างเดียว ได้ยินเสียงดีดลิ้นเมื่อไหร่ ให้ย่อง",
  "Teacher Wit. The plaza in front of the broadcast tower has four speakers on poles. Every twelve seconds they broadcast, and the broadcast drives every enemy nearby straight at you. Go to a speaker, press E and stay close for two seconds to rip out its wires. A live speaker crackles softly; the beacon will lead you. Watch for the listeners: they're blind and hunt by sound alone. When you hear tongue clicks, sneak")
t("m17.complete", "ลำโพงเงียบหมดแล้ว. กด Enter", "Every speaker is silent. Press Enter")
t("stage.m17.silence", "ปิดลำโพงบนลาน ปิดแล้ว {0} จาก {1} ตัว", "Silence the plaza speakers: {0} of {1}")
t("m18.title", "บทที่ 5 ภารกิจที่ 18 ชั้นสตูดิโอ", "Chapter 5, mission 18, the studio floor")
t("m18.briefing", "ครูวิทย์. ต่ายขังตัวเองในห้องควบคุมหลักทางใต้ของทางเดิน. กุญแจอยู่ในห้องดีเจ สตูดิโอที่สองทางเหนือ. ในชั้นนี้มีเปรต ตัวสูงเกือบถึงเพดาน แขนยาว เอื้อมได้ไกล ได้ยินเสียงหวีดแหลมจากข้างบน ให้ถอยห่างไว้ น้ำมนต์ทำให้มันเซ. แบบแปลนปืนคลื่นเสียงน่าจะอยู่ในห้องเก็บอุปกรณ์ประกอบฉาก",
  "Teacher Wit. Tai has locked himself in master control, south of the corridor. The key is in the DJ booth, the second studio to the north. There is a pret on this floor: it stands almost to the ceiling and its long arms reach far. When you hear a thin whistle from above, keep your distance. Holy water makes it reel. The sonic gun blueprint should be in the props store")
t("m18.complete", "ต่ายปลอดภัยแล้ว. กด Enter", "Tai is safe. Press Enter")
t("stage.m18.rescue", "หาต่ายในห้องควบคุมหลัก ต้องมีกุญแจห้องควบคุมหลัก", "Find Tai in master control; you need the master control key")
t("stage.m18.extract", "พาต่ายกลับไปที่จุดอพยพ", "Lead Tai back to the exit")
t("m19.title", "บทที่ 5 ภารกิจที่ 19 ห้องเครื่องลิฟต์", "Chapter 5, mission 19, the lift machine room")
t("m19.briefing", "ครูวิทย์. แผงควบคุมลิฟต์อยู่กลางชุดเฟืองยกในห้องเครื่อง. กด E เพื่อเดินเครื่อง แล้วยันไว้หนึ่งร้อยสิบวินาทีจนลิฟต์ขึ้นถึงยอด. ลำโพงในห้องนี้ยังประกาศอยู่สามตัว ถ้ามีเวลา ปิดมันก่อนเดินเครื่อง",
  "Teacher Wit. The lift console stands in the middle of the winding gear in the machine room. Press E to start it, then hold for one hundred and ten seconds until the lift reaches the top. Three speakers in this room are still broadcasting; if there's time, silence them before you start")
t("m19.complete", "ลิฟต์ถึงยอดหอแล้ว. กด Enter", "The lift has reached the top. Press Enter")
t("stage.m19.defend", "ไปที่แผงควบคุมลิฟต์ แล้วกด E เพื่อเดินเครื่อง", "Go to the lift console and press E to start it")
t("m20.title", "บทที่ 5 ภารกิจที่ 20 ห้องออกอากาศ", "Chapter 5, mission 20, the broadcast hall")
t("m20.briefing", "ครูวิทย์. ผู้ประกาศอยู่ในลำโพงห้าตัวรอบห้องออกอากาศ. มันจะพูดจากตัวหนึ่ง แล้วลำโพงอีกสองตัวสะท้อนเสียงตามหลังเล็กน้อย. หันไปหาเสียงที่มาก่อน แล้วยิงภายในสี่วินาที ถ้าช้า มันจะประกาศ ทุกคนเจ็บ และผู้ฟังจะมาเพิ่ม. เมื่อเลือดมันเหลือครึ่ง มันจะลงมาเป็นร่างกลางห้อง เดินช้า แต่ปล่อยคลื่นเสียงเป็นรูปกรวยไปข้างหน้า ได้ยินเสียงประจุดังขึ้น ให้หลบออกด้านข้างหรือหลังโต๊ะ แล้วยิงตอนมันเซ",
  "Teacher Wit. The Announcer lives in the five speakers around the broadcast hall. It speaks from one, and two others echo it a moment later. Turn to the voice that came first and fire within four seconds. Too slow, and it broadcasts: everyone is hurt and more listeners come. At half health it comes down into a body in the middle of the hall. It walks slowly but blasts a cone of sound ahead of it: when you hear the charge rising, step out to the side or behind a desk, then shoot while it reels")
t("m20.complete", "ผู้ประกาศเงียบแล้ว. กด Enter", "The Announcer is silent. Press Enter")
t("stage.m20.boss", "ทำให้ผู้ประกาศเงียบ", "Silence the Announcer")
t("chapter.5.done", "บทที่ 5 หอกระจายเสียง จบแล้ว. คุณจบเรื่องคืนที่เมืองดับแล้ว", "Chapter 5, the broadcast tower, is complete. You have finished Silent City")
t("tape_17.text", "เสียงชายหนุ่มเบาๆ. เขาบอกให้เราฟัง ฟังทุกคืน ยิ่งฟังยิ่งไม่ต้องใช้ตา. ตอนนี้ผมไม่เห็นอะไรแล้ว แต่ผมได้ยินเสียงหัวใจของคนในห้องข้างๆ. ผมหิว",
  "A young man, quietly. They told us to listen, every night. The more we listened, the less we needed our eyes. I can't see anything now, but I can hear the heartbeat of the people in the next room. I'm hungry")
t("tape_18.text", "เสียงต่าย. สัญญาณไม่ได้อยู่ในคำพูด มันอยู่ใต้คำพูด และมันไม่ได้ส่งทางเสียงอย่างเดียว ไฟกะพริบบนยอดหอกะพริบตามจังหวะเดียวกัน. คนที่ทั้งได้ยินและเห็นถูกพาไปหมด. คนตาบอด คนหูหนวก รอด. ครูวิทย์ ถ้าได้ยินนี่ คนที่ครูส่งไปทุกคืน นั่นคือเหตุผลที่เขารอดมาได้",
  "Tai. The signal isn't in the words, it's under them, and it doesn't travel by sound alone: the beacon lights on top of the tower flash in the same rhythm. Everyone who both heard and saw was taken. The blind survived. The deaf survived. Teacher Wit, if you hear this: the one you send out every night, that's why they've survived")
t("tape_19.text", "เสียงวิศวกรหอ. ผู้ประกาศไม่ใช่คน. มันคือเสียงของท่านประธาน ที่บันทึกไว้แล้วเล่นวนซ้ำจนเสียงนั้นมีชีวิตของมันเอง. คณะกรรมการไม่มีใครเหลือแล้ว เหลือแต่เสียง",
  "The tower engineer. The Announcer is not a person. It is the chairman's voice, recorded and played in a loop until the voice came alive on its own. There is nobody left on the committee. Only the voice")
t("tape_20.text", "เสียงชายชรา เหนื่อยมาก. ถึงใครก็ตามที่ปิดมันได้. เราอยากให้คนทั้งประเทศได้ยินเสียงเดียวกัน เราคิดว่านั่นคือความสงบ. เราผิด. ความเงียบที่คุณกำลังจะได้ยิน ขอให้มันเป็นของคุณ",
  "An old man, very tired. To whoever manages to turn it off. We wanted the whole country to hear one voice. We thought that was peace. We were wrong. The silence you're about to hear: may it be yours")
t("announcer.intro", "ลำโพงทุกตัวในห้องเปิดพร้อมกัน ผู้ประกาศเริ่มพูด", "Every speaker in the hall switches on at once. The Announcer begins to speak")
t("announcer.stunned", "ผู้ประกาศเซ ยิงเลย", "The Announcer reels. Shoot now")
t("announcer.dead", "เสียงของผู้ประกาศแตกเป็นเสียงซ่า แล้วเงียบสนิท", "The Announcer's voice breaks into static, then into complete silence")
t("announcer.spoils", "คุณได้ {0}", "You receive {0}")
t("announcer.summon", "เสียงหวีดจากเพดาน เปรตกำลังมา", "A whistle from the ceiling. A pret is coming")
t("announcer.phase2", "ลำโพงทุกตัวดับ เสียงรวมตัวเป็นร่างกลางห้อง", "Every speaker dies. The voice gathers into a body in the middle of the hall")
t("speaker.cutting", "กำลังดึงสาย อยู่ใกล้ลำโพง {0} วินาที", "Ripping out the wires. Stay by the speaker for {0} seconds")
t("speaker.stopped", "หยุดดึงสายแล้ว", "Stopped")
t("speaker.off", "ลำโพงเงียบแล้ว เหลือ {0} ตัว", "Speaker silenced. {0} left")
t("speaker.allOff", "ลำโพงเงียบหมดแล้ว", "Every speaker is silent")
t("radar.speakerOn", "ลำโพงที่ยังประกาศ {0} {1} เมตร", "a live speaker, {0} {1} metres")
t("radar.speakerOff", "ลำโพงที่เงียบแล้ว {0} {1} เมตร", "a silenced speaker, {0} {1} metres")
t("ending.title", "ฉากจบ เช้าวันแรก", "Ending: the first morning")
t("ending.1", "เสียงของผู้ประกาศแตกเป็นเสียงซ่า แล้วเงียบ. เป็นความเงียบจริงๆ ครั้งแรกตั้งแต่คืนที่เมืองดับ",
  "The Announcer's voice breaks into static, and then it stops. It is real silence, the first since the night the city went dark")
t("ending.2", "ทั่วทั้งเมือง พวกกลวงหยุดเดิน. บางตัวล้มลงตรงนั้น บางตัวนั่งลงช้าๆ. บางคนกะพริบตา แล้วถามว่าที่นี่ที่ไหน",
  "All over the city, the Hollow stop walking. Some fall where they stand. Some sit down slowly. Some blink, and ask where they are")
t("ending.3", "ต่ายเปิดเครื่องส่งใหม่ในคลื่นที่สะอาด. ครูวิทย์ยื่นไมโครโฟนให้คุณ เพราะคุณคือคนที่ฟังเมืองนี้ได้ดีที่สุด",
  "Tai restarts the transmitter on a clean channel. Teacher Wit hands you the microphone, because you are the one who has listened to this city best")
t("ending.4", "คุณพูดว่า ที่นี่ศูนย์พักพิง. ถ้าคุณได้ยินเสียงนี้ คุณไม่ได้อยู่คนเดียว. เดินตามเสียงมา",
  "You say: this is the shelter. If you can hear this, you are not alone. Follow the sound")
t("ending.5", "ป้าแดงทำกับข้าวเลี้ยงทุกคน ช่างต้นซ่อมวิทยุให้ทุกบ้าน หมอนิดดูแลคนที่ตื่นขึ้นมา ครูวิทย์เริ่มอัดเทปม้วนใหม่ ม้วนที่ไม่มีเรื่องน่ากลัว",
  "Aunt Daeng cooks for everyone. Ton fixes a radio for every home. Dr Nid looks after those who woke up. Teacher Wit starts recording new tapes, ones with nothing frightening on them")
t("ending.6", "เสียงเช้ากลับมา. นกร้อง มอเตอร์ไซค์คันแรกสตาร์ต ระฆังวัดดังไกลๆ. คืนที่เมืองดับจบลงแล้ว",
  "The sounds of morning return. Birds. The first motorbike starting up. A temple bell far away. The night the city went dark is over")
t("ending.credits", "เครดิต", "Credits")
t("ending.again", "ฟังฉากจบอีกครั้ง", "Hear the ending again")
t("ending.back", "กลับศูนย์พักพิง", "Back to the shelter")
t("credits.1", "คืนที่เมืองดับ Silent City", "Silent City, คืนที่เมืองดับ")
t("credits.2", "สร้างโดย Peera Pilarit", "Created by Peera Pilarit")
t("credits.3", "ร่วมเขียนโค้ดและเนื้อเรื่องกับ Claude", "Code and story written with Claude")
t("credits.4", "เสียงพากย์: รอใส่รายชื่อนักพากย์", "Voice cast: to be announced")
t("credits.5", "เสียงสามมิติ OpenAL Soft สัญญาอนุญาต LGPL. อ่านหน้าจอผ่าน NVDA Controller Client ของ NV Access สัญญาอนุญาต LGPL",
  "3D audio: OpenAL Soft, LGPL. Screen reader output: NVDA Controller Client by NV Access, LGPL")
t("credits.6", "ขอบคุณผู้ทดสอบทุกคน ที่ช่วยฟังเมืองนี้ด้วยกัน", "Thank you to every tester who listened to this city with us")

root = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "data", "lang")
for i, code in enumerate(["th", "en"]):
    out = {k: v[i] for k, v in S.items()}
    with open(os.path.join(root, code + ".json"), "w", encoding="utf-8") as f:
        json.dump(out, f, ensure_ascii=False, indent=2)
        f.write("\n")
print(len(S), "strings")
