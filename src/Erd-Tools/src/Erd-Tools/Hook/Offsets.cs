namespace Erd_Tools
{
    internal class Offsets
    {
        public const int IsLoadedOffset1 = 0x320;
        public const int IsLoadedOffset2 = 0xC8;
        public const int IsLoadedOffset3 = 0xC0;
        public const int IsLoadedOffset4 = 0x100;
        public const int IsLoaded = 0x48;

        public const int RelativePtrAddressOffset = 0x3;
        public const int RelativePtrAddressOffset2 = 0x2;
        public const int RelativePtrInstructionSize = 0x7;
        public const int LargeRelativePtrInstructionSize = 0x8;

        public const string GameDataManAoB = "48 8B 05 ? ? ? ? 48 85 C0 74 05 48 8B 40 58 C3 C3";
        public const string GameManAoB = "48 8B 05 ? ? ? ? 80 B8 ? ? ? ? 0D 0F 94 C0 C3";

        public enum GameMan
        {
            // 0xB30 before patch 1.12
            LastGrace = 0xB60
        }

        public enum GameDataMan
        {
            PlayerGameData = 0x8
        }

        public enum PlayerGameData
        {
            Name = 0x9C,
            MaximumItems = 0x410,
            MaximumNormalItems = 0x414,
            InventoryCount = 0x420,
            MaximumSpecialItems = 0x424,
            InventoryLength = 0x488,
            HeldNormalItems = 0x450,
            HeldSpecialItems = 0x460,
            /// <summary>
            /// int: runes held.
            /// </summary>
            HeldRunes = 0x6C,
            /// <summary>
            /// Every rune the character ever gained. The game reads 32 bits of it and stores 64.
            /// </summary>
            TotalRunes = 0x70,
            /// <summary>
            /// byte: set by the game while TotalRunes is at its limit.
            /// </summary>
            TotalRunesMaxed = 0x109,
            GestureGameData = 0x8D8,
        }

        public enum ChrIns
        {
            ArmStyle = 0x328,
            CurrWepSlotOffsetLeft = 0x32C,
            CurrWepSlotOffsetRight = 0x330,
            LHandWeapon1 = 0x39C,
            LHandWeapon2 = 0x3A4,
            LHandWeapon3 = 0x3AC,
            RHandWeapon1 = 0x3A0,
            RHandWeapon2 = 0x3A8,
            RHandWeapon3 = 0x3B0,
            Arrow1 = 0x3B4,
            Bolt1 = 0x3B8,
            Arrow2 = 0x3BC,
            Bolt2 = 0x3C0
        }

        public enum Player
        {
            Level = 0x68
        }

        public const string SoloParamRepositoryAoB = "48 8B 0D ? ? ? ? 48 85 C9 0F 84 ? ? ? ? 45 33 C0 BA 8E 00 00 00";

        public const string CapParamCallAoB =
            "48 8B C4 55 41 56 41 57 48 8D 68 A1 48 81 EC A0 00 00 00 48 C7 45 E7 FE FF FF FF 48 89 58 08 48 89 70 10";

        public enum Param
        {
            ParamFileSize = -0x10,
            TotalParamLength = 0x0,
            NameOffset = 0x10,
            TableLength = 0x30,
        }

        public enum EquipParamGem
        {
            SwordArtsParamId = 0x18,
            ConfigurableWepAttr = 0x30,
            CanMountWep_Dagger = 0x38,
            CanMountWep_SwordPierce = 0x39,
            CanMountWep_SpearLarge = 0x3A,
            CanMountWep_BowSmall = 0x3B,
            CanMountWep_ShieldSmall = 0x3C,
            IsDiscard = 0x34,
            Default_WepAttr = 0x35,
            IconID = 0x4
        }

        public enum EquipParamAccessory
        {
            IsDeposit = 0x40,
            IconID = 0x26
        }

        public enum EquipParamGoods
        {
            MaxNum = 0x3A,
            IsFullSuppleItem = 0x4A,
            IsDrop = 0x6F,
            IconID = 0x30
        }

        public enum EquipParamProtector
        {
            IsDiscard = 0xE3,
            IconID = 0xA8
        }

        public enum EquipParamWeapon
        {
            SortID = 0x8,
            MaterialSetID = 0x5C,
            OriginEquipWep = 0x60,
            IconID = 0xBE,
            ReinforceTypeID = 0xDA,
            BaseChangeCategory = 0x108,
            DisableMultiDropShare = 0x109,
            SwordArtsParamId = 0x198,
            WepType = 0x1A6,
            MaxArrowQuantity = 0x235,
            OriginEquipWep16 = 0x250
        }

        public const string ItemGiveAoB = "8B 02 83 F8 0A";

        /// <summary>
        /// EquipInventoryData::RemoveItem(EquipInventoryData* this, uint slot, bool releaseGaItem).
        /// Removes the item from the lists of one EquipInventoryData. Does not touch equipment or quick slots.
        /// </summary>
        public const string RemoveItemAoB = "?? 83 ec ?? 8b f2 ?? 8b e9 ?? 85 c0 74";
        public const int RemoveItemOffset = -0x10;

        /// <summary>
        /// EquipGameData::RemoveItem(EquipGameData* this, int slot, bool releaseGaItem, bool refreshQuickSlots).
        /// Unequips the item, clears its quick slot and pouch entries, then calls EquipInventoryData::RemoveItem.
        /// </summary>
        public const string RemoveEquipItemAoB =
            "45 0F B6 F1 41 0F B6 E8 8B F2 48 8B F9 E8 ?? ?? ?? ?? 83 F8 FF 74 0D 41 B0 01";
        public const int RemoveEquipItemOffset = -0x1A;

        /// <summary>
        /// EquipInventoryData::SetQuantity(EquipInventoryData* this, uint slot, uint quantity).
        /// Clamps the quantity to what the list allows for the item and returns the quantity it set.
        /// </summary>
        public const string SetItemQuantityAoB =
            "41 56 48 83 EC 20 8B 81 80 00 00 00 45 8B F0 FF C0 8B EA 48 8B F9 3B D0 0F 83";
        public const int SetItemQuantityOffset = -0xA;

        /// <summary>
        /// int PlayerGameData::AddSoul(PlayerGameData* this, int amount): the routine the game gives and takes
        /// runes with, from its first byte to its ret. Only the address of the 999999999 constant is left open.
        /// <code>
        /// runes = clamp(runes + amount, 0, 999999999)
        /// if it went up: total = min(total + what was gained, 0xFFFFFFFF), maxed = (total == 0xFFFFFFFF)
        /// </code>
        /// The tool does not call it. It is the proof that this game version keeps runes where the tool writes
        /// them and treats them the way the tool does: the rune editor is off unless every byte matches.
        /// </summary>
        public const string AddRunesAoB =
            "44 8B 49 6C 45 33 DB 44 89 5C 24 10 45 8D 04 11 44 89 44 24 08 45 85 C0 79 07 48 8D 44 24 10 EB 17 " +
            "41 81 F8 FF C9 9A 3B 48 8D 15 ? ? ? ? 48 8D 44 24 08 48 0F 4F C2 8B 00 89 41 6C 41 2B C1 85 C0 7E 4A " +
            "8B 51 70 41 BA FF FF FF FF 48 98 48 03 D0 4C 89 54 24 18 48 89 54 24 20 4C 89 5C 24 08 79 07 " +
            "48 8D 44 24 08 EB 11 49 3B D2 48 8D 44 24 18 4C 8D 44 24 20 49 0F 4E C0 48 8B 00 49 3B C2 " +
            "48 89 41 70 0F 94 C0 88 81 09 01 00 00 8B 41 6C 41 2B C1 C3";

        /// <summary>
        /// Where in AddSoul the rip-relative address of the rune limit is, and where that instruction ends.
        /// </summary>
        public const int AddRunesLimitAddressOffset = 0x2B;
        public const int AddRunesLimitInstructionEnd = 0x2F;

        /// <summary>
        /// The most runes that can be held.
        /// </summary>
        public const int MaxRunes = 999999999;

        /// <summary>
        /// Where the count of all runes ever gained stops.
        /// </summary>
        public const uint MaxTotalRunes = 0xFFFFFFFF;

        //public const string ItemGiveAoB = "40 55 56 57 41 54 41 55 41 56 41 57 48 8D 6C 24 B0 48 81 EC 50 01 00 00 48 C7 45 C0 FE FF FF FF";
        public const string MapItemManAoB =
            "48 8B 0D ? ? ? ? C7 44 24 50 FF FF FF FF C7 45 A0 FF FF FF FF 48 85 C9 75 2E";

        public const int ItemGiveOffset = -0x52;

        public const int ItemInfoArraySize = 0xA0;

        public enum ItemGiveStruct
        {
            ItemStructHeaderSize = 0x24,
            ItemStructEntrySize = 0x10,
            Count = 0x20,
            ID = 0x24,
            Quantity = 0x28,
            Gem = 0x30
        }

        /// <summary>
        /// PlayerGameData + 0x2B0 is the embedded EquipGameData.
        /// </summary>
        public const int EquipGameDataOffset = 0x2B0;
        /// <summary>
        /// EquipGameData + 0x158 is the embedded EquipInventoryData of the player (PlayerGameData + 0x408).
        /// </summary>
        public const int EquipInventoryDataEmbeddedOffset = EquipGameDataOffset + 0x158;
        /// <summary>
        /// PlayerGameData + 0x5D0 holds a pointer to the EquipInventoryData above.
        /// </summary>
        public const int EquipInventoryDataOffset = 0x5D0;
        public const int EquipStorageDataOffset = 0x8D0;
        public const int MaxInventoryLimit = 0x8;
        public const int NormalInventoryLimit = 0xC;
        public const int InventoryEntrySize = 0x18;

        public enum EquipInventoryData
        {
            TotalInventoryCap = 0x0,
            NormalInventory = 0xC,
            KeyInventory = 0x1C,
            /// <summary>
            /// Copies of the key items that are usable in multiplayer.
            /// </summary>
            MultiplayKeyInventory = 0x2C,
            /// <summary>
            /// Capacity of the key item list. Slot numbers of normal items start after it.
            /// </summary>
            TailIndex = 0x1C,
        }

        public enum InventoryItemList
        {
            Cap = 0x0,
            Pointer = 0x4,
            Entries = 0xC,
        }

        public enum InventoryEntry
        {
            /// <summary>
            /// int GaItemHandle
            /// </summary>
            GaItemHandle = 0x0,
            /// <summary>
            /// int ItemID
            /// </summary>
            ItemID = 0x4,
            /// <summary>
            /// int Quantity
            /// </summary>
            Quantity = 0x8,
            /// <summary>
            /// int DisplayId
            /// </summary>
            DisplayID = 0xC,
            /// <summary>
            /// bool IsNew, followed by three bytes of padding
            /// </summary>
            IsNew = 0x10,
            /// <summary>
            /// int PotType
            /// </summary>
            PotType = 0x14,
        }

        public const string IsEventCallAoB = "48 83 EC 28 8B 12 85 D2";

        public const string SetEventCallAoB =
            "? ? ? ? ? 48 89 74 24 18 57 48 83 EC 30 48 8B DA 41 0F B6 F8 8B 12 48 8B F1 85 D2 0F 84 ? ? ? ? 45 84 C0";

        public const string WorldChrManAoB = "48 8B 05 ?? ?? ?? ?? 48 85 C0 74 0F 48 39 88";

        public enum WorldChrMan
        {
            NumWorldBlockChr = 0xb528,
            WorldBlockChr = 0x330,
            ChrSet1 = 0x17420,
            ChrSet2 = 0x17438
        }

        public enum WorldBlockChr
        {
            NumChr = 0x88,
            ChrSet = 0x90
        }

        public enum ChrSet
        {
            EnemyIns = 0x10,
            NumEntries = 0x20,
        }

        public enum EnemyIns
        {
            /// <summary>
            /// int EnemyHandle
            /// </summary>
            EnemyHandle = 0x8,

            /// <summary>
            /// int EnemyArea
            /// </summary>
            EnemyArea = 0xC,

            /// <summary>
            /// IntPtr EnemyCtrl
            /// </summary>
            EnemyCtrl = 0x58,

            /// <summary>
            /// int NpcParamID
            /// </summary>
            NpcParam = 0x60,

            /// <summary>
            /// int ModelNumber
            /// </summary>
            ModelNumber = 0x64,

            /// <summary>
            /// int ChrType
            /// </summary>
            ChrType = 0x68,

            /// <summary>
            /// byte TeamType
            /// </summary>
            TeamType = 0x6C,

            /// <summary>
            /// IntPtr ModuleBase
            /// </summary>
            ModuleBase = 0x190
        }

        public enum ModuleBase
        {
            /// <summary>
            /// IntPtr EnemyData
            /// </summary>
            EnemyData = 0x0,

            /// <summary>
            /// IntPtr Module0x18
            /// </summary>
            Module0x18 = 0x18,

            /// <summary>
            /// IntPtr ResistanceData
            /// </summary>
            ResistanceData = 0x20,

            /// <summary>
            /// IntPtr StaggerData
            /// </summary>
            StaggerData = 0x40,

            /// <summary>
            /// IntPtr PhysicsData
            /// </summary>
            PhysicsData = 0x68,

            /// <summary>
            /// IntPtr ChrActionRequestModule
            /// </summary>
            ActionRequest = 0x80,
        }

        public enum EnemyData
        {
            /// <summary>
            /// UnicodeString[16] Model
            /// </summary>
            Model = 0xC8,

            /// <summary>
            /// int Hp
            /// </summary>
            Hp = 0x138,

            /// <summary>
            /// int HpMax
            /// </summary>
            HpMax = 0x140,

            /// <summary>
            /// int HpBase
            /// </summary>
            HpBase = 0x144,

            /// <summary>
            /// int Fp
            /// </summary>
            Fp = 0x148,

            /// <summary>
            /// int FpMax
            /// </summary>
            FpMax = 0x14C,

            /// <summary>
            /// int FpBase
            /// </summary>
            FpBase = 0x150,

            /// <summary>
            /// int Stam
            /// </summary>
            Stam = 0x154,

            /// <summary>
            /// int StamMax
            /// </summary>
            StamMax = 0x158,

            /// <summary>
            /// int StamBase
            /// </summary>
            StamBase = 0x15C,

            /// <summary>
            /// UnicodeString[20]
            /// </summary>
            Name = 0x1A0,
        }

        public enum Module0x18
        {
            /// <summary>
            /// int CurrentAnimation
            /// Current animation, but not effected by frame blending
            /// </summary>
            CurrentAnimation = 0x20,
        }

        public enum ResistenceData
        {
            /// <summary>
            /// int Poison
            /// </summary>
            Poison = 0x10,

            /// <summary>
            /// int Rot
            /// </summary>
            Rot = 0x14,

            /// <summary>
            /// int Bleed
            /// </summary>
            Bleed = 0x18,

            /// <summary>
            /// int Blight
            /// </summary>
            Blight = 0x1C,

            /// <summary>
            /// int Frost
            /// </summary>
            Frost = 0x20,

            /// <summary>
            /// int Sleep
            /// </summary>
            Sleep = 0x24,

            /// <summary>
            /// int Madness
            /// </summary>
            Madness = 0x28,

            /// <summary>
            /// int PoisonMax
            /// </summary>
            PoisonMax = 0x2C,

            /// <summary>
            /// int RotMax
            /// </summary>
            RotMax = 0x30,

            /// <summary>
            /// int BleedMax
            /// </summary>
            BleedMax = 0x34,

            /// <summary>
            /// int BlightMax
            /// </summary>
            BlightMax = 0x38,

            /// <summary>
            /// int FrostMax
            /// </summary>
            FrostMax = 0x3C,

            /// <summary>
            /// int SleepMax
            /// </summary>
            SleepMax = 0x40,

            /// <summary>
            /// int MadnessMax
            /// </summary>
            MadnessMax = 0x44,

            /// <summary>
            /// float PoisonMod
            /// </summary>
            PoisonMod = 0x80,

            /// <summary>
            /// float RotMod
            /// </summary>
            RotMod = 0x84,

            /// <summary>
            /// float BleedMod
            /// </summary>
            BleedMod = 0x88,

            /// <summary>
            /// float BlightMod
            /// </summary>
            BlightMod = 0x8C,

            /// <summary>
            /// float FrostMod
            /// </summary>
            ForstMod = 0x90,

            /// <summary>
            /// float SleepMod
            /// </summary>
            SleepMod = 0x94,

            /// <summary>
            /// float MadnessMod
            /// </summary>
            MadnessMod = 0x98,

            /// <summary>
            /// float PoisonMul
            /// </summary>
            PoisonMul = 0x9C,

            /// <summary>
            /// float RotMul
            /// </summary>
            RotMul = 0xA0,

            /// <summary>
            /// float BleedMul
            /// </summary>
            BleedMul = 0xA4,

            /// <summary>
            /// float BlightMul
            /// </summary>
            BlightMul = 0xA8,

            /// <summary>
            /// float FrostMul
            /// </summary>
            ForstMul = 0xAC,

            /// <summary>
            /// float SleepMul
            /// </summary>
            SleepMul = 0xB0,

            /// <summary>
            /// float MadnessMul
            /// </summary>
            MadnessMul = 0xB4,
        }

        public enum StaggerData
        {
            /// <summary>
            /// float Stagger
            /// </summary>
            Stagger = 0x10,

            /// <summary>
            /// float StaggerMax
            /// </summary>
            StaggerMax = 0x14,

            /// <summary>
            /// float ResetTimer
            /// </summary>
            ResetTime = 0x1C
        }

        public enum ActionRequest
        {
            /// <summary>
            /// int CurrentAnimation
            /// </summary>
            CurrentAnimation = 0x90
        }

        public const int PlayerInsOffset = 0x1E508;

        public enum PlayerIns
        {
            TargetHandle = 0x6B0,
            TargetArea = 0x6B4,
            Instance = 0x10EF8,
            Data = 0x0 * 10,
            ChrData = 0x580,
            Name = 0x9C
        }


        public const string DisableOpenMapAoB =
            "74 ?? C7 45 ?? ?? ?? ?? ?? C7 45 ?? ?? ?? ?? ?? C7 45 ?? ?? ?? ?? ?? 48 8D 05 ?? ?? ?? ?? 48 89 45 ?? 48 8D 4D ?? E8 ?? ?? ?? ?? E9 ?? ?? ?? ?? 48 83 BF";

        public const string CombatCloseMapAoB = "E8 ?? ?? ?? ?? 84 C0 75 ?? 38 83 ?? ?? ?? ?? 75 ?? 83 E6 FE";
        public const string WorldAreaWeatherAoB = "48 8B 15 ? ? ? ? 32 C0 48 85 D2 ? ? 8B 82";

        public enum WorldAreaWeather
        {
            ForceWeatherParamID = 0x2,
            WeatherParamID = 0x2A,
            ResetWeather = 0x88
        }

        public const string CSFD4VirtualMemoryFlagAoB = "48 8B 3D ? ? ? ? 48 85 FF 74 ? 48 8B 49";

        public enum CSFD4VirtualMemoryFlag
        {
            EventFlagDivisor = 0x1C,
            FlagHolderEntrySize = 0x20,
            FlagHolderEntryCount = 0x24,
            FlagHolder = 0x28,
            FlagGroupAllocator = 0x30,
            FlagGroupRootNode = 0x38,
            FlagGroupEntryCount = 0x40
        }

        public enum EventFlagGroupNode
        {
            Left = 0x0,
            Parent = 0x8,
            Right = 0x10,
            IsLeaf = 0x19,
            Group = 0x20,
            LocationMode = 0x28,
            Location = 0x30,
        }

        public const string CSLuaEventManagerAoB = "48 83 3D ? ? ? ? 00 48 8B F9 0F 84 ? ? ? ? 48";
        public const string LuaWarp_01AoB = "C3 ? ? ? ? ? ? 57 48 83 EC ? 48 8B FA 44";

        /// <summary>
        /// The start of the routine the game's event scripts warp the player with: bool (byte area, byte block,
        /// byte region, byte index, uint* entity ID of the point to arrive at). It makes the map's ID from the four
        /// numbers, stores it and the entity ID in GameMan and asks for the warp. The calls it makes are left open.
        /// </summary>
        public const string WarpToPointAoB =
            "48 83 EC 48 48 C7 44 24 28 FE FF FF FF E8 ? ? ? ? 48 8D 4C 24 20 48 89 4C 24 30 89 44 24 20 "
            + "48 8D 54 24 20 48 8D 4C 24 24 E8 ? ? ? ? 48 8B 4C 24 70 E8";

        public const string GetChrInsFromHandle = "48 83 EC 28 E8 17 FF FF FF 48 85 C0 74 08 48 8B 00 48 83 C4 28 C3";

        public const string ChrDebug = "48 8B 05 ?? ?? ?? ?? 41 83 FF 02 ?? ?? 48 85 C0";
        public const string ChrDebugFlags = "80 3D ?? ?? ?? ?? 00 0F 85 ?? ?? ?? ?? 32 C0 48";
        public const string LevelUpAoB = "DE AD BE EF"; // needs AoB

        public const string MsgRepositoryImpAoB = "48 8B 3D ?? ?? ?? ?? 44 0F B6 30 48 85 FF 75";

        public enum MsgRepositoryImp
        {
            Categories = 0x8,
            VersionCount = 0x10,
            CategoryCount = 0x14,
        }

        public enum FmgFile
        {
            FileSize = 0x4,
            StringOffsetsOffset = 0x18,
        }

        public const string CSDlcImpAoB =
            "41 8b f8 48 8b da 48 8b f1 c7 44 24 ?? 00 00 00 00 48 8b ?? e8 ?? ?? ?? ?? 90 c6 43 ?? 01 c7 44 24 ?? 01 00 00 00 48 8b 0d ?? ?? ?? ?? 48 85 ?? 75 ?? 48 8d 0d ?? ?? ?? ?? e8 ?? ?? ?? ?? 4c 8b c8 4c 8d 05 ?? ?? ?? ??";

        public const int CSDlcImpOffset = 0x29;
        public const int CSDlcImpInstructionSize = CSDlcImpOffset + 0x4;

        public const string ChrDebugFlagsAoB = "80 3D ?? ?? ?? ?? 00 0F 85 ?? ?? ?? ?? 32 C0 48";
        public const string ChrDebugsAoB = "48 8B 05 ?? ?? ?? ?? 41 83 FF 02 ?? ?? 48 85 C0";

    }
}