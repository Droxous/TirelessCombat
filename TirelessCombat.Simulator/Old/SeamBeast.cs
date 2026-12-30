// What only the code of the Beastmaster asks the game for: its gauge, the beast that is there, and the lists of all beasts.
#pragma warning disable IDE1006, CA2211
using System.Reflection;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel.Sheets.Experimental;
using TirelessCombat.Simulator;
using TirelessCombat.Simulator.Jobs;
using WrathCombo.CustomComboNS.Functions;
using WrathCombo.Data;

namespace Dalamud.Plugin.Services
{
    internal interface IFramework
    {
        delegate void OnUpdateDelegate(IFramework framework);
    }
}

namespace ECommons.DalamudServices
{
    internal static partial class Svc
    {
        public static Loop Framework { get; } = new();

        public sealed class Loop : IFramework
        {
            public event IFramework.OnUpdateDelegate? Update;

            /// <summary>One picture of the game. Only the job that is played looks at it.</summary>
            public void Pass(Type job)
            {
                // The first look at a job makes it listen.
                System.Runtime.CompilerServices.RuntimeHelpers.RunClassConstructor(job.TypeHandle);
                foreach (var x in this.Update?.GetInvocationList() ?? [])
                {
                    if (x.Method.DeclaringType == job)
                        ((IFramework.OnUpdateDelegate)x)(this);
                }
            }
        }

        public static class Data
        {
            public static Sheet<T> GetExcelSheet<T>() where T : struct, IRow<T> => new();
        }

        public sealed class Sheet<T> : List<T> where T : struct, IRow<T>
        {
            public Sheet() : base(T.All)
            {
            }

            public T GetRow(uint row) => this.FirstOrDefault(x => x.RowId == row);
        }

        public interface IRow<T>
        {
            static abstract IEnumerable<T> All { get; }

            uint RowId { get; }
        }
    }
}

namespace Lumina.Excel.Sheets.Experimental
{
    internal readonly record struct Row<T>(uint RowId, T Value);

    /// <summary>A beast on the field. Its number is the same as in the book of beasts here.</summary>
    internal readonly record struct Pet(uint RowId) : ECommons.DalamudServices.Svc.IRow<Pet>
    {
        public static IEnumerable<Pet> All { get; } = [.. Enumerable.Range(1, 50).Select(x => new Pet((uint)x))];

        /// <summary>Trick and Tempered Release.</summary>
        public Row<uint>[] Abilities => [new(BeastmasterRules.TrickOf((int)this.RowId), 0), new(BeastmasterRules.TrickOf((int)this.RowId) + 1, 0)];

        public Row<PetMirage>[] AllowedPetMirage => [new(0, default)];

        public Row<uint> XBMPet => new(this.RowId, 0);
    }

    internal readonly record struct XBMPet(uint RowId) : ECommons.DalamudServices.Svc.IRow<XBMPet>
    {
        public static IEnumerable<XBMPet> All { get; } = [.. Enumerable.Range(1, 50).Select(x => new XBMPet((uint)x))];

        public Row<Pet> Pet => new(this.RowId, new Pet(this.RowId));
    }

    internal readonly record struct PetMirage(uint RowId) : ECommons.DalamudServices.Svc.IRow<PetMirage>
    {
        public static IEnumerable<PetMirage> All => [];

        public Row<Shape> ModelChara => default;
    }

    internal readonly record struct Shape(uint Model, byte Base);

    /// <summary>The enemies here can't be captured.</summary>
    internal readonly record struct BNpcBase(uint RowId) : ECommons.DalamudServices.Svc.IRow<BNpcBase>
    {
        public static IEnumerable<BNpcBase> All => [];

        public byte Unknown10 => 0;

        public Row<Shape> ModelChara => default;
    }
}

namespace FFXIVClientStructs.FFXIV.Client.Game
{
    internal static class JobGaugeManager
    {
        /// <summary>The gauge as it lies in the memory of the game.</summary>
        public static unsafe class StaticAddressPointers
        {
            private const int Size = 64;

            [ThreadStatic]
            private static byte* only;

            public static byte* pInstance
            {
                get
                {
                    if (only == null)
                        only = (byte*)System.Runtime.InteropServices.NativeMemory.AllocZeroed(Size);
                    *(TmpBSTGauge*)(only + 8) = Seam.World.Rules.Gauge(Seam.World) is TmpBSTGauge gauge ? gauge : default;
                    return only;
                }
            }
        }
    }

    internal unsafe struct XBMManager
    {
        private static readonly XBMManager* Only = (XBMManager*)System.Runtime.InteropServices.NativeMemory.AllocZeroed(16);

        public static XBMManager* Instance() => Only;

        public bool IsPetUnlocked(uint pet) => true;
    }
}

namespace FFXIVClientStructs.FFXIV.Client.Game.UI
{
    internal unsafe struct UIState
    {
        [ThreadStatic]
        private static UIState* only;

        [ThreadStatic]
        private static Buddy.BuddyMember* pet;

        public Buddy Buddy;

        public static UIState* Instance()
        {
            if (only == null)
            {
                only = (UIState*)System.Runtime.InteropServices.NativeMemory.AllocZeroed((nuint)sizeof(UIState));
                pet = (Buddy.BuddyMember*)System.Runtime.InteropServices.NativeMemory.AllocZeroed((nuint)sizeof(Buddy.BuddyMember));
                only->Buddy.PetInfo.Pet = pet;
            }

            pet->DataId = Seam.World.Rules is BeastmasterRules rules ? (uint)rules.Beast : 0;
            return only;
        }
    }

    internal unsafe struct Buddy
    {
        public Info PetInfo;

        public struct Info
        {
            public BuddyMember* Pet;
        }

        public struct BuddyMember
        {
            public uint DataId;
        }
    }
}

namespace WrathCombo.Extensions
{
    internal static class BeastExtensions
    {
        extension(IBattleChara x)
        {
            public uint BaseId => 0;
        }
    }
}

namespace WrathCombo.Combos.PvE
{
    internal partial class BST
    {
        /// <summary>The clock of the computer, for the old code. It follows the simulated one.</summary>
        internal readonly record struct DateTime(double Seconds)
        {
            public static DateTime Now => new(Seam.World.Now);

            public static TimeSpan operator -(DateTime a, DateTime b) => TimeSpan.FromSeconds(a.Seconds - b.Seconds);
        }

        /// <summary>The settings as they come after installing.</summary>
        public static readonly UserInt
            BST_Instinctual_TpGauge = new(100),
            BST_Intentional_TpGauge = new(100);

        public static readonly UserBool
            BST_Intentional_Infinitive = new(false),
            // Off after installing. BST_CYCLE=1 shows the comparison with it.
            BST_SimpleMode_CycleBeasts = new(System.Environment.GetEnvironmentVariable("BST_CYCLE") is "1"),
            BST_Borrow_OnlyCurrentHorn = new(false);

        /// <summary>What was planned in the fight before.</summary>
        private static void ForgetLists() => FinisherActions.Clear();
    }
}
