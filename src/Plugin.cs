using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.Mono;
using BepInEx.Unity.Mono.Configuration;
using HarmonyLib;
using UnityEngine;

namespace HermesFlotsamTrainer
{
    /// <summary>所有开关的运行时状态（Harmony 补丁里直接读，避免每帧查配置）</summary>
    internal static class Flags
    {
        internal static bool NoHunger;
        internal static bool NoThirst;
        internal static bool NoPollution;
        internal static bool InfResearch;
        internal static bool FreeBuild;
        internal static bool InfEnergy;
        internal static bool MaxMorale;
        internal static bool InstaProduce;
        internal static bool FreeProd;
        internal static bool RevealMap;
        internal static bool BigStorage;

        internal static bool AnyOn()
        {
            return NoHunger || NoThirst || NoPollution || InfResearch || FreeBuild || InfEnergy
                   || MaxMorale || InstaProduce || FreeProd || RevealMap || BigStorage;
        }
    }

    [BepInPlugin(Guid, "Hermes Flotsam Trainer", "1.4.0")]
    public class TrainerPlugin : BaseUnityPlugin
    {
        public const string Guid = "cn.hermes.flotsam.trainer";
        internal static TrainerPlugin Inst;
        internal static ManualLogSource L;

        private class Cheat
        {
            internal string Label;
            internal string Desc;
            internal ConfigEntry<KeyboardShortcut> Key;
            internal ConfigEntry<bool> On;
            internal Action<bool> Apply;
        }

        private readonly List<Cheat> _cheats = new List<Cheat>();
        private ConfigEntry<KeyboardShortcut> _hkAllOff;
        private ConfigEntry<KeyboardShortcut> _hkHelp;

        private string _toast = "";
        private float _toastUntil;
        private bool _showHelp;
        private Font _font;

        private void Awake()
        {
            Inst = this;
            L = Logger;

            _hkAllOff = Config.Bind("热键", "一键全关", new KeyboardShortcut(KeyCode.Home), "关闭所有修改功能");
            _hkHelp = Config.Bind("热键", "帮助面板", new KeyboardShortcut(KeyCode.F12), "显示 / 隐藏热键列表");

            Add("不饥饿", KeyCode.F1, "饥饿值不再增长，漂民永远不会饿死", v => Flags.NoHunger = v);
            Add("不口渴", KeyCode.F2, "口渴值不再增长，漂民永远不会渴死", v => Flags.NoThirst = v);
            Add("无污染", KeyCode.F3, "污染值不再增长，不会得病", v => Flags.NoPollution = v);
            Add("无限研究点", KeyCode.F4, "研究花费永不减少", v => Flags.InfResearch = v);
            Add("免费建造", KeyCode.F5, "放置建筑自动刷出所需材料（施工流程正常，贴图正常）", v => { Flags.FreeBuild = v; SetFreeBuildModes(v); });
            Add("无限能量", KeyCode.F6, "电网恒满、恒有电，顺带船只不耗油", v => { Flags.InfEnergy = v; SetFreeMovement(v); });
            Add("士气锁满", KeyCode.F7, "所有漂民士气锁在最高档（移速/经验加成）", v => Flags.MaxMorale = v);
            Add("瞬间生产", KeyCode.F8, "生产建筑配方瞬间完成", v => Flags.InstaProduce = v);
            Add("制作免材料", KeyCode.F9, "生产配方结算后把原料退回仓库", v => Flags.FreeProd = v);
            Add("清除迷雾", KeyCode.F10, "按一下立刻揭示全图迷雾", v => { Flags.RevealMap = v; if (v) RevealAllFog(); });
            Add("存储容量×10", KeyCode.F11, "所有仓储容量放大 10 倍", v => Flags.BigStorage = v);

            ApplyPatches();

            Logger.LogInfo("Hermes 浮游世界修改器已加载：F1~F11 开关，F12 帮助，Home 全关");
            Toast("Hermes 修改器已就绪：F12 查看热键");
        }

