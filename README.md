# 浮游世界修改器（Flotsam Trainer）

《浮游世界》（Flotsam）的非官方 Windows 单机修改器，使用 BepInEx 6（Unity Mono）。没有独立启动器，直接在游戏里按热键。

## 安装与使用

1. 备份游戏存档，退出游戏。从 [BepInEx 官方文档](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_mono.html) 安装适用于 Windows Unity Mono 的 BepInEx 6，启动游戏一次确认加载器正常，然后退出。
2. 在 [Releases](../../releases) 下载 `Flotsam-Trainer-v1.4.0.zip`，将 ZIP 内的 `BepInEx` 目录合并到 `Flotsam.exe` 所在目录。只需放入 `BepInEx/plugins/HermesFlotsamTrainer.dll`，不覆盖加载器或其他插件。
3. 启动游戏。**F12** 打开中文热键面板，**Home** 关闭全部开关。开关和热键记录在 `BepInEx/config/cn.hermes.flotsam.trainer.cfg`，下次启动会沿用。卸载前先关功能并检查存档，退出游戏后再移除插件 DLL。

| 按键 | 功能 | 按键 | 功能 |
| --- | --- | --- | --- |
| F1 | 阻止饥饿增长 | F7 | 士气锁满 |
| F2 | 阻止口渴增长 | F8 | 瞬间生产 |
| F3 | 阻止污染增长 | F9 | 生产结束后向有空位的仓库返还材料 |
| F4 | 消耗研究点时不扣点 | F10 | 清除地图迷雾 |
| F5 | 放置建筑时补齐建材，保留施工流程 | F11 | 创建仓储／液体库存时容量 ×10 |
| F6 | 无限能量、船只不耗燃料 | | |

## 兼容性与存档

- 原版成品在 **Epic Windows 版、Unity 6000.3.28f1、BepInEx 6.0.0** 下有加载记录及游戏内状态日志。未验证其他发行渠道、新版游戏、其他插件组合或每项热键在所有存档上的表现。
- **Home 不是撤销。** 已揭开的地图、已产生的物品，以及已经创建的扩容库存不会立即恢复。尤其是 F11：若库存超过原容量，关闭扩容或卸载后再读档可能失败；先清到原容量或恢复备份。建议使用独立存档测试。
- 本项目不附游戏本体、原版程序集、反编译文件、BepInEx 或用户存档。

## 源码与方案

见 [技术方案与构建说明](docs/design.md)。
