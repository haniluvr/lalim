namespace Lalim.DDA
{
    /// <summary>Knob keys used by the Level 3 MinigameDifficultyProfile assets (Data/Difficulty).</summary>
    public static class Level3DifficultyKnobs
    {
        // Laguindingan: Outfall Tracker
        public const string Outfalls = "outfalls";                 // outfalls to find and plug
        public const string Forks = "forks";                       // forks in the trail
        public const string DecoyBranches = "decoyBranches";       // false branches off the trail
        public const string PlantSeconds = "plantSeconds";         // seconds to plant the seagrass plug
        public const string OutfallPause = "outfallPause";         // seconds the outfall stops flowing

        // Laguindingan: Light the Tubod
        public const string HeavyTiles = "heavyTiles";             // tiles that need the dugong to tow
        public const string ToxicTiles = "toxicTiles";             // tiles lying in bad water
        public const string Notches = "notches";                   // notches in a stone's full turn
        public const string ShaftDrift = "shaftDrift";             // seconds between clouds knocking a stone off (0 = never)
        public const string TubodErrorLimit = "tubodErrorLimit";   // wrong stones before the carried tile drops back

        // Laguindingan: River Mouth Run
        public const string RiverSpeed = "riverSpeed";             // m/s the river carries the diver
        public const string GeysersPerStretch = "geysersPerStretch"; // fraction of the riverbed's vents that wake (0..1)
        public const string GeyserWarn = "geyserWarn";             // seconds of warning before a geyser erupts
        public const string GeyserErupt = "geyserErupt";           // seconds a geyser erupts
        public const string DamStrength = "damStrength";           // Surge hits (mid-dash) a dam takes
        public const string RiverErrorLimit = "riverErrorLimit";   // (retired: geyser hits now cost HP, no restart)
        public const string GeyserDamage = "geyserDamage";         // HP a geyser hit takes
        public const string GeyserRestMin = "geyserRestMin";       // seconds, shortest rest between a vent's eruptions
        public const string GeyserRestMax = "geyserRestMax";       // seconds, longest

        // Laguindingan: Silt Wake
        public const string Clouds = "clouds";                     // silt clouds to clear
        public const string CloudDrift = "cloudDrift";             // m/s the clouds drift at
        public const string PitRadius = "pitRadius";               // metres, size of the safe pit
        public const string CoralHeadsInWay = "coralHeadsInWay";
        public const string SiltErrorLimit = "siltErrorLimit";     // mistakes allowed

        // Hinatuan: Quiet Dive
        public const string Stakes = "stakes";                     // stakes to reach
        public const string SiltFillRate = "siltFillRate";         // multiplier on how fast the silt gauge fills
        public const string CalmPaceLimit = "calmPaceLimit";       // fraction of top speed allowed while calm
        public const string SpringCurrent = "springCurrent";       // multiplier on the spring's push
        public const string QuietErrorLimit = "quietErrorLimit";

        // Hinatuan: Spring Unblocker
        public const string BlocksPerPile = "blocksPerPile";
        public const string HeavyShare = "heavyShare";             // fraction of blocks that are heavy
        public const string TunnelWidth = "tunnelWidth";           // metres
        public const string ShelteredPerPile = "shelteredPerPile"; // animals sheltering in each pile
        public const string DugongStamina = "dugongStamina";       // seconds of Tidebond the dugong can pull

        // Hinatuan: Sunken Gongs (2026-11-27)
        public const string GongsPreHung = "gongsPreHung";       // gongs already on their chains at the start
        public const string GongSingSpeed = "gongSingSpeed";     // fraction of top swim speed that makes a carried gong sing
        public const string CrabLoopSeconds = "crabLoopSeconds"; // seconds for Tambanokano to walk once round his loop
        public const string CrabHearRange = "crabHearRange";     // metres he hears a gong from
        public const string CrabLureSeconds = "crabLureSeconds"; // seconds he stands looking at a gong rung on the Oracle (the lure)
        public const string FootfallDamage = "footfallDamage";   // HP his footfall takes

        // The Eclipse (Level 3 Zone 2, game 2, 2026-11-28).
        public const string EclipseStages = "eclipseStages";       // times he must be driven back down
        public const string ClimbSpeed = "climbSpeed";             // multiplier on how fast he climbs the moonlight
        public const string TurnSeconds = "turnSeconds";           // seconds before he turns to another side by himself
        public const string ClawWarnSeconds = "clawWarnSeconds";   // warning (eye lightning, dark water) before a claw sweep
        public const string ClawDamage = "clawDamage";             // HP a claw sweep takes
        public const string SurgeStrength = "surgeStrength";       // multiplier on the tide surge's push

        // City of Mati: Tidegate Steering
        public const string Gates = "gates";
        public const string TideTurnEvery = "tideTurnEvery";       // seconds between tide turns
        public const string TideTurnLasts = "tideTurnLasts";       // seconds a turn lasts
        public const string JamsPerMinute = "jamsPerMinute";
        public const string StreamSpeed = "streamSpeed";           // multiplier on the stream's speed

        // City of Mati: Blink Run
        public const string BlinkEvery = "blinkEvery";             // seconds between blinks
        public const string FlashSeconds = "flashSeconds";         // how long the flash lasts
        public const string RouteMetres = "routeMetres";
        public const string RockStun = "rockStun";                 // seconds stunned by a rock
        public const string ClawShadowSpeed = "clawShadowSpeed";   // m/s
        public const string SenseLightSeconds = "senseLightSeconds"; // how long Spirit Sense lights the way
    }
}