        /// <summary>
        /// 免费建造：用游戏自带的 AutoSpawnResources（放置时把材料刷进仓库），
        /// 保持正常施工流程 —— 不走 InstantBuild，避免建筑跳过视觉初始化出现"没贴图"的样子。
        /// </summary>
        private static void SetFreeBuildModes(bool on)
        {
            try
            {
                BuildingDevTools.InstantBuild = false;      // 永不使用：会跳过施工视觉流程
                BuildingDevTools.AutoSpawnResources = on;
                var pc = Community.PlayerCommunity;
                if (pc != null) pc.UpdateBuildables();
            }
            catch (Exception e) { L.LogWarning("免费建造设置失败: " + e.Message); }
        }

        /// <summary>船只自由移动（不烧燃料），转成静态属性写入</summary>
        private static void SetFreeMovement(bool on)
        {
            try
            {
                var prop = typeof(EnergyDevTools).GetProperty("FreeMovement", BindingFlags.Public | BindingFlags.Static);
                var setter = prop == null ? null : prop.GetSetMethod(true);
                if (setter != null) setter.Invoke(null, new object[] { on });
            }
            catch (Exception e) { L.LogWarning("FreeMovement 设置失败: " + e.Message); }
        }

        /// <summary>立刻把全图迷雾侦察掉（对每块迷雾都按世界坐标放大半径扫一遍）</summary>
        private void RevealAllFog()
        {
            try
            {
                var all = Resources.FindObjectsOfTypeAll<WorldMapFogOfWar>();
                int n = 0;
                foreach (var fog in all)
                {
                    if (fog == null) continue;
                    var b = fog.Bounds;
                    WorldMapFogOfWar.ScoutArea(new Vector3(b.center.x, 0f, b.center.y), 100000f);
                    n++;
                }
                L.LogInfo("[迷雾] 已扫描 " + n + " 个迷雾区域");
            }
            catch (Exception e)
            {
                L.LogWarning("[迷雾] 清除失败: " + e.Message);
            }
        }

        private void ApplyPatches()
        {
            try
            {
                var harmony = new Harmony(Guid);
                harmony.PatchAll(typeof(TrainerPlugin).Assembly);
                var patched = harmony.GetPatchedMethods().ToList();
                Logger.LogInfo(string.Format("[Harmony] 成功挂钩 {0} 个游戏方法：", patched.Count));
                foreach (var m in patched)
                {
                    Logger.LogInfo("[Harmony]   " + m.DeclaringType.FullName + "." + m.Name);
                }
            }
            catch (Exception e)
            {
                Logger.LogError("[Harmony] 挂钩失败: " + e);
            }
        }

        private void Add(string label, KeyCode def, string desc, Action<bool> apply)
        {
            var key = Config.Bind("热键", label, new KeyboardShortcut(def), desc);
            var on = Config.Bind("开关", label, false, desc + "（进游戏后按热键切换，状态自动保存）");
            _cheats.Add(new Cheat { Label = label, Desc = desc, Key = key, On = on, Apply = apply });
            try { apply(on.Value); } catch { }
        }

        private void Update()
        {
            for (int i = 0; i < _cheats.Count; i++)
            {
                var c = _cheats[i];
                try
                {
                    if (c.Key.Value.IsDown()) Set(c, !c.On.Value);
                }
                catch (Exception e)
                {
                    Logger.LogWarning("热键读取异常: " + e.Message);
                }
            }

            if (_hkAllOff.Value.IsDown())
            {
                for (int i = 0; i < _cheats.Count; i++) Set(_cheats[i], false);
                Toast("已关闭全部修改功能");
            }

            if (_hkHelp.Value.IsDown()) _showHelp = !_showHelp;

            if (Flags.AnyOn() && Time.frameCount % 900 == 0) DumpState();
        }

