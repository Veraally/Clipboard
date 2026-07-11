# 架构设计

## 概述

本应用基于 Electron 三进程架构，主进程负责系统级操作和数据处理，渲染进程负责 UI 展示，预加载脚本作为二者之间的安全桥梁。

---

## 进程模型

```
┌─────────────────────────────────────────────────────┐
│                    主进程 (Main)                      │
│                                                     │
│  ┌──────────────┐  ┌──────────────┐  ┌───────────┐ │
│  │ BrowserWindow│  │    Tray      │  │ Shortcut  │ │
│  │   (窗口管理)  │  │  (系统托盘)   │  │ (Alt+V)   │ │
│  └──────────────┘  └──────────────┘  └───────────┘ │
│                                                     │
│  ┌──────────────┐  ┌──────────────┐  ┌───────────┐ │
│  │ Poller       │  │   Store      │  │  Cleaner  │ │
│  │ (剪贴板轮询)  │  │  (SQLite)    │  │ (自动清理) │ │
│  └──────────────┘  └──────────────┘  └───────────┘ │
│                                                     │
│  ┌──────────────┐  ┌──────────────┐                 │
│  │ ImageStore   │  │ AutoLaunch   │                 │
│  │ (图片文件管理)│  │ (开机自启)    │                │
│  └──────────────┘  └──────────────┘                 │
│                                                     │
│  ┌─────────────────────────────────────────────┐    │
│  │              IPC Handlers                    │    │
│  │  (处理渲染进程发来的请求，调用各模块)         │    │
│  └─────────────────────────────────────────────┘    │
└───────────────────────┬─────────────────────────────┘
                        │
                   contextBridge
                        │
┌───────────────────────┴─────────────────────────────┐
│                 预加载脚本 (Preload)                  │
│                                                     │
│  window.electronAPI = {                             │
│    clipboard: { getList, copyToClip, delete, pin }, │
│    settings:  { getAll, update },                   │
│    window:    { minimize, hide },                   │
│    onNewItem: (callback) => { ... },                │
│  }                                                  │
└───────────────────────┬─────────────────────────────┘
                        │
                   window.electronAPI
                        │
┌───────────────────────┴─────────────────────────────┐
│                 渲染进程 (Renderer)                   │
│                                                     │
│  ┌─────────────────────────────────────────────┐   │
│  │                  App.tsx                      │   │
│  │  ┌──────────┐ ┌──────────┐ ┌─────────────┐ │   │
│  │  │TitleBar  │ │SearchBar │ │SettingsBtn  │ │   │
│  │  └──────────┘ └──────────┘ └─────────────┘ │   │
│  │  ┌──────────────────────────────────────┐  │   │
│  │  │            ClipList                   │  │   │
│  │  │  ┌────────────────────────────────┐  │  │   │
│  │  │  │  ClipCard (×N, 虚拟滚动)        │  │  │   │
│  │  │  │  ├─ TextPreview (文字卡片)      │  │  │   │
│  │  │  │  └─ ImageThumbnail (图片卡片)   │  │  │   │
│  │  │  └────────────────────────────────┘  │  │   │
│  │  └──────────────────────────────────────┘  │   │
│  │  ┌──────────┐  ┌──────────────────────┐    │   │
│  │  │  Toast   │  │  ImageViewer (弹窗)  │    │   │
│  │  └──────────┘  └──────────────────────┘    │   │
│  │  ┌──────────────────────────────────────┐  │   │
│  │  │  SettingsPanel (侧边滑出)            │  │   │
│  │  └──────────────────────────────────────┘  │   │
│  └─────────────────────────────────────────────┘   │
│                                                     │
│  ┌─────────────────────────────────────────────┐   │
│  │              Zustand Store                    │   │
│  │  clipStore: { items, search, settings, ... } │   │
│  └─────────────────────────────────────────────┘   │
└─────────────────────────────────────────────────────┘
```

---

## 目录结构

