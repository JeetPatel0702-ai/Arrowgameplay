using UnityEngine;

namespace ArrowEscape.Data
{
    /// <summary>
    /// Global constants for the Arrow Escape Puzzle game.
    /// All magic numbers and configuration values are centralized here.
    /// </summary>
    public static class Constants
    {
        // ═══════════════════════════════════════════════════════════
        //  MOVEMENT
        // ═══════════════════════════════════════════════════════════
        public const float ArrowMoveSpeed        = 800f;   // pixels per second (constant, no friction)
        public const float StopDistance           = 5f;     // pixels gap before wall/arrow
        public const float MinSwipeDistance       = 30f;    // minimum swipe to register
        public const float MaxTapTime             = 0.3f;   // seconds – shorter = tap, longer = swipe

        // ═══════════════════════════════════════════════════════════
        //  ARROW DIMENSIONS (world units, 1 unit ≈ 100 pixels)
        // ═══════════════════════════════════════════════════════════
        public const float ArrowWidth             = 0.8f;
        public const float ArrowHeight            = 1.2f;
        public const float ArrowHeadHeight        = 0.4f;
        public const float ArrowBodyHeight        = 0.7f;
        public const float ArrowTailHeight        = 0.1f;

        // ═══════════════════════════════════════════════════════════
        //  ANIMATION DURATIONS (seconds)
        // ═══════════════════════════════════════════════════════════
        public const float StopSquashDuration     = 0.2f;
        public const float ExitAnimationDuration  = 0.5f;
        public const float SelectScaleDuration    = 0.15f;
        public const float InvalidShakeDuration   = 0.3f;
        public const float LevelCompleteDuration  = 1.5f;
        public const float HintDrawDuration       = 2.0f;

        // ═══════════════════════════════════════════════════════════
        //  ANIMATION VALUES
        // ═══════════════════════════════════════════════════════════
        public const float StopSquashScale        = 0.9f;
        public const float SelectGlowScale        = 1.1f;
        public const float ShakeAmplitude         = 10f;    // pixels
        public const float ExitRotation           = 360f;   // degrees

        // ═══════════════════════════════════════════════════════════
        //  CANVAS / BOARD
        // ═══════════════════════════════════════════════════════════
        public const float CanvasWidth            = 1080f;
        public const float CanvasHeight           = 1920f;
        public const float HeaderHeight           = 60f;
        public const float StatsBarHeight         = 50f;
        public const float ControlBarHeight       = 80f;

        // ═══════════════════════════════════════════════════════════
        //  COLORS (Hex)
        // ═══════════════════════════════════════════════════════════
        public static readonly Color BackgroundColor = HexColor("#0F0F1E");
        public static readonly Color ObstacleColor   = HexColor("#3A3A5C");

        // Arrow Primary Colors
        public static readonly Color ArrowRed        = HexColor("#FF5252");
        public static readonly Color ArrowBlue       = HexColor("#448AFF");
        public static readonly Color ArrowGreen      = HexColor("#69F0AE");
        public static readonly Color ArrowYellow     = HexColor("#FFD740");
        public static readonly Color ArrowPurple     = HexColor("#E040FB");
        public static readonly Color ArrowOrange     = HexColor("#FFAB40");
        public static readonly Color ArrowCyan       = HexColor("#18FFFF");

        // Arrow Shadow/Dark Colors
        public static readonly Color ArrowRedDark    = HexColor("#B71C1C");
        public static readonly Color ArrowBlueDark   = HexColor("#0D47A1");
        public static readonly Color ArrowGreenDark  = HexColor("#1B5E20");
        public static readonly Color ArrowYellowDark = HexColor("#F57F17");
        public static readonly Color ArrowPurpleDark = HexColor("#4A148C");
        public static readonly Color ArrowOrangeDark = HexColor("#E65100");
        public static readonly Color ArrowCyanDark   = HexColor("#006064");

        // UI Colors
        public static readonly Color UIPrimary       = HexColor("#448AFF");
        public static readonly Color UISuccess       = HexColor("#69F0AE");
        public static readonly Color UIDanger        = HexColor("#FF5252");
        public static readonly Color UINeutral       = HexColor("#3A3A5C");

        // ═══════════════════════════════════════════════════════════
        //  ECONOMY
        // ═══════════════════════════════════════════════════════════
        public const int HintCostCoins            = 100;
        public const int SkipLevelCostCoins       = 200;
        public const int UndoCostCoins            = 50;
        public const int WatchAdRewardCoins       = 50;
        public const int AchievementMinReward     = 100;
        public const int AchievementMaxReward     = 500;

        // Level complete coin rewards by stars
        public const int CoinsFor1Star            = 10;
        public const int CoinsFor2Stars           = 25;
        public const int CoinsFor3Stars           = 50;

