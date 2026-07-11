# Clipboard — 剪贴板历史管理器

纯离线 Windows 剪贴板效率工具。后台自动记录文字与图片，支持历史回溯、全文检索、置顶管理，全局热键一键唤起，系统托盘常驻。

> 🛡️ **100% 离线** — 所有数据仅存于本地，不上传任何服务器，不请求任何网络权限。

---

## ✨ 功能

- 📋 **自动捕获** — 后台监听系统剪贴板，文字 + 图片自动入库
- 🔍 **全文检索** — 输入关键词即时筛选历史记录
- 📌 **置顶收藏** — 重要内容固定顶部，不受过期清理影响
- 🗑️ **过期清理** — 支持 1/3/5 天保留策略 + 数量上限，置顶端豁免
- ⌨️ **Alt+V 全局热键** — 一键呼出 / 隐藏，不打断工作流
- 📷 **图片缩略图** — 自动生成 200px 缩略图，FIFO 内存缓存加速渲染
- 🪟 **毛玻璃 UI** — Win11 原生亚克力圆角，Win10 自动降级兼容

---

## 🚀 快速开始

### 方式一：直接下载 EXE（推荐）

从 [Releases](https://github.com/Veraally/Clipboard/releases) 下载 `ClipboardHistory.exe`，双击运行即可。

> 首次启动可能被 Windows Defender 提示，点击「更多信息 → 仍要运行」即可。

### 方式二：从源码编译

**环境要求：**
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- Windows 10/11（系统自带 WebView2 Runtime）

```bash
# 1. 克隆仓库
git clone https://github.com/Veraally/Clipboard.git
cd Clipboard

# 2. 编译
dotnet build src/ClipboardHistory.csproj -c Release

# 3. 运行
dotnet run --project src/ClipboardHistory.csproj
```

**打包为独立 EXE：**
```bash
dotnet publish src/ClipboardHistory.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
# EXE 输出到 src/bin/Release/net8.0-windows/win-x64/publish/
```

---

## 🏗️ 项目结构

```
Clipboard/
├── src/
│   ├── MainForm.cs                  # 主窗口 — WebView2 初始化 / DWM 毛玻璃 / 窗口交互
│   ├── Program.cs                   # 应用入口
│   ├── ClipboardHistory.csproj      # .NET 8 项目文件
│   ├── Models/
│   │   └── ClipItem.cs              # 数据模型
│   ├── Services/
│   │   ├── ClipboardService.cs      # 剪贴板轮询 + 三层哈希去重 + 互斥锁
│   │   ├── DatabaseService.cs       # SQLite CRUD + 事务 + 参数化 SQL
│   │   ├── ThumbnailCache.cs        # FIFO 缩略图内存缓存
│   │   ├── TrayManager.cs           # 系统托盘图标 + 右键菜单
│   │   ├── HotkeyManager.cs         # 全局快捷键注册
│   │   └── AutoStart.cs             # 注册表开机自启
│   └── wwwroot/
│       └── index.html               # 前端 UI（卡片列表 / 搜索 / 设置）
├── docs/                            # 项目文档
└── README.md
```

---

## 🔧 技术栈

| 层级 | 技术 |
|------|------|
| 框架 | .NET 8 + WinForms |
| UI 渲染 | WebView2（HTML/CSS/JS 内嵌） |
| 数据库 | SQLite（Microsoft.Data.Sqlite） |
| JSON | Newtonsoft.Json |
| 窗口特效 | DWM API（Win11 亚克力）+ SetWindowRgn（Win10 降级） |
| 并发控制 | `lock` 互斥锁 |
| 缓存 | FIFO 内存缓存（上限 50 张缩略图） |

---

## 📦 数据存储

所有数据位于 `%APPDATA%/ClipboardHistory/`：

```
ClipboardHistory/
├── data.db           # SQLite 数据库（clips + settings 双表）
├── images/           # 原始图片（PNG 格式）
├── thumbnails/       # 缩略图（200px，PNG 格式）
└── debug.log         # 异常日志
```

---

## 📄 开源协议

MIT License
