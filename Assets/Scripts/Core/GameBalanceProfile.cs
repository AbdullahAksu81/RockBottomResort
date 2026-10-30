using UnityEngine;

namespace RockBottom.Core
{
    /// <summary>
    /// Every scattered balance number in one Inspector-editable asset (Assets/Settings/GameBalanceProfile.asset), also editable
    /// live from the developer panel (F1). Systems read these through <see cref="Balance.P"/> at the moment they use them.
    /// All values are placeholders for playtests.
    /// </summary>
    [CreateAssetMenu(menuName = "Rock Bottom/Game Balance Profile")]
    public class GameBalanceProfile : ScriptableObject
    {
        [Header("Economy (GDD 3.5 / 3.11)")]
        public int mossPrice = 8;
        public int crystalPrice = 35;
        [Tooltip("Value of one unit of mechanical part (small 1, medium 2, large 4 units).")]
        public int partPrice = 30;
        [Tooltip("Order list value at level 0 (= the rent).")]
        public int listValueBase = 100;
        [Tooltip("Order list value added per level (floor and cave depth).")]
        public int listValueStep = 25;

        [Header("Rent and market (GDD 3.24)")]
        [Tooltip("Rent = listValueBase + listValueStep x level, plus this much more for every 3 days played (Buck's innovation fee).")]
        public int rentNoveltyStep = 20;
        [Tooltip("Price drop for each unit of the same item sold on one day (shared market).")]
        public float marketDropPerSale = 0.08f;
        public float marketMaxDrop = 0.5f;
        [Tooltip("Price bonus of the item Buck has listed as in demand today.")]
        public float marketDemandBonus = 0.5f;
        [Tooltip("Energy fraction the morning after rent could not be paid.")]
        [Range(0.1f, 1f)] public float unpaidEnergyFraction = 0.7f;

        [Header("Day")]
        [Tooltip("Real minutes for the 08:00-18:00 cave day.")]
        public float realMinutesPerDay = 16f;
        [Tooltip("Test only: 2 = the clock runs twice as fast.")]
        public float timeSpeedMultiplier = 1f;
        public float elevatorWindowSeconds = 45f;

        [Header("Energy and lamp")]
        [Tooltip("Energy lost per second just by being in the cave.")]
        public float energyPassiveDrain = 0.06f;
        [Tooltip("Lamp battery % lost per second (0.1 = about 16 minutes).")]
        public float lampDrain = 0.1f;
        public float pickaxeSwingCost = 2f;

        [Header("Revive")]
        public float reviveSeconds = 5f;
        public int reviveHealth = 35;
        [Tooltip("Hold the left click on a fainted guest with a Pill Bottle selected: seconds until they are up (the Pill Bottle is used up).")] public float revivePillSeconds = 3f;
        [Tooltip("Same with a Medkit on a guest who died for the day (Stone Shark, Animatör penalty).")] public float reviveMedkitSeconds = 8f;
        [Tooltip("Health a guest has after a Medkit revive.")] public int reviveMedkitHealth = 50;
        public float reviveMinEnergy = 30f;

        [Header("Mushrooms (energy, health, hallucination chance)")]
        public float whiteEnergy = 20f;
        public float whiteHallucinationChance = 0.10f;
        public float redEnergy = 45f;
        public int redHeal = 25;
        public float redHallucinationChance = 0.35f;
        public float blueEnergy = 10f;
        public int blueHeal = 40;
        public float blueHallucinationChance = 0.20f;

        [Header("Hotel: reception and minibar")]
        public int startCredit = 20;
        public int priceLampBattery = 12;
        public int priceGlowStick = 6;
        public int priceGranolaBar = 5;
        public int priceLunchTray = 14;
        public float granolaEnergy = 20f;
        public float lunchEnergy = 55f;
        [Tooltip("Glow Sticks topped up to this amount every morning.")]
        public int dailyGlowSticks = 2;

