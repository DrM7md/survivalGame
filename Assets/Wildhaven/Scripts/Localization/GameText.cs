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
                "مرحبًا بك في وادي الصنوبر",
                "Welcome to Pine Valley");
            Add(TextId.MenuTitle,
                "عالم هادئ. مغامرتك أنت.",
                "A quiet world. Your adventure.");
            Add(TextId.MenuBody,
                "اجمع الموارد، وابنِ مأواك الأول، وأشعل النار. هدفك أن تنجو حتى صباح اليوم الثاني.",
                "Gather resources, build your first shelter and light a fire. Your goal is to survive until the morning of day two.");
            Add(TextId.HelpBody,
                "الكمبيوتر: WASD للحركة، Shift للركض، Space للقفز.\nحرّك الماوس للنظر، والعجلة للتقريب، والزر الأيسر أو E للتفاعل والبناء.\nالأرقام 1-5 للأدوات، B لقطعة البناء التالية، F للأكل، Esc للإيقاف المؤقت.",
                "Keyboard: WASD to move, Shift to run, Space to jump.\nMove the mouse to look, scroll to zoom, left click or E to interact and build.\nKeys 1-5 select tools, B picks the next shelter piece, F eats, Esc pauses.");
            Add(TextId.HelpTouch,
                "الجوال: اسحب أسفل اليسار للحركة، وادفع العصا إلى آخرها للركض.\nاسحب وسط الشاشة لتدوير الكاميرا، واختر الأدوات وأزرار التفاعل والأكل باللمس.",
                "Touch: drag the lower left to move, push the stick all the way to run.\nDrag the middle of the screen to turn the camera, and tap the tool, interact and eat buttons.");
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
            Add(TextId.BuildShelter,
                "ابنِ المأوى",
                "Build the shelter");
            Add(TextId.LightFire,
                "أشعل نار المخيم",
                "Light the campfire");
            Add(TextId.SurviveNight,
                "انجُ حتى اليوم الثاني",
                "Survive until day two");
            Add(TextId.Location,
                "وادي الصنوبر · أرض المغامرة",
                "Pine Valley · Land of adventure");
            Add(TextId.Wood,
                "خشب",
                "Wood");
            Add(TextId.Stone,
                "حجر",
                "Stone");
            Add(TextId.Berries,
                "توت",
                "Berries");
            Add(TextId.Day,
                "اليوم",
                "Day");
            Add(TextId.Tools,
                "حقيبة الأدوات · اختر ثم تفاعل",
                "Tool bag · select, then interact");
            Add(TextId.Axe,
                "الفأس",
                "Axe");
            Add(TextId.Floor,
                "أرضية",
                "Floor");
            Add(TextId.Wall,
                "جدار",
                "Wall");
            Add(TextId.Roof,
                "سقف",
                "Roof");
            Add(TextId.Fire,
                "نار",
                "Fire");
            Add(TextId.Harvest,
                "جمع الموارد",
                "Gather");
            Add(TextId.DesktopHelp,
                "WASD حركة · Space قفز · الماوس نظر · الزر الأيسر أو E تفاعل · F أكل · 1-5 أدوات · Esc إيقاف",
                "WASD move · Space jump · Mouse look · Left click or E interact · F eat · 1-5 tools · Esc pause");
            Add(TextId.TouchHelp,
                "يسار الشاشة: حركة · سحب الوسط: تدوير الكاميرا",
                "Left side: move · Drag the middle: turn the camera");
            Add(TextId.Interact,
                "تفاعل / بناء",
                "Interact / Build");
            Add(TextId.Eat,
                "تناول التوت",
                "Eat berries");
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
            Add(TextId.Won,
                "نجوت من ليلتك الأولى! المأوى والنار جاهزان. يمكنك مواصلة الاستكشاف.",
                "You survived your first night! Shelter and fire are ready. Feel free to keep exploring.");
            Add(TextId.ComeCloser,
                "اقترب من شجرة أو صخرة أو شجيرة توت.",
                "Move closer to a tree, a rock or a berry bush.");
            Add(TextId.Rest,
                "طاقتك منخفضة. توقف قليلًا لاستعادتها.",
                "Your stamina is low. Stop for a moment to recover.");
            Add(TextId.Gained,
                "+{0} {1}",
                "+{0} {1}");
            Add(TextId.FireSpace,
                "اختر مكانًا مفتوحًا بعيدًا عن المأوى والأشجار والنيران.",
                "Pick an open spot away from the shelter, trees and other fires.");
            Add(TextId.FireCost,
                "تحتاج {0} خشب و{1} حجر. الحد الأقصى {2} نيران.",
                "You need {0} wood and {1} stone. The limit is {2} fires.");
            Add(TextId.FireBuilt,
                "اشتعلت النار. اقترب منها للدفء واستعادة صحتك.",
                "The fire is lit. Stay close to warm up and heal.");
            Add(TextId.NearShelter,
                "اقترب من موقع المأوى المحدد بالأوتاد.",
                "Move closer to the shelter site marked by stakes.");
            Add(TextId.ShelterReady,
                "مأواك مكتمل! ادخل من الفتحة الأمامية للاحتماء من البرد.",
                "Your shelter is complete! Enter through the front opening to escape the cold.");
            Add(TextId.WrongPiece,
                "تم اختيار القطعة التالية. اضغط تفاعل مرة أخرى للبناء.",
                "The next piece was selected. Interact again to build it.");
            Add(TextId.NeedWood,
                "تحتاج إلى مزيد من الخشب لبناء هذه القطعة.",
                "You need more wood to build this piece.");
            Add(TextId.PieceBuilt,
                "أضفت قطعة إلى مأواك.",
                "You added a piece to your shelter.");
            Add(TextId.NoBerries,
                "لا تملك توتًا. ابحث عن شجيرة بنفسجية.",
                "You have no berries. Look for a purple bush.");
            Add(TextId.Full,
                "أنت شبعان بالفعل.",
                "You are already full.");
            Add(TextId.Ate,
                "تناولت التوت · +{0} شبع",
                "You ate berries · +{0} hunger");
            Add(TextId.HintWood,
                "E · اجمع الخشب",
                "E · Gather wood");
            Add(TextId.HintStone,
                "E · اجمع الحجر",
                "E · Gather stone");
            Add(TextId.HintBerries,
                "E · اجمع التوت",
                "E · Gather berries");
            Add(TextId.HintFire,
                "E · أشعل النار أمامك",
                "E · Light a fire ahead");
            Add(TextId.HintBuild,
                "اقترب من الأوتاد ثم اضغط E للبناء",
                "Go to the stakes, then press E to build");
            Add(TextId.Cold,
                "الليل بارد. اقترب من النار أو ادخل المأوى المكتمل.",
                "The night is cold. Get close to a fire or enter the finished shelter.");
            for(int i=0;i<Count;i++)
                if(Arabic[i]==null||English[i]==null)throw new InvalidOperationException("Missing translation for TextId."+(TextId)i);
        }
    }
}
