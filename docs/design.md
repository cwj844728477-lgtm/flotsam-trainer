# 《浮游世界》修改器技术方案

## 实现

- **入口与控制**：`TrainerPlugin` 由 BepInEx 6 Unity Mono 加载；`Plugin.cs` 管理中文面板、配置和热键；`Patches.cs` 用 Harmony 挂接单机玩法方法。默认值为关，运行时直接读开关状态。
- **切在玩法判定处**：饥饿、口渴和污染拦截增长，研究点拦截扣除；电网同时处理供电请求和存储用电量，避免只改显示值；士气同时处理当前值与每次重算的心情分数。
- **建造与生产**：免费建造使用 `BuildingDevTools.AutoSpawnResources`，不使用 `InstantBuild`，也不清空 `RequiredResources`，以保留正常施工、外观和读档需要的容量。瞬间生产推进配方进度；免材料在结算前记下原料，结算后将物品返还到有空位的仓库，不塞进生产出口。源码中关于 `InstantBuild` 和返料出口的旧注释不代表 v1.4.0 的实际行为，以函数体为准。
- **迷雾与容量**：清雾在开启时主动触发。F11 只在构造时调整 `Storage` / `Liquid` 的容量，不修改与施工进度共享的 `Capacity` getter，也不触碰 `Composition`。已有实例不会原地缩容，关闭或卸载前应确认物品没有超过原容量。

## 本地构建（Windows）

需要 Python 3、自己安装的 Flotsam（Mono）、游戏目录中的 BepInEx 6，以及 NuGet 的 [`Microsoft.Net.Compilers.Toolset` 5.9.0](https://www.nuget.org/packages/Microsoft.Net.Compilers.Toolset/5.9.0)（解压后使用 `tasks/net472/csc.exe`）。在仓库根目录运行：

```powershell
python build.py "D:\Games\Flotsam" "D:\Tools\Roslyn\tasks\net472\csc.exe"
```

生成 `dist/BepInEx/plugins/HermesFlotsamTrainer.dll`。构建只读取游戏与加载器的程序集，不会写入游戏目录；发布包使用此前交付的 v1.4.0 DLL，不要求本地重编译结果的文件哈希相同。

## 验证边界

历史运行日志确认 v1.4.0 被加载，记录了 12 处挂钩及存档内饥渴／士气等状态。日志不是逐项功能回归；跨版本、扩容后关闭功能的读档，以及与第三方插件并用，仍应先在备份存档验证。
