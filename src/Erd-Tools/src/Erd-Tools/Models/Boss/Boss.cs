using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace Erd_Tools.Models
{
    /// <summary>
    /// What the game calls a boss on the banner it shows once the boss is defeated.
    /// </summary>
    public enum BossRank
    {
        /// <summary>"Great Enemy Felled"</summary>
        GreatEnemy,
        /// <summary>"Legend Felled": the bosses that leave a Remembrance</summary>
        Legend,
        /// <summary>"Demigod Felled": the bosses that hold a Great Rune</summary>
        Demigod,
        /// <summary>"God Slain"</summary>
        God
    }

    /// <summary>
    /// A map of the game, by the four numbers of its name: m60_43_36_00 is area 60, block 43, region 36, index 0.
    /// </summary>
    public readonly record struct MapName(byte Area, byte Block, byte Region, byte Index)
    {
        public override string ToString()
        {
            return $"m{Area:D2}_{Block:D2}_{Region:D2}_{Index:D2}";
        }

        /// <summary>
        /// The map an entity of the game is in, which its ID says. This is the game's own reading of an ID:
        /// below a billion it is area, block and four digits of the entity's own (12011940 is in m12_01_00_00);
        /// from a billion on it is 1 for the Lands Between or 2 for the Land of Shadow, the index, the two
        /// numbers of the tile and four digits (1043361941 is in m60_43_36_00). Null for an ID that says no map.
        /// </summary>
        public static MapName? OfEntity(int entityId)
        {
            if (entityId <= 0)
                return null;

            int block = entityId / 1000000 % 100;
            int region = entityId / 10000 % 100;
            switch (entityId / 1000000000)
            {
                case 0:
                    return new MapName((byte)block, (byte)region, 0, 0);
                case 1:
                    return new MapName(60, (byte)block, (byte)region, (byte)(entityId / 100000000 % 10));
                case 2:
                    return new MapName(61, (byte)block, (byte)region, (byte)(entityId / 100000000 % 10));
                default:
                    return null;
            }
        }
    }

    /// <summary>
    /// A boss the tool can travel to. The tool does not move the player to the boss itself: it travels to the last
    /// site of grace on the way there, with the game's own travel, or to the Stake of Marika of the boss's arena
    /// where it has one.
    /// </summary>
    public class Boss
    {
        /// <summary>
        /// What the game adds to the ID of a site of grace, or takes from the ID of a point to arrive at, when it
        /// names one as a place to appear: the grace 10001952 is 10002952 there.
        /// </summary>
        public const int ArrivalOffset = 1000;

        /// <summary>
        /// The entity ID of the point in the map where the game puts the player at a site of grace or at a Stake
        /// of Marika, counted from the ID of the grace or the stake: the stake 1043361941 has the point 1043360971.
        /// </summary>
        public const int SpawnPointOffset = -970;

        /// <summary>The name on the boss's health bar, in English.</summary>
        public string Name { get; }

        /// <summary>The area of the game the boss is listed under, such as "Limgrave" or "Mt. Gelmir".</summary>
        public string Region { get; }
        public BossRank Rank { get; }

        /// <summary>The event flag the game sets once the boss is defeated.</summary>
        public int DefeatFlagID { get; }

        /// <summary>The site of grace to land at, by the ID the game's list of graces has for it.</summary>
        public int GraceEntityID { get; }

        /// <summary>
        /// Metres in a straight line from the grace to where the boss stands. Null where that says nothing,
        /// because the boss is reached through a waygate, a coffin or the like.
        /// </summary>
        public int? Distance { get; }

        /// <summary>What has to be done or known to get from the grace to the boss, where it is not a plain walk.</summary>
        public string Note { get; }

        /// <summary>
        /// The Stake of Marika of the boss's arena: the one the game offers to revive at there. It is the entity
        /// ID the stake has in its map. Null for a boss without one, which is most: a stake stands where the last
        /// site of grace is a long way back.
        /// </summary>
        public int? StakeEntityID { get; private set; }

        /// <summary>
        /// Metres in a straight line from where the stake puts the player to where the boss stands. Null without
        /// a stake, and where the boss is not in the stake's map.
        /// </summary>
        public int? StakeDistance { get; private set; }

        /// <summary>What there is to know about arriving at the stake instead of at the grace.</summary>
        public string StakeNote { get; private set; } = "";

        public bool HasStake => StakeEntityID != null;

        /// <summary>The map the stake is in, which its entity ID says. Null without a stake.</summary>
        public MapName? StakeMap => StakeEntityID is int stake ? MapName.OfEntity(stake) : null;

        /// <summary>
        /// The site of grace to land at, as the running game lists it. Set by <see cref="ErdHook.GetBosses"/>.
        /// </summary>
        public Grace? Grace { get; internal set; }

        public Boss(string name, string region, BossRank rank, int defeatFlagId, int graceEntityId, int? distance,
            string note)
        {
            Name = name;
            Region = region;
            Rank = rank;
            DefeatFlagID = defeatFlagId;
            GraceEntityID = graceEntityId;
            Distance = distance;
            Note = note;
        }

        public override string ToString()
        {
            return Name;
        }

        private const string ResourceName = "Erd_Tools.Models.Boss.Bosses.txt";

        /// <summary>
        /// Reads the list of bosses that is built into the tool. The bosses come back in the order of the list,
        /// which is the order of progress through the game: area by area, by the scaling the game gives the
        /// enemies of each place. They are new objects on every call.
        /// </summary>
        public static List<Boss> ReadAll()
        {
            using Stream? stream = typeof(Boss).Assembly.GetManifestResourceStream(ResourceName);
            if (stream == null)
                throw new InvalidOperationException($"The list of bosses ({ResourceName}) is missing from Erd-Tools.");

            using StreamReader reader = new(stream);
            return Parse(reader.ReadToEnd());
        }

        /// <summary>
        /// Reads a list of bosses. A line in [brackets] starts a region, a line that starts with # is a comment,
        /// and every other line is "name | rank | defeat flag | grace entity ID | metres | note", the last two
        /// of which can be empty. A boss can be followed by one line "+ stake | stake entity ID | metres | note"
        /// for the Stake of Marika of its arena, again with the last two empty or left out.
        /// </summary>
        public static List<Boss> Parse(string text)
        {
            List<Boss> bosses = new();
            string? region = null;
            int lineNumber = 0;

            foreach (string rawLine in text.Split('\n'))
            {
                lineNumber++;
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    region = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                if (line.StartsWith('+'))
                {
                    // Belongs to the boss on the line before, which is in the same region by then
                    if (bosses.Count == 0 || bosses[^1].Region != region || !bosses[^1].ReadStake(line))
                        throw new FormatException($"Line {lineNumber} of the list of bosses is not a stake: {line}");
                    continue;
                }

                // The note is the last field and is free text
                string[] fields = line.Split('|', 6);
                if (region == null || fields.Length < 4)
                    throw new FormatException($"Line {lineNumber} of the list of bosses is not a boss: {line}");

                string name = fields[0].Trim();
                string rankText = fields[1].Trim();
                string distanceText = fields.Length > 4 ? fields[4].Trim() : "";
                string note = fields.Length > 5 ? fields[5].Trim() : "";

                if (name.Length == 0
                    // By name only: Enum.Parse alone would also take a number
                    || !Enum.IsDefined(typeof(BossRank), rankText)
                    || !int.TryParse(fields[2].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int flag)
                    || !int.TryParse(fields[3].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int grace)
                    || flag <= 0 || grace <= 0)
                    throw new FormatException($"Line {lineNumber} of the list of bosses is not a boss: {line}");

                int? distance = null;
                if (distanceText.Length > 0)
                {
                    if (!int.TryParse(distanceText, NumberStyles.None, CultureInfo.InvariantCulture, out int metres))
                        throw new FormatException($"Line {lineNumber} of the list of bosses has no distance: {line}");
                    distance = metres;
                }

                bosses.Add(new Boss(name, region, Enum.Parse<BossRank>(rankText), flag, grace, distance, note));
            }

            return bosses;
        }

        /// <summary>
        /// Takes the boss's stake from a line "+ stake | stake entity ID | metres | note". False, with the boss
        /// unchanged, if the line is not that, if the ID names no map, or if the boss has a stake already.
        /// </summary>
        private bool ReadStake(string line)
        {
            // The note is the last field and is free text
            string[] fields = line.Substring(1).Split('|', 4);
            if (HasStake || fields.Length < 2 || fields[0].Trim() != "stake"
                || !int.TryParse(fields[1].Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int stake)
                // The game goes from the stake's ID to its map, to the stake's point in it and to that point's name
                // as a place to arrive at: all three have to be IDs of the one map
                || stake + SpawnPointOffset <= 0 || stake > int.MaxValue - ArrivalOffset
                || MapName.OfEntity(stake) is not MapName map
                || MapName.OfEntity(stake + SpawnPointOffset) != map
                || MapName.OfEntity(stake + ArrivalOffset) != map)
                return false;

            string distanceText = fields.Length > 2 ? fields[2].Trim() : "";
            int? distance = null;
            if (distanceText.Length > 0)
            {
                if (!int.TryParse(distanceText, NumberStyles.None, CultureInfo.InvariantCulture, out int metres))
                    return false;
                distance = metres;
            }

            StakeEntityID = stake;
            StakeDistance = distance;
            StakeNote = fields.Length > 3 ? fields[3].Trim() : "";
            return true;
        }
    }
}