        // Daily login rewards (7-day cycle)
        public static readonly int[] DailyRewards = { 10, 20, 30, 50, 75, 100, 200 };

        // ═══════════════════════════════════════════════════════════
        //  ADS
        // ═══════════════════════════════════════════════════════════
        public const int InterstitialFrequency    = 3;     // show every N levels
        public const string AdMobBannerIdAndroid  = "ca-app-pub-XXXXXXX/XXXXXXX";
        public const string AdMobInterstitialIdAndroid = "ca-app-pub-XXXXXXX/XXXXXXX";
        public const string AdMobRewardedIdAndroid     = "ca-app-pub-XXXXXXX/XXXXXXX";

        // ═══════════════════════════════════════════════════════════
        //  SAVE KEYS
        // ═══════════════════════════════════════════════════════════
        public const string SaveKey               = "ArrowEscape_PlayerData";
        public const string SettingsKey            = "ArrowEscape_Settings";

        // ═══════════════════════════════════════════════════════════
        //  AUDIO
        // ═══════════════════════════════════════════════════════════
        public const float MusicVolumeNormal      = 0.7f;
        public const float MusicVolumeIdle        = 0.5f;
        public const float MusicVolumeMoving      = 0.8f;
        public const float MusicVolumeComplete     = 1.0f;
        public const float PitchVariation         = 0.05f;  // ±5%

        // ═══════════════════════════════════════════════════════════
        //  LAYERS & TAGS
        // ═══════════════════════════════════════════════════════════
        public const string ArrowTag              = "Arrow";
        public const string ObstacleTag           = "Obstacle";
        public const string BoundaryTag           = "Boundary";
        public const int ArrowLayer               = 6;
        public const int ObstacleLayer            = 7;

        // ═══════════════════════════════════════════════════════════
        //  STAR THRESHOLDS
        // ═══════════════════════════════════════════════════════════
        public const float Star3MoveMultiplier    = 1.0f;   // par or fewer
        public const float Star2MoveMultiplier    = 1.5f;   // up to 1.5x par
        public const float Star3TimeMultiplier    = 1.0f;   // par time or less
        public const float Star2TimeMultiplier    = 2.0f;   // up to 2x par time

        // ═══════════════════════════════════════════════════════════
        //  HELPERS
        // ═══════════════════════════════════════════════════════════
        private static Color HexColor(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out Color color);
            return color;
        }

        /// <summary>
        /// Returns the primary color for a given arrow color enum value.
        /// </summary>
        public static Color GetArrowColor(ArrowColorType colorType)
        {
            return colorType switch
            {
                ArrowColorType.Red    => ArrowRed,
                ArrowColorType.Blue   => ArrowBlue,
                ArrowColorType.Green  => ArrowGreen,
                ArrowColorType.Yellow => ArrowYellow,
                ArrowColorType.Purple => ArrowPurple,
                ArrowColorType.Orange => ArrowOrange,
                ArrowColorType.Cyan   => ArrowCyan,
                _ => Color.white
            };
        }

        /// <summary>
        /// Returns the dark/shadow color for glow and gradient effects.
        /// </summary>
        public static Color GetArrowDarkColor(ArrowColorType colorType)
        {
            return colorType switch
            {
                ArrowColorType.Red    => ArrowRedDark,
                ArrowColorType.Blue   => ArrowBlueDark,
                ArrowColorType.Green  => ArrowGreenDark,
                ArrowColorType.Yellow => ArrowYellowDark,
                ArrowColorType.Purple => ArrowPurpleDark,
                ArrowColorType.Orange => ArrowOrangeDark,
                ArrowColorType.Cyan   => ArrowCyanDark,
                _ => Color.gray
            };
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  ENUMS
    // ═══════════════════════════════════════════════════════════════

    public enum Direction
    {
        Up    = 0,
        Right = 1,
        Down  = 2,
        Left  = 3
    }

    public enum ArrowType
    {
        Basic     = 0,
        Double    = 1,
        Rotating  = 2,
        Locked    = 3,
        Portal    = 4
    }

    public enum ArrowColorType
    {
        Red    = 0,
        Blue   = 1,
        Green  = 2,
        Yellow = 3,
        Purple = 4,
        Orange = 5,
        Cyan   = 6
    }

    public enum ObstacleType
    {
        Static    = 0,
        Breakable = 1,
        Moving    = 2
    }

    public enum GameState
    {
        Loading,
        MainMenu,
        LevelSelect,
        Playing,
        Paused,
        LevelComplete,
        LevelFail,
        Settings,
        Shop
    }

    public enum Difficulty
    {
        Tutorial,
        Easy,
        Medium,
        Hard,
        Expert,
        Master,
        Impossible
    }
}