        [Header("Running")]
        [Tooltip("Energy spent per second while running (hold Shift and move).")]
        public float runEnergyPerSecond = 0.5f;
        [Tooltip("Radius of the noise a runner makes (pickaxe is 12, thrown rock 22).")]
        public float runNoiseRadius = 8f;
        [Tooltip("Seconds between run noises (and energy charges).")]
        public float runNoiseInterval = 0.6f;

        [Header("Pickaxe and throwing")]
        [Tooltip("Hit points a pickaxe swing takes off a monster.")]
        public int pickaxeDamage = 1;
        public float pickaxeReach = 2.8f;
        public float pickaxeCooldown = 0.45f;
        public float pickaxeNoise = 12f;
        [Tooltip("Until weapons can be found in the caves: every morning a player who owns no pickaxe gets one in the first free slot. Turn off once weapon pickups exist.")]
        public bool startWithPickaxe = true;
        public float spiderStunSeconds = 1.8f;
        public float rockCooldown = 0.8f;
        public float throwSpeed = 13f;
        public float rockNoise = 22f;
        public float glowStickBurnSeconds = 30f;
        public float glowStickRepelRadius = 5.5f;

        [Header("Spiders")]
        public float spiderWalkSpeed = 1.6f;
        public float spiderChaseSpeed = 4.8f;
        public float spiderDetectRange = 9f;
        public float spiderCloseSenseRange = 3f;
        public float spiderLoseRange = 16f;
        public float spiderAttackRange = 1.5f;
        public float spiderAttackInterval = 1f;
        public int spiderBiteDamage = 15;
        public int spiderHealth = 6;
        public float spiderRespawnSeconds = 60f;

        [Header("Bellboy")]
        public float bellboyWalkSpeed = 1.5f;
        public float bellboyStalkSpeed = 3.2f;
        public float bellboyDragSpeed = 2.6f;
        [Tooltip("Speed once the warning is over and it runs the target down. Faster than a sprinting player (6.5).")]
        public float bellboyGrabSpeed = 7.2f;
        [Tooltip("How far away it can notice a lone player.")]
        public float bellboyDetectRange = 24f;
        [Tooltip("A player with no living teammate this close is 'alone'.")]
        public float bellboyLoneDistance = 12f;
        [Tooltip("Seconds the target has to get back to the group (or into a light) before it is grabbed.")]
        public float bellboyWarnSeconds = 8f;
        public float bellboyDingInterval = 2.5f;
        public float bellboyGrabRange = 1.4f;
        public float bellboyStunSeconds = 3f;
        [Tooltip("Pause after a grab, a rescue or a repel before it hunts again.")]
        public float bellboyCooldown = 25f;
        [Tooltip("Ambient laugh while it wanders (no target): random gap in seconds.")]
        public float bellboyAmbientLaughMin = 25f;
        public float bellboyAmbientLaughMax = 70f;
        [Tooltip("Seconds between the fast bell rings while it runs a target down.")]
        public float bellboyChaseBellInterval = 1.3f;
        [Tooltip("Random gap between laughs during the run-down.")]
        public float bellboyChaseLaughMin = 5f;
        public float bellboyChaseLaughMax = 9f;

        [Header("Water (floor 3)")]
        [Tooltip("Walking speed multiplier in knee-deep water.")]
        public float wadeSpeedMult = 0.7f;
        [Tooltip("Radius of the noise a wader makes (same as running by design).")]
        public float wadeNoiseRadius = 8f;
        [Tooltip("Seconds between wading noises while moving in shallow water.")]
        public float wadeNoiseInterval = 0.6f;
        [Tooltip("Speed (m/s) at which the current carries someone in deep water to the shore ramp.")]
        public float deepDriftSpeed = 3f;
        [Tooltip("Noise radius of a creaking bridge board.")]
        public float bridgeCreakRadius = 6f;
        public float bridgeCreakInterval = 1f;

        [Header("Welcome Crab (floor 3)")]
        public float crabSpeed = 2.4f;
        public float crabDetectRange = 7f;
        public float crabAttackRange = 1.1f;
        public float crabAttackInterval = 1.5f;
        public int crabPinchDamage = 8;
        public int crabHealth = 4;
        public float crabRespawnSeconds = 60f;

