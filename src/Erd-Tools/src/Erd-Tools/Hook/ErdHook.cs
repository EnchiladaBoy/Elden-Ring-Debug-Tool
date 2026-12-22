using Keystone;
using PropertyHook;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using Category = Erd_Tools.Models.Item.Category;
using static SoulsFormats.PARAMDEF;
using System.Collections;
using System.Text.RegularExpressions;
using SoulsFormats;
using System.Threading.Tasks;
using System.Threading;
using Erd_Tools.Models;
using Erd_Tools.Models.Items;
using Erd_Tools.Utils;
using Erd_Tools.ErdToolsException;
using Erd_Tools.Models.CSFD4;
using Erd_Tools.Models.Game;
using Erd_Tools.Models.Msg;
using Erd_Tools.Models.System;
using Erd_Tools.Models.System.Dlc;
using Erd_Tools.Models.Unlock;
using Erd_Tools.Structs;
using System.Runtime.InteropServices;
using Architecture = Keystone.Architecture;

namespace Erd_Tools
{
    public class ErdHook : PHook, INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new(name));
        }

        public event EventHandler<PHEventArgs>? OnSetup;

        /// <summary>
        /// Raised when the hook attached to the game but could not finish reading it.
        /// </summary>
        public event EventHandler<Exception>? OnSetupFailed;

        /// <summary>
        /// Why the last setup failed, or null.
        /// </summary>
        public Exception? SetupError { get; private set; }

        private void RaiseOnSetup()
        {
            OnSetup?.Invoke(this, new(this));
        }

        public PHPointer GameDataMan { get; set; }
        public PHPointer GameMan { get; set; }
        public PlayerGameData PlayerGameData { get; set; }
        private PHPointer SoloParamRepositoryPtr { get; set; }
        private PHPointer SoloParamRepository { get; set; }
        private PHPointer CapParamCall { get; set; }
        public PHPointer ItemGive { get; set; }
        private PHPointer RemoveItemFunction { get; set; }
        private PHPointer RemoveEquipItemFunction { get; set; }
        private PHPointer SetItemQuantityFunction { get; set; }
        private PHPointer AddRunesFunction { get; set; }
        public PHPointer MapItemMan { get; set; }
        public PHPointer SetEventFlagFunction { get; set; }
        public PHPointer IsEventFlagFunction { get; set; }
        public PHPointer WorldChrMan { get; set; }
        public PHPointer PlayerIns { get; set; }
        public PHPointer DisableOpenMap { get; set; }
        public PHPointer CombatCloseMap { get; set; }
        public PHPointer WorldAreaWeather { get; set; }
        public PHPointer CSLuaEventManager { get; set; }
        public PHPointer LuaWarp_01AoB { get; set; }
        public PHPointer WarpToPointAoB { get; set; }
        public PHPointer Crash { get; set; }
        public PHPointer GetChrInsFromHandle { get; set; }
        public PHPointer ChrDebug { get; set; }
        public PHPointer ChrDebugFlags { get; set; }
        public PHPointer LevelUp { get; set; }
        public MsgRepositoryImp MsgRepository { get; private set; }
        public PHPointer CSFD4VirtualMemoryFlagPtr { get; set; }
        public CSFD4VirtualMemoryFlag CSFD4VirtualMemoryFlag { get; private set; }

        public CSDlcImp CSDlc { get; private set; }
        public static bool Reading { get; set; }
        public string ID => Process?.Id.ToString() ?? "Not Hooked";

        public List<PHPointer>? ParamPointers { get; set; }

        //private PHPointer DurabilityAddr { get; set; }
        //private PHPointer DurabilitySpecialAddr { get; set; }
        public bool Loaded => PlayerIns != null ? PlayerIns.Resolve() != IntPtr.Zero : false;
        public bool Setup = false;
        public bool Focused => Hooked && User32.GetForegroundProcessID() == Process.Id;

        public ErdHook(int refreshInterval, int minLifetime, Func<Process, bool> processSelector)
            : base(refreshInterval, minLifetime, processSelector)
        {
            OnHooked += async (s, e) =>
            {
                // Nothing awaits this handler, so an error that leaves it would end the process
                try
                {
                    SetupError = null;
                    await ErdHook_OnHooked(s, e);
                }
                catch (Exception ex)
                {
                    Setup = false;

                    // The game was closed while it was being read: nothing went wrong
                    if (!Hooked) return;

                    SetupError = ex;
                    OnSetupFailed?.Invoke(this, ex);
                }
            };
            OnUnhooked += ErdHook_OnUnhooked;

            GameDataMan = RegisterRelativeAOB(Offsets.GameDataManAoB, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize, 0x0);

            GameMan = RegisterRelativeAOB(Offsets.GameManAoB, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize, 0x0);

            PlayerGameData =
                new PlayerGameData(CreateChildPointer(GameDataMan, (int)Offsets.GameDataMan.PlayerGameData), this);

            SoloParamRepositoryPtr = RegisterRelativeAOB(Offsets.SoloParamRepositoryAoB,
                Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize);
            SoloParamRepository = RegisterRelativeAOB(Offsets.SoloParamRepositoryAoB, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize, 0x0);

            MsgRepository =
                new MsgRepositoryImp(
                    RegisterRelativeAOB(Offsets.MsgRepositoryImpAoB, Offsets.RelativePtrAddressOffset,
                        Offsets.RelativePtrInstructionSize, 0x0), this);

            ItemGive = RegisterAbsoluteAOB(Offsets.ItemGiveAoB);
            RemoveItemFunction = RegisterAbsoluteAOB(Offsets.RemoveItemAoB);
            RemoveEquipItemFunction = RegisterAbsoluteAOB(Offsets.RemoveEquipItemAoB);
            AddRunesFunction = RegisterAbsoluteAOB(Offsets.AddRunesAoB);
            SetItemQuantityFunction = RegisterAbsoluteAOB(Offsets.SetItemQuantityAoB);

            MapItemMan = RegisterRelativeAOB(Offsets.MapItemManAoB, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize);
            SetEventFlagFunction = RegisterAbsoluteAOB(Offsets.SetEventCallAoB);
            IsEventFlagFunction = RegisterAbsoluteAOB(Offsets.IsEventCallAoB);

            CapParamCall = RegisterAbsoluteAOB(Offsets.CapParamCallAoB);

            WorldChrMan = RegisterRelativeAOB(Offsets.WorldChrManAoB, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize, 0x0);
            PlayerIns = CreateChildPointer(WorldChrMan, Offsets.PlayerInsOffset);

            DisableOpenMap = RegisterAbsoluteAOB(Offsets.DisableOpenMapAoB);
            CombatCloseMap = RegisterAbsoluteAOB(Offsets.CombatCloseMapAoB);
            WorldAreaWeather = RegisterRelativeAOB(Offsets.WorldAreaWeatherAoB, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize, 0x0);

            CSFD4VirtualMemoryFlagPtr = RegisterRelativeAOB(Offsets.CSFD4VirtualMemoryFlagAoB,
                Offsets.RelativePtrAddressOffset, Offsets.RelativePtrInstructionSize, 0x0);
            CSLuaEventManager = RegisterRelativeAOB(Offsets.CSLuaEventManagerAoB, Offsets.RelativePtrAddressOffset,
                Offsets.LargeRelativePtrInstructionSize);
            LuaWarp_01AoB = RegisterAbsoluteAOB(Offsets.LuaWarp_01AoB);
            WarpToPointAoB = RegisterAbsoluteAOB(Offsets.WarpToPointAoB);

            GetChrInsFromHandle = RegisterAbsoluteAOB(Offsets.GetChrInsFromHandle);

            ChrDebug = RegisterRelativeAOB(Offsets.GetChrInsFromHandle, Offsets.RelativePtrAddressOffset,
                Offsets.RelativePtrInstructionSize, 0x0);
            ChrDebugFlags = RegisterRelativeAOB(Offsets.GetChrInsFromHandle, Offsets.RelativePtrAddressOffset2,
                Offsets.RelativePtrInstructionSize, 0x0);

            LevelUp = RegisterAbsoluteAOB(Offsets.LevelUpAoB);

            ItemEventDictionary = BuildItemEventDictionary();
            ItemCategory.GetItemCategories();


            CSDlc = new CSDlcImp(RegisterRelativeAOB(Offsets.CSDlcImpAoB, Offsets.CSDlcImpOffset,
                Offsets.CSDlcImpInstructionSize, 0));
        }

        private void ErdHook_OnUnhooked(object? sender, PHEventArgs e)
        {
            Setup = false;
            // These belong to the process that just went away.
            CombatMapEnabled = false;
            OriginalCombatCloseMap = null;
            LastTargetEnemy = null;
            _lastRuneEdit = null;
            _runeRoutineChecked = IntPtr.Zero;
        }

        private async Task ErdHook_OnHooked(object? sender, PHEventArgs e)
        {
#if DEBUG
            IntPtr gameDataMan = GameDataMan.Resolve();
            IntPtr pParam = SoloParamRepositoryPtr.Resolve();
            IntPtr param = SoloParamRepository.Resolve();
            IntPtr itemGive = ItemGive.Resolve();
            IntPtr mapItemMan = MapItemMan.Resolve();
            IntPtr eventFlagMan = CSFD4VirtualMemoryFlagPtr.Resolve();
            IntPtr capParamCall = CapParamCall.Resolve();
            IntPtr worldChrMan = WorldChrMan.Resolve();
            IntPtr playeIns = PlayerIns.Resolve();
            IntPtr warp = LuaWarp_01AoB.Resolve();
            IntPtr pgd = PlayerGameData.Resolve();
            IntPtr inv = PlayerGameData.Inventory.Resolve();
            IntPtr str = PlayerGameData.Storage.Resolve();
            ulong paramOffset =
                (ulong)(pParam.ToInt64() -
                        Process.MainModule.BaseAddress
                            .ToInt64()); //Make sure Solo Param Repository is no being de-referenced.

            IntPtr disableOpenMap = DisableOpenMap.Resolve();
            IntPtr combatCloseMap = CombatCloseMap.Resolve();
            IntPtr getChrInsFromHandle = GetChrInsFromHandle.Resolve();
            IntPtr csDlc = CSDlc.Resolve();
#endif

            await AsyncSetup();
        }

        public GestureGameData GestureGameData;

        private async Task AsyncSetup()
        {
            if (!CheckParamsLoaded()) return;

            MsgRepository.ClearCache();
            Params = GetParams();
            await ReadParams();
            GestureGameData =
                new GestureGameData(
                    CreateChildPointer(PlayerGameData.GetPointer(), (int)Offsets.PlayerGameData.GestureGameData),
                    GestureParam, MsgRepository);
            CSFD4VirtualMemoryFlag = new CSFD4VirtualMemoryFlag(CSFD4VirtualMemoryFlagPtr, this);
            Setup = true;

            // The game can close while its params are read, and the unhook handler may already have run
            if (!Hooked)
            {
                Setup = false;
                return;
            }

            RaiseOnSetup();
        }

        public TimeSpan LoadTimeout = new(0, 1, 30);

        /// <summary>
        /// Waits until the game has loaded its params.
        /// </summary>
        /// <returns>False if the game went away while waiting.</returns>
        private bool CheckParamsLoaded()
        {
            DateTime start = DateTime.Now;
            PHPointer pointer = GetParamPointer(0xAA8);
            string paramTypeName = "ACTIONBUTTON_PARAM";

            while (true)
            {
                if (!Hooked) return false;

                int length = pointer.ReadInt32((int)Offsets.Param.NameOffset);
                string paramType = pointer.ReadString(length, Encoding.UTF8, (uint)paramTypeName.Length);

                if (paramType == paramTypeName) return true;

                Thread.Sleep(50);

                if (DateTime.Now - start > LoadTimeout)
                    throw new ParamLoadedTimeoutException("Timed out waiting for params to load.\n " +
                                                          "Either param pointer is broken or you need to add more time to the timeout in the settings tab after launching debug tool after the game has fully loaded.");
            }
        }

        private void LogABunchOfStuff()
        {
            List<string> list = new()
            {
                $"WorldChrMan {WorldChrMan.Resolve().ToInt64() - Process.MainModule.BaseAddress.ToInt64():X2}",
                $"ItemGib {ItemGive.Resolve().ToInt64() - -Process.MainModule.BaseAddress.ToInt64():X2}",
                $"GameDataMan {GameDataMan.Resolve().ToInt64() - Process.MainModule.BaseAddress.ToInt64():X2}",
                $"SoloParamRepository {SoloParamRepository.Resolve().ToInt64() - Process.MainModule.BaseAddress.ToInt64():X2}"
            };
            File.WriteAllLines(Environment.CurrentDirectory + @"\HookLog.txt", list);
        }

        public Param? EquipParamAccessory;
        public Param? EquipParamGem;
        public Param? EquipParamGoods;
        public Param? EquipParamProtector;
        public Param? EquipParamWeapon;
        public Param? MagicParam;
        public Param? NpcParam;
        public Param? BonfireWarpTabParam;
        public Param? BonfireWarpSubCategoryParam;
        public Param? BonfireWarpParam;
        public Param? GestureParam;

        private Engine Engine = new(Architecture.X86, Mode.X64);

        /// <summary>
        /// Puts a listing in the one form the assembler reads reliably: no comments, Windows line endings.
        /// Keystone 0.9 takes the text of a ";comment" as a statement, fails on it without reporting an error and,
        /// when lines end with a line feed only, drops the line after it as well. A build made from a checkout
        /// with Unix line endings would otherwise run stubs with instructions missing.
        /// </summary>
        internal static string PrepareAsm(string asm)
        {
            StringBuilder listing = new();
            foreach (string line in asm.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                int comment = line.IndexOf(';');
                string code = (comment < 0 ? line : line[..comment]).Trim().TrimStart('\uFEFF');
                if (code.Length > 0) listing.Append(code).Append("\r\n");
            }

            return listing.ToString();
        }

        //TKCode
        public void AsmExecute(string asm)
        {
            asm = PrepareAsm(asm);

            //Assemble once to get the size
            EncodedData? bytes = Engine.Assemble(asm, (ulong)Process.MainModule.BaseAddress);
            //DebugPrintArray(bytes.Buffer);
            KeystoneError error = Engine.GetLastKeystoneError();
            if (error != KeystoneError.KS_ERR_OK)
                throw new("Something went wrong during assembly. Code could not be assembled.");

            IntPtr insertPtr = GetPrefferedIntPtr(bytes.Buffer.Length,
                flProtect: PropertyHook.Kernel32.PAGE_EXECUTE_READWRITE);

            //Reassemble with the location of the isertPtr to support relative instructions
            bytes = Engine.Assemble(asm, (ulong)insertPtr);
            error = Engine.GetLastKeystoneError();

            if (bytes == null || error != KeystoneError.KS_ERR_OK)
            {
                Free(insertPtr);
                throw new("Something went wrong during assembly. Code could not be assembled.");
            }

            try
            {
                PropertyHook.Kernel32.WriteBytes(Handle, insertPtr, bytes.Buffer);
#if DEBUG
                DebugPrintArray(bytes.Buffer);
#endif

                Execute(insertPtr);
            }
            finally
            {
                Free(insertPtr);
            }
        }

