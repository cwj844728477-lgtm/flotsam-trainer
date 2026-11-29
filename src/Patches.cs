using System;
using System.Reflection;
using HarmonyLib;
using PajamaLlama.Flotsam.Morale;
using PajamaLlama.Fltsm;

namespace HermesFlotsamTrainer
{
    /// <summary>漂民饥饿 / 口渴：让饥渴值不再增长（原本只有"找不到吃喝"时才涨，涨到上限就死）</summary>
    [HarmonyPatch(typeof(DietVital), "IncreaseAmount")]
    internal static class DietVitalIncreasePatch
    {
        private static bool Prefix(DietVital __instance)
        {
            if (__instance == null) return true;
            var type = __instance.VitalType;
            if (type == VitalType.Hunger && Flags.NoHunger) return false;
            if (type == VitalType.Thirst && Flags.NoThirst) return false;
            return true;
        }
    }

    /// <summary>污染：只是不让它涨，已经得的病仍可照常治</summary>
    [HarmonyPatch(typeof(Pollution), "Increase")]
    internal static class PollutionIncreasePatch
    {
        private static bool Prefix()
        {
            return !Flags.NoPollution;
        }
    }

    /// <summary>研究点：消耗时直接返回成功但不清零</summary>
    [HarmonyPatch(typeof(CommunityResearch), "RemoveResearchPoints")]
    internal static class ResearchPointsPatch
    {
        private static bool Prefix(ref bool __result)
        {
            if (!Flags.InfResearch) return true;
            __result = true;
            return false;
        }
    }

    /// <summary>
    /// 免费建造原本想用"把 RequiredResources 返回空"实现，但那会让建筑库存的合成容量变 0，
    /// 读档时存档里的材料数量 > 容量 0 → 抛异常导致"进档加载时发生错误"。
    /// 现在改为完全依赖游戏自带的 BuildingDevTools.InstantBuild（放置检查免料 + 落地即建成），不再动这个 getter。
    /// </summary>

    /// <summary>电网：要多少给多少，且恒定处于"有电"状态</summary>
    [HarmonyPatch(typeof(EnergyGrid), "RequestStorageEnergy")]
    internal static class EnergyRequestPatch
    {
        private static bool Prefix(float requestedAmount, ref float __result)
        {
            if (!Flags.InfEnergy) return true;
            __result = requestedAmount;
            return false;
        }
    }