```
src/
├── main/                         # 主进程
│   ├── index.ts                  # 入口：创建窗口、注册 IPC、初始化各模块
│   ├── clipboard-poller.ts       # 剪贴板轮询（300ms 间隔）
│   ├── tray-manager.ts           # 系统托盘
│   ├── global-shortcut.ts        # 快捷键 Alt+V
│   ├── auto-launch.ts            # 开机自启
│   ├── ipc-handlers.ts           # IPC 请求处理
│   ├── store.ts                  # SQLite 数据库封装
│   ├── image-store.ts            # 图片文件存储
│   ├── cleaner.ts                # 自动清理调度
│   └── migrations/
│       └── 001_init.sql          # 建表 SQL
│
├── preload/
│   └── index.ts                  # contextBridge API 暴露
│
├── renderer/                     # 渲染进程 (React)
│   ├── index.html                # HTML 入口
│   ├── main.tsx                  # React 挂载
│   ├── App.tsx                   # 根组件
│   ├── components/
│   │   ├── ClipCard.tsx          # 内容卡片
│   │   ├── ClipList.tsx          # 卡片列表
│   │   ├── ImageViewer.tsx       # 图片查看器
│   │   ├── SearchBar.tsx         # 搜索栏
│   │   ├── SettingsPanel.tsx     # 设置面板
│   │   ├── TitleBar.tsx          # 自定义标题栏
│   │   └── Toast.tsx             # 提示组件
│   ├── hooks/
│   │   ├── useClipboard.ts       # 剪贴板数据 hook
│   │   ├── useDebounce.ts        # 防抖 hook
│   │   └── useSettings.ts        # 设置 hook
│   ├── store/
│   │   └── clipStore.ts          # Zustand store
│   └── styles/
│       └── global.css            # 全局样式 + CSS 变量
│
└── shared/                       # 主进程/渲染进程共享
    ├── types.ts                  # TypeScript 类型
    ├── ipc-channels.ts           # IPC 通道常量
    └── constants.ts              # 默认设置值
```

---

## 数据存储

### 数据库（SQLite）

文件位置：`%APPDATA%/clipboard-history/data.db`

#### clips 表

| 列名 | 类型 | 说明 |
|------|------|------|
| id | TEXT PK | UUID v4 |
| type | TEXT | 'text' 或 'image' |
| content | TEXT | 文字内容（图片为 NULL） |
| content_hash | TEXT | SHA-256 前 16 字节 hex |
| image_path | TEXT | 原始图片相对路径 |
| thumb_path | TEXT | 缩略图相对路径 |
| source_app | TEXT | 来源窗口标题 |
| char_count | INTEGER | 字符数 |
| is_pinned | INTEGER | 0/1 |
| created_at | INTEGER | Unix 毫秒时间戳 |
| last_used_at | INTEGER | 上次粘贴时间 |

#### settings 表

| 列名 | 类型 | 说明 |
|------|------|------|
| key | TEXT PK | 设置项名 |
| value | TEXT | 设置值 |

### 图片文件

```
%APPDATA%/clipboard-history/
├── data.db
├── images/           # 原始图片
│   └── {uuid}.png
└── thumbnails/       # 缩略图（200px 宽）
    └── {uuid}.png
```

---

## 启动流程

```
应用启动
    │
    ├── 解析命令行参数（--hidden）
    ├── 初始化数据库（store.init）
    ├── 运行首次清理（cleaner.run）
    ├── 注册全局快捷键（global-shortcut.register）
    ├── 创建系统托盘（tray-manager.create）
    ├── 启动剪贴板轮询（clipboard-poller.start）
    ├── 注册 IPC 处理器（ipc-handlers.register）
    ├── 创建 BrowserWindow
    │   ├── 加载渲染进程页面
    │   ├── 如果 --hidden → 不显示窗口
    │   └── 否则 → 显示窗口
    └── 启动清理定时器（每小时检查一次）
```

---

## 安全模型

- 渲染进程**不直接**访问 Node.js API（`nodeIntegration: false`）
- 渲染进程**不直接**访问剪贴板（由主进程代理读写）
- 所有主进程能力通过 `contextBridge` 白名单暴露
- 不加载远程内容（所有资源本地打包）
- 不引入 `remote` 模块（Electron 安全最佳实践）