        [Header("Weak bridge (floor 4)")]
        [Tooltip("Seconds of running / carrying a heavy part on the deck before the boards give way.")]
        public float bridgeCollapseDelay = 0.35f;
        public float bridgeRebuildSeconds = 25f;
        [Tooltip("Noise radius of the cracking boards (the warning).")]
        public float bridgeCrackRadius = 10f;

        [Header("Dark zones (floor 4)")]
        public float darkLampRangeMult = 0.5f;
        public float darkLampDrainMult = 2f;

        [Header("Spider Nest (floor 4)")]
        [Tooltip("A sleeping nest spider wakes the whole nest when a player comes this close.")]
        public float nestWakeClose = 2.5f;

        [Header("Lost suitcases (floor 4)")]
        [Tooltip("Cash in each suitcase = this x floor number.")]
        public int suitcaseCashPerFloor = 6;
        [Header("Lost items (GDD 3.28)")]
        [Tooltip("Lost items (GDD 3.28) per floor = this + the floor number (6 on floor 1, 10 on floor 5).")]
        public int lostItemsBase = 5;

        [Header("Alarm Lamp")]
        public float alarmHoverHeight = 2.2f;
        public float alarmSpeed = 3.4f;
        [Tooltip("How far away it notices the loudest player.")]
        public float alarmDetectRange = 30f;
        [Tooltip("A player's recent loudness must be at least this to attract it.")]
        public float alarmMinLoudness = 4f;
        [Tooltip("Seconds without a loud player before it gives up and drifts away.")]
        public float alarmLoseSeconds = 25f;
        public float alarmSirenInterval = 7f;
        public float alarmSirenDuration = 1.8f;
        [Tooltip("Noise radius of one siren blast (pulls other monsters).")]
        public float alarmSirenNoiseRadius = 38f;
        [Tooltip("Pickaxe hits to bring it down.")]
        public int alarmHealth = 2;
        [Tooltip("Seconds it is pulled toward a thrown rock's landing spot.")]
        public float alarmDistractSeconds = 7f;

        [Header("Stone Shark")]
        [Tooltip("Seconds it stays under the floor between appearances (random between the two).")]
        public float sharkDiveMin = 25f;
        public float sharkDiveMax = 50f;
        [Tooltip("Players this close to its home point make it surface.")]
        public float sharkWakeRange = 28f;
        public float sharkCruiseSeconds = 18f;
        public float sharkCruiseSpeed = 1.6f;
        public float sharkHuntSpeed = 6.5f;
        [Tooltip("A player louder than this (recent loudness) within range is attacked.")]
        public float sharkAttackLoudness = 7f;
        public float sharkAttackRange = 22f;
        [Tooltip("Rumble and cracking floor before the bite.")]
        public float sharkWarnSeconds = 1.5f;
        [Tooltip("Moving farther than this from the spot during the warning means the target escaped.")]
        public float sharkEscapeDistance = 4.5f;
        [Tooltip("Seconds of continued noise after surfacing before it bites without any warning.")]
        public float sharkPersistSeconds = 6f;
        public float sharkPersistLoudness = 5f;
        [Tooltip("The corpse is spat out this many seconds after the bite (random between the two).")]
        public float sharkSpitMin = 20f;
        public float sharkSpitMax = 30f;

        [Header("Anti-Gravity Foam")]
        [Tooltip("Seconds a touched player floats upward.")]
        public float foamEffectSeconds = 15f;
        [Tooltip("Gravity multiplier while a bubble carries the player (negative = up).")]
        public float foamGravityMult = -0.8f;
        public float foamDriftSpeed = 0.7f;
        public float foamTouchRadius = 0.9f;
        public float foamHeight = 1.4f;