#if DEBUG
        private static void DebugPrintArray(byte[] bytes)
        {
            Debug.WriteLine("");
            foreach (byte b in bytes)
            {
                Debug.Write($"{b.ToString("X2")} ");
            }

            Debug.WriteLine("");
        }
#endif

        #region Params

        public List<Param> Params;

        private List<Param> GetParams()
        {
            List<Param> paramList = new List<Param>();
            string paramPath = $"{Util.ExeDir}/Resources/Params/";

            string pointerPath = $"{paramPath}/Pointers/";
            string[] paramPointers = Directory.GetFiles(pointerPath, "*.txt");
            foreach (string path in paramPointers)
            {
                string[] pointers = File.ReadAllLines(path);
                AddParam(paramList, paramPath, path, pointers);
            }

            return paramList;
        }

        public void AddParam(List<Param> paramList, string paramPath, string path, string[] pointers)
        {
            foreach (string entry in pointers)
            {
                if (!Util.IsValidTxtResource(entry)) continue;

                string[] info = entry.TrimComment().Split(':');
                string name = info[1];
                string defName = info.Length > 2 ? info[2] : name;

                string defPath = $"{paramPath}/Defs/{defName}.xml";
                if (!File.Exists(defPath))
                    throw new(
                        $"The PARAMDEF {defName} does not exist for {entry}. If the PARAMDEF is named differently than the param name, add another \":\" and append the PARAMDEF name" +
                        $"Example: 3130:WwiseValueToStrParam_BgmBossChrIdConv:WwiseValueToStrConvertParamFormat");

                int offset = int.Parse(info[0], System.Globalization.NumberStyles.HexNumber);

                PHPointer pointer = GetParamPointer(offset);

                PARAMDEF paramDef = XmlDeserialize(defPath);

                Param param = new Param(pointer, offset, paramDef, name);

                SetParamPtrs(param);

                paramList.Add(param);
            }

            paramList.Sort();
        }

        private void SetParamPtrs(Param param)
        {
            switch (param.Name)
            {
                case "EquipParamAccessory":
                    EquipParamAccessory = param;
                    break;
                case "EquipParamGem":
                    EquipParamGem = param;
                    break;
                case "EquipParamGoods":
                    EquipParamGoods = param;
                    break;
                case "EquipParamProtector":
                    EquipParamProtector = param;
                    break;
                case "EquipParamWeapon":
                    EquipParamWeapon = param;
                    break;
                case "Magic":
                    MagicParam = param;
                    break;
                case "NpcParam":
                    NpcParam = param;
                    break;
                case "BonfireWarpTabParam":
                    BonfireWarpTabParam = param;
                    break;
                case "BonfireWarpSubCategoryParam":
                    BonfireWarpSubCategoryParam = param;
                    break;
                case "BonfireWarpParam":
                    BonfireWarpParam = param;
                    break;
                case "GestureParam":
                    GestureParam = param;
                    break;
                default:
                    break;
            }
        }

        internal PHPointer GetParamPointer(int offset)
        {
            return CreateChildPointer(SoloParamRepository, new int[] { offset, 0x80, 0x80 });
        }

        public void SaveParam(Param param)
        {
            string asmString = Util.GetEmbededResource("Assembly.SaveParams.asm");
            string asm = string.Format(asmString, SoloParamRepository.Resolve(), param.Offset, CapParamCall.Resolve());
            AsmExecute(asm);
        }

        public void RestoreParams()
        {
            if (!Setup) return;

            EquipParamWeapon.RestoreParam();
            EquipParamGem.RestoreParam();
        }

        private async Task ReadParams()
        {
            List<Task> tasks = new();

            foreach (ItemCategory category in ItemCategory.All.Concat(ItemCategory.Hidden))
            {
                tasks.Add(Task.Run(() => SetupItems(category)));
            }

            Task setupItems = Task.WhenAll(tasks);
            await setupItems;
            if (setupItems.Exception != null) throw setupItems.Exception;

            tasks.Clear();

            foreach (ItemCategory category in ItemCategory.All)
            {
                if (category.Category == Category.Weapons) tasks.Add(Task.Run(() => SetupGems(category)));
            }

            Task setupGems = Task.WhenAll(tasks);
            await setupGems;
            if (setupGems.Exception != null) throw setupGems.Exception;

            tasks.Clear();
        }

        #endregion

        /// <summary>
        /// Sets the event flag in game by calling the "Set Event Flag" function.
        /// </summary>
        /// <param name="flag">Flag Id</param>
        /// <param name="state">On or off</param>
        [Obsolete("This function is deprecated. Use CSFD4VirtualMemoryFlag.SetEventFlag, instead")]
        public void SetEventFlag(int flag, bool state)
        {
            CSFD4VirtualMemoryFlag.SetEventFlag(flag, state);
        }

        /// <summary>
        /// Returns the state of the flag in game by calling the "Is Event Flag" function.
        /// </summary>
        /// <param name="flag">Flag Id</param>
        /// <returns>Flag state</returns>
        [Obsolete("This function is deprecated. Use CSFD4VirtualMemoryFlag.IsEventFlag, instead.")]
        public bool IsEventFlag(int flag)
        {
            return CSFD4VirtualMemoryFlag.IsEventFlag(flag);
        }

        #region Inventory

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.MaxNormalItems, instead.")]
        public int MaxNormalItems =>
            PlayerGameData.GetPointer().ReadInt32((int)Offsets.PlayerGameData.MaximumNormalItems);

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.MaxSpecialItems, instead.")]
        public int MaxSpecialItems =>
            PlayerGameData.GetPointer().ReadInt32((int)Offsets.PlayerGameData.MaximumSpecialItems);

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.HeldNormalItems, instead.")]
        public int HeldNormalItems
        {
            get => PlayerGameData.HeldNormalItems;
            set => PlayerGameData.HeldNormalItems = value;
        }

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.HeldSpecialItems, instead.")]
        public int HeldSpecialItems
        {
            get => PlayerGameData.HeldSpecialItems;
            set => PlayerGameData.HeldSpecialItems = value;
        }

        //HeldNormalItemsPtr = 0x414,
        //HeldSpecialItemsPtr = 0x424, 
        //HeldNormalItems = 0x450,
        //HeldSpecialItems = 0x460

        private static Regex ItemEventEntryRx = new(@"^(?<event>\S+) (?<item>\S+)$", RegexOptions.CultureInvariant);

        private static Dictionary<int, int> ItemEventDictionary;

        private Dictionary<int, int> BuildItemEventDictionary()
        {
            Dictionary<int, int> itemEventDictionary = new Dictionary<int, int>();
            string[] goodsEvents = Util.GetListResource("Resources/Events/GoodsEvents.txt");
            foreach (string line in goodsEvents)
            {
                if (!Util.IsValidTxtResource(line)) continue;

                Match itemEntry = ItemEventEntryRx.Match(line.TrimComment());
                int eventID = Convert.ToInt32(itemEntry.Groups["event"].Value);
                int itemID = Convert.ToInt32(itemEntry.Groups["item"].Value);
                itemEventDictionary.Add(itemID + (int)Category.Goods, eventID);
            }

            return itemEventDictionary;
        }

        private void SetupGems(ItemCategory category)
        {
            foreach (Weapon weapon in category.Items)
            {
                Gem? gem = Gem.All.FirstOrDefault(gem => gem.SwordArtID == weapon.SwordArtId);
                if (gem != null) weapon.DefaultGem = gem;
            }
        }

        private void SetupItems(ItemCategory category)
        {
            foreach (Item item in category.Items)
            {
                SetupItem(item);

                // The events are for goods. A weapon, armor piece or talisman with the same number as one of
                // these goods must not set its flag.
                item.EventID = -1;
                if (item.ItemCategory != Category.Goods) continue;

                int fullID = item.ID + (int)Category.Goods;
                if (ItemEventDictionary.TryGetValue(fullID, out int eventID)) item.EventID = eventID;
            }
        }

        private void SetupItem(Item item)
        {
            switch (item.ItemCategory)
            {
                case Category.Weapons:
                    item.SetupItem(EquipParamWeapon);
                    break;
                case Category.Protector:
                    item.SetupItem(EquipParamProtector);
                    break;
                case Category.Accessory:
                    item.SetupItem(EquipParamAccessory);
                    break;
                case Category.Goods:
                    item.SetupItem(EquipParamGoods);
                    break;
                case Category.Gem:
                    item.SetupItem(EquipParamGem);
                    break;
                default:
                    break;
            }
        }

        public void GetItem(ItemSpawnInfo item)
        {
            byte[] itemInfobytes = new byte[(int)Offsets.ItemGiveStruct.ItemStructHeaderSize +
                                            (int)Offsets.ItemGiveStruct.ItemStructEntrySize];
            IntPtr itemInfo = GetPrefferedIntPtr(itemInfobytes.Length);

            byte[] bytes = BitConverter.GetBytes(0x1);
            Array.Copy(bytes, 0x0, itemInfobytes, (int)Offsets.ItemGiveStruct.Count, bytes.Length);

            bytes = BitConverter.GetBytes(item.ID + item.Infusion + item.Upgrade + (int)item.Category);
            Array.Copy(bytes, 0x0, itemInfobytes, (int)Offsets.ItemGiveStruct.ID, bytes.Length);

            bytes = BitConverter.GetBytes(item.Quantity);
            Array.Copy(bytes, 0x0, itemInfobytes, (int)Offsets.ItemGiveStruct.Quantity, bytes.Length);

            bytes = BitConverter.GetBytes(item.Gem);
            Array.Copy(bytes, 0x0, itemInfobytes, (int)Offsets.ItemGiveStruct.Gem, bytes.Length);

            PropertyHook.Kernel32.WriteBytes(Handle, itemInfo, itemInfobytes);

            string asmString = Util.GetEmbededResource("Assembly.ItemGib.asm");
            string asm = string.Format(asmString, itemInfo.ToString("X2"), MapItemMan.Resolve(),
                ItemGive.Resolve() + Offsets.ItemGiveOffset);
            AsmExecute(asm);
            Free(itemInfo);

            if (item.EventID != -1) SetEventFlag(item.EventID, true);
        }

        public void GetItem(List<ItemSpawnInfo> items, CancellationToken token)
        {
            List<InventoryEntry> inventory = PlayerGameData.Inventory.GetNormalInventory();

            IEnumerable<IEnumerable<ItemSpawnInfo>> chunks = items.Chunk(10);

            foreach (IEnumerable<ItemSpawnInfo> chunk in chunks)
            {
                List<(ItemSpawnInfo Item, int Quantity)> give = new();
                foreach (ItemSpawnInfo item in chunk)
                {
                    InventoryEntry? entry = inventory.FirstOrDefault(x =>
                        x.ItemID == item.ID + item.Infusion + item.Upgrade && x.Category == item.Category);

                    if (entry != null && entry.Quantity >= item.MaxQuantity) continue;

                    // Top the stack up, never past what can be held.
                    int quantity = entry == null
                        ? item.Quantity
                        : Math.Min(item.Quantity, item.MaxQuantity - entry.Quantity);

                    if (quantity <= 0) continue;

                    give.Add((item, quantity));
                }

                // Nothing left to give in this chunk when it is empty
                if (give.Count > 0) GiveItemChunk(give);

                token.ThrowIfCancellationRequested();
            }
        }

        /// <summary>
        /// The most items the game's routine takes in one call.
        /// </summary>
        private const int ItemGiveChunkSize = 10;

        /// <summary>
        /// Gives up to ten items with one call of the game's own routine, then sets the event flags of the items.
        /// </summary>
        private void GiveItemChunk(IReadOnlyList<(ItemSpawnInfo Item, int Quantity)> give)
        {
            if (give.Count == 0 || give.Count > ItemGiveChunkSize)
                throw new ArgumentOutOfRangeException(nameof(give), $"The game gives 1 to {ItemGiveChunkSize} items at a time.");

            byte[] itemInfoBytes = new byte[(int)Offsets.ItemGiveStruct.ItemStructHeaderSize +
                                            (give.Count * (int)Offsets.ItemGiveStruct.ItemStructEntrySize)];
            int position = 0;
            byte[] bytes;
            foreach ((ItemSpawnInfo item, int quantity) in give)
            {
                bytes = BitConverter.GetBytes(item.ID + item.Infusion + item.Upgrade + (int)item.Category);
                Array.Copy(bytes, 0x0, itemInfoBytes, (int)Offsets.ItemGiveStruct.ID + position, bytes.Length);

                bytes = BitConverter.GetBytes(quantity);
                Array.Copy(bytes, 0x0, itemInfoBytes, (int)Offsets.ItemGiveStruct.Quantity + position, bytes.Length);

                bytes = BitConverter.GetBytes(item.Gem);
                Array.Copy(bytes, 0x0, itemInfoBytes, (int)Offsets.ItemGiveStruct.Gem + position, bytes.Length);

                position += (int)Offsets.ItemGiveStruct.ItemStructEntrySize;
            }

            bytes = BitConverter.GetBytes(give.Count);
            Array.Copy(bytes, 0x0, itemInfoBytes, (int)Offsets.ItemGiveStruct.Count, bytes.Length);

            IntPtr itemInfo = GetPrefferedIntPtr(itemInfoBytes.Length);
            try
            {
                PropertyHook.Kernel32.WriteBytes(Handle, itemInfo, itemInfoBytes);

                string asmString = Util.GetEmbededResource("Assembly.ItemGib.asm");
                string asm = string.Format(asmString, itemInfo.ToString("X2"), MapItemMan.Resolve(),
                    ItemGive.Resolve() + Offsets.ItemGiveOffset);
                AsmExecute(asm);
            }
            finally
            {
                Free(itemInfo);
            }

            foreach ((ItemSpawnInfo item, _) in give)
            {
                if (item.EventID != -1) SetEventFlag(item.EventID, true);
            }
        }

        /// <summary>
        /// Removes the item at an index of the normal item list of the inventory or the storage box, without
        /// any of the checks RemoveInventoryItem makes.
        /// </summary>
        public void RemoveItem(bool storage, uint index)
        {
            EquipInventoryData inventory = storage ? PlayerGameData.Storage : PlayerGameData.Inventory;
            InventoryEntry? entry = inventory.NormalItems.GetEntry(index);
            if (entry != null) RemoveInventoryItem(entry);
        }

        /// <summary>
        /// Outcome of a change to an inventory entry.
        /// </summary>
        public enum InventoryEditResult
        {
            Success,
            /// <summary>No character is loaded.</summary>
            NotLoaded,
            /// <summary>The game function was not found, or the inventory is not laid out as expected.</summary>
            NotSupported,
            /// <summary>The slot no longer holds the item the entry was read from.</summary>
            EntryChanged,
            /// <summary>The entry is one the game needs (Unarmed, bare body parts).</summary>
            BuiltInItem,
            /// <summary>The quantity is below 1, or the item is not a stack.</summary>
            InvalidQuantity,
            /// <summary>The game was called but the item is still there.</summary>
            NotRemoved,
        }

        /// <summary>
        /// True if the game function for removing carried items was found.
        /// </summary>
        public bool CanRemoveInventoryItems => Hooked && RemoveEquipItemFunction.Resolve() != IntPtr.Zero;

        /// <summary>
        /// True if the game function for removing storage box items was found.
        /// </summary>
        public bool CanRemoveStorageItems => Hooked && RemoveItemFunction.Resolve() != IntPtr.Zero;

        /// <summary>
        /// True if the game function for setting a quantity was found.
        /// </summary>
        public bool CanSetInventoryQuantity => Hooked && SetItemQuantityFunction.Resolve() != IntPtr.Zero;

        /// <summary>
        /// The removal and quantity functions take the embedded EquipGameData and EquipInventoryData of the
        /// player. This checks that the inventory pointer the lists are read through points at that embedded
        /// EquipInventoryData, so a slot number means the same thing to the tool and to the game.
        /// </summary>
        private bool IsInventoryLayoutKnown()
        {
            IntPtr playerGameData = PlayerGameData.Resolve();
            if (playerGameData == IntPtr.Zero) return false;

            return PlayerGameData.Inventory.Resolve() == playerGameData + Offsets.EquipInventoryDataEmbeddedOffset;
        }

        /// <summary>
        /// Slot number the game uses for an entry: key items come first, everything else follows.
        /// </summary>
        private static uint GetInventorySlot(InventoryEntry entry)
        {
            InventoryItemList list = entry.List!;
            return list.IsKeyList ? entry.Index : list.Owner.KeyInventoryCap + entry.Index;
        }

        private InventoryEditResult CheckInventoryEdit(InventoryEntry entry)
        {
            if (!Setup || !Loaded) return InventoryEditResult.NotLoaded;
            if (entry.List == null) return InventoryEditResult.NotSupported;

            EquipInventoryData owner = entry.List.Owner;
            if (owner.Resolve() == IntPtr.Zero) return InventoryEditResult.NotLoaded;
            if (!owner.IsStorage && !IsInventoryLayoutKnown()) return InventoryEditResult.NotSupported;
            if (!entry.IsCurrent()) return InventoryEditResult.EntryChanged;

            return InventoryEditResult.Success;
        }

        /// <summary>
        /// Removes an entry from the inventory or the storage box by calling the game's own function.
        /// Carried items are unequipped and taken out of the quick slots and the pouch first.
        /// </summary>
        public InventoryEditResult RemoveInventoryItem(InventoryEntry entry)
        {
            InventoryEditResult check = CheckInventoryEdit(entry);
            if (check != InventoryEditResult.Success) return check;
            if (entry.IsBuiltIn) return InventoryEditResult.BuiltInItem;

            EquipInventoryData owner = entry.List!.Owner;
            IntPtr instance;
            IntPtr function;
            if (owner.IsStorage)
            {
                if (!CanRemoveStorageItems) return InventoryEditResult.NotSupported;
                instance = owner.Resolve();
                function = RemoveItemFunction.Resolve() + Offsets.RemoveItemOffset;
            }
            else
            {
                if (!CanRemoveInventoryItems) return InventoryEditResult.NotSupported;
                instance = PlayerGameData.Resolve() + Offsets.EquipGameDataOffset;
                function = RemoveEquipItemFunction.Resolve() + Offsets.RemoveEquipItemOffset;
            }

            string asmString = Util.GetEmbededResource("Assembly.RemoveItem.asm");
            string asm = string.Format(asmString, instance.ToInt64(), GetInventorySlot(entry), function.ToInt64());
            AsmExecute(asm);

            return entry.ReadRawItemId() == uint.MaxValue ? InventoryEditResult.Success : InventoryEditResult.NotRemoved;
        }

        /// <summary>
        /// Sets the quantity of a stack by calling the game's own function, which caps it at what can be held.
        /// </summary>
        /// <param name="newQuantity">The quantity in the slot after the call.</param>
        public InventoryEditResult SetInventoryItemQuantity(InventoryEntry entry, int quantity, out int newQuantity)
        {
            newQuantity = entry.Quantity;

            InventoryEditResult check = CheckInventoryEdit(entry);
            if (check != InventoryEditResult.Success) return check;
            if (!CanSetInventoryQuantity) return InventoryEditResult.NotSupported;
            if (quantity < 1 || !entry.IsStackable) return InventoryEditResult.InvalidQuantity;

            IntPtr instance = entry.List!.Owner.Resolve();
            IntPtr function = SetItemQuantityFunction.Resolve() + Offsets.SetItemQuantityOffset;

            string asmString = Util.GetEmbededResource("Assembly.SetItemQuantity.asm");
            string asm = string.Format(asmString, instance.ToInt64(), GetInventorySlot(entry), quantity,
                function.ToInt64());
            AsmExecute(asm);

            newQuantity = entry.ReadQuantity();
            return InventoryEditResult.Success;
        }


        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.Inventory.InventoryEntries, instead.")]
        public uint TotalInventoryEntries => PlayerGameData.Inventory.NormalInventoryEntries +
                                             PlayerGameData.Inventory.KeyInventoryEntries;

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.Inventory.InventoryEntries, instead.")]
        public uint InventoryEntries =>
            PlayerGameData.Inventory.NormalInventoryEntries;

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.Storage.InventoryEntries, instead.")]
        public uint StorageEntries => PlayerGameData.Storage.NormalInventoryEntries;

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.InventoryLength, instead.")]
        public uint InventoryLength => PlayerGameData.InventoryLength;


        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.Inventory.GetNormalInventory(), instead.")]
        public IEnumerable GetInventory()
        {
            return PlayerGameData.Inventory.GetNormalInventory();
        }

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.Storage.GetNormalInventory(), instead.")]
        public IEnumerable GetStorage()
        {
            return PlayerGameData.Storage.GetNormalInventory();
        }

        [Obsolete(
            "This property is deprecated, and will be removed, soon.")]
        public void ResetInventory()
        {
            
        }

        [Obsolete(
            "This property is deprecated, and will be removed, soon.")]
        public void ResetStorage()
        {
            
        }

        #endregion

        #region Runes

        /// <summary>
        /// Outcome of a change to the runes held.
        /// </summary>
        public enum RuneEditResult
        {
            Success,
            /// <summary>No character is loaded.</summary>
            NotLoaded,
            /// <summary>The game's rune routine is not the one this library was written against.</summary>
            NotSupported,
            /// <summary>The amount is outside what the game can hold.</summary>
            InvalidAmount,
            /// <summary>The rune count in the game is not one the game could have produced. Nothing was written.</summary>
            UnexpectedValue,
            /// <summary>The game kept changing the runes while the tool was reading them. Nothing was written.</summary>
            Busy,
            /// <summary>The game's memory could not be written.</summary>
            WriteFailed,
            /// <summary>There is no change to take back.</summary>
            NothingToUndo,
            /// <summary>The last change can no longer be taken back exactly. Nothing was written.</summary>
            CannotUndo,
        }

        /// <summary>
        /// What a change did, as read back from the game.
        /// </summary>
        public readonly struct RuneEdit
        {
            public RuneEdit(int runesBefore, int runes, uint totalBefore, uint total)
            {
                RunesBefore = runesBefore;
                Runes = runes;
                TotalBefore = totalBefore;
                Total = total;
            }

            public int RunesBefore { get; }
            public int Runes { get; }
            public uint TotalBefore { get; }
            public uint Total { get; }

            /// <summary>
            /// Runes gained (positive) or lost (negative). Less than what was asked for when a limit was hit.
            /// </summary>
            public int Change => Runes - RunesBefore;
        }

        private sealed class LastRuneEdit
        {
            public int Change;
            public int RunesAfter;
            public uint TotalChange;
            public uint TotalAfter;
            public byte MaxedBefore;
            public byte MaxedAfter;
            public string Name = string.Empty;
        }

        /// <summary>
        /// The most runes the game lets a character hold.
        /// </summary>
        public const int MaxRunes = Offsets.MaxRunes;

        private const int RuneEditAttempts = 4;


        private LastRuneEdit? _lastRuneEdit;
        private IntPtr _runeRoutineChecked;
        private bool _runeRoutineKnown;

        /// <summary>
        /// True if the game gives and takes runes with the routine this library knows. The routine is found by
        /// all of its bytes, so a game update that moves the rune fields or changes the rules turns the editor
        /// off instead of letting it write somewhere else.
        /// </summary>
        public bool CanEditRunes
        {
            get
            {
                if (!Hooked) return false;

                IntPtr routine = AddRunesFunction.Resolve();
                if (routine == IntPtr.Zero) return false;

                if (routine != _runeRoutineChecked)
                {
                    // The limit the routine clamps to has to be the one this library clamps to
                    int relative = CreateBasePointer(routine).ReadInt32(Offsets.AddRunesLimitAddressOffset);
                    IntPtr limit = routine + Offsets.AddRunesLimitInstructionEnd + relative;
                    _runeRoutineKnown = CreateBasePointer(limit).ReadInt32(0) == Offsets.MaxRunes;
                    _runeRoutineChecked = routine;
                }

                return _runeRoutineKnown;
            }
        }

        /// <summary>
        /// True if there is a change to the runes that <see cref="UndoRuneEdit"/> can try to take back.
        /// </summary>
        public bool CanUndoRuneEdit => _lastRuneEdit != null && Hooked;

        private RuneEditResult CheckRuneEdit()
        {
            if (!Setup || !Loaded || PlayerGameData.Resolve() == IntPtr.Zero) return RuneEditResult.NotLoaded;
            if (!CanEditRunes) return RuneEditResult.NotSupported;

            int runes = PlayerGameData.Runes;
            if (runes < 0 || runes > Offsets.MaxRunes) return RuneEditResult.UnexpectedValue;

            return RuneEditResult.Success;
        }

        /// <summary>
        /// Gives runes, or takes them with a negative amount, by the rules of the game's own routine:
        /// the runes held stay between 0 and 999,999,999, and what is gained is added to the count of all runes
        /// ever gained, like runes from an enemy. Taking runes leaves that count alone, like spending them.
        /// </summary>
        /// <param name="amount">-999,999,999 to 999,999,999.</param>
        /// <param name="edit">The values before and after, read back from the game.</param>
        public RuneEditResult AddRunes(int amount, out RuneEdit edit)
        {
            edit = default;
            if (amount < -Offsets.MaxRunes || amount > Offsets.MaxRunes) return RuneEditResult.InvalidAmount;

            return ChangeRunes(amount, false, out edit);
        }

        /// <summary>
        /// Gives or takes whatever it needs for the character to hold this many runes. See <see cref="AddRunes"/>.
        /// </summary>
        /// <param name="runes">0 to 999,999,999.</param>
        public RuneEditResult SetRunes(int runes, out RuneEdit edit)
        {
            edit = default;
            if (runes < 0 || runes > Offsets.MaxRunes) return RuneEditResult.InvalidAmount;

            return ChangeRunes(runes, true, out edit);
        }

        private RuneEditResult ChangeRunes(int value, bool absolute, out RuneEdit edit)
        {
            edit = default;
            RuneEditResult check = CheckRuneEdit();
            if (check != RuneEditResult.Success) return check;

            for (int attempt = 0; attempt < RuneEditAttempts; attempt++)
            {
                int runes = PlayerGameData.Runes;
                uint total = PlayerGameData.TotalRunes;
                byte maxed = PlayerGameData.TotalRunesMaxed;
                if (runes < 0 || runes > Offsets.MaxRunes) return RuneEditResult.UnexpectedValue;

                // Both numbers are at most 999,999,999 either way, so the sum cannot wrap around
                int newRunes = absolute ? value : Math.Clamp(runes + value, 0, Offsets.MaxRunes);
                int gained = newRunes - runes;

                uint newTotal = total;
                byte newMaxed = maxed;
                if (gained > 0)
                {
                    newTotal = (uint)Math.Min((long)total + gained, Offsets.MaxTotalRunes);
                    newMaxed = (byte)(newTotal == Offsets.MaxTotalRunes ? 1 : 0);
                }

                if (gained != 0)
                {
                    // The game may have given or taken runes since they were read: work it out again
                    if (PlayerGameData.Runes != runes || PlayerGameData.TotalRunes != total) continue;

                    // Same order as the game: runes, total, the flag for the total
                    if (!PlayerGameData.WriteRunes(newRunes)) return RuneEditResult.WriteFailed;

                    if (gained > 0 &&
                        !(PlayerGameData.WriteTotalRunes(newTotal) && PlayerGameData.WriteTotalRunesMaxed(newMaxed)))
                    {
                        // Do not leave runes behind that the total does not know about
                        PlayerGameData.WriteTotalRunes(total);
                        PlayerGameData.WriteRunes(runes);
                        return RuneEditResult.WriteFailed;
                    }

                    _lastRuneEdit = new LastRuneEdit
                    {
                        Change = gained,
                        RunesAfter = newRunes,
                        TotalChange = newTotal - total,
                        TotalAfter = newTotal,
                        MaxedBefore = maxed,
                        MaxedAfter = newMaxed,
                        Name = PlayerGameData.Name,
                    };
                }

                edit = new RuneEdit(runes, PlayerGameData.Runes, total, PlayerGameData.TotalRunes);
                return RuneEditResult.Success;
            }

            return RuneEditResult.Busy;
        }

        /// <summary>
        /// Takes back the last change made by <see cref="AddRunes"/> or <see cref="SetRunes"/>, the count of
        /// all runes ever gained included. Only for the character it was made on, and only while it can be
        /// exact: runes that were given must still be there, runes that were taken must still fit, and a count
        /// of all runes that reached its limit must not have been through anything else since.
        /// </summary>
        public RuneEditResult UndoRuneEdit(out RuneEdit edit)
        {
            edit = default;
            LastRuneEdit? last = _lastRuneEdit;
            if (last == null) return RuneEditResult.NothingToUndo;

            RuneEditResult check = CheckRuneEdit();
            if (check != RuneEditResult.Success) return check;

            for (int attempt = 0; attempt < RuneEditAttempts; attempt++)
            {
                int runes = PlayerGameData.Runes;
                uint total = PlayerGameData.TotalRunes;
                if (runes < 0 || runes > Offsets.MaxRunes) return RuneEditResult.UnexpectedValue;

                // The total never goes down in the game. If it is lower than the edit left it, or the name is
                // another one, this is not the character the edit was made on.
                if (PlayerGameData.Name != last.Name || total < last.TotalAfter)
                {
                    _lastRuneEdit = null;
                    return RuneEditResult.CannotUndo;
                }

                long restored = (long)runes - last.Change;
                if (restored < 0 || restored > Offsets.MaxRunes) return RuneEditResult.CannotUndo;

                // A total at its limit no longer says what was gained after it got there. Runes given into
                // such a total are only taken back while nothing else has happened to them.
                bool totalAtLimit = last.TotalAfter == Offsets.MaxTotalRunes || total == Offsets.MaxTotalRunes;
                if (last.Change > 0 && totalAtLimit && (runes != last.RunesAfter || total != last.TotalAfter))
                    return RuneEditResult.CannotUndo;

                if (PlayerGameData.Runes != runes || PlayerGameData.TotalRunes != total) continue;

                if (!PlayerGameData.WriteRunes((int)restored)) return RuneEditResult.WriteFailed;

                bool written = last.TotalChange == 0 || PlayerGameData.WriteTotalRunes(total - last.TotalChange);

                // The flag only if the edit changed it and nothing changed it since
                if (written && last.MaxedAfter != last.MaxedBefore &&
                    PlayerGameData.TotalRunesMaxed == last.MaxedAfter)
                    written = PlayerGameData.WriteTotalRunesMaxed(last.MaxedBefore);

                if (!written)
                {
                    PlayerGameData.WriteTotalRunes(total);
                    PlayerGameData.WriteRunes(runes);
                    return RuneEditResult.WriteFailed;
                }


                _lastRuneEdit = null;
                edit = new RuneEdit(runes, PlayerGameData.Runes, total, PlayerGameData.TotalRunes);
                return RuneEditResult.Success;
            }

            return RuneEditResult.Busy;
        }

        /// <summary>
        /// Forgets the last change to the runes.
        /// </summary>
        public void ForgetRuneEdit()
        {
            _lastRuneEdit = null;
        }

        #endregion

        #region Target
        [Obsolete("This property is deprecated, and will be removed, soon. Use PlayerGameData.Name, instead.")]
        public string Name
        {
            get => PlayerGameData.Name;
            set => PlayerGameData.Name = value;
        }

        public enum PhantomParam
        {
            Normal = 0x00,
            Friendly = 0x01,
            Invader = 0x02,
            Phantom = 0x03,
            Original = 0x05,
            HostOfFingers = 0x08,
            InvaderNoText = 0x10,
            BrightWhitePhantomNoText = 0x14,
            BloodyFingerRedText = 0x15,
            RecusantText = 0x16,
            BlueHunterText = 0x17,
            BloodyFingerRedText2 = 0x18,
            OrangeGlowNoText = 0x19,
            InvalidInvader = 0x20,
            InvalidInvader1 = 0x21,
            InvalidInvader2 = 0x22,
        }

        private Enemy? LastTargetEnemy { get; set; }

        public long CurrentTargetHandle => PlayerIns?.ReadInt64((int)Offsets.PlayerIns.TargetHandle) ?? 0;
        public int CurrentTargetArea => PlayerIns?.ReadInt32((int)Offsets.PlayerIns.TargetArea) ?? 0;

        public void UpdateLastEnemy()
        {
            if (CurrentTargetHandle == -1 || CurrentTargetHandle == LastTargetEnemy?.Handle) return;

            GetTarget();
        }

        public Enemy GetTarget()
        {
            IntPtr handlePtr = GetPrefferedIntPtr(sizeof(long));
            PropertyHook.Kernel32.WriteBytes(Handle, handlePtr, BitConverter.GetBytes(CurrentTargetHandle));
            IntPtr returnPtr = GetPrefferedIntPtr(sizeof(long));

            string asmString = Util.GetEmbededResource("Assembly.GetChrInsByHandle.asm");
            string asm = string.Format(asmString, WorldChrMan.Resolve(), handlePtr, GetChrInsFromHandle.Resolve(),
                returnPtr);
            IntPtr returnVal;
            try
            {
                AsmExecute(asm);
                returnVal = PropertyHook.Kernel32.ReadIntPtr(Handle, returnPtr, true);
            }
            finally
            {
                Free(handlePtr);
                Free(returnPtr);
            }

            if (returnVal != IntPtr.Zero)
            {
                return new Enemy(CreateBasePointer(returnVal), this);
            }

            return null;
        }

        public Enemy GetTargetOld()
        {
            PHPointer worldBlockChr =
                CreateBasePointer(WorldChrMan.Resolve() + (int)Offsets.WorldChrMan.WorldBlockChr);
            long targetHandle = CurrentTargetHandle; //Only read from memory once
            int targetArea = CurrentTargetArea;

            while (true)
            {
                int numChrs = worldBlockChr.ReadInt32((int)Offsets.WorldBlockChr.NumChr);
                PHPointer chrSet = CreateChildPointer(worldBlockChr, (int)Offsets.WorldBlockChr.ChrSet);

                for (int j = 0; j <= numChrs; j++)
                {
                    PHPointer enemyIns = CreateChildPointer(chrSet, (j * (int)Offsets.ChrSet.EnemyIns));
                    int enemyHandle = enemyIns.ReadInt32((int)Offsets.EnemyIns.EnemyHandle);
                    int enemyArea = enemyIns.ReadInt32((int)Offsets.EnemyIns.EnemyArea);

                    if (targetHandle == enemyHandle && targetArea == enemyArea) return new(enemyIns, this);
                }

                long assertVal = worldBlockChr.ReadInt64(0x80);
                if (assertVal == -1)
                    worldBlockChr = CreateBasePointer(worldBlockChr.Resolve() + 0x160);
                else
                    break;
            }

            Enemy lastTargetEnemy = TryGetEnemy(targetHandle, targetArea, (int)Offsets.WorldChrMan.ChrSet1);

            if (lastTargetEnemy != null) return lastTargetEnemy;

            return TryGetEnemy(targetHandle, targetArea, (int)Offsets.WorldChrMan.ChrSet2);
        }

        public Enemy TryGetEnemy(long targetHandle, int targetArea, int offset)
        {
            PHPointer chrSet1 = CreateChildPointer(WorldChrMan, offset);
            int numEntries1 = chrSet1.ReadInt32((int)Offsets.ChrSet.NumEntries);

            for (int i = 0; i <= numEntries1; i++)
            {
                long enemyHandle = chrSet1.ReadInt64(0x78 + (i * 0x10));
                int enemyArea = chrSet1.ReadInt32(0x78 + 4 + (i * 0x10));
                if (targetHandle == enemyHandle && targetArea == enemyArea)
                    return new(CreateChildPointer(chrSet1, 0x78 + 8 + (i * 0x10)), this);
            }

            return null;
        }

        #endregion

        [Obsolete(
            "This property is deprecated, and will be removed, soon. Use PlayerGameData.Level, instead.")]
        public int Level => PlayerGameData.Level;

        [Obsolete("This property is deprecated, and will be removed, soon. Use PlayerGameData.LevelString, instead.")]
        public string LevelString => PlayerGameData.LevelString;

        #region Cheats

        byte[]? OriginalCombatCloseMap;

        public bool CombatMapEnabled { get; set; }

        public void ToggleMapCombat(bool enable)
        {
            if (enable)
                EnableMapInCombat();
            else
                DisableMapInCombat();
        }

        private void EnableMapInCombat()
        {
            byte[]? assembly = new byte[] { 0x48, 0x31, 0xC0, 0x90, 0x90 };
            byte[] current = CombatCloseMap.ReadBytes(0x0, 0x5);

            // If the patch is already in place (enabled twice, or by an earlier run of the tool) the bytes read
            // here are the patch, not the original call.
            if (!current.SequenceEqual(assembly)) OriginalCombatCloseMap = current;

            DisableOpenMap.WriteByte(0x0, 0xEB); //Write Jump
            CombatCloseMap.WriteBytes(0x0, assembly);
            CombatMapEnabled = true;
        }

        private void DisableMapInCombat()
        {
            DisableOpenMap.WriteByte(0x0, 0x74); //Write Jump Equals
            if (OriginalCombatCloseMap != null)
                CombatCloseMap.WriteBytes(0x0, OriginalCombatCloseMap); //Place original bytes back for combat close map
            CombatMapEnabled = false;
        }

        private short WeatherParamID => WorldAreaWeather?.ReadInt16((int)Offsets.WorldAreaWeather.WeatherParamID) ?? 0;

        private short ForceWeatherParamID
        {
            set => WorldAreaWeather?.WriteInt16((int)Offsets.WorldAreaWeather.ForceWeatherParamID, value);
        }

        public enum WeatherTypes
        {
            [Description("Slightly Cloudy")] SlightlyCloudy = 0,
            Sunny = 1,
            Overcast = 10,
            [Description("Storm Clouds")] StormClouds = 11,
            Rain = 20,
            [Description("Heavy Rain")] HeavyRain = 21,
            Downpour = 30,
            Fog = 31,
            [Description("Light Snow")] LightSnow = 40,
            Snow = 41,
            [Description("Freezing Fog")] FreezingFog = 50,
            [Description("Deep Freezing Fog")] DeepFreezingFog = 51,

            [Description("Deep Freezing Rainy Fog")]
            DeepFreezingRainyFog = 52,
            Windy = 60,
            Blizzard = 81,
            [Description("Rain and Snow")] RainSnow = 82,
            Moonlight = 83,
            [Description("Light Fog")] ClearLightFog = 99,
            Weather1001 = 1001,
            Weather1010 = 1010,
            Weather1011 = 1011,
            Weather1020 = 1020,
            Weather1021 = 1021,
            Weather1040 = 1040,
            Weather1050 = 1050,
            Weather1051 = 1051,
            Weather1052 = 1052,
            Weather2010 = 2010,
            Weather2011 = 2011,
            Weather2020 = 2020,
            Weather2021 = 2021,
            Weather2110 = 2110,
            Weather2111 = 2111,
            Weather3010 = 3010,
            Weather3011 = 3011,
            Weather3101 = 3101,
            Weather3110 = 3110,
            Weather3111 = 3111,
            Weather3120 = 3120,
            Weather4000 = 4000,
            Weather4010 = 4010,
            Weather4011 = 4011,
            Weather4040 = 4040,
            Weather4110 = 4110,
            Weather4111 = 4111,
            Weather4140 = 4140,
            Weather4201 = 4201,
            Weather4210 = 4210,
            Weather4211 = 4211,
            Weather4220 = 4220,
            Weather4221 = 4221,
            Weather4230 = 4230,
            Weather4231 = 4231,
            Weather4240 = 4240,
            Weather4241 = 4241,
            Weather4250 = 4250,
            Weather4251 = 4251,
            Weather4252 = 4252,
            Weather4260 = 4260,
        }


        private WeatherTypes _selectedWeather;

        //public WeatherTypes SelectedWeather {
        //    get => _selectedWeather;
        //    set 
        //    { 
        //        _selectedWeather = value;
        //        if (_forceWeather)
        //            ForceWeatherParamID = (short)_selectedWeather;
        //    }
        //}
        private WeatherTypes _lastSelectedWeather;

        private bool _forceWeather { get; set; }
        //public bool ForceWeather
        //{
        //    get { return _forceWeather; }
        //    set 
        //    {
        //        ForceWeatherParamID = (short)_selectedWeather;
        //        _forceWeather = value;

        //        if (_forceWeather)
        //            _lastSelectedWeather = (WeatherTypes)WeatherParamID;
        //        else
        //            ForceWeatherParamID = (short)_lastSelectedWeather;

        //    }
        //}

        public void SetForcedWeatherValue(WeatherTypes weather)
        {
            _selectedWeather = weather;
        }

        public void ToggleForceWeather(bool enable)
        {
            if (enable)
                _lastSelectedWeather = (WeatherTypes)WeatherParamID;
            else
                ForceWeatherParamID = (short)_lastSelectedWeather;
        }

        public async Task ForceWeather()
        {
            ForceWeatherParamID = (short)_selectedWeather;
        }

        public void ForceSetWeather()
        {
            ForceWeatherParamID = (short)_selectedWeather;
        }

        #endregion

        #region ChrAsm

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public byte ArmStyle
        {
            get => PlayerGameData.ArmStyle;
            set => PlayerGameData.ArmStyle = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int CurrWepSlotOffsetLeft
        {
            get => PlayerGameData.CurrWepSlotOffsetLeft;
            set => PlayerGameData.CurrWepSlotOffsetLeft = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int CurrWepSlotOffsetRight
        {
            get => PlayerGameData.CurrWepSlotOffsetRight;
            set => PlayerGameData.CurrWepSlotOffsetRight = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int RHandWeapon1
        {
            get => PlayerGameData.RHandWeapon1;
            set => PlayerGameData.RHandWeapon1 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int RHandWeapon2
        {
            get => PlayerGameData.RHandWeapon2;
            set => PlayerGameData.RHandWeapon2 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int RHandWeapon3
        {
            get => PlayerGameData.RHandWeapon3;
            set => PlayerGameData.RHandWeapon3 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int LHandWeapon1
        {
            get => PlayerGameData.LHandWeapon1;
            set => PlayerGameData.LHandWeapon1 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int LHandWeapon2
        {
            get => PlayerGameData.LHandWeapon2;
            set => PlayerGameData.LHandWeapon2 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int LHandWeapon3
        {
            get => PlayerGameData.LHandWeapon3;
            set => PlayerGameData.LHandWeapon3 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int Arrow1
        {
            get => PlayerGameData.Arrow1;
            set => PlayerGameData.Arrow1 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int Arrow2
        {
            get => PlayerGameData.Arrow2;
            set => PlayerGameData.Arrow2 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int Bolt1
        {
            get => PlayerGameData.Bolt1;
            set => PlayerGameData.Bolt1 = value;
        }

        [Obsolete("Please use PlayerGameData for this field. It will me removed, soon.")]
        public int Bolt2
        {
            get => PlayerGameData.Bolt2;
            set => PlayerGameData.Bolt2 = value;
        }

        #endregion

        private int OGRHandWeapon1 { get; set; }

        private PHPointer OGRHandWeapon1Param
        {
            get => CreateBasePointer(EquipParamWeapon.Pointer.Resolve() + EquipParamWeapon.OffsetDict[OGRHandWeapon1]);
        }

        private int OGRHandWeapon1SwordArtID
        {
            get => OGRHandWeapon1Param?.ReadInt32((int)Offsets.EquipParamWeapon.SwordArtsParamId) ?? 0;
            set => OGRHandWeapon1Param?.WriteInt32((int)Offsets.EquipParamWeapon.SwordArtsParamId, value);
        }

        private int OGLHandWeapon1 { get; set; }

        private PHPointer OGLHandWeapon1Param
        {
            get => CreateBasePointer(EquipParamWeapon.Pointer.Resolve() + EquipParamWeapon.OffsetDict[OGLHandWeapon1]);
        }

        private int OGLHandWeapon1SwordArtID
        {
            get => OGLHandWeapon1Param?.ReadInt32((int)Offsets.EquipParamWeapon.SwordArtsParamId) ?? 0;
            set => OGLHandWeapon1Param?.WriteInt32((int)Offsets.EquipParamWeapon.SwordArtsParamId, value);
        }

        #region Grace

        public int LastGrace
        {
            get => GameMan.ReadInt32((int)Offsets.GameMan.LastGrace);
            set => GameMan.WriteInt32((int)Offsets.GameMan.LastGrace, value);
        }

        [Obsolete("This function is deprecated. Use CSFD4VirtualMemoryFlag.IsEventFlagFast, instead.")]
        public bool CheckGraceStatus(int ptrOffset, int dataOffset, int bitStart)
        {
            PHPointer bonfireInfo = CreateChildPointer(CSFD4VirtualMemoryFlagPtr, ptrOffset);
            byte bitfield = bonfireInfo.ReadByte(dataOffset);
            return (bitfield & (1 << bitStart)) != 0;
        }

        public void Warp(int bonfireID)
        {
            string asmString = Util.GetEmbededResource("Assembly.Warp.asm");
            string asm = string.Format(asmString, CSLuaEventManager.Resolve(), bonfireID, LuaWarp_01AoB.Resolve() + 2);
            AsmExecute(asm);
        }

        /// <summary>
        /// Gets the bonfire "Continents" or "Tabs". Contains all continents, hubs and graces.
        /// </summary>
        /// <returns></returns>
        public List<Continent> GetContinents()
        {
            if (Continent.All == null)
            {
                Continent.All = _populateContinents();
            }

            return Continent.All;
        }

        private List<Continent> _populateContinents()
        {
            List<Continent> continents = new();
            foreach (Param.Row row in BonfireWarpTabParam.Rows)
            {
                DlcName dlc = DlcName.None;
                int textId = BonfireWarpTabParam.Pointer.ReadInt32(row.DataOffset + row["textId"].FieldOffset);
                string? name = MsgRepository.GetEntry(FmgId.GR_MenuText, textId);
                if (name == null)
                {
                    name = MsgRepository.GetEntry(FmgId.GR_MenuText_dlc01, textId);
                    dlc = DlcName.ShadowOfTheErdtree;
                }

                if (name != null)
                {
                    continents.Add(new Continent(name, row.ID, new List<Hub>(), textId, dlc));
                }
            }

            foreach (Param.Row row in BonfireWarpSubCategoryParam.Rows)
            {
                DlcName dlc = DlcName.None;
                ushort tabId =
                    BonfireWarpSubCategoryParam.Pointer.ReadUInt16(row.DataOffset + row["tabId"].FieldOffset);
                int textId = BonfireWarpSubCategoryParam.Pointer.ReadInt32(row.DataOffset + row["textId"].FieldOffset);
                string? name = MsgRepository.GetEntry(FmgId.GR_MenuText, textId);
                if (name == null)
                {
                    name = MsgRepository.GetEntry(FmgId.GR_MenuText_dlc01, textId);
                    dlc = DlcName.ShadowOfTheErdtree;
                }

                if (name != null)
                {
                    continents.Find((c) => c.RowId == tabId)?.Hubs
                        .Add(new Hub(name, row.ID, tabId, dlc, new()));
                }
            }

            foreach (Param.Row row in BonfireWarpParam.Rows)
            {
                DlcName dlc = DlcName.None;
                int eventFlagId =
                    (int)BonfireWarpParam.Pointer.ReadUInt32(row.DataOffset + row["eventflagId"].FieldOffset);
                int entityId =
                    (int)BonfireWarpParam.Pointer.ReadUInt32(row.DataOffset + row["bonfireEntityId"].FieldOffset);
                int subCategoryId =
                    BonfireWarpParam.Pointer.ReadInt32(row.DataOffset + row["bonfireSubCategoryId"].FieldOffset);
                int textId = BonfireWarpParam.Pointer.ReadInt32(row.DataOffset + row["textId1"].FieldOffset);
                string name = MsgRepository.GetEntry(FmgId.PlaceName, textId);
                if (name == null)
                {
                    name = MsgRepository.GetEntry(FmgId.PlaceName_dlc01, textId);
                    dlc = DlcName.ShadowOfTheErdtree;
                }

                if (name == null) continue;
                Continent? continent = continents.Find((c) => c.Hubs.Find((h) => h.RowId == subCategoryId) != null);
                Hub? hub = continent?.Hubs.Find((h) => h.RowId == subCategoryId);
                if (continent == null || hub == null) continue;

                hub.Graces.Add(new Grace(name, hub.Name, continent.Name, eventFlagId, entityId, dlc));
            }

            return continents;
        }

        #endregion

        #region Bosses

        /// <summary>
        /// The bosses the tool can travel to, each with its site of grace as the running game lists it.
        /// A boss whose grace the game does not list is left out, so that the tool never travels to a place
        /// the game does not know: without Shadow of the Erdtree that is every boss of it.
        /// </summary>
        public List<Boss> GetBosses()
        {
            Dictionary<int, Grace> graces = new();
            foreach (Continent continent in GetContinents())
            {
                foreach (Hub hub in continent.Hubs)
                {
                    foreach (Grace grace in hub.Graces)
                    {
                        graces.TryAdd(grace.EntityID, grace);
                    }
                }
            }

            List<Boss> bosses = new();
            foreach (Boss boss in Boss.ReadAll())
            {
                if (!graces.TryGetValue(boss.GraceEntityID, out Grace? grace))
                    continue;

                boss.Grace = grace;
                bosses.Add(boss);
            }

            return bosses;
        }

        /// <summary>
        /// Whether the game has the boss down as defeated. Only reads.
        /// </summary>
        public bool IsBossDefeated(Boss boss)
        {
            return CSFD4VirtualMemoryFlag.IsEventFlagFast(boss.DefeatFlagID);
        }

        /// <summary>
        /// Travels to the last site of grace before the boss, with the game's own travel between graces.
        /// Returns false, and does nothing, for a boss that has no grace in the running game's list.
        /// </summary>
        public bool WarpToBoss(Boss boss)
        {
            if (boss.Grace == null || boss.Grace.EntityID != boss.GraceEntityID)
                return false;

            Warp(boss.Grace.EntityID);
            return true;
        }

        /// <summary>
        /// Whether the running game has the routine the travel to a Stake of Marika is made with. False while no
        /// game is hooked, and for a version of the game in which the routine is not found.
        /// </summary>
        public bool CanWarpToStake => Hooked && WarpToPointAoB.Resolve() != IntPtr.Zero;

        /// <summary>
        /// Warps the player to a point of a map, with the routine the game's own event scripts warp the player
        /// with. The game looks the entity ID up in the map once it is loaded: first among the regions that are
        /// points to arrive at, then, less <see cref="Boss.ArrivalOffset"/> and plus
        /// <see cref="Boss.SpawnPointOffset"/>, among the points of sites of grace and Stakes of Marika. Unlike the
        /// travel to a grace, this plays no animation and leaves the character's last grace as it is.
        /// </summary>
        public void WarpToPoint(MapName map, int entityId)
        {
            IntPtr routine = WarpToPointAoB.Resolve();
            if (routine == IntPtr.Zero)
                throw new InvalidOperationException("The game's routine for a warp to a point of a map was not found.");

            string asmString = Util.GetEmbededResource("Assembly.WarpToPoint.asm");
            string asm = string.Format(asmString, map.Area, map.Block, map.Region, map.Index, entityId,
                routine.ToInt64());
            AsmExecute(asm);
        }

        /// <summary>
        /// Travels to the Stake of Marika of the boss's arena: to the point where the game puts a player who
        /// revives at that stake. As after the travel to the grace, the character's last grace is then the last
        /// one before the boss. Returns false, and does nothing, for a boss without a stake, for a boss that has
        /// no grace in the running game's list, and when the game's routine was not found.
        /// </summary>
        public bool WarpToBossStake(Boss boss)
        {
            if (boss.Grace == null || boss.Grace.EntityID != boss.GraceEntityID)
                return false;

            if (boss.StakeEntityID is not int stake || boss.StakeMap is not MapName map || !CanWarpToStake)
                return false;

            WarpToPoint(map, stake + Boss.ArrivalOffset);
            LastGrace = boss.Grace.EntityID + Boss.ArrivalOffset;
            return true;
        }

        #endregion

        #region Unlock

        /// <summary>
        /// True if the loaded game has the item: its row is in the game's table for its kind of item.
        /// </summary>
        public bool GameHasItem(Item item)
        {
            Param? param = item.ItemCategory switch
            {
                Category.Weapons => EquipParamWeapon,
                Category.Protector => EquipParamProtector,
                Category.Accessory => EquipParamAccessory,
                Category.Goods => EquipParamGoods,
                Category.Gem => EquipParamGem,
                _ => null,
            };
            return param != null && param.OffsetDict.ContainsKey(item.ID);
        }

        /// <summary>
        /// True if the game has Shadow of the Erdtree.
        /// </summary>
        public bool HasShadowOfTheErdtree => CSDlc.DlcAvailable(DlcName.ShadowOfTheErdtree);

        /// <summary>
        /// Everything the loaded character has: the normal and key items of the inventory and of the storage box.
        /// </summary>
        public List<HeldItem> GetHeldItems()
        {
            List<HeldItem> held = new();
            void Add(EquipInventoryData inventory, bool storage)
            {
                foreach ((Category category, int id, int quantity) in inventory.NormalItems.GetItemIds().Concat(inventory.KeyItems.GetItemIds()))
                    held.Add(new HeldItem(category, id, quantity, storage));
            }

            Add(PlayerGameData.Inventory, false);
            Add(PlayerGameData.Storage, true);
            return held;
        }

        /// <summary>
        /// Works out what the Unlock panel would give the loaded character. Only reads.
        /// </summary>
        public UnlockPlan PlanUnlock(UnlockOptions options)
        {
            IEnumerable<ItemCategory> lists = options.Everything ? ItemCategory.All.Concat(ItemCategory.Hidden) : ItemCategory.All;
            return UnlockPlan.Build(lists, GetHeldItems(), options, UnlockData.BuiltIn, GameHasItem);
        }

        /// <summary>
        /// The free slots the Unlock panel leaves in each item list of the inventory. It stops before a list has
        /// fewer, so that there is still room for what the player picks up.
        /// </summary>
        public const int UnlockFreeSlots = 10;

        /// <summary>
        /// How long the Unlock panel waits between two calls of the game's routine, in milliseconds, so that the
        /// game has a moment for its pop-ups.
        /// </summary>
        public int UnlockChunkPause { get; set; } = 50;

        /// <summary>How a run of <see cref="GiveUnlockItems"/> ended.</summary>
        public enum UnlockStop
        {
            Done,
            InventoryFull,
            Cancelled,
            NotLoaded,
            /// <summary>The inventory was full and the storage box nearly so.</summary>
            StorageFull,
            /// <summary>The inventory was full and the game did not put the items in the storage box.</summary>
            StorageRefused,
        }

        /// <summary>
        /// Lets <see cref="GiveUnlockItems"/> go on once the inventory is full, with the game putting the rest in the
        /// storage box: which items the box does not take, and which goods the game keeps in the key-item list
        /// (<see cref="UnlockData.NotStorable"/>, <see cref="UnlockData.KeyListGoods"/>).
        /// </summary>
        public record UnlockStorage(IReadOnlySet<(Category, int)> NotStorable, IReadOnlySet<int> KeyListGoods)
        {
            public static UnlockStorage From(UnlockData data) => new(data.NotStorable, data.KeyListGoods);
        }

        /// <summary>What <see cref="GiveUnlockItems"/> did.</summary>
        /// <param name="Given">Items given, in the inventory or the storage box.</param>
        /// <param name="Skipped">Single items the character had by the time their turn came, because the game gave
        /// them itself during the run (a tutorial note, for example).</param>
        public record UnlockGiveResult(int Given, int Skipped, int Total, UnlockStop Stop)
        {
            /// <summary>Of <see cref="Given"/>, the items the game put in the storage box.</summary>
            public int InStorage { get; init; }

            /// <summary>The positions in the list of the items not given, in order. By default all after the
            /// given and skipped ones.</summary>
            public IReadOnlyList<int> NotGiven { get; init; } = Array.Empty<int>();

            /// <summary>
            /// Of <see cref="NotGiven"/>, the items left out while the rest went to the storage box: the box does
            /// not take them, the key-item list had no room, or the game did not take them.
            /// </summary>
            public int Waiting { get; init; }

            /// <summary>Free slots in the inventory at the end, when the rest went to the storage box.</summary>
            public int? FreeSlotsLeft { get; init; }

            /// <summary>Items dealt with: given, skipped, or left to wait for room.</summary>
            public int Handled => Total - NotGiven.Count + Waiting;
        }

        /// <summary>
        /// True if both item lists of the inventory have room for this many new entries and the free slots the
        /// panel leaves. False if the lists cannot be read.
        /// </summary>
        public bool InventoryHasRoomFor(int count)
        {
            EquipInventoryData inventory = PlayerGameData.Inventory;
            uint normalCap = inventory.NormalInventoryCap, normalUsed = inventory.NormalInventoryEntries;
            uint keyCap = inventory.KeyInventoryCap, keyUsed = inventory.KeyInventoryEntries;

            // Not an inventory: the game is loading, or the layout is not the one the tool knows
            if (normalCap == 0 || keyCap == 0 || normalCap > 0x4000 || keyCap > 0x4000 || normalUsed > normalCap || keyUsed > keyCap)
                return false;

            return normalCap - normalUsed >= count + UnlockFreeSlots && keyCap - keyUsed >= count + UnlockFreeSlots;
        }

        /// <summary>
        /// Gives the items of an Unlock plan, ten at a time with the game's own routine, and sets their event flags.
        /// Before each call it reads the inventory and the storage box again and leaves out a single item the
        /// character has by now: the game gives some items itself, a tutorial note when an item of the run brings up
        /// its tutorial, and refuses a second one. Stops between two calls when the token is cancelled or the
        /// character is unloaded.
        /// <para>
        /// When the inventory is nearly full it stops, unless <paramref name="storage"/> is given: then it goes on
        /// with <see cref="GiveRestToStorage"/>, which has the game put the rest in the storage box and keeps the free
        /// slots of the inventory.
        /// </para>
        /// </summary>
        /// <param name="extraFlags">Goods and the flags set just before they are given (<see cref="UnlockData.ExtraFlags"/>).</param>
        /// <param name="progress">Called with the number of items dealt with so far.</param>
        public UnlockGiveResult GiveUnlockItems(IReadOnlyList<ItemSpawnInfo> items, IReadOnlyDictionary<int, int[]> extraFlags,
            Action<int>? progress, CancellationToken token, UnlockStorage? storage = null)
        {
            int given = 0, skipped = 0;
            UnlockGiveResult Result(UnlockStop stop) => new(given, skipped, items.Count, stop)
            {
                NotGiven = Enumerable.Range(given + skipped, items.Count - given - skipped).ToList(),
            };

            int from = 0;
            foreach (ItemSpawnInfo[] chunk in items.Chunk(ItemGiveChunkSize))
            {
                if (token.IsCancellationRequested) return Result(UnlockStop.Cancelled);
                if (!Loaded) return Result(UnlockStop.NotLoaded);

                HashSet<(Category, int)> held = GetHeldItems().Select(h => UnlockPlan.HeldKey(h.Category, h.ItemId)).ToHashSet();
                List<ItemSpawnInfo> toGive = chunk
                    .Where(i => UnlockPlan.Stacks(i) || !held.Contains(UnlockPlan.HeldKey(i.Category, i.ID)))
                    .ToList();

                if (!InventoryHasRoomFor(toGive.Count))
                {
                    if (storage == null) return Result(UnlockStop.InventoryFull);
                    return GiveRestToStorage(items, from, given, skipped, extraFlags, storage, progress, token);
                }

                GiveWithFlags(toGive, extraFlags);
                given += toGive.Count;
                skipped += chunk.Length - toGive.Count;
                from += chunk.Length;
                progress?.Invoke(given + skipped);
                if (UnlockChunkPause > 0 && given + skipped < items.Count) Thread.Sleep(UnlockChunkPause);
            }

            return Result(UnlockStop.Done);
        }

        /// <summary>Gives up to ten items with the game's routine, their extra flags set first.</summary>
        private void GiveWithFlags(IReadOnlyList<ItemSpawnInfo> toGive, IReadOnlyDictionary<int, int[]> extraFlags)
        {
            if (toGive.Count == 0) return;

            // The flags first: a tutorial note's flag has to be set before anything can bring up its tutorial
            foreach (ItemSpawnInfo item in toGive)
            {
                if (item.Category != Category.Goods || !extraFlags.TryGetValue(item.ID, out int[]? flags)) continue;
                foreach (int flag in flags) CSFD4VirtualMemoryFlag.SetEventFlag(flag, true);
            }

            GiveItemChunk(toGive.Select(i => (i, i.Quantity)).ToList());
        }

        /// <summary>
        /// The rest of an Unlock run once the inventory is nearly full. The game puts an item in the storage box
        /// when the inventory is full, so this fills the last free slots with weapons and armor first, then gives
        /// the rest, which goes to the box. Goods the game keeps in the key-item list go there while it has room;
        /// items the box does not take wait for room in the inventory. At the end it gives the weapons and armor of
        /// the last slots a second time, to the box, and removes their copies from the inventory, so the inventory
        /// has its free slots again: the game needs them for quest items the box does not take, such as letters.
        /// The first call that should reach the box is checked: if nothing arrived there, the weapons and armor of
        /// the last slots are removed again and the run stops.
        /// </summary>
        private UnlockGiveResult GiveRestToStorage(IReadOnlyList<ItemSpawnInfo> items, int from, int given, int skipped,
            IReadOnlyDictionary<int, int[]> extraFlags, UnlockStorage storage, Action<int>? progress, CancellationToken token)
        {
            int inStorage = 0;
            List<int> waiting = new();
            HashSet<int> handled = new();
            EquipInventoryData inventory = PlayerGameData.Inventory;
            EquipInventoryData box = PlayerGameData.Storage;

            UnlockGiveResult Result(UnlockStop stop, int? freeSlots)
            {
                List<int> notGiven = Enumerable.Range(from, items.Count - from).Where(i => !handled.Contains(i)).Concat(waiting).OrderBy(i => i).ToList();
                return new UnlockGiveResult(given, skipped, items.Count, stop)
                {
                    InStorage = inStorage, NotGiven = notGiven, Waiting = waiting.Count, FreeSlotsLeft = freeSlots,
                };
            }

            int FreeSlots() => (int)inventory.NormalInventoryCap - (int)inventory.NormalInventoryEntries;
            (Category, int) Key(ItemSpawnInfo i) => UnlockPlan.HeldKey(i.Category, i.ID);
            bool KeyList(ItemSpawnInfo i) => i.Category == Category.Goods && storage.KeyListGoods.Contains(i.ID);
            bool Storable(ItemSpawnInfo i) => !storage.NotStorable.Contains((i.Category, i.ID));

            // How much of each item the character has, all together and in the storage box
            (Dictionary<(Category, int), int> All, Dictionary<(Category, int), int> Box) Amounts()
            {
                Dictionary<(Category, int), int> all = new(), inBox = new();
                foreach (HeldItem h in GetHeldItems())
                {
                    (Category, int) k = UnlockPlan.HeldKey(h.Category, h.ItemId);
                    all[k] = all.GetValueOrDefault(k) + Math.Max(h.Quantity, 1);
                    if (h.InStorage) inBox[k] = inBox.GetValueOrDefault(k) + Math.Max(h.Quantity, 1);
                }
                return (all, inBox);
            }

            // Removes from the inventory the copy of each of these weapons and armor; with checkBox, only those with
            // a copy in the storage box. Returns how many were removed.
            int RemoveFromInventory(IEnumerable<ItemSpawnInfo> which, bool checkBox)
            {
                HashSet<(Category, int)> inBox = checkBox ? Amounts().Box.Keys.ToHashSet() : new();
                int removed = 0;
                foreach (ItemSpawnInfo item in which)
                {
                    if (checkBox && !inBox.Contains(Key(item))) continue;
                    InventoryEntry? entry = inventory.GetNormalInventory()
                        .FirstOrDefault(e => !e.IsEmpty && UnlockPlan.HeldKey(e.Category, e.ItemID) == Key(item));
                    if (entry != null && RemoveInventoryItem(entry) == InventoryEditResult.Success) removed++;
                }
                return removed;
            }

            // What is left, without the single items the character has by now
            HashSet<(Category, int)> heldNow = GetHeldItems().Select(h => UnlockPlan.HeldKey(h.Category, h.ItemId)).ToHashSet();
            List<int> rest = new();
            for (int i = from; i < items.Count; i++)
            {
                if (!UnlockPlan.Stacks(items[i]) && heldNow.Contains(Key(items[i]))) { skipped++; handled.Add(i); }
                else rest.Add(i);
            }

            // 1. The last free slots: weapons and armor, of which the game takes a second copy
            int free = FreeSlots();
            List<int> margin = rest
                .Where(i => items[i].Category is Category.Weapons or Category.Protector && !UnlockPlan.Stacks(items[i]) && Storable(items[i]))
                .Take(Math.Max(free, 0)).ToList();
            if (!CanRemoveInventoryItems || free < 0 || free > 2 * ItemGiveChunkSize + UnlockFreeSlots || margin.Count < free ||
                (int)box.NormalInventoryCap - (int)box.NormalInventoryEntries < margin.Count + UnlockFreeSlots)
                return Result(UnlockStop.InventoryFull, null);

            foreach (int[] part in margin.Chunk(ItemGiveChunkSize))
            {
                GiveWithFlags(part.Select(i => items[i]).ToList(), extraFlags);
                given += part.Length;
                foreach (int i in part) handled.Add(i);
            }
            progress?.Invoke(given + skipped);

            // Undoes step 1: the slots it filled are free again, its items not given
            UnlockGiveResult Undo(UnlockStop stop)
            {
                RemoveFromInventory(margin.Select(i => items[i]), false);
                given -= margin.Count;
                foreach (int i in margin) handled.Remove(i);
                return Result(stop, FreeSlots());
            }

            if (FreeSlots() != 0) return Undo(UnlockStop.InventoryFull);

            // 2. The rest, ten at a time
            UnlockStop stop = UnlockStop.Done;
            bool reachedBox = false;
            List<int> queue = rest.Where(i => !margin.Contains(i)).ToList();
            for (int q = 0; q < queue.Count;)
            {
                if (token.IsCancellationRequested) { stop = UnlockStop.Cancelled; break; }
                if (!Loaded) { stop = UnlockStop.NotLoaded; break; }

                // The next ten that can be given: what the storage box does not take waits, and so do key-list goods
                // when that list has no room
                int keyFree = (int)inventory.KeyInventoryCap - (int)inventory.KeyInventoryEntries - UnlockFreeSlots;
                List<int> batch = new();
                while (q < queue.Count && batch.Count < ItemGiveChunkSize)
                {
                    int i = queue[q++];
                    ItemSpawnInfo item = items[i];
                    if (KeyList(item) ? keyFree-- <= 0 : !Storable(item)) { waiting.Add(i); handled.Add(i); continue; }
                    batch.Add(i);
                }
                if (batch.Count == 0) continue;

                int toBox = batch.Count(i => !KeyList(items[i]));
                // Room in the box for this batch, the second copies of step 3 and a few free slots; else the batch
                // and what follows stay to give
                if ((int)box.NormalInventoryCap - (int)box.NormalInventoryEntries < toBox + margin.Count + UnlockFreeSlots)
                {
                    stop = UnlockStop.StorageFull;
                    break;
                }

                (Dictionary<(Category, int), int> allBefore, Dictionary<(Category, int), int> boxBefore) = Amounts();
                List<ItemSpawnInfo> give = batch.Where(i => UnlockPlan.Stacks(items[i]) || !allBefore.ContainsKey(Key(items[i]))).Select(i => items[i]).ToList();
                skipped += batch.Count - give.Count;
                GiveWithFlags(give, extraFlags);
                (Dictionary<(Category, int), int> allAfter, Dictionary<(Category, int), int> boxAfter) = Amounts();

                int arrivedInBox = 0;
                foreach (int i in batch)
                {
                    handled.Add(i);
                    ItemSpawnInfo item = items[i];
                    if (!give.Contains(item)) continue;
                    (Category, int) k = Key(item);
                    if (allAfter.GetValueOrDefault(k) <= allBefore.GetValueOrDefault(k)) { waiting.Add(i); continue; }   // not taken
                    given++;
                    if (boxAfter.GetValueOrDefault(k) > boxBefore.GetValueOrDefault(k)) { inStorage++; arrivedInBox++; }
                }

                // The first call meant for the storage box tells whether the game puts items there
                if (!reachedBox && toBox > 0)
                {
                    if (arrivedInBox == 0) return Undo(UnlockStop.StorageRefused);
                    reachedBox = true;
                }

                progress?.Invoke(given + skipped + waiting.Count);
                if (UnlockChunkPause > 0) Thread.Sleep(UnlockChunkPause);
            }

            // 3. The free slots back: the weapons and armor of the last slots a second time, to the storage box, and
            // their copies in the inventory removed
            if (Loaded)
            {
                foreach (int[] part in margin.Chunk(ItemGiveChunkSize))
                    GiveItemChunk(part.Select(i => (items[i], items[i].Quantity)).ToList());
                inStorage += RemoveFromInventory(margin.Select(i => items[i]), true);
            }

            return Result(stop, Loaded ? FreeSlots() : null);
        }

        /// <summary>
        /// Sets the flag with which the game's scripts mark a tutorial note as given, for every note the character
        /// has (carried or stored) whose flag is not set yet: notes given by an earlier version of the panel or by
        /// other tools. Without it a tutorial that comes up later would make the game give the note again, and refuse
        /// it. Returns how many flags were set.
        /// </summary>
        public int MarkHeldNotes(IReadOnlyDictionary<int, int> noteFlags)
        {
            HashSet<int> heldGoods = GetHeldItems().Where(h => h.Category == Category.Goods).Select(h => h.ItemId).ToHashSet();
            int marked = 0;
            foreach ((int note, int flag) in noteFlags)
            {
                if (!heldGoods.Contains(note) || CSFD4VirtualMemoryFlag.IsEventFlagFast(flag)) continue;

                CSFD4VirtualMemoryFlag.SetEventFlag(flag, true);
                marked++;
            }

            return marked;
        }

        /// <summary>
        /// Unlocks the sites of grace of the running game, all but the ones the Unlock data leaves out (with
        /// <paramref name="everything"/>, those too), and those of Shadow of the Erdtree only when the game has it.
        /// Returns how many were not unlocked before.
        /// </summary>
        public int UnlockGraces(bool hasDlc, CancellationToken token, bool everything = false)
        {
            IReadOnlyDictionary<int, UnlockData.Exclusion> excluded = everything
                ? new Dictionary<int, UnlockData.Exclusion>() : UnlockData.BuiltIn.ExcludedGraces;
            int unlocked = 0;
            HashSet<int> done = new();
            foreach (Grace grace in GetContinents().SelectMany(c => c.Hubs).SelectMany(h => h.Graces))
            {
                token.ThrowIfCancellationRequested();
                if (!done.Add(grace.EventFlagID) || excluded.ContainsKey(grace.EntityID)) continue;
                if (grace.Dlc != DlcName.None && !hasDlc) continue;
                if (CSFD4VirtualMemoryFlag.IsEventFlagFast(grace.EventFlagID)) continue;

                CSFD4VirtualMemoryFlag.SetEventFlag(grace.EventFlagID, true);
                unlocked++;
            }

            return unlocked;
        }

        /// <summary>
        /// The sites of grace of the running game the Unlock panel leaves out, with the reason.
        /// </summary>
        public List<LeftOutItem> GracesLeftOut(bool everything = false)
        {
            if (everything) return new();
            IReadOnlyDictionary<int, UnlockData.Exclusion> excluded = UnlockData.BuiltIn.ExcludedGraces;
            return GetContinents().SelectMany(c => c.Hubs).SelectMany(h => h.Graces)
                .Where(g => excluded.ContainsKey(g.EntityID))
                .GroupBy(g => g.EntityID).Select(g => g.First())
                .Select(g => new LeftOutItem($"{g.Name} ({g.Hub})", excluded[g.EntityID].Reason)).ToList();
        }

        /// <summary>
        /// Turns on the gestures the game has, those of a DLC only when the game has it. Returns how many were
        /// off before.
        /// </summary>
        public int UnlockGestures(IEnumerable<Gesture> gestures)
        {
            int unlocked = 0;
            foreach (Gesture gesture in gestures)
            {
                if (gesture.Dlc != DlcName.None && !CSDlc.DlcAvailable(gesture.Dlc)) continue;
                if (GestureGameData.CheckGesture(gesture.Id)) continue;
                if (GestureGameData.SetGesture(gesture.Id, true)) unlocked++;
            }

            return unlocked;
        }

        #endregion

        #region Player

        public void LevelUpPlayer(int vigor, int mind, int endurance, int strength, int dexterity, int intelligence,
            int faith, int arcane)
        {
            LevelUpStruct levelUpStruct = new();
            levelUpStruct.Vigor = vigor;
            levelUpStruct.Mind = mind;
            levelUpStruct.Endurance = endurance;
            levelUpStruct.Strength = strength;
            levelUpStruct.Dexterity = dexterity;
            levelUpStruct.Intelligence = intelligence;
            levelUpStruct.Faith = faith;
            levelUpStruct.Arcane = arcane;

            IntPtr buf = Marshal.AllocHGlobal(
                Marshal.SizeOf(levelUpStruct));
            Marshal.StructureToPtr(levelUpStruct,
                buf, false);
            string asmString = Util.GetEmbededResource("Assembly.LevelUp.asm");
            string asm = string.Format(asmString, buf.ToString("X2"), LevelUp.Resolve());

            Marshal.FreeHGlobal(buf);
        }

        #endregion
    }
}