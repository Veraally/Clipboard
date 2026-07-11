# 技术方案规范

## 技术栈

| 层级 | 技术 | 版本 | 用途 |
|------|------|------|------|
| 桌面框架 | Electron | ^43.x | Windows 桌面应用壳 |
| 构建工具 | electron-vite | ^5.x | main/preload/renderer 统一构建 |
| UI 框架 | React | ^19.x | 渲染进程界面 |
| 状态管理 | Zustand | ^5.x | React 全局状态 |
| 语言 | TypeScript | ^5.7 | 全栈类型安全 |
| 数据库 | better-sqlite3 | ^12.x | 本地 SQLite 存储 |
| 图片处理 | sharp | ^0.33 | 缩略图生成 |
| 开机自启 | auto-launch | ^5.x | 注册表管理 |
| 打包 | electron-builder | ^26.x | NSIS 安装包 |

## 选型理由

### 为什么是 Electron 而不是 Tauri
- 当前环境已安装 Node.js v23.9.0，零额外配置
- npm 生态中剪贴板监听、系统托盘等方案经过大规模生产验证
- HTML/CSS 实现卡片式 UI 最为灵活高效
- 社区资料丰富，后续维护成本低

### 为什么是 better-sqlite3 而不是 sql.js
- better-sqlite3 是同步 API，主进程中性能最优
- 原生 C++ 模块，查询速度更快
- sql.js 作为备选（纯 WASM，无需编译），当 better-sqlite3 编译失败时启用

### 为什么是 sharp 而不是 canvas
- sharp 是 C++ 原生模块，图片缩放速度极快
- 内存占用低，适合批量缩略图生成

## 构建配置

### package.json scripts
```json
{
  "dev": "electron-vite dev",
  "build": "electron-vite build",
  "preview": "electron-vite preview",
  "postinstall": "electron-builder install-app-deps",
  "pack": "npm run build && electron-builder --win"
}
```

### TypeScript 配置
- 主进程：`tsconfig.json` → target ES2022, module ESNext
- 渲染进程：`tsconfig.json` → 继承 Vite + React 默认配置
- 启用 strict 模式

## 进程架构

```
┌──────────────────────────────────────────┐
│              主进程 (Main)                 │
│  - 窗口管理 (BrowserWindow)               │
│  - 系统托盘 (Tray)                        │
│  - 全局快捷键 (globalShortcut)             │
│  - 剪贴板轮询 (setInterval 300ms)          │
│  - SQLite 数据库 (better-sqlite3)         │
│  - 图片文件管理 (sharp)                    │
│  - 自动清理调度 (setInterval)              │
│  - IPC 处理 (ipcMain.handle)              │
└──────────────┬───────────────────────────┘
               │ IPC (contextBridge)
┌──────────────┴───────────────────────────┐
│           预加载脚本 (Preload)              │
│  - 暴露安全 API (clipboard, settings,     │
│    window 操作)                          │
└──────────────┬───────────────────────────┘
               │ window.electronAPI
┌──────────────┴───────────────────────────┐
│           渲染进程 (Renderer)              │
│  - React 应用                            │
│  - 卡片列表 + 搜索 + 设置 UI               │
│  - Zustand 状态管理                      │
│  - 通过 electronAPI 调用主进程功能         │
└──────────────────────────────────────────┘
```

## IPC 通信设计

所有主进程能力通过 `contextBridge` 暴露，渲染进程无法直接访问 Node.js API。

### 通道列表

| 通道名 | 方向 | 用途 |
|--------|------|------|
| `clipboard:getList` | 渲染→主 | 分页获取历史列表 |
| `clipboard:copyToClip` | 渲染→主 | 将指定条目写回剪贴板 |
| `clipboard:delete` | 渲染→主 | 删除单条记录 |
| `clipboard:deleteAll` | 渲染→主 | 清空所有记录 |
| `clipboard:pin` | 渲染→主 | 切换置顶状态 |
| `clipboard:getImage` | 渲染→主 | 获取图片 base64 |
| `settings:getAll` | 渲染→主 | 读取全部设置 |
| `settings:update` | 渲染→主 | 更新单项设置 |
| `window:minimize` | 渲染→主 | 最小化窗口 |
| `window:hide` | 渲染→主 | 隐藏到托盘 |
| `clipboard:newItem` | 主→渲染 | 推送新记录通知 |
| `clipboard:itemsDeleted` | 主→渲染 | 推送清理通知 |

## 数据流

```
用户按 Ctrl+C 复制
       │
       ▼
剪贴板内容变更
       │
       ▼
clipboard-poller 检测到变化 (300ms 轮询)
       │
       ├── 文字 → hash 去重 → store.insert({type:'text', content})
       │
       └── 图片 → hash 去重 → image-store.save(pngBuffer)
                  → sharp.thumbnail() → store.insert({type:'image', ...paths})
       │
       ▼
store.insert() 写入 SQLite
       │
       ▼
触发清理检查 (5秒冷却)
       │
       ▼
通过 IPC 推送 clipboard:newItem → 渲染进程实时更新 UI
```
