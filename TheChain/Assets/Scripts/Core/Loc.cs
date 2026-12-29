using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TheChain
{
    // Localization: English is the key, Arabic is looked up. Includes Arabic letter shaping
    // (contextual forms + lam-alef) and right-to-left line layout, since Unity's text renderers don't do it.
    public static class Loc
    {
        public static bool Arabic { get; private set; } = PlayerPrefs.GetString("lang", DefaultLang()) == "ar";

        static string DefaultLang() => Application.systemLanguage == SystemLanguage.Arabic ? "ar" : "en";

        public static void SetLanguage(string lang)
        {
            PlayerPrefs.SetString("lang", lang);
            PlayerPrefs.Save();
            Arabic = lang == "ar";
        }

        public static string T(string en)
        {
            if (!Arabic || string.IsNullOrEmpty(en)) return en;
            return Ar.TryGetValue(en, out var ar) ? ar : en;
        }

        static readonly Dictionary<string, string> Ar = new Dictionary<string, string>
        {
            // Menus & HUD
            { "THE CHAIN", "السلسلة" }, { "Connected Minds", "عقول متصلة" },
            { "Continue", "متابعة" }, { "Chapters", "الفصول" }, { "Journal", "المفكرة" }, { "Settings", "الإعدادات" },
            { "Coins", "العملات" }, { "coins", "عملة" }, { "Stars", "النجوم" }, { "Language", "اللغة" }, { "English", "English" },
            { "Music", "الموسيقى" }, { "Sound effects", "المؤثرات الصوتية" }, { "On", "تشغيل" }, { "Off", "إيقاف" },
            { "Reset Progress", "إعادة ضبط التقدم" }, { "Progress reset.", "تمت إعادة ضبط التقدم." }, { "Back", "رجوع" },
            { "Locked", "مقفل" }, { "SOLVED", "تم الحل" }, { "Play", "العب" }, { "Replay", "إعادة" }, { "Map", "الخريطة" },
            { "Hint", "تلميح" }, { "Hints", "التلميحات" }, { "Begin", "ابدأ" }, { "Solved!", "تم الحل!" }, { "Solved", "الحل" },
            { "No hints", "بدون تلميحات" }, { "Used hints", "استخدمت تلميحات" }, { "Relic Shard", "شظية أثرية" },
            { "Shard still hidden", "الشظية ما زالت مخفية" }, { "New Journal entries recorded.", "سُجلت ملاحظات جديدة في المفكرة." },
            { "Stay", "البقاء" }, { "Next", "التالي" }, { "Next Chapter", "الفصل التالي" }, { "Chapter Complete", "اكتمل الفصل" }, { "Close", "إغلاق" },
            { "(locked)", "(مقفل)" }, { "free", "مجاني" }, { "Reveal hint", "اكشف التلميح" },
            { "Using any hint costs the ★ for 'no hints'.", "استخدام أي تلميح يُفقدك نجمة «بدون تلميحات»." },
            { "Nothing recorded yet.", "لا شيء مسجل بعد." }, { "Not enough coins.", "العملات غير كافية." },
            { "Relic Shard found!", "عثرت على شظية أثرية!" }, { "Relic Shard found in", "عُثر على شظية أثرية في" },
            { "Finish the previous chapter to open this one.", "أنهِ الفصل السابق لتفتح هذا الفصل." },
            { "Sealed", "مختوم" }, { "Enter", "ادخل" }, { "Hall", "القاعة" }, { "To the Hall", "إلى القاعة" },

            // Guns
            { "Shoot", "أطلق" },
            { "Bullets", "الرصاص" },
            { "bullets", "رصاصات" },
            { "Flintlock Pistol", "مسدس الصوان" },
            { "Revolver", "المسدس الدوّار" },
            { "Blunderbuss", "البندقية القصيرة" },
            { "Long Rifle", "البندقية الطويلة" },
            { "Repeater", "البندقية المتكررة" },
            { "Hand Cannon", "مدفع اليد" },
            { "One careful shot at a time.", "طلقة واحدة دقيقة في كل مرة." },
            { "Fires quickly.", "يطلق بسرعة." },
            { "A storm of shot. Best up close. Uses 2 bullets.", "عاصفة من الطلقات. الأفضل عن قرب. تستهلك رصاصتين." },
            { "Slow, but every bullet bites deep.", "بطيئة، لكن كل رصاصة تصيب بقوة." },
            { "Shot after shot, as long as you have bullets.", "طلقة بعد طلقة، ما دام معك رصاص." },
            { "One shot shakes the temple. Uses 3 bullets.", "طلقة واحدة تهز المعبد. يستهلك 3 رصاصات." },
            { "You take the gun:", "أخذت السلاح:" },
            { "Look for boxes of bullets on every floor.", "ابحث عن صناديق الرصاص في كل طابق." },
            { "And a new gun:", "وسلاحًا جديدًا:" },
            { "And a big box of bullets!", "وصندوقًا كبيرًا من الرصاص!" },
            { "Not enough bullets for this gun. You draw the blade.", "لا يكفي الرصاص لهذا السلاح. تسحب النصل." },
            { "Out of bullets! You draw the blade. Find a box of bullets.", "نفد الرصاص! تسحب النصل. ابحث عن صندوق رصاص." },

            // Floors and monsters
            { "Floor", "الطابق" },
            { "Blade", "النصل" },
            { "Charms", "التمائم" },
            { "Attack", "هجوم" },
            { "Try again", "حاول مرة أخرى" },
            { "The monster caught you!", "أمسك بك الوحش!" },
            { "You start this floor again. Everything you found and solved is still yours.", "ستبدأ هذا الطابق من جديد. كل ما وجدته وحللته ما زال معك." },
            { "Find the Keeper's Blade.", "اعثر على نصل الحارس." },
            { "Beat the monster to get its key.", "اهزم الوحش لتأخذ مفتاحه." },
            { "Take the key to the stairs.", "خذ المفتاح إلى الدرج." },
            { "The stairs up are open.", "الدرج إلى الأعلى مفتوح." },
            { "Beat the master of the temple.", "اهزم سيد المعبد." },
            { "The way is clear. Finish the temple's last puzzle.", "الطريق آمن. أكمل اللغز الأخير في المعبد." },
            { "The stairs are barred. The monster on this floor carries the key.", "الدرج مسدود بالقضبان. وحش هذا الطابق يحمل المفتاح." },
            { "The key turns. The stairs are open!", "يدور المفتاح. الدرج مفتوح الآن!" },
            { "Keeper's Blade", "نصل الحارس" },
            { "Key to floor", "مفتاح الطابق" },
            { "Power Stone", "حجر القوة" },
            { "Guardian Charm", "تميمة الحماية" },
            { "Coral Key", "المفتاح المرجاني" },
            { "Chapter 3 Key", "مفتاح الفصل الثالث" },
            { "You take the KEEPER'S BLADE. Somewhere in the temple, something wakes up.", "أخذت نصل الحارس. في مكان ما من المعبد، استيقظ شيء ما." },
            { "A GUARDIAN CHARM! If a monster catches you, it breaks instead of you.", "تميمة حماية! إذا أمسك بك وحش فستنكسر هي بدلًا منك." },
            { "Inside: 40 coins and a GUARDIAN CHARM! If a monster catches you, it breaks instead of you.", "في الداخل: 40 عملة وتميمة حماية! إذا أمسك بك وحش فستنكسر هي بدلًا منك." },
            { "A heavy key, dropped by a monster. It opens the stairs to the next floor.", "مفتاح ثقيل أسقطه وحش. يفتح الدرج إلى الطابق التالي." },
            { "It has seen you. RUN, or strike it with the blade when it comes close!", "لقد رآك. اهرب، أو اضربه بالنصل عندما يقترب!" },
            { "Something moves in the dark...", "شيء ما يتحرك في الظلام..." },
            { "Another monster has come. This one is stronger.", "جاء وحش آخر. هذا أقوى." },
            { "You beat it! It dropped a KEY and a POWER STONE.", "هزمته! أسقط مفتاحًا وحجر قوة." },
            { "You beat it! It dropped a POWER STONE.", "هزمته! أسقط حجر قوة." },
            { "You beat it!", "هزمته!" },
            { "You take the KEY. It opens the stairs to the next floor.", "أخذت المفتاح. يفتح الدرج إلى الطابق التالي." },
            { "You take the POWER STONE. The blade burns brighter: it hits harder now.", "أخذت حجر القوة. يتوهج النصل أكثر: ضربته أقوى الآن." },
            { "Your charm breaks and throws the monster back. Run!", "انكسرت تميمتك وقذفت الوحش إلى الخلف. اهرب!" },
            { "Open the bronze chest", "افتح الصندوق البرونزي" },
            { "Open the coral chest", "افتح الصندوق المرجاني" },
            { "Locked. The keyhole is ringed with coral.", "مقفل. ثقب المفتاح محاط بالمرجان." },
            { "You take the CORAL KEY. It must open a chest somewhere.", "أخذت المفتاح المرجاني. لا بد أنه يفتح صندوقًا في مكان ما." },
            { "A shadow lies over the altar. Its master still walks this floor. Beat it first.", "يخيّم ظل على المذبح. سيده ما زال يمشي في هذا الطابق. اهزمه أولًا." },
            { "The Heart is dark. The Tide King still rules this floor. Beat him first.", "القلب مظلم. ملك المد ما زال يحكم هذا الطابق. اهزمه أولًا." },
            { "Four empty sockets. Parts of the Heart found:", "أربعة تجاويف فارغة. أجزاء القلب التي وجدتها:" },
            { "The Stone Guardian", "الحارس الحجري" },
            { "The Hungry Shade", "الظل الجائع" },
            { "The Horned King", "الملك ذو القرون" },
            { "The Drowned Guard", "الحارس الغريق" },
            { "The Deep One", "ساكن الأعماق" },
            { "The Tide King", "ملك المد" },
            { "The Crypt", "السرداب" },
            { "The Ossuary", "حجرة العظام" },
            { "The Shadow Cloister", "رواق الظلال" },
            { "The Bone Gallery", "ممر العظام" },
            { "The Horned King's Hall", "قاعة الملك ذي القرون" },
            { "The Star Chapel", "مصلى النجمة" },
            { "The Great Hall", "القاعة الكبرى" },
            { "The Flooded Passage", "الممر المغمور" },
            { "The Hall of Statues", "قاعة التماثيل" },
            { "The Coral Gallery", "ممر المرجان" },
            { "The Drowned Hall", "القاعة الغارقة" },
            { "The Tide Throne", "عرش المد" },
            { "The Abyss Chapel", "مصلى الأعماق" },
            { "Look closer: Vessels", "انظر عن قرب: الأوعية" },
            { "Look closer: Braziers", "انظر عن قرب: المواقد" },
            { "Look closer: Balance", "انظر عن قرب: الميزان" },
            { "Look closer: Chimes", "انظر عن قرب: الأجراس" },
            { "Look closer: The Heart Gate", "انظر عن قرب: بوابة القلب" },
            { "A part of the Heart, from the Shrine of Water. It is engraved with a 4.", "جزء من القلب، من مزار الماء. منقوش عليه الرقم 4." },
            { "A part of the Heart, from the Shrine of Fire. It is engraved with a 5.", "جزء من القلب، من مزار النار. منقوش عليه الرقم 5." },
            { "A part of the Heart, from the Shrine of Earth. It is engraved with a 9.", "جزء من القلب، من مزار الأرض. منقوش عليه الرقم 9." },
            { "A part of the Heart, from the Shrine of Winds. It is engraved with a 3.", "جزء من القلب، من مزار الريح. منقوش عليه الرقم 3." },
            { "A key grown over with coral. It opens a chest somewhere in this temple.", "مفتاح نما عليه المرجان. يفتح صندوقًا في مكان ما من هذا المعبد." },
            { "Rare artifact: the second link of the Chain.", "قطعة نادرة: الحلقة الثانية من السلسلة." },
            { "It opens the way to the Silent Library.", "يفتح الطريق إلى المكتبة الصامتة." },

            // Exploring (walkable chapters)
            { "Use", "استخدم" }, { "Try", "جرّب" }, { "Explore", "استكشف" }, { "Bag", "الحقيبة" }, { "Take:", "خذ:" },
            { "You take the", "أخذت" }, { "Puzzle solved!", "تم حل اللغز!" },
            { "Bronze Key", "المفتاح البرونزي" }, { "Silver Key", "المفتاح الفضي" }, { "Star Fragment", "شظية النجمة" },
            { "Stone Crown", "التاج الحجري" }, { "Stone Hand", "اليد الحجرية" }, { "Stone Bowl", "الوعاء الحجري" },
            { "Chapter 2 Key", "مفتاح الفصل الثاني" }, { "The First Link", "الحلقة الأولى" },
            { "A heavy bronze key, found in the box.", "مفتاح برونزي ثقيل وجدته في الصندوق." },
            { "Engraved on it: \"Open what remembers.\"", "منقوش عليه: «افتح ما يتذكّر.»" },
            { "A small stone point. It looks broken off something bigger.", "طرف حجري صغير. يبدو أنه انكسر من شيء أكبر." },
            { "A stone crown with five spikes along one edge.", "تاج حجري له خمسة أطراف مدببة على حافة واحدة." },
            { "A stone hand with spread fingers.", "يد حجرية بأصابع مفرودة." },
            { "A shallow stone bowl.", "وعاء حجري ضحل." },
            { "It opens the way to the Sunken Temple.", "يفتح الطريق إلى المعبد الغارق." },
            { "Rare artifact: the first link of the Chain.", "قطعة أثرية نادرة: الحلقة الأولى من السلسلة." },
            { "Read: The Letter", "اقرأ: الرسالة" },
            { "\"Every answer creates another question.\"\n\nBelow the words: a circle drawn from four overlapping shapes. The sign of the Chain.",
              "«كل إجابة تصنع سؤالًا آخر.»\n\nوتحت الكلمات: دائرة مرسومة من أربعة أشكال متداخلة. علامة السلسلة." },
            { "Examine this side", "افحص هذا الجانب" }, { "The Box", "الصندوق" },
            { "The side under the sun.\nOne dot is carved here.", "الجانب الذي تحت الشمس.\nنُقشت هنا نقطة واحدة." },
            { "Four dots are carved on this side.", "نُقشت أربع نقاط على هذا الجانب." },
            { "This side is smooth. Nothing is carved here.", "هذا الجانب أملس. لا شيء منقوش هنا." },
            { "Try the lock", "جرّب القفل" }, { "Box Lock", "قفل الصندوق" }, { "The box is already open.", "الصندوق مفتوح بالفعل." },
            { "The lock doesn't move.", "القفل لا يتحرك." },
            { "Inside the box: a heavy BRONZE KEY.", "داخل الصندوق: مفتاح برونزي ثقيل." },
            { "Open the door", "افتح الباب" }, { "The bronze key turns. The door opens.", "يدور المفتاح البرونزي. ينفتح الباب." },
            { "Locked. There is a bronze keyhole.", "مقفل. هناك ثقب مفتاح برونزي." },
            { "Place a piece on the pedestal", "ضع قطعة على المنصة" }, { "Turn the crown", "أدر التاج" }, { "Look at the sun", "انظر إلى الشمس" },
            { "Place which piece?", "أي قطعة تضع؟" }, { "Its shadow is nothing like the sun.", "ظلها لا يشبه الشمس أبدًا." },
            { "The crown's shadow falls on the wall. Turn it.", "يسقط ظل التاج على الجدار. أدره." },
            { "The sun on the wall glows.", "الشمس على الجدار تتوهج." },
            { "Examine the stone gate", "افحص البوابة الحجرية" }, { "A heavy stone gate. It won't move.", "بوابة حجرية ثقيلة. لن تتحرك." },
            { "Examine the wall", "افحص الجدار" }, { "The Wall", "الجدار" },
            { "The silver key turns. The wall slides open.", "يدور المفتاح الفضي. ينزلق الجدار مفتوحًا." },
            { "A tiny silver keyhole is hidden in the stone. Around it, almost worn away:\n\n\"What is remembered is kept behind me.\"",
              "ثقب مفتاح فضي صغير مخفي في الحجر. وحوله نقش يكاد يُمحى:\n\n«ما يُتذكَّر محفوظ خلفي.»" },
            { "Turn the left wheel", "أدر العجلة اليسرى" }, { "Turn the middle wheel", "أدر العجلة الوسطى" }, { "Turn the right wheel", "أدر العجلة اليمنى" },
            { "Only the light you found may begin.\nThe one who sees stands between.\nThe night closes the path.",
              "وحده النور الذي وجدته يبدأ.\nالذي يرى يقف في المنتصف.\nالليل يغلق الطريق." },
            { "Read the inscription", "اقرأ النقش" }, { "The Inscription", "النقش" },
            { "\"Only the light you found may begin.\"\n\"The one who sees stands between.\"\n\"The night closes the path.\"",
              "«وحده النور الذي وجدته يبدأ.»\n«الذي يرى يقف في المنتصف.»\n«الليل يغلق الطريق.»" },
            { "Examine the carvings", "افحص النقوش" }, { "Carvings", "نقوش" },
            { "A moon carved in three phases: I, II, III.\n\nNext to it, an eye with a single pupil.", "قمر منحوت في ثلاثة أطوار: I، II، III.\n\nوبجانبه عين ببؤبؤ واحد." },
            { "Examine the cracked star", "افحص النجمة المكسورة" }, { "The Cracked Star", "النجمة المكسورة" },
            { "A star with five points. One point has broken off, and it is nowhere to be seen.", "نجمة لها خمسة أطراف. انكسر أحدها ولا أثر له في أي مكان." },
            { "Examine the pillars", "افحص الأعمدة" }, { "Five Pillars", "خمسة أعمدة" },
            { "Five pillars, carved in order:\n\nthe Sun   ·   13   ·   25   ·   49   ·   ?", "خمسة أعمدة منقوشة بالترتيب:\n\nالشمس   ·   13   ·   25   ·   49   ·   ؟" },
            { "Turn the floor dial", "أدر القرص الأرضي" }, { "Floor Dial", "القرص الأرضي" }, { "The dial is locked at 97.", "القرص مثبت على 97." },
            { "The chest opens. Inside: the SILVER KEY. \"Open what remembers.\"", "ينفتح الصندوق. بداخله: المفتاح الفضي. «افتح ما يتذكّر.»" },
            { "Open the chest", "افتح الصندوق" }, { "The chest is empty now.", "الصندوق فارغ الآن." },
            { "The chest is locked tight. Something else must open it.", "الصندوق مقفل بإحكام. شيء آخر يجب أن يفتحه." },
            { "Study the map", "ادرس الخريطة" }, { "The Map", "الخريطة" },
            { "A map of the temple. A path runs through four rooms, each marked only with a number:\n\n7  →  1  →  3  →  5\n\nThe last room is not drawn. Four stone rings wait below the map.",
              "خريطة للمعبد. مسار يمر عبر أربع غرف، كل منها معلّمة برقم فقط:\n\n7  ←  1  ←  3  ←  5\n\nالغرفة الأخيرة غير مرسومة. وتحت الخريطة أربع حلقات حجرية تنتظر." },
            { "Turn ring", "أدر الحلقة" },
            { "A sealed gate. The rings below the map must hold the key.", "بوابة مختومة. لا بد أن الحلقات تحت الخريطة تحمل المفتاح." },
            { "A gate grinds open. In the last ring you find the STAR FRAGMENT.", "تنفتح بوابة بصرير. وفي الحلقة الأخيرة تجد شظية النجمة." },
            { "Turn the altar lock", "أدر قفل المذبح" }, { "Altar Lock", "قفل المذبح" },
            { "The lock has already sunk into the altar.", "القفل غاص في المذبح بالفعل." },
            { "Use the broken star", "استخدم النجمة المكسورة" },
            { "A stone lock still covers the star.", "ما زال قفل حجري يغطي النجمة." },
            { "One point of the star is missing.", "أحد أطراف النجمة مفقود." },
            { "Use which item?", "أي غرض تستخدم؟" }, { "It doesn't fit.", "لا يناسب." },

            // The Attic (big room)
            { "Lens: on", "العدسة: تعمل" }, { "Lens: off", "العدسة: لا تعمل" }, { "Move closer.", "اقترب أكثر." },
            { "Drag to look around. Tap things to use them.", "اسحب لتنظر حولك. المس الأشياء لتستخدمها." },
            { "Tap parts to use them.", "المس الأجزاء لتستخدمها." },
            { "Brass Gear", "ترس نحاسي" }, { "Brass Key", "المفتاح النحاسي" }, { "Lens", "العدسة" }, { "Sun Disc", "قرص الشمس" },
            { "Chain Stone (1/4)", "حجر السلسلة (1/4)" },
            { "Desk", "المكتب" }, { "Bookshelf", "رف الكتب" }, { "Clock", "الساعة" }, { "Old Box", "الصندوق القديم" },
            { "Look closer: Desk", "انظر عن قرب: المكتب" }, { "Look closer: Bookshelf", "انظر عن قرب: رف الكتب" },
            { "Look closer: Clock", "انظر عن قرب: الساعة" }, { "Look closer: Old Box", "انظر عن قرب: الصندوق القديم" },
            { "Look at the window", "انظر إلى النافذة" }, { "Lift the rug corner", "ارفع طرف السجادة" }, { "Search the coat", "فتّش المعطف" },
            { "Diary Page", "صفحة من المذكرات" }, { "Stained Glass", "الزجاج الملوّن" },
            { "The clock stopped\nat ten past four.", "توقفت الساعة\nعند الرابعة وعشر دقائق." },
            { "Through the lens, a line of hidden ink appears under the words:\n\n\"The clock stopped at ten past four.\"",
              "من خلال العدسة يظهر سطر بحبر خفي تحت الكلمات:\n\n«توقفت الساعة عند الرابعة وعشر دقائق.»" },
            { "\"Every answer creates another question.\"\n\nBelow the words: a circle drawn from four overlapping shapes. The sign of the Chain.\n\nThe paper looks thicker than it should, as if something is written that you can't see.",
              "«كل إجابة تصنع سؤالًا آخر.»\n\nوتحت الكلمات: دائرة مرسومة من أربعة أشكال متداخلة. علامة السلسلة.\n\nالورقة أسمك مما ينبغي، كأن عليها كتابة لا تستطيع رؤيتها." },
            { "The brass key turns. The drawer slides open.", "يدور المفتاح النحاسي. ينزلق الدرج مفتوحًا." },
            { "The drawer is locked. It has a small brass keyhole.", "الدرج مقفل. فيه ثقب مفتاح نحاسي صغير." },
            { "You take the SUN DISC. One of its rays is longer than the others.", "أخذت قرص الشمس. أحد أشعته أطول من الباقي." },
            { "\"The box remembers the sun.\n\nStart where the sun points. Go the way a clock's hands go. Count what each side holds, and skip the side that holds nothing.\"",
              "«الصندوق يتذكر الشمس.\n\nابدأ حيث تشير الشمس. اتجه كما تتحرك عقارب الساعة. عُدّ ما يحمله كل جانب، وتجاوز الجانب الذي لا يحمل شيئًا.»" },
            { "The vase is empty.", "المزهرية فارغة." }, { "You tip the vase. A BRASS GEAR falls out.", "تُميل المزهرية فيسقط منها ترس نحاسي." },
            { "A wooden panel. It doesn't open by hand. Something on the shelf must work it.", "لوح خشبي لا يُفتح باليد. لا بد أن شيئًا على الرف يحرّكه." },
            { "You take a LENS of blue glass. Try looking at things through it.", "أخذت عدسة من زجاج أزرق. جرّب أن تنظر إلى الأشياء من خلالها." },
            { "The books won't move any more.", "الكتب لم تعد تتحرك." }, { "Click. The books slide back into place.", "طَق. تنزلق الكتب عائدة إلى مكانها." },
            { "A panel drops open at the bottom of the shelf!", "ينفتح لوح في أسفل الرف!" },
            { "Four panes of coloured glass, from left to right:\n\nblue,  yellow,  red,  green.", "أربعة ألواح من الزجاج الملوّن، من اليسار إلى اليمين:\n\nأزرق،  أصفر،  أحمر،  أخضر." },
            { "The clock has stopped. Two knobs below the face turn the hands.", "الساعة متوقفة. مقبضان تحت الوجه يحرّكان العقربين." },
            { "The case door is locked. The clock must show the right time.", "باب الصندوق مقفل. يجب أن تُظهر الساعة الوقت الصحيح." },
            { "The case door is locked. The clock isn't working.", "باب الصندوق مقفل. الساعة لا تعمل." },
            { "You take a small BRASS KEY.", "أخذت مفتاحًا نحاسيًا صغيرًا." }, { "The gears turn smoothly.", "التروس تدور بسلاسة." },
            { "Three gear sockets are empty. Gears you have:", "ثلاث فتحات للتروس فارغة. التروس التي معك:" },
            { "The gears click into place. The clock ticks again.", "تستقر التروس في أماكنها. وتعود الساعة إلى الدقّ." },
            { "The clock stays at ten past four.", "تبقى الساعة عند الرابعة وعشر دقائق." },
            { "The hands spin loosely. The clock is missing its gears.", "العقارب تدور بلا مقاومة. الساعة تنقصها تروسها." },
            { "The clock chimes. The case door swings open!", "تدق الساعة. وينفتح باب صندوقها!" },
            { "Only dust under the rug now.", "لا شيء تحت السجادة الآن سوى الغبار." }, { "Under the rug: a BRASS GEAR.", "تحت السجادة: ترس نحاسي." },
            { "Nothing else in the pockets.", "لا شيء آخر في الجيوب." }, { "In the coat pocket: a BRASS GEAR.", "في جيب المعطف: ترس نحاسي." },
            { "The sun's long ray points to the side under it.", "الشعاع الطويل للشمس يشير إلى الجانب الذي تحته." },
            { "A round hollow in the lid. Something round would fit here.", "تجويف دائري في الغطاء. شيء دائري سيناسبه." },
            { "The sun disc clicks into the lid. Dots begin to glow on the sides of the box.", "يستقر قرص الشمس في الغطاء. وتبدأ نقاط بالتوهج على جوانب الصندوق." },
            { "Turn around the box with the arrows to see every side.", "دُر حول الصندوق بالأسهم لترى كل جوانبه." },
            { "Old wood, worn smooth. There's a round hollow in the lid.", "خشب قديم أملس. في الغطاء تجويف دائري." },
            { "The lid springs open! Something glows inside.", "ينفتح الغطاء فجأة! شيء ما يتوهج في الداخل." },
            { "You found PART 1 of the CHAIN STONE!", "وجدت الجزء الأول من حجر السلسلة!" },
            { "You take the BRONZE KEY. It must open the attic door.", "أخذت المفتاح البرونزي. لا بد أنه يفتح باب العلية." },
            { "A small brass key, from inside the clock.", "مفتاح نحاسي صغير من داخل الساعة." },
            { "A lens of blue glass. Turn it on while looking closely at something to see hidden marks.", "عدسة من زجاج أزرق. شغّلها وأنت تنظر عن قرب إلى شيء لترى العلامات الخفية." },
            { "A flat golden sun. One ray is longer than the others, like a pointer.", "شمس ذهبية مسطحة. أحد أشعتها أطول من الباقي، كأنه مؤشر." },
            { "A small brass gear from a clock.", "ترس نحاسي صغير من ساعة." },
            { "Part 1 of the Chain Stone. It glows faintly. Three more parts must be somewhere.", "الجزء الأول من حجر السلسلة. يتوهج بخفوت. لا بد أن ثلاثة أجزاء أخرى في مكان ما." },
            // The Hall (big room)
            { "Bronze Weight", "ثقل برونزي" }, { "Chain Stone (2/4)", "حجر السلسلة (2/4)" }, { "Flask of Oil", "قارورة زيت" }, { "Flint", "حجر الصوان" },
            { "Part 2 of the Chain Stone. It fits against part 1 like a puzzle piece.", "الجزء الثاني من حجر السلسلة. يتطابق مع الجزء الأول كقطعة أحجية." },
            { "A small clay flask of lamp oil.", "قارورة فخارية صغيرة فيها زيت مصابيح." },
            { "A piece of flint. Struck against metal, it makes sparks.", "قطعة من حجر الصوان. إذا ضُربت بالمعدن تصنع شررًا." },
            { "A bronze weight. Its number is stamped on top.", "ثقل برونزي. رقمه منقوش على وجهه." },
            { "Use the brazier", "استخدم المجمرة" }, { "Pillar", "العمود" }, { "Statue", "التمثال" }, { "Scale", "الميزان" },
            { "Look closer: Pillar", "انظر عن قرب: العمود" }, { "Look closer: Statue", "انظر عن قرب: التمثال" },
            { "Look closer: Urn", "انظر عن قرب: الجرة" }, { "Look closer: Scale", "انظر عن قرب: الميزان" },
            { "As above, so below.", "كما في الأعلى، كذلك في الأسفل." }, { "THE SUN KING", "ملك الشمس" }, { "The Pillar", "العمود" }, { "The Sun King", "ملك الشمس" },
            { "The brazier burns brightly.", "المجمرة تشتعل بقوة." },
            { "An empty brazier. It needs oil, and a spark.", "مجمرة فارغة. تحتاج إلى زيت، وإلى شرارة." },
            { "You pour the oil into the brazier.", "تسكب الزيت في المجمرة." },
            { "The oil is ready. You need something to make a spark.", "الزيت جاهز. تحتاج إلى شيء يصنع شرارة." },
            { "Sparks catch the oil! Light floods the north wall.", "يشتعل الزيت بالشرر! ويغمر الضوء الجدار الشمالي." },
            { "It's too dark to see any shadow. Light the brazier first.", "المكان مظلم جدًا لرؤية أي ظل. أشعل المجمرة أولًا." },
            { "The crown sits on the pedestal. It's too dark to see its shadow.", "التاج على القاعدة. المكان مظلم جدًا لرؤية ظله." },
            { "The sun blazes! A niche opens in the wall, and something glows inside.", "تتوهج الشمس! تنفتح كوة في الجدار، وشيء ما يلمع بداخلها." },
            { "You found PART 2 of the CHAIN STONE!", "وجدت الجزء الثاني من حجر السلسلة!" },
            { "Nine marks are carved in a square. Five of them are gold: the four corners and the centre.\n\nAbove them: \"As above, so below.\"",
              "تسع علامات منقوشة في مربع. خمس منها ذهبية: الزوايا الأربع والوسط.\n\nوفوقها: «كما في الأعلى، كذلك في الأسفل.»" },
            { "The tiles lock in place. Stone grinds open at the statue's base.", "تثبت البلاطات في مكانها. ويُفتح حجر عند قاعدة التمثال." },
            { "A stone slab is set in the base. It won't move by hand.", "لوح حجري مثبت في القاعدة. لا يتحرك باليد." },
            { "You take a small FLASK OF OIL.", "أخذت قارورة زيت صغيرة." },
            { "A stone king with an empty crown socket on his head.\n\nCarved on his chest: \"My crown waits on the scales. Pay what it weighs.\"",
              "ملك من حجر، على رأسه مكان فارغ لتاج.\n\nمنقوش على صدره: «تاجي ينتظر على الميزان. ادفع ما يزنه.»" },
            { "\"THE SUN KING\". The floor tiles in front of him look like they move.", "«ملك الشمس». البلاطات أمامه تبدو كأنها تتحرك." },
            { "The old clay cracks.", "يتشقق الفخار القديم." }, { "The crack spreads. Something rattles inside.", "يتسع الشق. شيء ما يخشخش في الداخل." },
            { "The urn breaks apart! Inside: a piece of flint and a bronze weight.", "تتحطم الجرة! في داخلها: قطعة صوان وثقل برونزي." },
            { "You take the FLINT. Strike it to make a spark.", "أخذت حجر الصوان. اضربه لتصنع شرارة." },
            { "A bronze clasp pins the crown to its pan. The scale must balance first.", "مشبك برونزي يثبت التاج في كفته. يجب أن يتوازن الميزان أولًا." },
            { "You lift the STONE CROWN from the scale.", "رفعت التاج الحجري عن الميزان." },
            { "The scale is balanced. Leave it.", "الميزان متوازن. اتركه." }, { "The scale is balanced.", "الميزان متوازن." },
            { "Put which weight on the pan?", "أي ثقل تضع في الكفة؟" },
            { "The scale balances. The clasp springs open!", "يتوازن الميزان. وينفتح المشبك!" },
            { "The crown's side is still heavier. Tap a weight on the pan to take it back.", "جانب التاج ما زال أثقل. المس ثقلًا في الكفة لتستعيده." },
            { "Too heavy! Tap a weight on the pan to take it back.", "ثقيل جدًا! المس ثقلًا في الكفة لتستعيده." },
            // The Symbol Chamber (big room)
            { "Chain Stone (3/4)", "حجر السلسلة (3/4)" }, { "Trowel", "مجرفة صغيرة" }, { "Star Point", "طرف النجمة" }, { "Eye Stone", "حجر العين" },
            { "Part 3 of the Chain Stone. Only one part is still missing.", "الجزء الثالث من حجر السلسلة. لم يبقَ إلا جزء واحد." },
            { "A small digging trowel.", "مجرفة صغيرة للحفر." }, { "A broken point of a stone star.", "طرف مكسور من نجمة حجرية." },
            { "A round blue stone. Light moves inside it.", "حجر أزرق مستدير. يتحرك الضوء بداخله." },
            { "Levers", "الرافعات" }, { "Sand Pit", "حفرة الرمل" }, { "Cracked Star", "النجمة المشقوقة" }, { "Eye", "العين" },
            { "Look closer: Levers", "انظر عن قرب: الرافعات" }, { "Look closer: Sand Pit", "انظر عن قرب: حفرة الرمل" },
            { "Look closer: Cracked Star", "انظر عن قرب: النجمة المشقوقة" }, { "Look closer: Eye", "انظر عن قرب: العين" },
            { "Look at the mural", "انظر إلى الجدارية" }, { "Turn the mirror", "أدر المرآة" }, { "Examine the moons", "افحص الأقمار" },
            { "The Mural", "الجدارية" }, { "The Moons", "الأقمار" }, { "The Eye", "العين" },
            { "The keepers greet the light.", "الحرّاس يحيّون النور." },
            { "Three stone keepers stand side by side. From left to right: the first raises his arms, the second lowers them, the third raises them.\n\nBelow: \"The keepers greet the light.\"",
              "ثلاثة حرّاس من حجر يقفون جنبًا إلى جنب. من اليسار إلى اليمين: الأول يرفع ذراعيه، والثاني يخفضهما، والثالث يرفعهما.\n\nوفي الأسفل: «الحرّاس يحيّون النور.»" },
            { "The wheels are locked. The door is dark, as if it waits for light.", "العجلات مقفلة. الباب مظلم، كأنه ينتظر النور." },
            { "The levers are locked in place.", "الرافعات مثبتة في مكانها." },
            { "Clunk. The cage bars rise into the ceiling.", "طَخ. ترتفع قضبان القفص إلى السقف." },
            { "Iron bars. Something inside works them.", "قضبان حديدية. شيء ما في الغرفة يحرّكها." },
            { "You can't reach it through the bars.", "لا تستطيع الوصول إليه من بين القضبان." },
            { "You take a small TROWEL.", "أخذت مجرفة صغيرة." },
            { "You take a broken STAR POINT, carved from pale stone.", "أخذت طرف نجمة مكسورًا، منحوتًا من حجر فاتح." },
            { "Only sand now.", "لا شيء الآن سوى الرمل." },
            { "Fine sand. Something is buried here, but your hands slip. You need a tool.", "رمل ناعم. شيء ما مدفون هنا، لكن يديك تنزلقان. تحتاج إلى أداة." },
            { "You dig into the sand.", "تحفر في الرمل." }, { "Your trowel scrapes stone!", "مجرفتك تحتك بحجر!" },
            { "Under the sand: a broken point of a stone star.", "تحت الرمل: طرف مكسور من نجمة حجرية." },
            { "The star is whole again.", "النجمة كاملة من جديد." },
            { "The point clicks into place. The star glows, and a slab below it slides away!", "يستقر الطرف في مكانه. تتوهج النجمة، وينزاح لوح تحتها!" },
            { "A stone slab, fitted tight under the star.", "لوح حجري مثبت بإحكام تحت النجمة." },
            { "You take the EYE STONE. Light moves inside it.", "أخذت حجر العين. يتحرك الضوء بداخله." },
            { "The eye shines a beam of light across the room.", "العين تطلق شعاعًا من الضوء عبر الغرفة." },
            { "A great carved eye. Its pupil is an empty round socket.\n\nAcross the room stands a bronze mirror.", "عين كبيرة منحوتة. بؤبؤها تجويف دائري فارغ.\n\nوفي الجهة الأخرى من الغرفة مرآة برونزية." },
            { "The eye opens! A beam of light strikes the mirror.", "تنفتح العين! ويضرب شعاع من الضوء المرآة." },
            { "The mirror is locked in place. The moons shine.", "المرآة مثبتة في مكانها. الأقمار تضيء." },
            { "The mirror turns. Nothing shines on it.", "تدور المرآة. لا شيء يضيء عليها." },
            { "The beam strikes the moons. They blaze, and the door's wheels glow!", "يضرب الشعاع الأقمار. فتتوهج، وتضيء عجلات الباب!" },
            { "The three moons shine. Behind the great door, something hums.", "الأقمار الثلاثة تضيء. وخلف الباب الكبير شيء يطنّ." },
            { "Three dark moons, marked I, II and III. They look like they are waiting to catch the light.", "ثلاثة أقمار مظلمة، عليها I وII وIII. تبدو كأنها تنتظر أن تلتقط الضوء." },
            { "You found PART 3 of the CHAIN STONE!", "وجدت الجزء الثالث من حجر السلسلة!" },
            { "A trowel sits in the cage in the south-west corner. The levers next to it work the cage.", "في القفص بالزاوية الجنوبية الغربية مجرفة. والرافعات بجانبه تحرّك القفص." },
            { "The mural on the south wall shows how the keepers hold their arms.", "الجدارية على الجدار الجنوبي تُظهر كيف يضع الحرّاس أذرعهم." },
            { "Set the levers: up, down, up.", "اضبط الرافعات: أعلى، أسفل، أعلى." },
            { "The cage is open.", "القفص مفتوح." }, { "Take the trowel from the cage.", "خذ المجرفة من القفص." },
            { "Look closer at the levers, turn to the cage and tap the trowel.", "انظر إلى الرافعات عن قرب، ثم انتقل إلى القفص والمس المجرفة." },
            { "Something is buried in this room.", "شيء ما مدفون في هذه الغرفة." }, { "Dig in the sand pit with the trowel.", "احفر في حفرة الرمل بالمجرفة." },
            { "Look closer at the sand pit and tap the sand three times, then take the star point.", "انظر إلى حفرة الرمل عن قرب والمس الرمل ثلاث مرات، ثم خذ طرف النجمة." },
            { "The star point belongs to something broken.", "طرف النجمة ينتمي إلى شيء مكسور." },
            { "The cracked star on the east wall is missing a point.", "النجمة المشقوقة على الجدار الشرقي ينقصها طرف." },
            { "Look closer at the cracked star and tap it.", "انظر إلى النجمة المشقوقة عن قرب والمسها." },
            { "Fixing the star opened something.", "إصلاح النجمة فتح شيئًا." }, { "Look below the star.", "انظر تحت النجمة." },
            { "Take the eye stone from the niche under the star.", "خذ حجر العين من الكوة تحت النجمة." },
            { "The eye stone is the pupil of an eye.", "حجر العين هو بؤبؤ لعين." }, { "The great eye is carved on the south wall.", "العين الكبيرة منحوتة على الجدار الجنوبي." },
            { "Look closer at the eye and tap the empty socket.", "انظر إلى العين عن قرب والمس التجويف الفارغ." },
            { "The beam from the eye hits the mirror. Where should the light go?", "شعاع العين يضرب المرآة. إلى أين يجب أن يذهب الضوء؟" },
            { "The three moons on the north wall are waiting for light.", "الأقمار الثلاثة على الجدار الشمالي تنتظر الضوء." },
            { "Turn the mirror until the beam points north-east, onto the moons.", "أدر المرآة حتى يتجه الشعاع إلى الشمال الشرقي، نحو الأقمار." },
            { "The wheels on the great door can turn now. Read the inscription.", "عجلات الباب الكبير تدور الآن. اقرأ النقش." },
            { "The light you found first was the Sun. The one who sees is the Eye. The night is the Moon.", "النور الذي وجدته أولًا هو الشمس. ومن يرى هو العين. والليل هو القمر." },
            { "Set the wheels to SUN, EYE, MOON.", "اضبط العجلات على: الشمس، العين، القمر." },
            // Daily Chain and sharing
            { "Daily Chain", "السلسلة اليومية" }, { "Daily Chain: solved", "السلسلة اليومية: محلولة" },
            { "Streak", "أيام متتالية" }, { "Delete", "حذف" }, { "Tries", "المحاولات" }, { "Hint shown", "التلميح ظاهر" },
            { "Share", "مشاركة" }, { "The Chain", "السلسلة" }, { "Chain Stone", "حجر السلسلة" }, { "Best", "الأفضل" }, { "Won", "الفوز" },
            { "What is the next link of the chain?", "ما الحلقة التالية في السلسلة؟" },
            { "The chain holds!", "السلسلة متماسكة!" }, { "too high", "أكبر من اللازم" }, { "too low", "أصغر من اللازم" },
            { "The chain broke. Come back tomorrow for a new one.", "انقطعت السلسلة. عد غدًا لسلسلة جديدة." },
            { "The chain broke", "انقطعت السلسلة" }, { "the chain broke", "انقطعت السلسلة" },
            { "Solved in", "حُلّت في" }, { "solved in", "حُلّت في" }, { "with a hint", "بتلميح" }, { "The answer was", "كانت الإجابة" },
            { "Why", "السبب" }, { "Next chain in", "السلسلة التالية بعد" },
            { "Can you find the next link?", "هل تستطيع إيجاد الحلقة التالية؟" }, { "Can you rebuild the chain?", "هل تستطيع إعادة بناء السلسلة؟" },
            { "I found", "وجدت" }, { "parts of the Chain Stone", "أجزاء من حجر السلسلة" },
            { "Free on the App Store and Google Play", "مجانية على App Store و Google Play" },
            { "Each number grows by the same amount.", "كل رقم يزيد بالمقدار نفسه." },
            { "Each number is about twice the one before.", "كل رقم ضعف الرقم الذي قبله تقريبًا." },
            { "Think of square numbers: 1, 4, 9, 16, 25...", "فكّر في الأعداد المربعة: 1، 4، 9، 16، 25..." },
            { "Each number is the sum of the two before it.", "كل رقم هو مجموع الرقمين اللذين قبله." },
            { "The steps between the numbers take turns.", "الخطوات بين الأرقام تتناوب." },
            { "The gaps between the numbers grow by the same amount each time.", "الفروق بين الأرقام تكبر بالمقدار نفسه كل مرة." },
            { "Each number is about three times the one before.", "كل رقم ثلاثة أضعاف الرقم الذي قبله تقريبًا." },
            // Opening, banners, settings and the altar finale
            { "Tap to skip", "المس للتخطي" },
            { "The Chain Stone kept this temple whole.", "كان حجر السلسلة يحفظ هذا المعبد متماسكًا." },
            { "Until it broke into four parts...", "حتى انكسر إلى أربعة أجزاء..." },
            { "...and the temple sealed itself. Find the four parts. Rebuild the Chain.", "...وأغلق المعبد أبوابه. اعثر على الأجزاء الأربعة. وأعد بناء السلسلة." },
            { "Room complete!", "اكتملت الغرفة!" }, { "Tip: solve without hints for another star.", "نصيحة: احلّها دون تلميحات لتنال نجمة أخرى." },
            { "The Chain Stone", "حجر السلسلة" }, { "Part", "الجزء" },
            { "All four parts! Bring them to the altar.", "الأجزاء الأربعة كلها! خذها إلى المذبح." },
            { "Link of the chain", "حلقة من السلسلة" }, { "answer", "الإجابة" },
            { "Best played with headphones", "يُفضَّل اللعب مع سماعات الرأس" },
            { "Vibration", "الاهتزاز" }, { "Visual effects", "المؤثرات البصرية" },
            { "You found PART 4 of the CHAIN STONE! All four parts are yours.", "وجدت الجزء الرابع من حجر السلسلة! أصبحت الأجزاء الأربعة معك." },
            { "The star blazes. Around the altar, four hollows begin to glow. Each is marked with an answer...", "تتوهج النجمة. وحول المذبح تبدأ أربعة تجاويف بالتوهج. على كل منها إجابة..." },
            { "The star is whole. Now the four hollows wait for the parts of the Chain Stone.", "اكتملت النجمة. والآن تنتظر التجاويف الأربعة أجزاء حجر السلسلة." },
            { "Set a part of the Chain Stone", "ضع جزءًا من حجر السلسلة" }, { "Set which part?", "أي جزء تضع؟" },
            { "The Chain Stone is whole.", "اكتمل حجر السلسلة." },
            { "An empty hollow. Under it, carved: an answer you have seen before.", "تجويف فارغ. وتحته منقوشة إجابة رأيتها من قبل." },
            { "This part has settled into place.", "استقر هذا الجزء في مكانه." },
            { "The part won't settle. This answer belongs to another room.", "الجزء لا يستقر. هذه الإجابة تخص غرفة أخرى." },
            { "The part settles into the hollow and glows.", "يستقر الجزء في التجويف ويتوهج." },
            { "The four parts rise...", "ترتفع الأجزاء الأربعة..." }, { "The Chain is whole again.", "عادت السلسلة كاملة من جديد." },
            { "The words on the wall tell you how to read the lock.", "الكلمات على الجدار تخبرك كيف تقرأ القفل." },
            { "Walk the chain backward: read the symbols from right to left, and use the map's numbers.", "امشِ في السلسلة إلى الوراء: اقرأ الرموز من اليمين إلى اليسار، واستخدم أرقام الخريطة." },
            { "The code is 5317.", "الرمز هو 5317." },
            { "The star on the altar is broken.", "النجمة على المذبح مكسورة." },
            { "You found a piece of a star in the last ring.", "وجدت قطعة من نجمة في الحلقة الأخيرة." },
            { "Use the Star Fragment on the broken star.", "استخدم شظية النجمة على النجمة المكسورة." },
            { "Each hollow is marked with an answer you already found.", "كل تجويف عليه إجابة وجدتها من قبل." },
            { "Open the Journal: every link of the chain lists a room and its answer.", "افتح المذكرات: كل حلقة من السلسلة تذكر غرفة وإجابتها." },
            { "Put each part where its own room's answer is carved: part 1 (Attic) at 142, part 2 (Hall) at XI, part 3 at SUN · EYE · MOON, part 4 at 97.",
              "ضع كل جزء حيث نُقشت إجابة غرفته: الجزء 1 (العلية) عند 142، والجزء 2 (القاعة) عند XI، والجزء 3 عند SUN · EYE · MOON، والجزء 4 عند 97." },
            // The Pillar Chamber (big room)
            { "Chain Stone (4/4)", "حجر السلسلة (4/4)" }, { "Bell Clapper", "لسان الجرس" }, { "Stone Tablet", "لوح حجري" },
            { "The last part of the Chain Stone. All four parts fit together.", "الجزء الأخير من حجر السلسلة. الأجزاء الأربعة تتطابق معًا." },
            { "A small bronze ball on a hook. It belongs inside a bell.", "كرة برونزية صغيرة على خطّاف. مكانها داخل جرس." },
            { "A stone tablet with a number carved on it. It fits a slot in a pillar.", "لوح حجري منقوش عليه رقم. يناسب فتحة في أحد الأعمدة." },
            { "Pillars", "الأعمدة" }, { "East Wall", "الجدار الشرقي" }, { "Bells", "الأجراس" }, { "Keeper", "الحارس" }, { "Mosaic", "الفسيفساء" },
            { "Look closer: Pillars", "انظر عن قرب: الأعمدة" }, { "Look closer: East Wall", "انظر عن قرب: الجدار الشرقي" },
            { "Look closer: Bells", "انظر عن قرب: الأجراس" }, { "Look closer: Keeper", "انظر عن قرب: الحارس" }, { "Look closer: Mosaic", "انظر عن قرب: الفسيفساء" },
            { "The Keeper", "الحارس" }, { "The Scroll", "اللفافة" },
            { "The numbers are set in stone now.", "الأرقام ثابتة في الحجر الآن." },
            { "Set which tablet?", "أي لوح تضع؟" },
            { "The pillars stay dark. The numbers don't follow each other. Tap a tablet to take it back.", "تبقى الأعمدة مظلمة. الأرقام لا تتبع بعضها. المس لوحًا لتستعيده." },
            { "The pillars glow one after another. The last one, the \"?\", blazes. The floor dial wakes!", "تتوهج الأعمدة واحدًا تلو الآخر. ويشتعل الأخير، عمود «؟». ويستيقظ قرص الأرض!" },
            { "Solid stone.", "حجر صلب." },
            { "The marked brick slides out. Behind it: a stone tablet and a small bronze ball.", "ينزلق الطوب المعلَّم إلى الخارج. خلفه: لوح حجري وكرة برونزية صغيرة." },
            { "You take a stone tablet carved with 13.", "أخذت لوحًا حجريًا منقوشًا عليه 13." },
            { "You take a stone tablet carved with 25.", "أخذت لوحًا حجريًا منقوشًا عليه 25." },
            { "You take a stone tablet carved with 49.", "أخذت لوحًا حجريًا منقوشًا عليه 49." },
            { "You take a bronze CLAPPER. It looks like it belongs inside a bell.", "أخذت لسان جرس برونزيًا. يبدو أن مكانه داخل جرس." },
            { "His stone fist is clenched tight around something. Below him: \"I open when the bells sing.\"", "قبضته الحجرية مشدودة على شيء ما. وتحته: «أنفتح حين تغنّي الأجراس.»" },
            { "A stone keeper, one fist held out and clenched.\n\nCarved on the base: \"I open when the bells sing.\"", "حارس من حجر، يمدّ قبضة مشدودة.\n\nمنقوش على القاعدة: «أنفتح حين تغنّي الأجراس.»" },
            { "Three bells are painted on the scroll, one under the other: a big one with one dot, a small one with two dots, a middle-sized one with three dots.",
              "على اللفافة ثلاثة أجراس مرسومة، واحد تحت الآخر: كبير بنقطة واحدة، وصغير بنقطتين، ومتوسط بثلاث نقاط." },
            { "The bell rings softly.", "يرنّ الجرس بهدوء." },
            { "You hang the clapper inside the big bell.", "تعلّق اللسان داخل الجرس الكبير." },
            { "The big bell makes only a dull thunk. It has no clapper.", "الجرس الكبير لا يصدر إلا صوتًا مكتومًا. ليس فيه لسان." },
            { "BONG.", "بونغ." }, { "Dong.", "دونغ." }, { "Ding.", "دينغ." },
            { "The bells clash. The keeper doesn't move.", "تتنافر الأجراس. الحارس لا يتحرك." },
            { "The bells sing together. Across the room, stone grinds: the keeper opens his hand!", "تغنّي الأجراس معًا. وفي الجهة الأخرى يحتك الحجر: الحارس يفتح يده!" },
            { "A small square stone sits in the middle, fitted tight.", "حجر مربع صغير في الوسط، مثبت بإحكام." },
            { "The sun on the floor is whole! Its centre sinks, and a tablet rises.", "اكتملت الشمس على الأرض! يغوص وسطها، ويرتفع لوح." },
            { "The dial won't move. The pillars above are still dark.", "القرص لا يتحرك. الأعمدة فوقه ما زالت مظلمة." },
            { "The chest opens. Inside: the SILVER KEY, and something glowing.", "ينفتح الصندوق. في داخله: المفتاح الفضي، وشيء يتوهج." },
            { "You found PART 4 of the CHAIN STONE! The Chain Stone is whole.", "وجدت الجزء الرابع من حجر السلسلة! اكتمل حجر السلسلة." },
            { "Three pillars have empty slots. The missing tablets are hidden around the room.", "ثلاثة أعمدة فيها فتحات فارغة. الألواح الناقصة مخبأة في أنحاء الغرفة." },
            { "One brick in the east wall is marked with chalk.", "طوبة في الجدار الشرقي عليها علامة بالطباشير." },
            { "Look closer at the east wall and tap the brick with the white X.", "انظر إلى الجدار الشرقي عن قرب والمس الطوبة التي عليها X بيضاء." },
            { "The brick is out.", "خرجت الطوبة." }, { "Take what was hidden behind it.", "خذ ما كان مخبأً خلفها." },
            { "Take the tablet and the bronze clapper.", "خذ اللوح ولسان الجرس البرونزي." },
            { "The keeper opens when the bells sing. The big bell can't ring yet.", "الحارس ينفتح حين تغنّي الأجراس. الجرس الكبير لا يستطيع الرنين بعد." },
            { "Put the clapper in the big bell, then follow the scroll next to the bells.", "ضع اللسان في الجرس الكبير، ثم اتبع اللفافة بجانب الأجراس." },
            { "Ring the big bell, then the small one, then the middle one.", "اقرع الجرس الكبير، ثم الصغير، ثم المتوسط." },
            { "The keeper opened his hand.", "فتح الحارس يده." }, { "Look at the stone keeper in the north-east corner.", "انظر إلى الحارس الحجري في الزاوية الشمالية الشرقية." },
            { "Take the tablet from the keeper's hand.", "خذ اللوح من يد الحارس." },
            { "The floor in the middle of the room is a broken picture.", "الأرضية في وسط الغرفة صورة مكسورة." },
            { "Turn the four mosaic tiles until the sun is whole.", "أدر بلاطات الفسيفساء الأربع حتى تكتمل الشمس." },
            { "Every gold quarter-circle must touch the centre.", "كل ربع دائرة ذهبي يجب أن يلمس المركز." },
            { "The mosaic opened.", "انفتحت الفسيفساء." }, { "Look at the centre of the mosaic.", "انظر إلى وسط الفسيفساء." },
            { "Take the tablet from the centre of the mosaic.", "خذ اللوح من وسط الفسيفساء." },
            { "The tablets belong in the pillars. The numbers must follow each other.", "الألواح مكانها في الأعمدة. يجب أن تتبع الأرقام بعضها." },
            { "Put them in order from left to right.", "ضعها بالترتيب من اليسار إلى اليمين." }, { "13, then 25, then 49.", "13، ثم 25، ثم 49." },
            { "The first pillar isn't a number - or is it? What do you know about the Sun?", "العمود الأول ليس رقمًا، أم أنه كذلك؟ ماذا تعرف عن الشمس؟" },
            { "The Sun has 7 rays. Compare 7 with 13, and 13 with 25.", "للشمس 7 أشعة. قارن 7 بـ13، و13 بـ25." },
            { "Double it and subtract 1: 49 x 2 - 1 = 97.", "ضاعفه واطرح 1: 49 × 2 − 1 = 97." },
            // Hall hints
            { "The pillar by the west wall shows a pattern of nine marks.", "العمود بجوار الجدار الغربي يُظهر نمطًا من تسع علامات." },
            { "Walk on the floor tiles in the middle of the hall. Each step lights or darkens a tile. Copy the pillar.", "امشِ على بلاطات الأرض في وسط القاعة. كل خطوة تضيء بلاطة أو تطفئها. انسخ نمط العمود." },
            { "Light the four corner tiles and the centre tile, and nothing else.", "أضئ البلاطات الأربع في الزوايا والبلاطة الوسطى، ولا شيء غيرها." },
            { "Something opened when the tiles locked.", "شيء ما انفتح عندما ثبتت البلاطات." },
            { "Look at the base of the Sun King's statue.", "انظر إلى قاعدة تمثال ملك الشمس." },
            { "Take the flask of oil from the statue's base.", "خذ قارورة الزيت من قاعدة التمثال." },
            { "The brazier will need a spark. Old clay can hide things.", "المجمرة ستحتاج إلى شرارة. الفخار القديم قد يخفي أشياء." },
            { "The urn in the south-west corner is cracked.", "الجرة في الزاوية الجنوبية الغربية مشقوقة." },
            { "Look closer at the urn and tap it until it breaks. Take the flint.", "انظر إلى الجرة عن قرب والمسها حتى تنكسر. خذ حجر الصوان." },
            { "The brazier stands in front of the sun on the wall.", "المجمرة أمام الشمس المرسومة على الجدار." },
            { "Use the brazier once to pour in the oil, and again to strike the flint.", "استخدم المجمرة مرة لتسكب الزيت، ومرة أخرى لتضرب الصوان." },
            { "Oil first, then flint.", "الزيت أولًا، ثم الصوان." },
            { "The statue says its crown waits on the scales. The crown's pan is marked XI.", "التمثال يقول إن تاجه ينتظر على الميزان. كفة التاج مكتوب عليها XI." },
            { "Find the four bronze weights (1, 2, 4 and 8) and put the right ones on the empty pan.", "اعثر على الأثقال البرونزية الأربعة (1 و2 و4 و8) وضع الصحيحة منها في الكفة الفارغة." },
            { "XI is 11. Put 8, 2 and 1 on the pan.", "XI تعني 11. ضع 8 و2 و1 في الكفة." },

            { "Take the crown from the scale.", "خذ التاج من الميزان." }, { "Tap the crown on the scale's left pan.", "المس التاج في الكفة اليسرى من الميزان." },
            { "Put the crown on the pedestal in the brazier's light.", "ضع التاج على القاعدة في ضوء المجمرة." },
            { "Turn the crown until its shadow spreads upward like rays.", "أدر التاج حتى ينتشر ظله إلى الأعلى كالأشعة." },
            { "Turn it until the spikes point up (two turns).", "أدره حتى تشير أطرافه إلى الأعلى (دورتان)." },
            // Attic hints
            { "The old clock has no gears. Three brass gears are hidden around the attic.", "الساعة القديمة بلا تروس. ثلاثة تروس نحاسية مخبأة في أنحاء العلية." },
            { "Look on a shelf, under something on the floor, and in something you could wear.", "ابحث على رف، وتحت شيء على الأرض، وفي شيء يمكن أن تلبسه." },
            { "Tip the vase on the bookshelf, lift the rug corner, and search the coat.", "أمِل المزهرية على رف الكتب، وارفع طرف السجادة، وفتّش المعطف." },
            { "Four books on the shelf have coloured spines. Something else in the attic has the same colours.", "أربعة كتب على الرف لها أغلفة ملوّنة. وشيء آخر في العلية له الألوان نفسها." },
            { "The stained-glass window shows the order, from left to right.", "نافذة الزجاج الملوّن تُظهر الترتيب، من اليسار إلى اليمين." },
            { "Pull the books in this order: blue, yellow, red, green.", "اسحب الكتب بهذا الترتيب: الأزرق، الأصفر، الأحمر، الأخضر." },
            { "The bookshelf opened something.", "رف الكتب فتح شيئًا." }, { "Look at the bottom of the bookshelf.", "انظر إلى أسفل رف الكتب." },
            { "Take the lens from the open compartment.", "خذ العدسة من الحجرة المفتوحة." },
            { "A lens can show ink the eye can't see. Look again at something you've read.", "العدسة تُظهر حبرًا لا تراه العين. انظر مجددًا إلى شيء قرأته." },
            { "Zoom in on the letter on the desk and turn the lens on.", "اقترب من الرسالة على المكتب وشغّل العدسة." },
            { "The hidden line says: the clock stopped at ten past four.", "السطر الخفي يقول: توقفت الساعة عند الرابعة وعشر دقائق." },
            { "Put the three gears into the clock, then set the time from the letter.", "ضع التروس الثلاثة في الساعة، ثم اضبط الوقت المذكور في الرسالة." },
            { "Tap the gear plate to fit the gears. The H knob turns the hours, the M knob the minutes.", "المس لوح التروس لتركيبها. المقبض H يحرك الساعات، والمقبض M يحرك الدقائق." },
            { "Set the clock to 4:10.", "اضبط الساعة على 4:10." },
            { "The clock gave you a small key. What in the attic is small and locked?", "أعطتك الساعة مفتاحًا صغيرًا. ما الشيء الصغير المقفل في العلية؟" },
            { "Look at the desk.", "انظر إلى المكتب." }, { "Open the desk drawer with the brass key, then take what's inside.", "افتح درج المكتب بالمفتاح النحاسي، ثم خذ ما بداخله." },
            { "The sun disc fits something round. Read the diary page in the drawer.", "قرص الشمس يناسب شيئًا دائريًا. اقرأ صفحة المذكرات في الدرج." },
            { "Set the disc into the box lid. Then walk around the box: start where the long ray points and go clockwise.", "ضع القرص في غطاء الصندوق. ثم دُر حول الصندوق: ابدأ حيث يشير الشعاع الطويل واتجه مع عقارب الساعة." },
            { "North 1, east 4, south 2, west nothing: the code is 142.", "الشمال 1، الشرق 4، الجنوب 2، الغرب لا شيء: الرمز هو 142." },

            // Symbols & objects
            { "SUN", "الشمس" }, { "EYE", "العين" }, { "MOON", "القمر" }, { "STAR", "النجمة" }, { "(cracked)", "(مكسورة)" },
            { "Broken Block", "حجر مكسور" }, { "Crown", "التاج" }, { "Urn", "الجرة" },

            // P0
            { "CLOCKWISE", "مع عقارب الساعة" }, { "Lock", "القفل" }, { "The lock does not move.", "القفل لا يتحرك." },
            // P1
            { "Seven lights for the first answer", "سبعة أنوار للإجابة الأولى" },
            { "Tap a piece to place it in the light.", "المس قطعة لتضعها في الضوء." },
            { "Tap a piece to place it on the stage.", "المس قطعة لتضعها على المنصة." },
            // P2
            { "\"Only the light you found may begin.\"", "«وحده النور الذي وجدته يبدأ.»" },
            { "\"The one who sees stands between.\"", "«الذي يرى يقف في المنتصف.»" },
            { "\"The night closes the path.\"", "«الليل يغلق الطريق.»" },
            { "STAR (5) - cracked", "النجمة (5) - مكسورة" },
            { "An eye with a single pupil.", "عين ببؤبؤ واحد." },
            { "The moon, carved in phases: I, II, III.", "القمر منحوت في أطواره: I، II، III." },
            { "The full moon carving slides open...", "نقش البدر ينزلق مفتوحًا..." },
            { "The cracked Star slips out of place. It will not lock.", "النجمة المكسورة تنزلق من مكانها. لن تثبت." },
            { "Some wheels stay dark.", "بعض العجلات تبقى مظلمة." },
            { "Tip: tap the carvings on the door frame to look closer.", "نصيحة: المس النقوش على إطار الباب لتنظر عن قرب." },
            // P3
            { "\"Every answer creates another question.\"", "«كل إجابة تصنع سؤالًا آخر.»" },
            { "The dial will not turn to zero.", "القرص لا يدور إلى الصفر." }, { "The chain breaks after 49.", "السلسلة تنكسر بعد 49." },
            { "Floor dial", "قرص الأرضية" }, { "Turn dial", "أدر القرص" },
            // P4
            { "THE TEMPLE", "المعبد" }, { "ALTAR OF THE CHAIN", "مذبح السلسلة" }, { "Ring", "الحلقة" }, { "Align", "اضبط" },
            { "Some rooms on the map stay dark.", "بعض الغرف على الخريطة تبقى مظلمة." },
            // Master
            { "\"To close the chain, walk it backward.\"", "«لتغلق السلسلة، امشِ فيها إلى الوراء.»" },
            { "Stage A — The Lock", "المرحلة أ — القفل" }, { "Stage B — The Broken Star", "المرحلة ب — النجمة المكسورة" },
            { "Stage C — The Sigil", "المرحلة ج — الختم" }, { "The chain is closed.", "أُغلقت السلسلة." },
            { "The Letter", "الرسالة" }, { "The Letter's Sigil", "ختم الرسالة" }, { "Press", "اضغط" },
            { "Use: Star Fragment", "استخدم: شظية النجمة" }, { "Use item...", "استخدم غرضًا..." },
            { "Tap a plate to turn it. Make the shape from the letter.", "المس لوحًا لتديره. اصنع الشكل الذي في الرسالة." },
            { "The lock sinks into the altar. The broken star waits.", "يغوص القفل في المذبح. النجمة المكسورة تنتظر." },
            { "The altar does not answer.", "المذبح لا يجيب." }, { "You have nothing that fits here.", "لا تملك شيئًا يناسب هذا المكان." },
            { "The star is whole. Four plates rise behind the altar.", "اكتملت النجمة. أربعة ألواح ترتفع خلف المذبح." },
            // Chapter 2 — Water
            { "\"Give the scale half of the sea.\"", "«أعطِ الميزان نصف البحر.»" },
            { "Pour from one vessel into another.", "صب من وعاء إلى آخر." }, { "Refill", "أعد الملء" },
            { "That vessel is empty.", "هذا الوعاء فارغ." }, { "That vessel is already full.", "هذا الوعاء ممتلئ." },
            { "Something glints at the bottom of the empty vessel.", "شيء يلمع في قاع الوعاء الفارغ." },
            // Chapter 2 — Fire
            { "\"Five fires, one heart. Each flame wakes its neighbours.\"", "«خمس نيران، قلب واحد. كل شعلة توقظ جارتيها.»" },
            { "In the darkness, something glows between the braziers.", "في الظلام، شيء يتوهج بين المواقد." },
            { "Touch a brazier (or its button). Light all five.", "المس موقدًا (أو زره). أشعل الخمسة كلها." }, { "Reset", "إعادة" },
            // Chapter 2 — Earth
            { "\"The symbols remember their weight. Balance the nine.\"", "«الرموز تتذكر وزنها. وازن التسعة.»" },
            { "Under the Sun stone, something glints.", "تحت حجر الشمس، شيء يلمع." }, { "The left pan is empty.", "الكفة اليسرى فارغة." },
            { "The left pan rises. Too light.", "ترتفع الكفة اليسرى. خفيفة جدًا." }, { "The left pan sinks. Too heavy.", "تهبط الكفة اليسرى. ثقيلة جدًا." },
            { "Release the scale", "أطلق الميزان" }, { "Put stones on the left pan, then release the scale.", "ضع أحجارًا في الكفة اليسرى، ثم أطلق الميزان." },
            // Chapter 2 — Wind
            { "\"The wind sings three times. Answer it, and it will give.\"", "«الريح تغني ثلاث مرات. أجبها، فتعطيك.»" },
            { "Listen", "استمع" }, { "Listen to the wind first.", "استمع إلى الريح أولًا." },
            { "The wind falls silent. Listen again.", "تصمت الريح. استمع مرة أخرى." }, { "The wind sings again, longer.", "تغني الريح مجددًا، لحنًا أطول." },
            { "The wind is singing...", "الريح تغني..." }, { "Press Listen, then strike the chimes in the same order.", "اضغط «استمع»، ثم اضرب الأجراس بالترتيب نفسه." },
            // Chapter 2 — Heart Gate
            { "\"Where the sun is born, the smallest begins.\"", "«حيث تولد الشمس، يبدأ الأصغر.»" },
            { "\"Follow the sun's path, each greater than the last.\"", "«اتبع طريق الشمس، كل واحد أكبر مما قبله.»" },
            { "North", "الشمال" }, { "East", "الشرق" }, { "South", "الجنوب" }, { "West", "الغرب" }, { "empty", "فارغ" },
            { "Sapphire", "ياقوت أزرق" }, { "Ruby", "ياقوت أحمر" }, { "Emerald", "زمرد" }, { "Topaz", "توباز" },
            { "Every socket needs a gem part.", "كل تجويف يحتاج جزءًا من القلب." }, { "Each part can only be used once.", "كل جزء يُستخدم مرة واحدة فقط." },
            { "Some sockets stay dark.", "بعض التجاويف تبقى مظلمة." }, { "The Heart is cold. Four sockets wait around it.", "القلب بارد. أربعة تجاويف تنتظر حوله." },
            { "Set the Heart", "ركّب القلب" }, { "Tip: each gem part shows the number its shrine gave.", "نصيحة: كل جزء يُظهر الرقم الذي أعطاه مزاره." },
            // Chapter 3 — the Silent Library
            { "Sapphire Book", "الكتاب الأزرق" }, { "Ruby Book", "الكتاب الأحمر" }, { "Emerald Book", "الكتاب الأخضر" }, { "Topaz Book", "الكتاب الأصفر" },
            { "The Silent Book", "الكتاب الصامت" }, { "Bronze Moon", "القمر البرونزي" }, { "Star Chart", "خريطة النجوم" },
            { "Quill", "ريشة الكتابة" }, { "Ink Bottle", "زجاجة الحبر" }, { "Chapter 4 Key", "مفتاح الفصل الرابع" }, { "The Third Link", "الحلقة الثالثة" },
            { "N", "شمال" }, { "E", "شرق" }, { "S", "جنوب" }, { "W", "غرب" },
            { "THE SILENT LIBRARY", "المكتبة الصامتة" },
            { "Examine the library door", "افحص باب المكتبة" }, { "No keyhole. The library opens its own doors.", "لا ثقب مفتاح. المكتبة تفتح أبوابها بنفسها." },
            { "Examine the entrance", "افحص المدخل" }, { "The entrance closed behind you. The only way out is through.", "أُغلق المدخل خلفك. لا مخرج إلا إلى الأمام." },
            { "\"The Heart remembers.\nShelve it from least to greatest.\"", "«القلب يتذكر.\nرتّبه من الأصغر إلى الأكبر.»" },
            { "Shelf space", "مكان على الحامل" }, { "Shelve which book?", "أي كتاب تضع؟" },
            { "Read the librarian's note", "اقرأ ورقة أمين المكتبة" }, { "The Librarian's Note", "ورقة أمين المكتبة" },
            { "\"Four books fell when the Heart was taken from the sea. Each is bound in the colour of one of its parts, and each remembers that part's number.\n\nPut them back in their place, and the library will let you in.\"",
              "«سقطت أربعة كتب حين أُخذ القلب من البحر. لكل كتاب لون أحد أجزائه، وكل كتاب يتذكر رقم ذلك الجزء.\n\nأعدها إلى مكانها، فتأذن لك المكتبة بالدخول.»" },
            { "The stand pushes the books out again.", "يدفع الحامل الكتب إلى الخارج من جديد." },
            { "The books settle into place. The door to the east opens.", "تستقر الكتب في مكانها. ينفتح الباب الشرقي." },
            { "\"Where does a library hide a book? Among books.\"", "«أين تخفي المكتبة كتابًا؟ بين الكتب.»" },
            { "Look closer: Shelf of the Sun", "انظر عن قرب: رف الشمس" }, { "Look closer: Shelf of the Eye", "انظر عن قرب: رف العين" },
            { "Look closer: Shelf of the Moon", "انظر عن قرب: رف القمر" }, { "Look closer: Shelf of the Star", "انظر عن قرب: رف النجمة" },
            { "Shelf of the Sun", "رف الشمس" }, { "Shelf of the Eye", "رف العين" }, { "Shelf of the Moon", "رف القمر" }, { "Shelf of the Star", "رف النجمة" },
            { "Read the catalogue card", "اقرأ بطاقة الفهرس" }, { "Catalogue Card", "بطاقة الفهرس" },
            { "THE SILENT BOOK\n\nWritten after dark, so it was never shelved by daylight.\nWritten in secret, so it was never shelved under a watching eye.",
              "الكتاب الصامت\n\nكُتب بعد حلول الظلام، فلم يوضع قط في ضوء النهار.\nوكُتب سرًا، فلم يوضع قط تحت عين تراقب." },
            { "Read the borrowing slip", "اقرأ قسيمة الاستعارة" }, { "Borrowing Slip", "قسيمة الاستعارة" },
            { "\"Two shelves are left, and I know which. Of the two, take the symbol that counts higher.\n\nThe old Temple taught me to count.\"",
              "«بقي رفّان، وأنا أعرفهما. خذ منهما الرمز صاحب الرقم الأكبر.\n\nالمعبد القديم علّمني العد.»" },
            { "Read the torn page", "اقرأ الورقة الممزقة" }, { "Torn Page", "ورقة ممزقة" },
            { "\"...and for the volume, I took the number of the book's own symbol, less one for the eye that never read it.\"",
              "«...أما المجلد، فأخذت رقم رمز الكتاب نفسه، وطرحت منه واحدًا للعين التي لم تقرأه قط.»" },
            { "The silent book is already yours.", "الكتاب الصامت معك بالفعل." }, { "An ordinary book. You put it back.", "كتاب عادي. تعيده إلى مكانه." },
            { "Every page is blank. Far behind you, the western door opens.", "كل الصفحات فارغة. بعيدًا خلفك، ينفتح الباب الغربي." },
            { "\"Put out the sea. Put out the fire.\nRead by what remains.\"", "«أطفئ البحر. أطفئ النار.\nواقرأ بما تبقّى.»" },
            { "Touch the lamp", "المس المصباح" }, { "Use the book rest", "استخدم مسند الكتاب" }, { "An empty book rest.", "مسند كتاب فارغ." },
            { "The silent book lies open on the desk. The light falls on its page.", "الكتاب الصامت مفتوح على المكتب، والضوء يسقط على صفحته." },
            { "You open the silent book. Its page rises into the lamplight.", "تفتح الكتاب الصامت. ترتفع صفحته في ضوء المصابيح." },
            { "The ink runs and swims.\nNothing can be read in this light.", "الحبر يسيل ويتموّج.\nلا يمكن قراءة شيء في هذا الضوء." }, { "Too dark to read.", "الظلام أشد من أن تقرأ." },
            { "Open the desk drawer", "افتح درج المكتب" }, { "Desk Drawer", "درج المكتب" }, { "The drawer is empty now.", "الدرج فارغ الآن." }, { "The drawer stays shut.", "يبقى الدرج مغلقًا." },
            { "Inside: a BRONZE MOON and a STAR CHART. The north door of the reading room opens.", "في الداخل: قمر برونزي وخريطة نجوم. ينفتح الباب الشمالي لقاعة القراءة." },
            { "\"Set the sky as it was\nwhen the chain was made.\"", "«أعد السماء كما كانت\nيوم صُنعت السلسلة.»" }, { "The Orrery", "آلة السماء" },
            { "STAR + MOON", "النجمة + القمر" }, { "MOON + SUN", "القمر + الشمس" }, { "SUN + STAR", "الشمس + النجمة" },
            { "Turn lever", "أدر الذراع" }, { "Return the rings to the start", "أعد الحلقات إلى البداية" }, { "Examine the orrery", "افحص آلة السماء" },
            { "The middle ring is missing its moon.", "الحلقة الوسطى ينقصها قمرها." }, { "The bronze moon clicks into the middle ring. The levers come free.", "يستقر القمر البرونزي في الحلقة الوسطى. تتحرر الأذرع." },
            { "The sky is set.", "السماء في مكانها." }, { "The lever won't move. The orrery is missing a piece.", "الذراع لا تتحرك. آلة السماء تنقصها قطعة." },
            { "The sky stands still. The vault opens.", "تسكن السماء. ينفتح القبو." },
            { "\"Two Temples, two memories.\nTake the lesser from the greater.\nWhat remains opens the book.\"", "«معبدان، وذاكرتان.\nاطرح الأصغر من الأكبر.\nما يتبقى يفتح الكتاب.»" },
            { "Turn the book's lock", "أدر قفل الكتاب" }, { "Write on the last page", "اكتب على الصفحة الأخيرة" }, { "The Great Book", "الكتاب العظيم" },
            { "The last page is written.", "كُتبت الصفحة الأخيرة." }, { "The chains hold.", "السلاسل صامدة." },
            { "The chains fall. The last page is empty. It waits for someone to write on it.", "تسقط السلاسل. الصفحة الأخيرة فارغة، تنتظر من يكتب عليها." },
            { "You need something to write with. Scribes once worked in this library.", "تحتاج شيئًا تكتب به. كان النساخ يعملون في هذه المكتبة." },
            { "The quill is dry. Someone who charted the stars must have kept ink.", "الريشة جافة. لا بد أن من رسم النجوم كان يحتفظ بالحبر." },
            { "A book bound in sapphire blue, the colour of the sea. The Heart's blue part had a number too.", "كتاب أزرق بلون البحر. وكان لجزء القلب الأزرق رقم أيضًا." },
            { "A book bound in ruby red, the colour of fire. The Heart's red part had a number too.", "كتاب أحمر بلون النار. وكان لجزء القلب الأحمر رقم أيضًا." },
            { "A book bound in emerald green, the colour of the earth. The Heart's green part had a number too.", "كتاب أخضر بلون الأرض. وكان لجزء القلب الأخضر رقم أيضًا." },
            { "A book bound in topaz yellow, the colour of the wind. The Heart's yellow part had a number too.", "كتاب أصفر بلون الريح. وكان لجزء القلب الأصفر رقم أيضًا." },
            { "Every page is blank. Perhaps it needs the right light.", "كل صفحة فارغة. ربما يحتاج إلى الضوء المناسب." },
            { "A small bronze moon with a peg on its back. It belongs to some machine.", "قمر برونزي صغير في ظهره وتد. إنه جزء من آلة ما." },
            { "\"The STAR in the north, where travellers look.\nThe SUN where it is born.\nThe MOON where the sun goes to sleep.\"", "«النجمة في الشمال، حيث ينظر المسافرون.\nالشمس حيث تولد.\nالقمر حيث تنام الشمس.»" },
            { "A long white feather, cut for writing.", "ريشة بيضاء طويلة، مقصوصة للكتابة." },
            { "A bottle of dark blue ink. It glitters like a night sky.", "زجاجة حبر أزرق داكن، يلمع كسماء الليل." },
            { "Rare artifact: the third link of the Chain.", "قطعة أثرية نادرة: الحلقة الثالثة من السلسلة." }, { "It opens the way to the last link.", "يفتح الطريق إلى الحلقة الأخيرة." },
            // Chapter 4 — the Keeper's Tower
            { "The Second Link", "الحلقة الثانية" }, { "The Fourth Link", "الحلقة الرابعة" },
            { "Examine the iron gate", "افحص البوابة الحديدية" }, { "The stairway up is barred. This floor isn't finished with you.", "الدرج الصاعد مسدود. هذا الطابق لم ينتهِ منك بعد." },
            { "Climb the stairs", "اصعد الدرج" }, { "Go down the stairs", "انزل الدرج" },
            { "\"Say what every letter said first.\"", "«قل ما قالته كل رسالة أولًا.»" },
            { "EVERY", "كل" }, { "NO", "لا" }, { "ONE", "واحد" }, { "LAST", "آخر" },
            { "ANSWER", "إجابة" }, { "CHAIN", "سلسلة" }, { "DOOR", "باب" }, { "KEY", "مفتاح" },
            { "CREATES", "تصنع" }, { "OPENS", "تفتح" }, { "HIDES", "تخفي" }, { "ENDS", "تُنهي" },
            { "ANOTHER QUESTION", "سؤالًا آخر" }, { "ANOTHER DOOR", "بابًا آخر" }, { "NO ANSWER", "لا إجابة" },
            { "Turn word wheel", "أدر عجلة الكلمات" }, { "The words are set.", "الكلمات في مكانها." },
            { "The wheels lock together. The iron gate to the stairs rises.", "تتشابك العجلات. ترتفع البوابة الحديدية أمام الدرج." },
            { "Read the letters on the table", "اقرأ الرسائل على الطاولة" }, { "The Letters", "الرسائل" },
            { "Copies of every letter you received, in the order they came. The first one is the oldest, its edges soft from handling.\n\nOn top lies a new note:\n\"The tower opens for whoever remembers how it all began.\"",
              "نسخ من كل رسالة وصلتك، بالترتيب الذي وصلت به. الأولى أقدمها، وحوافها لينة من كثرة اللمس.\n\nوفوقها ورقة جديدة:\n«البرج ينفتح لمن يتذكر كيف بدأ كل شيء.»" },
            { "\"Each Keeper closed one chain,\nin the order the chains were made.\nThe last frame waits for the next.\"", "«كل حارس أغلق سلسلة واحدة،\nبالترتيب الذي صُنعت به السلاسل.\nوالإطار الأخير ينتظر التالي.»" },
            { "Look closer: Portraits", "انظر عن قرب: اللوحات" }, { "The Keepers", "الحراس" },
            { "The Keepers hang in order. The last frame has a face now.", "الحراس معلقون بالترتيب. وللإطار الأخير وجه الآن." },
            { "In the empty frame, the sign of the Chain begins to glow. Somewhere above, a gate opens.", "في الإطار الفارغ تبدأ علامة السلسلة بالتوهج. وفي مكان ما فوقك تنفتح بوابة." },
            { "H", "س" }, { "M", "د" },
            { "The Tower Clock", "ساعة البرج" },
            { "Read the Keeper's diary", "اقرأ مذكرات الحارس" }, { "The Keeper's Diary", "مذكرات الحارس" },
            { "\"I stopped the tower clock on the night the Chain was made, so I would never forget the hour.\n\nThe hour hand on the Heart's smallest part.\nThe minute hand on the weight that balanced the Earth.\n\nWind it again only when you remember.\"",
              "«أوقفت ساعة البرج في الليلة التي صُنعت فيها السلسلة، كي لا أنسى الساعة أبدًا.\n\nعقرب الساعات على أصغر أجزاء القلب.\nوعقرب الدقائق على الوزن الذي وازن الأرض.\n\nلا تُعِد تشغيلها إلا حين تتذكر.»" },
            { "The clock runs again.", "الساعة تدور من جديد." }, { "The clock ticks once, then stops again.", "تدق الساعة مرة واحدة، ثم تتوقف من جديد." },
            { "The pendulum swings. Gears turn in the walls, and the gate to the stairs rises.", "يتأرجح البندول. تدور التروس في الجدران، وترتفع البوابة أمام الدرج." },
            { "\"Give the light a path.\"", "«امنح الضوء طريقًا.»" }, { "Open the shutters", "افتح المصاريع" },
            { "Moonlight pours in through the window.", "ضوء القمر يتدفق من النافذة." },
            { "Examine the crystal", "افحص البلورة" }, { "The crystal burns with stored light.", "البلورة تتوهج بالضوء المخزون." },
            { "A clear crystal, dark and cold. It wants light.", "بلورة صافية، مظلمة وباردة. إنها تريد الضوء." },
            { "The light has found its path.", "وجد الضوء طريقه." },
            { "The crystal drinks the light and blazes. The last stairway opens: to the roof.", "تشرب البلورة الضوء وتتوهج. ينفتح الدرج الأخير: إلى السطح." },
            { "WHERE A STAR\nWAS MADE WHOLE", "حيث اكتملت\nنجمة" }, { "WHERE A HEART\nBURNED WHITE", "حيث توهّج\nقلب بالبياض" },
            { "WHERE A PAGE\nWAS WRITTEN", "حيث كُتبت\nصفحة" }, { "WHERE YOU\nSTAND", "حيث\nتقف" },
            { "Set a link in hollow", "ضع حلقة في التجويف" }, { "Hold out your hand", "مدّ يدك" }, { "Set which link?", "أي حلقة تضع؟" },
            { "\"Four chains, four numbers:\nthe Temple's first light,\nthe Heart's greatest part,\nthe Library's volume,\nthe Tower's hour.\"", "«أربع سلاسل، أربعة أرقام:\nأول نور في المعبد،\nأكبر أجزاء القلب،\nمجلد المكتبة،\nساعة البرج.»" },
            { "Turn the Keeper's lock", "أدر قفل الحارس" }, { "The Keeper's Lock", "قفل الحارس" }, { "The Keeper's lock is open.", "قفل الحارس مفتوح." },
            { "The lock stays shut.", "يبقى القفل مغلقًا." }, { "The lock sinks into the stone. Something in the table wakes.", "يغوص القفل في الحجر. شيء ما في الطاولة يستيقظ." },
            { "A link already rests in this hollow.", "في هذا التجويف حلقة بالفعل." }, { "The link will not settle there.", "الحلقة لا تستقر هناك." },
            { "The link settles into the hollow and begins to glow.", "تستقر الحلقة في التجويف وتبدأ بالتوهج." },
            { "The Chain is whole.", "اكتملت السلسلة." }, { "The other hollows are still empty.", "التجاويف الأخرى ما زالت فارغة." },
            { "You hold out your hand. Nothing happens. The Keeper's lock is still closed.", "تمد يدك. لا يحدث شيء. قفل الحارس ما زال مغلقًا." },
            { "The first link of the Chain, won at the Altar of the Forgotten Temple, where a broken star was made whole.", "الحلقة الأولى من السلسلة، رُبحت عند مذبح المعبد المنسي، حيث اكتملت النجمة المكسورة." },
            { "The second link of the Chain, won at the Heart Gate of the Sunken Temple, where the Heart burned white.", "الحلقة الثانية من السلسلة، رُبحت عند بوابة القلب في المعبد الغارق، حيث توهّج القلب بالبياض." },
            { "The third link of the Chain, won in the Silent Library, where the last page was written.", "الحلقة الثالثة من السلسلة، رُبحت في المكتبة الصامتة، حيث كُتبت الصفحة الأخيرة." },
            { "The fourth link of the Chain. It was never lost. You were holding it all along.", "الحلقة الرابعة من السلسلة. لم تضع قط. كنت تمسك بها طوال الوقت." },
            // Buttons
            { "Turn ◄", "أدر ◄" }, { "Turn ►", "أدر ►" }, { "Flip", "اقلب" }, { "Open", "افتح" }, { "Unlock", "افتح القفل" },
        };

        // ---------- Arabic shaping ----------

        // letter -> (isolated form, number of forms: 1 none, 2 right-joining, 4 dual-joining)
        static readonly Dictionary<char, (int iso, int n)> Forms = new Dictionary<char, (int, int)>
        {
            { 'ء', (0xFE80, 1) }, { 'آ', (0xFE81, 2) }, { 'أ', (0xFE83, 2) }, { 'ؤ', (0xFE85, 2) }, { 'إ', (0xFE87, 2) },
            { 'ئ', (0xFE89, 4) }, { 'ا', (0xFE8D, 2) }, { 'ب', (0xFE8F, 4) }, { 'ة', (0xFE93, 2) }, { 'ت', (0xFE95, 4) },
            { 'ث', (0xFE99, 4) }, { 'ج', (0xFE9D, 4) }, { 'ح', (0xFEA1, 4) }, { 'خ', (0xFEA5, 4) }, { 'د', (0xFEA9, 2) },
            { 'ذ', (0xFEAB, 2) }, { 'ر', (0xFEAD, 2) }, { 'ز', (0xFEAF, 2) }, { 'س', (0xFEB1, 4) }, { 'ش', (0xFEB5, 4) },
            { 'ص', (0xFEB9, 4) }, { 'ض', (0xFEBD, 4) }, { 'ط', (0xFEC1, 4) }, { 'ظ', (0xFEC5, 4) }, { 'ع', (0xFEC9, 4) },
            { 'غ', (0xFECD, 4) }, { 'ف', (0xFED1, 4) }, { 'ق', (0xFED5, 4) }, { 'ك', (0xFED9, 4) }, { 'ل', (0xFEDD, 4) },
            { 'م', (0xFEE1, 4) }, { 'ن', (0xFEE5, 4) }, { 'ه', (0xFEE9, 4) }, { 'و', (0xFEED, 2) }, { 'ى', (0xFEEF, 2) },
            { 'ي', (0xFEF1, 4) },
        };

        static bool IsMark(char c) => (c >= 'ً' && c <= 'ٟ') || c == 'ٰ';
        static bool IsArabicLetter(char c) => Forms.ContainsKey(c) || c == 'ـ';
        static bool JoinsForward(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f.n == 4);
        static bool JoinsBack(char c) => c == 'ـ' || (Forms.TryGetValue(c, out var f) && f.n > 1);
        static bool IsRtl(char c) => (c >= '؀' && c <= 'ۿ') || (c >= 'ﭐ' && c <= '﻿');
        static bool IsLtr(char c) => char.IsLetterOrDigit(c) && !IsRtl(c);

        static int LamAlef(char alef)
        {
            switch (alef) { case 'آ': return 0xFEF5; case 'أ': return 0xFEF7; case 'إ': return 0xFEF9; case 'ا': return 0xFEFB; default: return 0; }
        }

        // Convert logical Arabic text to contextual presentation forms (still in logical order).
        static string ShapeLogical(string s)
        {
            var sb = new StringBuilder(s.Length);
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (!Forms.TryGetValue(c, out var f)) { sb.Append(c); continue; }

                int p = i - 1; while (p >= 0 && IsMark(s[p])) p--;
                int nx = i + 1; while (nx < s.Length && IsMark(s[nx])) nx++;
                bool prevJoins = p >= 0 && JoinsForward(s[p]);
                bool nextJoins = nx < s.Length && IsArabicLetter(s[nx]) && JoinsBack(s[nx]);

                if (c == 'ل' && nx < s.Length && LamAlef(s[nx]) != 0)
                {
                    sb.Append((char)(LamAlef(s[nx]) + (prevJoins ? 1 : 0)));
                    i = nx;
                    continue;
                }
                int form; // 0 iso, 1 final, 2 initial, 3 medial
                if (f.n == 1) form = 0;
                else if (f.n == 2) form = prevJoins ? 1 : 0;
                else form = prevJoins ? (nextJoins ? 3 : 1) : (nextJoins ? 2 : 0);
                sb.Append((char)(f.iso + form));
            }
            return sb.ToString();
        }

        static readonly Dictionary<char, char> Mirror = new Dictionary<char, char>
        { { '(', ')' }, { ')', '(' }, { '«', '»' }, { '»', '«' }, { '[', ']' }, { ']', '[' }, { '<', '>' }, { '>', '<' } };

        // Reverse one line for display, keeping Latin/number runs in their own order.
        static string VisualLine(string logical)
        {
            var shaped = ShapeLogical(logical);
            var sb = new StringBuilder(shaped.Length);
            int i = shaped.Length - 1;
            while (i >= 0)
            {
                if (IsLtr(shaped[i]))
                {
                    int end = i;
                    // extend the run over LTR chars and inner punctuation like "." ":" between digits
                    while (i >= 0 && (IsLtr(shaped[i]) || ((shaped[i] == '.' || shaped[i] == ':' || shaped[i] == ',' || shaped[i] == ' ' || shaped[i] == '/') && i > 0 && IsLtr(shaped[i - 1]) && end - i < 60))) i--;
                    sb.Append(shaped, i + 1, end - i);
                }
                else
                {
                    char c = shaped[i];
                    sb.Append(Mirror.TryGetValue(c, out var m) ? m : c);
                    i--;
                }
            }
            return sb.ToString();
        }

        static bool HasArabic(string s)
        {
            foreach (var c in s) if (IsRtl(c)) return true;
            return false;
        }

        // Shape a (possibly multi-line) string for single-line renderers like buttons and 3D text.
        public static string Shape(string s)
        {
            if (string.IsNullOrEmpty(s) || !HasArabic(s)) return s;
            var lines = s.Split('\n');
            for (int i = 0; i < lines.Length; i++) lines[i] = VisualLine(lines[i]);
            return string.Join("\n", lines);
        }

        static readonly GUIContent tmp = new GUIContent();

        // IMGUI label with right-to-left word wrapping for Arabic.
        public static void Label(Rect r, string s, GUIStyle style)
        {
            if (string.IsNullOrEmpty(s) || !HasArabic(s)) { GUI.Label(r, s, style); return; }

            var st = new GUIStyle(style) { wordWrap = false, alignment = MirrorAlign(style.alignment) };
            string key = s + "\u0001" + (int)r.width + "\u0001" + style.fontSize + "\u0001" + style.wordWrap;
            if (cache.TryGetValue(key, out var cached)) { GUI.Label(r, cached, st); return; }
            var output = new StringBuilder();
            foreach (var para in s.Split('\n'))
            {
                if (!style.wordWrap) { Append(output, VisualLine(para)); continue; }
                var words = para.Split(' ');
                var line = new StringBuilder();
                foreach (var w in words)
                {
                    string trial = line.Length == 0 ? w : line + " " + w;
                    tmp.text = VisualLine(trial);
                    if (line.Length > 0 && st.CalcSize(tmp).x > r.width - 4)
                    {
                        Append(output, VisualLine(line.ToString()));
                        line.Clear().Append(w);
                    }
                    else { line.Clear().Append(trial); }
                }
                Append(output, VisualLine(line.ToString()));
            }
            if (cache.Count > 500) cache.Clear();
            cache[key] = output.ToString();
            GUI.Label(r, cache[key], st);
        }

        static readonly Dictionary<string, string> cache = new Dictionary<string, string>();

        static void Append(StringBuilder sb, string line) { if (sb.Length > 0) sb.Append('\n'); sb.Append(line); }

        static TextAnchor MirrorAlign(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                default: return a;
            }
        }
    }
}
