using System;

namespace Wildhaven.Localization
{
    /// <summary>
    /// Every UI string, Arabic and English side by side so a missing translation is obvious.
    /// Arabic is written in normal logical order; <see cref="Loc"/> prepares it for display.
    /// </summary>
    internal static class GameText
    {
        static readonly int Count=Enum.GetValues(typeof(TextId)).Length;
        static readonly string[] Arabic=new string[Count];
        static readonly string[] English=new string[Count];

        public static string Get(TextId id,Language language)
        {
            return (language==Language.Arabic?Arabic:English)[(int)id];
        }

        static void Add(TextId id,string arabic,string english)
        {
            Arabic[(int)id]=arabic;
            English[(int)id]=english;
        }

        static GameText()
        {
            Add(TextId.Tagline,
                "حكايتك تبدأ في البرية",
                "Your story begins in the wild");
            Add(TextId.Welcome,
                "مرحبًا بك في الجزيرة",
                "Welcome to the island");
            Add(TextId.MenuTitle,
                "عالم هادئ. مغامرتك أنت.",
                "A quiet world. Your adventure.");
            Add(TextId.Start,
                "ابدأ المغامرة",
                "Start adventure");
            Add(TextId.Continue,
                "متابعة المغامرة",
                "Continue adventure");
            Add(TextId.NewJourney,
                "رحلة جديدة",
                "New journey");
            Add(TextId.ConfirmReset,
                "تأكيد: بدء رحلة جديدة وحذف التقدم؟",
                "Confirm: start a new journey and erase progress?");
            Add(TextId.Pause,
                "إيقاف مؤقت",
                "Pause");
            Add(TextId.Mute,
                "كتم الصوت",
                "Mute sound");
            Add(TextId.Unmute,
                "تشغيل الصوت",
                "Unmute sound");
            Add(TextId.Quit,
                "خروج",
                "Quit");
            Add(TextId.Language,
                "اللغة: العربية",
                "Language: English");
            Add(TextId.Health,
                "الصحة",
                "Health");
            Add(TextId.Hunger,
                "الشبع",
                "Hunger");
            Add(TextId.Stamina,
                "الطاقة",
                "Stamina");
            Add(TextId.Guide,
                "دليلك للبقاء",
                "Your survival guide");
            Add(TextId.QuestTitle,
                "مكان تنتمي إليه",
                "A place to belong");
            Add(TextId.CollectWood,
                "اجمع {0} قطعة خشب",
                "Collect {0} wood");
            Add(TextId.LightFire,
                "أشعل نار المخيم",
                "Light the campfire");
            Add(TextId.SurviveNight,
                "انجُ حتى اليوم الثاني",
                "Survive until day two");
            Add(TextId.Location,
                "الجزيرة · أرض المغامرة",
                "The Island · Land of adventure");
            Add(TextId.Wood,
                "خشب",
                "Wood");
            Add(TextId.Stone,
                "حجر",
                "Stone");
            Add(TextId.Sticks,
                "عصي",
                "Sticks");
            Add(TextId.Fibre,
                "ألياف",
                "Fibre");
            Add(TextId.Leaves,
                "سعف",
                "Fronds");
            Add(TextId.Berries,
                "توت",
                "Berries");
            Add(TextId.Coconut,
                "جوز هند",
                "Coconut");
            Add(TextId.Day,
                "اليوم",
                "Day");
            Add(TextId.TouchHelp,
                "يسار الشاشة: حركة · سحب الوسط: تدوير الكاميرا",
                "Left side: move · Drag the middle: turn the camera");
            Add(TextId.Died,
                "انتهت هذه الرحلة",
                "This journey has ended");
            Add(TextId.DiedBody,
                "البرية لا ترحم الجائع والبردان. ابدأ رحلة جديدة واجمع ما يكفي قبل حلول الليل.",
                "The wild shows no mercy to the hungry and the cold. Start a new journey and gather enough before nightfall.");
            Add(TextId.SaveRecovered,
                "تعذّرت قراءة الحفظ. تم الاحتفاظ بالملف واستعادة النسخة الاحتياطية إن وجدت.",
                "The save could not be read. The file was kept and the backup restored if one exists.");
            Add(TextId.SaveFailed,
                "تعذّر حفظ التقدم. تحقق من مساحة التخزين.",
                "Progress could not be saved. Check your storage space.");
            Add(TextId.Rest,
                "طاقتك منخفضة. توقف قليلًا لاستعادتها.",
                "Your stamina is low. Stop for a moment to recover.");
            Add(TextId.MenuBody,
                "اجمع الخشب والحجر والألياف والسعف، وابنِ مأواك قطعةً قطعة حيث تشاء، وأشعل النار. هدفك الأول أن تنجو حتى صباح اليوم الثاني.",
                "Gather wood, stone, fibre and fronds, build your shelter piece by piece wherever you like, and light a fire. Your first goal is to survive until the morning of day two.");
            Add(TextId.HelpBody,
                "الكمبيوتر: WASD للحركة، Shift للركض، Space للقفز، الماوس للنظر والعجلة للتقريب.\nالزر الأيسر أو E للجمع والتفاعل، F للأكل، Esc للإيقاف المؤقت.\nB يفتح البناء: الأرقام 1-8 أو Q و Tab لاختيار القطعة، الزر الأيسر للتثبيت، R للتدوير، X للفك.",
                "Keyboard: WASD to move, Shift to run, Space to jump, mouse to look, scroll to zoom.\nLeft click or E gathers and interacts, F eats, Esc pauses.\nB opens building: keys 1-8 or Q and Tab pick a piece, left click places it, R rotates, X dismantles.");
            Add(TextId.HelpTouch,
                "الجوال: اسحب أسفل اليسار للحركة، وادفع العصا إلى آخرها للركض، واسحب وسط الشاشة لتدوير الكاميرا.\nزر «بناء» يفتح قائمة القطع: اختر قطعة ووجّه وسط الشاشة إلى مكانها ثم اضغط «تفاعل» لتثبيتها.",
                "Touch: drag the lower left to move, push the stick all the way to run, drag the middle of the screen to turn the camera.\nThe Build button opens the piece list: pick a piece, point the centre of the screen where it goes, then press Interact to place it.");
            Add(TextId.BuildShelter,
                "ابنِ مأوى: جداران وسقف",
                "Build a shelter: two walls and a roof");
            Add(TextId.DesktopHelp,
                "WASD حركة · Space قفز · الماوس نظر · الزر الأيسر أو E تفاعل · F أكل · B بناء · Esc إيقاف",
                "WASD move · Space jump · Mouse look · Left click or E interact · F eat · B build · Esc pause");
            Add(TextId.Interact,
                "تفاعل / تثبيت",
                "Interact / Place");
            Add(TextId.Eat,
                "كُل",
                "Eat");
            Add(TextId.Won,
                "نجوت من ليلتك الأولى! المأوى والنار جاهزان. واصل البناء والاستكشاف كما تشاء.",
                "You survived your first night! Shelter and fire are ready. Keep building and exploring as you like.");
            Add(TextId.Full,
                "أنت شبعان بالفعل.",
                "You are already full.");
            Add(TextId.Ate,
                "أكلت {0} · +{1} شبع",
                "You ate {0} · +{1} hunger");
            Add(TextId.Cold,
                "الليل بارد. اقترب من نار أو قف تحت سقف.",
                "The night is cold. Get close to a fire or stand under a roof.");
            Add(TextId.BagFull,
                "لا يتسع حملك للمزيد من هذا. ابنِ به شيئًا أولًا.",
                "You cannot carry any more of this. Build something with it first.");
            Add(TextId.NoFood,
                "لا طعام معك. ابحث عن شجيرة توت أو نخلة.",
                "You have no food. Look for a berry bush or a palm.");
            Add(TextId.HintPine,
                "E · اقطع الصنوبر: خشب وعصي",
                "E · Chop the pine: wood and sticks");
            Add(TextId.HintLeafyTree,
                "E · اقطع الشجرة: عصي وألياف وخشب",
                "E · Chop the tree: sticks, fibre and wood");
            Add(TextId.HintPalm,
                "E · اقطع النخلة: سعف وخشب",
                "E · Chop the palm: fronds and wood");
            Add(TextId.HintRock,
                "E · اكسر الصخر: حجر",
                "E · Break the rock: stone");
            Add(TextId.HintBush,
                "E · اقطف الشجيرة: توت وألياف",
                "E · Pick the bush: berries and fibre");
            Add(TextId.HintSleep,
                "E · نَم حتى الصباح",
                "E · Sleep until morning");
            Add(TextId.Slept,
                "نمت حتى الصباح. استعدت طاقتك.",
                "You slept until morning. Your stamina is back.");
            Add(TextId.SleepByDay,
                "النوم في الليل فقط.",
                "You can only sleep at night.");
            Add(TextId.SleepExposed,
                "لا نوم في العراء: تحتاج سقفًا فوق الفراش أو نارًا قريبة.",
                "No sleeping in the open: you need a roof over the bed or a fire close by.");
            Add(TextId.PieceFoundation,
                "أساس",
                "Foundation");
            Add(TextId.PieceWall,
                "جدار",
                "Wall");
            Add(TextId.PieceDoorway,
                "مدخل",
                "Doorway");
            Add(TextId.PieceRoof,
                "سقف قش",
                "Thatch roof");
            Add(TextId.PiecePillar,
                "عمود",
                "Pillar");
            Add(TextId.PieceBeam,
                "عارضة",
                "Beam");
            Add(TextId.PieceCampfire,
                "نار مخيم",
                "Campfire");
            Add(TextId.PieceBed,
                "فراش",
                "Bed");
            Add(TextId.BuildOpen,
                "B · بناء",
                "B · Build");
            Add(TextId.BuildTouch,
                "بناء",
                "Build");
            Add(TextId.BuildTitle,
                "البناء · اختر قطعة ثم ثبّتها حيث تشير",
                "Building · pick a piece, then place it where you point");
            Add(TextId.BuildRotate,
                "R · تدوير",
                "R · Rotate");
            Add(TextId.BuildDismantle,
                "X · فكّ",
                "X · Dismantle");
            Add(TextId.BuildExit,
                "B · خروج",
                "B · Exit");
            Add(TextId.BuildPlace,
                "الزر الأيسر أو E · ثبّت {0}",
                "Left click or E · place {0}");
            Add(TextId.BuildTakeDown,
                "X · فكّ {0}",
                "X · dismantle {0}");
            Add(TextId.Built,
                "ثبّتَّ: {0}",
                "Built: {0}");
            Add(TextId.Dismantled,
                "فككت {0} · استرجعت {1}",
                "Dismantled {0} · got back {1}");
            Add(TextId.DismantleCarrying,
                "هذه القطعة تحمل قطعًا أخرى. فكّ ما فوقها أولًا.",
                "This piece carries others. Take down what rests on it first.");
            Add(TextId.IssueReach,
                "بعيد جدًا. اقترب من المكان.",
                "Too far. Move closer.");
            Add(TextId.IssueWater,
                "الأرض هنا مبتلة. ابنِ على اليابسة.",
                "The ground here is wet. Build on dry land.");
            Add(TextId.IssueUneven,
                "الأرض هنا شديدة الانحدار لهذه القطعة.",
                "The ground here is too uneven for this piece.");
            Add(TextId.IssueOverlap,
                "المكان مشغول بقطعة أخرى.",
                "Another piece is in the way.");
            Add(TextId.IssueSupport,
                "هذه القطعة تحتاج ما يحملها: جدار أو عمود أو عارضة.",
                "This piece needs something to rest on: a wall, a pillar or a beam.");
            Add(TextId.IssueBlocked,
                "شيء يعترض المكان: شجرة أو صخرة أو أنت.",
                "Something is in the way: a tree, a rock, or you.");
            Add(TextId.IssueLimit,
                "بلغت الحد الأقصى من هذه القطع.",
                "You have reached the limit for these pieces.");
            Add(TextId.IssueCost,
                "ينقصك: {0}",
                "You still need: {0}");
            for(int i=0;i<Count;i++)
                if(Arabic[i]==null||English[i]==null)throw new InvalidOperationException("Missing translation for TextId."+(TextId)i);
        }
    }
}
