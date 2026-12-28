# Forest Game 3D — Polished Edition (Unity Built-in Render Pipeline)

مشروع لعبة أكشن ومغامرة 3D بلغة C# متوافق 100% مع **Unity Built-in Render Pipeline**، يتم فيه بناء المشهد الكامل، الخامات البرمجية، الشخصيات المفصّلة، الوحوش، الزعماء، المؤثرات، وواجهة المستخدم تلقائياً عبر سكربت المحرر دون الحاجة لأي ملفات أو حزم خارجية.

---

## طريقة التشغيل داخل Unity

1. افتح برنامج **Unity Hub** ثم أنشئ مشروعاً جديداً بنسخة **3D (Built-in Render Pipeline)** (أو افتح المجلد `d:\ForestGame_Unity` مباشرة).
2. انتظر حتى ينتهي Unity من تجميع (Compile) جميع سكربتات C#.
3. من الشريط العلوي داخل Unity Editor، اضغط على:
   **`Tools` → `Build Forest Game`**
4. سيقوم [ForestGameBuilder.cs](Assets/Editor/ForestGameBuilder.cs) تلقائياً بإنشاء:
   - خامات وصور نسيج برمجية (`Texture2D` للأرضية، المسار، لحاء الأشجار، الصخور، والصناديق الخشبية) داخل `Assets/Textures/` و`Assets/Materials/`.
   - غابة متصلة من 4 مراحل بأشجار متعددة الطبقات، أضواء نقطية (`Point Lights`) في المراحل المتقدمة، ومشاعل ملتهبة حول ساحة الزعيم النهائي.
   - شخصية اللاعب المفصّلة (درع، عباءة متحركة، ذراعان، ساقان، سيف بأثر ضوئي `TrailRenderer`، سوط بـ `LineRenderer`، وأجنحة مضيئة).
   - الأتباع والزعماء الأربعة بمجسمات مفصّلة وهالات طاقة وأشرطة صحة علوية.
   - واجهة المستخدم (`GameHUD`) شاملة شاشة البداية (**Main Menu**)، شريط الصحة المتدرج، وميض حواف الشاشة، وشاشتي الفوز والخسارة.
   - حفظ المشهد في `Assets/Scenes/ForestGame.unity` وإضافته إلى `Build Settings`.
5. اضغط **Play (▶)** ثم **Start Game** (أو `Enter`) للبدء!

---

## أزرار التحكم (Controls)

| الإجراء | الزر |
| --- | --- |
| بدء اللعب من القائمة الرئيسية | `Start Game` أو `Enter` / `Space` |
| الحركة في جميع الاتجاهات | `W` `A` `S` `D` (أو الأسهم) |
| الركض السريع (Sprint) | `Left Shift` / `Right Shift` |
| القفز | `Space` |
| المراوغة يميناً ويساراً (Dodge Roll + Invulnerability) | `Q` (يسار) / `E` (يمين) **أو** النقر المزدوج `A` مرتين / `D` مرتين |
| الهجوم بالسيف (أثر ضوئي + مدى قريب) | `Left Click` (زر الفأرة الأيسر) |
| الهجوم بالسوط (مدى بعيد بـ `LineRenderer`) | `Right Click` (زر الفأرة الأيمن) |
| تدوير الكاميرا (اختياري) | `Z` / `C` أو السحب بزر الفأرة الأوسط |
| إظهار / إخفاء قائمة التحكم | `H` |
| إعادة التشغيل عند الخسارة | `R` (أو زر الشاشة) |

### وسائل المساعدة (مفاتيح `1` – `5`)

| الرقم | الأداة | التأثير والمؤثرات |
| --- | --- | --- |
| `1` | **التفاحة (Apple)** | استعادة الصحة (`+50 HP`) مع وميض أخضر للشاشة ورقم شفاء طائر |
| `2` | **الدرع (Shield)** | تقليل الضرر المتلقى بنسبة `50%` لمدة `10` ثوانٍ مع كرة طاقة دوّارة حول اللاعب |
| `3` | **جرعة القوة (Power Potion)** | زيادة الضرر `+60%` لمدة `12` ثانية مع توهج ناري للسيف وهالة أرضية |
| `4` | **قنبلة الدخان (Smoke Bomb)** | سحابة دخان كثيفة تُربك الأعداء لمدة `5` ثوانٍ مع هالة نجوم دوّارة فوق رؤوسهم |
| `5` | **أداة الطيران (Flight Wings)** | تفتح الأجنحة المضيئة للطيران السريع أثناء القتال للهروب أو التفادي |

---

## التحسينات البصرية والتقنية المضافة

- **تصميم مفصّل وحركات برمجية (Procedural Animation):** تأرجح الذراعين والساقين وحركة العباءة أثناء المشي والركض، دوران سريع عند المراوغة، رفرفة الأجنحة عند الطيران، ورفع سلاح العدو ووميضه بالأحمر قبل الضربة (**Attack Telegraphing**).
- **شعور اللعب (Game Feel):** اهتزاز الكاميرا، توقف لحظي خاطف للضربة (**Hit-Stop**)، وميض أبيض/أحمر عند الضرر، أرقام ضرر وشفاء طائرة (`FloatingDamageNumber`)، وميض حواف الشاشة (`Screen Vignette`)، وجسيمات أوراق وحشرات مضيئة (Fireflies) تتحول إلى رماد وشرر في المراحل المتقدمة.
- **تدرّج الأجواء:** صباح دافئ (المرحلة 1) ← غروب برتقالي (المرحلة 2) ← غسق بنفسجي مع بلورات مضيئة (المرحلة 3) ← ليل مظلم وضباب قرمزي مع مشاعل نارية حول ساحة الزعيم النهائي (المرحلة 4).

---

## هيكل المجلدات (`Assets/`)

- `Assets/Editor/ForestGameBuilder.cs`: أداة بناء المشهد الكامل (`Tools/Build Forest Game`).
- `Assets/Scripts/Managers/`: `GameEnums.cs`, `StageData.cs`, `ForestAtmosphereController.cs`, `AmbientForestVfx.cs`, `GameManager.cs`.
- `Assets/Scripts/Player/`: `PlayerController.cs`, `PlayerCombat.cs`, `PlayerStats.cs`, `ThirdPersonCamera.cs`.
- `Assets/Scripts/Enemies/`: `EnemyBase.cs`, `MinionEnemy.cs`, `BossEnemy.cs`, `EnemyHealthBarUI.cs`.
- `Assets/Scripts/Combat/`: `IDamageable.cs`, `DamageInfo.cs`, `Projectile.cs`, `VfxFactory.cs`, `FloatingDamageNumber.cs`.
- `Assets/Scripts/Items/`: `AidItemData.cs`, `PickupItem.cs`, `BreakableCrate.cs`.
- `Assets/Scripts/UI/`: `GameHUD.cs`.
