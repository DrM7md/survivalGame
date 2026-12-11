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
            Add(TextId.LightFire,
                "أشعل نار المخيم",
                "Light the campfire");
            Add(TextId.SurviveNight,
                "انجُ حتى اليوم الثاني",
                "Survive until day two");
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
            Add(TextId.NoFood,
                "لا طعام معك. ابحث عن شجيرة توت أو نخلة.",
                "You have no food. Look for a berry bush or a palm.");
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
            Add(TextId.BuildTouch,
                "بناء",
                "Build");
            Add(TextId.Built,
                "ثبّتَّ: {0}",
                "Built: {0}");
            Add(TextId.Dismantled,
                "فككت {0} · استرجعت {1}",
                "Dismantled {0} · got back {1}");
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
            Add(TextId.IssueBlocked,
                "شيء يعترض المكان: شجرة أو صخرة أو أنت.",
                "Something is in the way: a tree, a rock, or you.");
            Add(TextId.IssueLimit,
                "بلغت الحد الأقصى من هذه القطع.",
                "You have reached the limit for these pieces.");
            Add(TextId.IssueCost,
                "ينقصك: {0}",
                "You still need: {0}");
            Add(TextId.MenuBody,
                "اجمع الخشب والحجر والألياف والسعف، وافتل الحبال واصنع أدواتك الحجرية، وابنِ مأواك قطعةً قطعة حيث تشاء، وأشعل النار. هدفك الأول أن تنجو حتى صباح اليوم الثاني.",
                "Gather wood, stone, fibre and fronds, twist rope and make your stone tools, build your shelter piece by piece wherever you like, and light a fire. Your first goal is to survive until the morning of day two.");
            Add(TextId.HelpTouch,
                "الجوال: اسحب أسفل اليسار للحركة، وادفع العصا إلى آخرها للركض، واسحب وسط الشاشة لتدوير الكاميرا.\nزر «تفاعل» يضرب ويجمع ويفتح الأبواب والصناديق. زر «حقيبة» يفتح الحقيبة والصناعة.\nزر «بناء» يفتح قائمة القطع: اختر قطعة ووجّه وسط الشاشة إلى مكانها ثم اضغط «تفاعل» لتثبيتها، وزر «وضع حر» يوقف الالتصاق.",
                "Touch: drag the lower left to move, push the stick all the way to run, drag the middle of the screen to turn the camera.\nInteract strikes, gathers and opens doors and crates. Bag opens the bag and crafting.\nBuild opens the piece list: pick a piece, point the centre of the screen where it goes, then press Interact to place it; Free placement turns snapping off.");
            Add(TextId.QuestGather,
                "اجمع في حقيبتك: {0}",
                "Gather in your bag: {0}");
            Add(TextId.QuestRope,
                "افتل حبلًا من الألياف",
                "Twist a rope from fibre");
            Add(TextId.QuestTool,
                "اصنع فأسًا أو معولًا حجريًا",
                "Make a stone axe or pick");
            Add(TextId.Rope,
                "حبل",
                "Rope");
            Add(TextId.StoneAxe,
                "فأس حجري",
                "Stone axe");
            Add(TextId.StonePick,
                "معول حجري",
                "Stone pick");
            Add(TextId.PieceDoor,
                "باب",
                "Door");
            Add(TextId.PieceCrate,
                "صندوق تخزين",
                "Storage crate");
            Add(TextId.IssueFire,
                "القش يشتعل: لا نار تحت سقف القش ولا سقف قش فوق النار.",
                "Thatch burns: no fire under a thatch roof and no thatch roof over a fire.");
            Add(TextId.IssueSupport,
                "هذه القطعة تحتاج ما يحملها: جدار أو عمود أو عارضة، والباب يحتاج مدخلًا.",
                "This piece needs something to rest on: a wall, a pillar or a beam; a door needs a doorway.");
            Add(TextId.DismantleNotEmpty,
                "الصندوق ليس فارغًا. أفرغه أولًا.",
                "The crate is not empty. Empty it first.");
            Add(TextId.DismantleCarrying,
                "هذه القطعة تحمل قطعًا أخرى. فكّ ما عليها أولًا.",
                "This piece carries others. Take down what rests on it first.");
            Add(TextId.HintDoorOpen,
                "{0} · افتح الباب",
                "{0} · Open the door");
            Add(TextId.HintDoorClose,
                "{0} · أغلق الباب",
                "{0} · Close the door");
            Add(TextId.DoorBlocked,
                "أنت تقف في طريق الباب.",
                "You are standing in the door's way.");
            Add(TextId.HintCrate,
                "{0} · افتح الصندوق",
                "{0} · Open the crate");
            Add(TextId.HintPine,
                "{0} · اقطع الصنوبر: خشب وعصي",
                "{0} · Chop the pine: wood and sticks");
            Add(TextId.HintLeafyTree,
                "{0} · اقطع الشجرة: عصي وألياف وخشب",
                "{0} · Chop the tree: sticks, fibre and wood");
            Add(TextId.HintPalm,
                "{0} · اقطع النخلة: سعف وخشب",
                "{0} · Chop the palm: fronds and wood");
            Add(TextId.HintRock,
                "{0} · اكسر الصخر: حجر",
                "{0} · Break the rock: stone");
            Add(TextId.HintBush,
                "{0} · اقطف الشجيرة: توت وألياف",
                "{0} · Pick the bush: berries and fibre");
            Add(TextId.HintSleep,
                "{0} · نَم حتى الصباح",
                "{0} · Sleep until morning");
            Add(TextId.BuildOpen,
                "{0} · بناء",
                "{0} · Build");
            Add(TextId.BuildRotate,
                "{0} · تدوير",
                "{0} · Rotate");
            Add(TextId.BuildDismantle,
                "{0} · فكّ",
                "{0} · Dismantle");
            Add(TextId.BuildExit,
                "{0} · خروج",
                "{0} · Exit");
            Add(TextId.BuildPlace,
                "{0} · ثبّت {1}",
                "{0} · place {1}");
            Add(TextId.BuildTakeDown,
                "{0} · فكّ {1}",
                "{0} · dismantle {1}");
            Add(TextId.BagOpen,
                "{0} · حقيبة وصناعة",
                "{0} · Bag and crafting");
            Add(TextId.BagTouch,
                "حقيبة",
                "Bag");
            Add(TextId.PanelBag,
                "الحقيبة",
                "Bag");
            Add(TextId.PanelCraft,
                "الصناعة",
                "Crafting");
            Add(TextId.PanelCrate,
                "الصندوق",
                "Crate");
            Add(TextId.PanelClose,
                "{0} · إغلاق",
                "{0} · Close");
            Add(TextId.Crafted,
                "صنعت: {0}",
                "Made: {0}");
            Add(TextId.CraftNoRoom,
                "لا يتسع حملك للمزيد من هذا.",
                "You cannot carry any more of this.");
            Add(TextId.TransferNoRoom,
                "لا مكان للمزيد من هذا هناك.",
                "There is no room for more of this there.");
            Add(TextId.BagFull,
                "لا يتسع حملك للمزيد من هذا. ابنِ به شيئًا أو ضعه في صندوق.",
                "You cannot carry any more of this. Build something with it or put it in a crate.");
            Add(TextId.ActMove,
                "حركة",
                "move");
            Add(TextId.ActLook,
                "نظر",
                "look");
            Add(TextId.ActJump,
                "قفز",
                "jump");
            Add(TextId.ActSprint,
                "ركض",
                "run");
            Add(TextId.ActPrimary,
                "ضرب وجمع",
                "strike and gather");
            Add(TextId.ActInteract,
                "تفاعل: باب، صندوق، فراش",
                "use: door, crate, bed");
            Add(TextId.ActEat,
                "أكل",
                "eat");
            Add(TextId.ActBuild,
                "بناء",
                "build");
            Add(TextId.ActBag,
                "حقيبة وصناعة",
                "bag and crafting");
            Add(TextId.ActPause,
                "إيقاف",
                "pause");
            Add(TextId.ActPlace,
                "تثبيت",
                "place");
            Add(TextId.ActCancel,
                "خروج من البناء",
                "leave building");
            Add(TextId.ActPick,
                "اختيار القطعة",
                "pick a piece");
            Add(TextId.ActCycle,
                "القطعة التالية والسابقة",
                "next and previous piece");
            Add(TextId.ActRotate,
                "تدوير",
                "rotate");
            Add(TextId.ActDismantle,
                "فكّ",
                "dismantle");
            Add(TextId.ActFree,
                "وضع حر ما دام مضغوطًا",
                "free placement while held");
            Add(TextId.ActExitBuild,
                "خروج",
                "exit");
            Add(TextId.ActRows,
                "اختيار",
                "choose");
            Add(TextId.ActSides,
                "تبديل الجهة",
                "switch side");
            Add(TextId.ActUse,
                "صنع أو نقل",
                "make or move");
            Add(TextId.ActSingle,
                "واحدة فقط ما دام مضغوطًا",
                "just one while held");
            Add(TextId.ActClose,
                "إغلاق",
                "close");
            Add(TextId.KeyMouse,
                "الماوس",
                "Mouse");
            Add(TextId.KeyMouseLeft,
                "الزر الأيسر",
                "Left click");
            Add(TextId.KeyMouseRight,
                "الزر الأيمن",
                "Right click");
            Add(TextId.KeyWheel,
                "العجلة",
                "Wheel");
            Add(TextId.HelpPlay,
                "اللعب",
                "Play");
            Add(TextId.HelpBuild,
                "البناء",
                "Building");
            Add(TextId.HelpPanel,
                "الحقيبة والصناديق",
                "Bag and crates");
            Add(TextId.BuildShelter,
                "ابنِ مأوى: جداران وسقف",
                "Build a shelter: two walls and a roof");
            Add(TextId.HelpMap,
                "الخريطة",
                "Map");
            Add(TextId.BuildFree,
                "{0} · وضع حر",
                "{0} · Free placement");
            Add(TextId.QuestStepOf,
                "الخطوة {0} من {1}",
                "Step {0} of {1}");
            Add(TextId.QuestDone,
                "اكتمل دليل البقاء",
                "Survival guide complete");
            Add(TextId.QuestDoneHint,
                "الجزيرة لك: ابنِ واستكشف كما تشاء.",
                "The island is yours: build and explore as you like.");
            Add(TextId.QuestGatherTitle,
                "اجمع موارد البداية",
                "Gather your first supplies");
            Add(TextId.QuestGatherHint,
                "عصي وحجارة وألياف من الأشجار والصخور والشجيرات",
                "Sticks, stone and fibre from trees, rocks and bushes");
            Add(TextId.QuestGatherCount,
                "الموارد",
                "Supplies");
            Add(TextId.QuestRopeTitle,
                "افتل حبلًا",
                "Twist a rope");
            Add(TextId.QuestRopeHint,
                "افتح الحقيبة واصنع حبلًا من الألياف",
                "Open the bag and twist fibre into rope");
            Add(TextId.QuestRopeCount,
                "الحبل",
                "Rope");
            Add(TextId.QuestToolTitle,
                "اصنع أداة حجرية",
                "Make a stone tool");
            Add(TextId.QuestToolHint,
                "فأس للأشجار أو معول للصخور",
                "An axe for trees or a pick for rocks");
            Add(TextId.QuestToolCount,
                "الأداة",
                "Tool");
            Add(TextId.QuestShelterTitle,
                "ابنِ مأوى",
                "Build a shelter");
            Add(TextId.QuestShelterHint,
                "جداران وسقف يحميانك من برد الليل",
                "Two walls and a roof against the night's cold");
            Add(TextId.QuestShelterCount,
                "القطع",
                "Pieces");
            Add(TextId.QuestFireTitle,
                "أشعل نار المخيم",
                "Light the campfire");
            Add(TextId.QuestFireHint,
                "ضع نارًا قرب مأواك لتدفأ",
                "Place a fire near your shelter to keep warm");
            Add(TextId.QuestFireCount,
                "النار",
                "Fire");
            Add(TextId.QuestSurviveTitle,
                "انجُ حتى الصباح",
                "Survive until morning");
            Add(TextId.QuestSurviveHint,
                "ابقَ دافئًا قرب النار أو تحت السقف حتى اليوم الثاني",
                "Stay warm by the fire or under a roof until day two");
            Add(TextId.MapTitle,
                "خريطة الجزيرة",
                "Map of the island");
            Add(TextId.MapYou,
                "أنت",
                "You");
            Add(TextId.MapCamp,
                "المخيم",
                "Camp");
            Add(TextId.MapFire,
                "نار",
                "Fire");
            Add(TextId.MapShelter,
                "المأوى",
                "Shelter");
            Add(TextId.MapCrate,
                "صندوق",
                "Crate");
            Add(TextId.MapGoal,
                "الهدف",
                "Goal");
            Add(TextId.CompassNorth,
                "ش",
                "N");
            Add(TextId.CompassEast,
                "ق",
                "E");
            Add(TextId.CompassSouth,
                "ج",
                "S");
            Add(TextId.CompassWest,
                "غ",
                "W");
            Add(TextId.ActMap,
                "خريطة",
                "map");
            Add(TextId.ActMake,
                "اصنع",
                "make");
            Add(TextId.ActTransfer,
                "انقل",
                "move");
            for(int i=0;i<Count;i++)
                if(Arabic[i]==null||English[i]==null)throw new InvalidOperationException("Missing translation for TextId."+(TextId)i);
        }
    }
}
