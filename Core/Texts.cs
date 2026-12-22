using TaleWorlds.Localization;

namespace BannerEffectsActuallyWork.Core;

internal static class Texts
{
    #region Settings
    public static readonly TextObject ModName = new(Ids.ModName);
    #endregion

    #region Text above a banner
    public static readonly TextObject BannerOnGround = new(Ids.BannerOnGround);
    public static readonly TextObject BannerSpare = new(Ids.BannerSpare);
    #endregion

    internal static class Ids
    {
        #region Settings
        public const string ModName = "{=BEAW_V09ZJ6Y}Banner Effects Actually Work";

        public const string GroupBannersInBattle = "{=BEAW_Uo8ExEH}Banners in battle";
        public const string AiFormationsCarryBanners = "{=BEAW_kMKHJP6}AI formations carry their lords' banners";
        public const string AiFormationsCarryBannersHint = "{=BEAW_9N0NubR}An AI formation without a banner raises the banner of the lord who has the most soldiers in it. One of his own soldiers carries it. Every lord has one banner. Your own formations keep the captains you assign. [Default: enabled]";
        public const string ReinforcementsBringBanners = "{=BEAW_ARzdlZ5}Reinforcements bring new banners";
        public const string ReinforcementsBringBannersHint = "{=BEAW_nz0TepX}When a formation has lost its banner, a reinforcement soldier brings a new one from his lord, as long as that lord is still fighting. Works for both sides. [Default: enabled]";
        public const string PickUpDistance = "{=BEAW_CNI43gT}Pick up fallen banners within";
        public const string PickUpDistanceHint = "{=BEAW_1jKG2FO}When a banner bearer falls, the nearest soldier of the same formation within this distance picks the banner up, unless he is fighting. In a melee, men right next to it and riders passing by take it too. If nobody of that formation is left, another formation without a banner takes it. Works for both sides. 0: only as in the base game, where it rarely happens. [Default: 30 m]";

        public const string GroupBannerMarkers = "{=BEAW_1m0x7FE}Banner outlines and texts";
        public const string ShowBanners = "{=BEAW_YTifAgP}Outline banners";
        public const string ShowBannersHint = "{=BEAW_aFdcGqU}Outlines every banner on the battlefield. Green helps your side, red helps the enemy, grey is not working. The key is the game's own key for showing indicators (Left Alt unless you changed it). [Default: while the key is held]";
        public const string ShowBannersWhileKeyHeld = "{=BEAW_UNBnWoH}While the indicators key is held";
        public const string ShowBannersAlways = "{=BEAW_1UUV3LU}Always";
        public const string ShowBannersNever = "{=BEAW_1Ve58kV}Never";
        public const string ShowBannerTexts = "{=BEAW_Rvwjk5H}Show text above banners";
        public const string ShowBannerTextsHint = "{=BEAW_Vo0InAL}Shows the bonus, the formation and the lord above every outlined banner, and the reason when the banner is not working. [Default: enabled]";
        public const string ShowBannersDistance = "{=BEAW_rj9JCX4}Show banners within";
        public const string ShowBannersDistanceHint = "{=BEAW_THA11u6}Banners further away from the camera than this are not outlined. The text above them fades in and reaches its full size at half this distance. [Default: 100 m]";

        public const string GroupTechnical = "{=BEAW_c1fLyK8}Technical settings";
        public const string LoggingEnabled = "{=BEAW_4XVoP4X}Logging for debugging";
        public const string LoggingEnabledHint = "{=BEAW_gTqxhFh}Logging for debugging. [Default: disabled]";
        #endregion

        #region Text above a banner
        public const string BannerOnGround = "{=BEAW_TcrmjXj}Not working: lying on the ground";
        public const string BannerSpare = "{=BEAW_iKDQ5ol}Not working: the formation already has a banner";
        #endregion
    }
}