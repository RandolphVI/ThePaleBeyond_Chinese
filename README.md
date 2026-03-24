# The Pale Beyond 简体中文汉化补丁

为 Steam 游戏 **《The Pale Beyond》** 提供简体中文翻译。

## 安装方法

1. 在 [Releases](../../releases) 页面下载最新版本的 `ThePaleBeyond_Chinese_V1.0.zip`
2. 将压缩包**解压到游戏安装目录**（覆盖同名文件）
   - 默认路径：`Steam\steamapps\common\The Pale Beyond\`
3. 启动游戏，即可看到中文界面和对话

> **提示**：可在 Steam 中右键游戏 → 管理 → 浏览本地文件，快速打开游戏目录。

## 卸载方法

在 Steam 中右键游戏 → 属性 → 已安装文件 → **验证游戏文件完整性**。Steam 会自动还原所有被修改的文件。

## 翻译内容

- 游戏全部对话和叙事文本（约 25,000+ 条）
- 主菜单、设置、难度选择等 UI 文本
- 角色名保留英文原名（Hunt, Templeton, Nutlee 等）
- 船名等专有名词保留英文（Temperance, Viscount 等）

## 系统要求

- Windows 10 / 11（依赖系统自带的微软雅黑字体渲染中文）
- Steam 版 The Pale Beyond

## 技术实现

- 使用 [BepInEx 5](https://github.com/BepInEx/BepInEx) + Harmony 进行运行时 UI 文本替换
- 使用 [UnityPy](https://github.com/K0lb3/UnityPy) 直接修改 Ink 叙事脚本和 UI 资源
- 翻译由 DeepSeek API 完成，经人工校对

## 已知问题

- 部分变量插值文本可能出现少量英文残留（如角色名前的单字母）
- Linux / Steam Deck 暂不支持（缺少中文系统字体）

## 许可证

MIT License - 详见 [LICENSE](LICENSE)

## 致谢

- [BepInEx](https://github.com/BepInEx/BepInEx) - Unity 游戏模组框架
- [UnityPy](https://github.com/K0lb3/UnityPy) - Unity 资源提取与修改工具
- [DeepSeek](https://www.deepseek.com/) - AI 翻译服务
- [Bellular Studios / Saltstone Studios](https://store.steampowered.com/app/1266030/The_Pale_Beyond/) - 游戏开发商