    [HarmonyPatch(typeof(EnergyGrid), "HasEnergy", MethodType.Getter)]
    internal static class EnergyHasPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (Flags.InfEnergy) __result = true;
        }
    }

    /// <summary>电网"已存电量"直接报成满的，效率自然算成 1（否则电池空时效率=0，生产照样停）</summary>
    [HarmonyPatch(typeof(EnergyGrid), "ReturnStorageEnergy")]
    internal static class EnergyStoragePatch
    {
        private static void Postfix(EnergyGrid __instance, ref float __result)
        {
            if (!Flags.InfEnergy || __instance == null) return;
            try
            {
                float cap = __instance.ReturnStorageCapacity();
                if (__result < cap) __result = cap;
            }
            catch { }
        }
    }

    /// <summary>士气：每帧把士气浮点值压到最高档，下一帧分类自然升级（移速/经验加成随之生效）</summary>
    [HarmonyPatch(typeof(Morale), "Update")]
    internal static class MoraleUpdatePatch
    {
        private static readonly MethodInfo Setter =
            AccessTools.PropertySetter(typeof(Morale), "CurrentMoraleFloat");

        private static bool _warned;

        private static void Postfix(Morale __instance)
        {
            if (!Flags.MaxMorale || __instance == null) return;
            if (Setter == null)
            {
                if (!_warned)
                {
                    _warned = true;
                    TrainerPlugin.L.LogWarning("[士气] 找不到 CurrentMoraleFloat 的 setter，功能不可用");
                }
                return;
            }
            var props = __instance.Properties;
            if (props == null) return;
            Setter.Invoke(__instance, new object[] { (float)props.MoraleRange.Maximum });
        }
    }

    /// <summary>士气：心情分数直接顶到上限（不同 MoraleStyle 下都能吃到最高档加成）</summary>
    [HarmonyPatch(typeof(Morale), "ReturnMoodScore")]
    internal static class MoraleMoodPatch
    {
        private static void Postfix(Morale __instance, ref int __result)
        {
            if (!Flags.MaxMorale || __instance == null) return;
            var p = __instance.Properties;
            if (p == null) return;
            if (__result < p.MoraleRange.Maximum) __result = p.MoraleRange.Maximum;
        }
    }

    /// <summary>瞬间生产：一次 tick 直接把配方进度顶到完成</summary>
    [HarmonyPatch(typeof(Producer), "Produce")]
    internal static class ProducerProducePatch
    {
        private static void Postfix(QueuedRecipe recipe)
        {
            if (!Flags.InstaProduce || recipe == null) return;
            recipe.Progress = recipe.ProductionTime;
        }
    }

    /// <summary>制作免材料：结算前记下被消耗的原料，结算后作为"产物"塞回生产建筑的出口，漂民会自动搬回仓库</summary>
    [HarmonyPatch(typeof(Producer), "FinishQueuedRecipe")]
    internal static class ProducerFreeMaterialsPatch
    {
        private static void Prefix(Producer __instance, QueuedRecipe queuedRecipe, out System.Collections.Generic.List<Item> __state)
        {
            __state = null;
            if (!Flags.FreeProd || queuedRecipe == null) return;
            var items = queuedRecipe.RecipeItems;
            if (items != null && items.Count > 0) __state = new System.Collections.Generic.List<Item>(items);
        }

        private static void Postfix(Producer __instance, System.Collections.Generic.List<Item> __state)
        {
            if (__state == null || __instance == null) return;
            try
            {
                var pc = Community.PlayerCommunity;
                if (pc == null) return;
                int ok = 0;
                foreach (var it in __state)
                {
                    if (it == null || it.Properties == null) continue;
                    if (pc.SpawnItemToAvailableStorage(it.Properties)) ok++;
                }
                if (ok > 0) TrainerPlugin.L.LogInfo("[免材料] 返还原料 " + ok + " 件到仓库");
            }
            catch (Exception e)
            {
                TrainerPlugin.L.LogWarning("[免材料] 返还原料失败: " + e.Message);
            }
        }
    }

    /// <summary>清除迷雾：把侦查半径放大到全图</summary>
    [HarmonyPatch(typeof(WorldMapFogOfWar), "ScoutArea")]
    internal static class FogScoutPatch
    {
        private static void Prefix(ref float clearRadius)
        {
            if (Flags.RevealMap) clearRadius = 10000000f;
        }
    }

    /// <summary>
    /// 仓储容量 × 10。
    /// 绝对不能去 patch SubInventory.Capacity/AvailableCapacity 的 getter：
    /// CompositionInventory 继承自 SubInventory，它的 Capacity 被放大后"建成度 = 已到料/容量"就变成 1/10，
    /// 建筑视觉会退化成地基残骸（本插件 v1.2 就踩过这个坑）。
    /// 正确做法：只在构造时放大，且只放大 Storage / Liquid。
    /// </summary>
    [HarmonyPatch(typeof(SubInventory), MethodType.Constructor, new Type[] { typeof(SubInventoryType), typeof(int) })]
    internal static class BigStorageCtorPatch
    {
        private static void Prefix(SubInventoryType type, ref int capacity)
        {
            if (!Flags.BigStorage) return;
            if (type != SubInventoryType.Storage && type != SubInventoryType.Liquid) return;
            if (capacity > 0 && capacity < 100000) capacity *= 10;
        }
    }
}
