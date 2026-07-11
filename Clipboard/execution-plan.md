# 分步执行计划

## 总览

| 步骤 | 名称 | 产出 | 依赖 |
|------|------|------|------|
| 〇 | 项目基础设施 | docs/ + dev-log/ + CLAUDE.md | 无 |
| 一 | 项目骨架搭建 | Electron + React + TS 可运行 | 〇 |
| 二 | 数据层 | SQLite CRUD + 图片存储 + 清理器 | 一 |
| 三 | 剪贴板监听 | 文字/图片自动捕获 | 二 |
| 四 | 系统集成 | 托盘 + 快捷键 + 自启 | 一 |
| 五 | UI 核心 | 卡片列表/搜索/操作/设置 | 二、三、四 |
| 六 | UI 美化 | 主题/动画 | 五 |
| 七 | 打包测试 | .exe 安装包 | 六 |
| 八 | 最终打磨 | 错误处理/引导/文档 | 七 |

---

## 第〇步：项目基础设施

**目标**：建立文档和日志体系，让项目有章可循。

**输入**：空项目目录

**产出**：
- `docs/requirements.md` — 产品需求规格
- `docs/tech-spec.md` — 技术方案规范
- `docs/design-spec.md` — UI 设计规范
- `docs/execution-plan.md` — 本文件
- `docs/architecture.md` — 架构设计
- `dev-log/2026-07-10.md` — 首日开发日志
- `CLAUDE.md` — AI 助手指引

**验证**：所有文件可正常打开，内容完整无占位符。

---

## 第一步：项目骨架搭建

**目标**：Electron + React + TypeScript 工程可运行，窗口能弹出。

**输入**：已初始化的项目目录

**具体操作**：
1. `npm init` 初始化 package.json
2. 安装依赖：electron, electron-vite, react, react-dom, typescript, zustand, uuid
3. 安装开发依赖：@types/react, @types/react-dom, @vitejs/plugin-react
4. 创建 electron-vite 配置（electron.vite.config.ts）
5. 创建 tsconfig 配置（主进程 + 渲染进程）
6. 创建主进程入口 `src/main/index.ts`（创建空 BrowserWindow）
7. 创建预加载脚本 `src/preload/index.ts`
8. 创建渲染进程入口 `src/renderer/index.html` + `main.tsx` + `App.tsx`
9. 配置 `package.json` 的 main 字段和 scripts

**产出**：约 8 个配置文件 + 源文件

**验证**：
- `npm run dev` 启动成功
- 弹出一个 420×680 的窗口
- 窗口中显示 React 渲染的页面

---

## 第二步：数据层

**目标**：SQLite 数据库正常读写，图片存储和清理逻辑可用。

**输入**：可运行的 Electron 项目

**具体操作**：
1. 安装 better-sqlite3, sharp 及其类型定义
2. 创建 `src/main/migrations/001_init.sql`（建表 SQL）
3. 实现 `src/main/store.ts`（数据库初始化 + CRUD 方法）
4. 实现 `src/main/image-store.ts`（图片保存 + 缩略图生成 + 文件清理）
5. 实现 `src/main/cleaner.ts`（过期清理 + 超量清理）
6. 创建 `src/shared/types.ts`（共享类型定义）
7. 编写模拟数据插入测试

**产出**：约 6 个源文件

**验证**：
- 调用 store.insert() 写入文字记录 → 数据库中有对应行
- 调用 image-store.save() 保存图片 → images/ 和 thumbnails/ 下有对应文件
- 调用 cleaner 清理过期数据 → 过期记录被删除，图片文件同步清除
- 置顶记录不受清理影响

---

## 第三步：剪贴板监听

**目标**：复制文字或图片后，自动捕获并存入数据库。

**输入**：数据层已完成

**具体操作**：
1. 实现 `src/main/clipboard-poller.ts`
   - 300ms 定时器轮询
   - 文字/图片检测与 hash 去重
   - 2 秒时间窗口去重
2. 在 `src/main/index.ts` 中启动轮询器
3. 实现 IPC 推送：新记录到达时通知渲染进程

**产出**：约 2 个源文件（修改 index.ts + 新建 poller）

**验证**：
- 随便复制一段文字 → 数据库 clilps 表出现新记录
- 截屏或复制网页图片 → 数据库出现图片记录，images/ 下出现文件
- 1 秒内重复复制相同内容 → 不产生重复记录
- 3 秒后复制相同内容 → 产生新记录