        private void Set(Cheat c, bool value)
        {
            c.On.Value = value;
            try { c.Apply(value); }
            catch (Exception e) { Logger.LogError("切换失败 " + c.Label + ": " + e); }
            Logger.LogInfo((value ? "[开] " : "[关] ") + c.Label);
            Toast((value ? "● " : "○ ") + c.Label + "：" + (value ? "已开启" : "已关闭"));
        }

        /// <summary>给排查用：把关键数值打到 BepInEx 日志里</summary>
        private void DumpState()
        {
            try
            {
                var pc = Community.PlayerCommunity;
                if (pc == null) return;
                string s = "[状态] 研究点=" + (pc.Research != null ? pc.Research.ResearchPoints.ToString() : "-");
                if (pc.Agents != null && pc.Agents.Count > 0)
                {
                    var a = pc.Agents[0];
                    if (a != null)
                    {
                        s += " 饥饿=" + a.Vitals.ReturnVitalAmount(VitalType.Hunger) + "/" + a.Vitals.ReturnVitalLimit(VitalType.Hunger);
                        s += " 口渴=" + a.Vitals.ReturnVitalAmount(VitalType.Thirst) + "/" + a.Vitals.ReturnVitalLimit(VitalType.Thirst);
                        if (a.Morale != null) s += " 士气=" + a.Morale.CurrentMorale;
                    }
                    s += " 漂民数=" + pc.Agents.Count;
                }
                Logger.LogInfo(s);
            }
            catch (Exception e)
            {
                Logger.LogWarning("[状态] 读取失败: " + e.Message);
            }
        }

        private void Toast(string text)
        {
            _toast = text;
            _toastUntil = Time.unscaledTime + 2.2f;
        }

        private void OnGUI()
        {
            try
            {
                if (_font == null)
                {
                    _font = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "Arial" }, 16);
                }
                if (_font != null && GUI.skin.font != _font) GUI.skin.font = _font;

                if (!string.IsNullOrEmpty(_toast) && Time.unscaledTime < _toastUntil)
                {
                    var style = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 20,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = new Color(1f, 0.85f, 0.3f) }
                    };
                    var rect = new Rect(0f, Screen.height * 0.12f, Screen.width, 32f);
                    var shadow = new GUIStyle(style);
                    shadow.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
                    GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), _toast, shadow);
                    GUI.Label(rect, _toast, style);
                }

                if (_showHelp)
                {
                    float w = 430f, lineH = 22f;
                    float h = 40f + _cheats.Count * lineH + 26f;
                    var panel = new Rect(30f, 90f, w, h);
                    GUI.color = new Color(0f, 0f, 0f, 0.78f);
                    GUI.DrawTexture(panel, Texture2D.whiteTexture);
                    GUI.color = Color.white;
                    var title = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
                    title.normal.textColor = new Color(1f, 0.85f, 0.3f);
                    GUI.Label(new Rect(panel.x + 12f, panel.y + 8f, w - 24f, lineH), "Hermes 浮游世界修改器  (F12 隐藏)", title);
                    var item = new GUIStyle(GUI.skin.label) { fontSize = 14 };
                    for (int i = 0; i < _cheats.Count; i++)
                    {
                        var c = _cheats[i];
                        string key = c.Key.Value.Serialize();
                        item.normal.textColor = c.On.Value ? new Color(0.45f, 1f, 0.45f) : new Color(0.85f, 0.85f, 0.85f);
                        GUI.Label(new Rect(panel.x + 14f, panel.y + 32f + i * lineH, w - 28f, lineH),
                            string.Format("{0,-20} {1}  {2}", key, c.Label, c.On.Value ? "开" : "关"), item);
                    }
                    var foot = new GUIStyle(GUI.skin.label) { fontSize = 13 };
                    foot.normal.textColor = new Color(0.7f, 0.7f, 0.7f);
                    GUI.Label(new Rect(panel.x + 14f, panel.y + h - 26f, w - 28f, lineH),
                        "Home = 一键全关      热键可在 BepInEx/config/" + Guid + ".cfg 里改", foot);
                }
            }
            catch
            {
                // 画面绘制绝不能把游戏带崩
            }
        }
    }
}