        [Header("Acoustic Crystal")]
        public float crystalMinRadius = 0.45f;
        public float crystalMaxRadius = 2.2f;
        [Tooltip("Growth (radius metres) per metre of absorbed noise radius.")]
        public float crystalGrowPerNoiseMeter = 0.012f;
        [Tooltip("Seconds without absorbing anything before it starts shrinking.")]
        public float crystalSilenceSeconds = 5f;
        public float crystalShrinkPerSecond = 0.12f;
        [Tooltip("A passage always keeps at least this much free width beside the crystal.")]
        public float crystalMinGap = 1.3f;
        [Tooltip("Noises this far from the crystal (centre to source) are absorbed even if the radius would not reach.")]
        public float crystalHearBonus = 3f;
        public int crystalPickaxeHits = 3;

        [Header("Amber Scorpion")]
        public float scorpionWalkSpeed = 2.2f;
        public float scorpionDetectRange = 18f;
        [Tooltip("It stops and spits when the target is within this range and in view.")]
        public float scorpionSpitRange = 12f;
        public float scorpionSpitCooldown = 5f;
        public float scorpionBlobSpeed = 16f;
        [Tooltip("A blob hits when the target is this close to the aim point on landing.")]
        public float scorpionHitRadius = 1.1f;
        [Tooltip("Seconds the amber shell holds before it dissolves.")]
        public float amberHoldSeconds = 45f;
        public int amberShellHits = 3;
        public int scorpionHealth = 2;
        public float scorpionFleeSeconds = 10f;

        [Header("Disco Eye")]
        public float discoRange = 20f;
        [Tooltip("Half angle of the player's view cone in which the mirror ball catches them.")]
        public float discoViewAngle = 38f;
        [Tooltip("Hang height above the floor (high enough that only a thrown rock reaches it).")]
        public float discoHangHeight = 3.2f;
        public float discoSpinSpeed = 40f;

        [Header("Neural Tick")]
        public float tickCrawlSpeed = 4.2f;
        public float tickDetectRange = 22f;
        [Tooltip("How fast the Tick walks its victim, as a fraction of normal walking speed (low enough for teammates to catch up).")]
        [Range(0.1f, 1f)] public float tickPullSpeed = 0.25f;
        [Tooltip("While walking its victim toward a teammate to attack, as a fraction of normal walking speed.")]
        [Range(0.1f, 1f)] public float tickChasePullSpeed = 0.35f;
        [Tooltip("The victim looks for a teammate to attack within this distance (path-aware when a NavMesh exists).")]
        public float tickSeekRange = 40f;
        public int tickAttackDamage = 12;
        public float tickAttackRange = 2.1f;
        public float tickAttackCooldown = 1.2f;
        public float tickAttackNoise = 14f;
        [Tooltip("Seconds it rides a player before letting go.")]
        public float tickHoldSeconds = 25f;
        [Tooltip("The same player cannot be grabbed again for this long.")]
        public float tickRegrabSeconds = 30f;
        public int tickHealth = 2;
        [Tooltip("Only goes for players while at least two are alive, so a teammate can pick it off.")]
        public bool tickNeedsTeam = true;
        [Tooltip("Part carriers are this many times more attractive than other players.")]
        public float tickCarrierBias = 2.5f;

        [Header("Ruh Degistirici (soul swap)")]
        public float soulSpeed = 2.2f;
        public float soulHoverHeight = 2.0f;
        [Tooltip("It starts looking for a pair of players this close to it.")]
        public float soulDetectRange = 28f;
        [Tooltip("Two players this close to each other can be swapped.")]
        public float soulPairDistance = 5.5f;
        public float soulSwapMinSeconds = 20f;
        public float soulSwapMaxSeconds = 30f;
        public int soulHealth = 2;