---

## 第四步：系统集成

**目标**：软件的行为像一个真正的 Windows 常驻工具。

**输入**：项目骨架完成

**具体操作**：
1. 实现 `src/main/tray-manager.ts`
   - 托盘图标 + 右键菜单（显示窗口/设置/退出）
   - 左键点击切换窗口显示/隐藏
   - 窗口关闭时隐藏到托盘
2. 实现 `src/main/global-shortcut.ts`
   - 注册 Alt+V 快捷键
   - 冲突时降级并提示
3. 实现 `src/main/auto-launch.ts`
   - 写入/删除注册表开机自启项
   - 启动参数 --hidden 支持
4. 在 index.ts 中集成上述模块

**产出**：约 4 个源文件

**验证**：
- 关闭窗口 → 程序仍在任务管理器运行，托盘有图标
- 右键托盘 → 弹出菜单，点击能正常操作
- Alt+V → 窗口弹出/隐藏
- 启用开机自启 → 注册表 HKCU\...\Run 下有对应项

---

## 第五步：UI 核心功能

**目标**：完整的用户交互界面，所有功能可用。

**输入**：数据层、剪贴板监听、系统集成均就绪

**具体操作**：
1. 创建 `src/shared/ipc-channels.ts`（IPC 通道常量）
2. 完善 `src/preload/index.ts`（contextBridge 暴露 API）
3. 实现 `src/main/ipc-handlers.ts`（所有 IPC 处理函数）
4. 实现 React 组件：
   - App.tsx（主布局）
   - ClipList.tsx + ClipCard.tsx（卡片列表）
   - SearchBar.tsx（搜索 + 筛选）
   - SettingsPanel.tsx（设置面板）
   - ImageViewer.tsx（图片查看器）
   - Toast.tsx（提示组件）
5. 实现 hooks：useClipboard, useSettings, useDebounce
6. 实现 Zustand store：clipStore

**产出**：约 15 个源文件

**验证**（端到端）：
- 复制文字 → 列表顶部出现新卡片
- 点击卡片复制按钮 → 可粘贴到记事本
- 点击置顶 → 卡片移到最上方，有视觉标识
- 点击删除 → 卡片消失
- 搜索关键词 → 列表实时过滤
- 修改保留天数 → 设置保存成功
- 图片卡片点击 → 弹出大图查看

---

## 第六步：UI 美化

**目标**：界面与 design-spec.md 完全一致。

**输入**：UI 核心功能完成

**具体操作**：
1. 创建 `src/renderer/styles/global.css`（CSS 变量 + 全局样式）
2. 各组件样式细化（CSS Module 或 Tailwind）
3. 动画实现：卡片 hover、Toast 滑入/淡出、设置面板滑入、图片查看器淡入
4. 托盘图标优化（多尺寸适配）
5. 滚动条美化

**产出**：约 4 个样式文件

**验证**：
- 与 design-spec.md 逐项对照
- 颜色、字体、间距、圆角、阴影均符合规范
- 动画流畅无卡顿

---

## 第七步：打包与安装测试

**目标**：产出可交付的 .exe 安装包。

**输入**：所有功能完成且验证通过

**具体操作**：
1. 创建 `electron-builder.yml` 配置
2. 准备 `resources/icon.ico`（应用图标）
3. 配置 NSIS 安装选项（中文界面、桌面快捷方式等）
4. 执行 `npm run pack` 生成安装包
5. 全新环境安装测试
6. 卸载测试（检查残留文件）

**产出**：`dist/剪贴板历史 Setup x.x.x.exe`

**验证**：
- 双击安装包 → 中文安装向导 → 安装成功
- 桌面有快捷方式
- 启动 → 托盘运行 → 功能正常
- 控制面板卸载 → 无残留文件和注册表项

---

## 第八步：最终打磨

**目标**：完善边界情况处理和用户引导。

**输入**：打包验证通过

**具体操作**：
1. 错误边界：数据库损坏恢复、图片加载失败降级
2. 首次启动引导：欢迎提示 + 功能一览
3. 快捷键冲突提示
4. 空状态页面（尚无历史记录时显示引导文字）
5. 编写 README.md（用户使用说明）

**产出**：约 3 个文件

**验证**：
- 故意删除图片文件 → 卡片不崩溃，显示"图片丢失"占位
- 首次启动 → 显示引导
- 阅读 README → 新用户能独立安装和使用
