# 剪贴板历史管理器 — AI 助手指引

## 项目简介

这是一个 Windows 桌面剪贴板历史管理工具，使用 **Electron + React + TypeScript + SQLite** 构建。软件在后台自动记录用户复制的文字和图片，提供卡片式历史浏览、搜索、置顶、删除等功能，支持设置保留天数和数量上限，最终打包为 `.exe` 安装包。

---

## 标准文档索引

在开始任何编码工作之前，务必先阅读对应的标准文档：

| 文档 | 路径 | 用途 |
|------|------|------|
| 产品需求规格 | [docs/requirements.md](docs/requirements.md) | 功能列表、验收标准——做什么 |
| 技术方案规范 | [docs/tech-spec.md](docs/tech-spec.md) | 技术栈、选型理由、IPC 设计——用什么做 |
| UI 设计规范 | [docs/design-spec.md](docs/design-spec.md) | 配色、字体、间距、组件样式——长什么样 |
| 分步执行计划 | [docs/execution-plan.md](docs/execution-plan.md) | 每一步的目标、输入、产出、验证——怎么做 |
| 架构设计 | [docs/architecture.md](docs/architecture.md) | 进程模型、目录结构、数据流——整体视图 |

---

## 开发日志

每次开发会话结束后，在 [dev-log/](dev-log/) 文件夹中更新或创建当天的日志文件。

日志格式：
```markdown
# 开发日志 — YYYY-MM-DD

## 今日完成
- [x] 完成项1
- [x] 完成项2

## 待办事项
- [ ] 待办项1
- [ ] 待办项2

## 遇到的问题
- 问题描述 + 解决方案
```

---

## 工作原则

1. **一次只做一步**：严格按照 [execution-plan.md](docs/execution-plan.md) 的步骤顺序执行，做完一步、验证通过、再进入下一步。不要跨步跳跃。
2. **每步必验证**：每一步结束后，按执行计划中列出的验证方式进行端到端验证，确认通过后再更新日志。
3. **每天写日志**：每次开发会话结束后更新 dev-log/ 中的日志文件，记录完成了什么、接下来做什么、遇到了什么问题。
4. **文档即宪法**：所有编码决策以 docs/ 中的标准文档为准，如有变更需求，先更新文档再改代码。
5. **先读后写**：修改任何文件前，先用 Read 工具确认当前内容，再用 Edit 或 Write。
6. **稳健推进**：宁可多一步验证，也不要一口气写大量代码后才发现问题。

---

## 目录结构速查

```
历史粘贴/
├── CLAUDE.md              ← 你正在读的文件
├── docs/                  ← 项目标准文档（开发前必读）
│   ├── requirements.md
│   ├── tech-spec.md
│   ├── design-spec.md
│   ├── execution-plan.md
│   └── architecture.md
├── dev-log/               ← 每日开发日志
├── src/
│   ├── main/              ← 主进程 (Node.js)
│   ├── preload/           ← 预加载脚本
│   ├── renderer/          ← 渲染进程 (React UI)
│   └── shared/            ← 共享类型/常量
├── resources/             ← 图标等静态资源
├── package.json
└── electron-builder.yml   ← 打包配置
```

---

## 当前状态

- **已完成**：第〇步（项目基础设施）
- **进行中**：第一步（项目骨架搭建）
- **下一步**：第二步（数据层）