        [Header("Casino slot machines (GDD 3.31, placeholder numbers)")]
        public int slotPriceGold = 50;
        public int slotPricePickaxe = 60;
        public int slotPriceMedkit = 20;
        public int slotPriceLuckyShot = 250;
        public int slotPriceDoubleBarrel = 400;
        public int slotPriceParts = 150;
        [Range(0f, 1f)] public float slotChanceGold = 0.25f;
        [Range(0f, 1f)] public float slotChancePickaxe = 0.15f;
        [Range(0f, 1f)] public float slotChanceMedkit = 0.30f;
        [Range(0f, 1f)] public float slotChanceLuckyShot = 0.05f;
        [Range(0f, 1f)] public float slotChanceDoubleBarrel = 0.03f;
        [Range(0f, 1f)] public float slotChanceParts = 0.12f;
        [Tooltip("Gold Rush: share of wins that are a jackpot")] [Range(0f, 1f)] public float slotGoldJackpotShare = 0.10f;
        [Tooltip("Gold Rush: jackpot payout as a multiple of the price")] public float slotGoldJackpotMult = 7f;
        [Tooltip("Gold Rush: normal win payout as a multiple of the price (close to the price)")] public float slotGoldSmallMult = 1f;
        [Tooltip("Parts & Pieces: a part is guaranteed after this many empty pulls (0 = off)")] public int slotPityPulls = 5;
        [Tooltip("Seconds the reels spin before the result")] public float slotSpinSeconds = 2.2f;
        [Tooltip("Volume of the slot machine sounds (Resources/Audio/Slots)")] [Range(0f, 2f)] public float slotVolume = 0.7f;

        [Header("Guns (GDD 3.33): revolver 6 rounds, sawn-off 2; guns and ammo only come from the slot machines")]
        [Tooltip("Monster hit points per revolver bullet (a pickaxe swing does 1)")] public int revolverDamage = 3;
        [Tooltip("Health a guest loses per revolver bullet; friendly fire is on (100 = full health)")] public int revolverPlayerDamage = 30;
        public float revolverCooldown = 0.38f;
        [Tooltip("Automatic reload when the gun is empty (seconds)")] public float revolverReloadSeconds = 2.2f;
        [Tooltip("Cone half-angle of a revolver shot (degrees)")] public float revolverSpread = 0.6f;
        public float revolverRange = 60f;
        [Tooltip("Noise radius of a revolver shot (m): monsters this close come to look")] public float revolverNoise = 34f;
        [Tooltip("Camera kick in degrees per revolver shot")] public float revolverRecoil = 3.2f;
        public int sawnoffPellets = 8;
        [Tooltip("Monster hit points per pellet (8 pellets: up to 8 point-blank)")] public int sawnoffPelletDamage = 1;
        [Tooltip("Health a guest loses per pellet")] public int sawnoffPelletPlayerDamage = 9;
        public float sawnoffCooldown = 0.6f;
        public float sawnoffReloadSeconds = 1.4f;
        [Tooltip("Cone half-angle of the pellet spread (degrees)")] public float sawnoffSpread = 5f;
        public float sawnoffRange = 30f;
        public float sawnoffNoise = 46f;
        public float sawnoffRecoil = 7f;
        [Tooltip("Overall strength of gun feel (camera kick, shake, gun model jump)")] public float gunFeel = 1.3f;
        [Tooltip("Share of the camera kick that permanently lifts the aim (0 = visual only)")] public float recoilAimClimb = 0.7f;
        [Tooltip("Spare revolver rounds one ammo prize gives")] public int ammoPerRevolverPrize = 6;
        [Tooltip("Spare shells one ammo prize gives")] public int ammoPerSawnoffPrize = 2;
        [Tooltip("Most spare revolver rounds a guest can carry")] public int reserveMaxRevolver = 24;
        [Tooltip("Most spare shells a guest can carry")] public int reserveMaxSawnoff = 8;
        [Tooltip("Volume of shots, reloads and dry clicks (Resources/Audio/Weapons)")] [Range(0f, 2f)] public float gunVolume = 1f;

        [Header("Crystal clusters")]
        public int crystalHitsNeeded = 3;
        [Tooltip("Hits spaced at least this far apart keep the crystals intact (2 drops).")]
        public float crystalCleanHitInterval = 0.8f;
    }

    /// <summary>Static access to the active balance profile. Falls back to the built-in defaults if no asset was assigned.</summary>
    public static class Balance
    {
        static GameBalanceProfile p;
        public static GameBalanceProfile P
        {
            get { if (p == null) p = ScriptableObject.CreateInstance<GameBalanceProfile>(); return p; }
            set { p = value; }
        }
    }
}
