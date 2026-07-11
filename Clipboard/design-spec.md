# UI 设计规范

## 设计理念

**简洁、直观、不打扰**。用户的核心任务是快速找到并复用之前复制的内容，UI 应为此服务，减少一切不必要的装饰。

---

## 色彩系统

### 主色调 — 淡蓝系

```css
--color-primary:        #4A90D9;  /* 主色：按钮、选中态、强调元素 */
--color-primary-hover:  #3A7BC8;  /* 悬停加深 */
--color-primary-light:  #E8F0FE;  /* 浅蓝背景：置顶卡片、选中高亮 */
--color-primary-dark:   #2D6BB4;  /* 深色：按下态 */
```

### 中性色

```css
--color-bg:             #F5F7FA;  /* 页面背景 */
--color-card-bg:        #FFFFFF;  /* 卡片背景 */
--color-text-primary:   #1E293B;  /* 主要文字 */
--color-text-secondary: #64748B;  /* 次要文字、时间戳 */
--color-text-muted:     #94A3B8;  /* 弱化文字、placeholder */
--color-border:         #E2E8F0;  /* 边框、分隔线 */
```

### 功能色

```css
--color-danger:         #EF4444;  /* 删除按钮 */
--color-danger-hover:   #DC2626;  /* 删除悬停 */
--color-success:        #22C55E;  /* 成功提示 */
--color-pin:            #F59E0B;  /* 置顶图标 */
--color-pin-active:     #D97706;  /* 已置顶图标 */
```

### 阴影

```css
--shadow-card:          0 2px 8px rgba(0,0,0,0.06);   /* 卡片默认 */
--shadow-card-hover:    0 4px 16px rgba(0,0,0,0.10);  /* 卡片悬停 */
--shadow-dialog:        0 8px 32px rgba(0,0,0,0.15);  /* 弹窗遮罩 */
```

---

## 字体

```css
--font-family: -apple-system, BlinkMacSystemFont, "Segoe UI",
               "Microsoft YaHei", "PingFang SC", sans-serif;

/* 字号层级 */
--text-xs:   12px;  /* 辅助信息、角标 */
--text-sm:   13px;  /* 时间戳、字符数 */
--text-base: 14px;  /* 正文、卡片内容 */
--text-lg:   16px;  /* 标题、搜索框 */
--text-xl:   20px;  /* 弹窗标题 */
```

---

## 间距

```css
--space-xs:  4px;
--space-sm:  8px;
--space-md:  12px;
--space-lg:  16px;
--space-xl:  24px;
```

---

## 圆角

```css
--radius-sm:  6px;   /* 按钮、标签 */
--radius-md:  10px;  /* 搜索框、输入框 */
--radius-lg:  12px;  /* 卡片 */
--radius-xl:  16px;  /* 弹窗 */
```

---

## 组件样式规范

### 窗口
- 宽度：420px，高度：680px
- 无系统默认标题栏 → 使用自定义 TitleBar
- 背景色：`--color-bg`

### TitleBar（自定义标题栏）
- 高度：36px
- 左侧：应用图标(20×20) + "剪贴板历史" 文字
- 右侧：最小化按钮 + 关闭按钮
- 可拖拽移动窗口

### SearchBar（搜索栏）
- 高度：40px
- 左侧搜索图标 + 输入框
- 右侧清除按钮（有内容时显示）
- 下方：类型筛选标签（全部 | 文字 | 图片）
- 圆角：`--radius-md`
- 背景：白色

### ClipCard（内容卡片）
- 背景：白色
- 圆角：`--radius-lg`
- 内边距：`14px 16px`
- 阴影：`--shadow-card`
- hover 时阴影加深
- 底部操作栏：
  - 左侧：时间戳（相对时间）
  - 右侧：复制按钮 | 置顶按钮 | 删除按钮
- 置顶卡片：左侧有黄色竖条标识，背景微蓝

### 文字卡片
- 默认展示 3 行，行高 1.5
- 超过 200 字符显示"展开"按钮
- 展开后显示"收起"按钮
- 右上角显示字符数标签

### 图片卡片
- 缩略图尺寸：200×200px，居中裁剪
- 圆角：`--radius-sm`
- 点击缩略图弹出 ImageViewer
- 右下角显示图片尺寸标签

### ImageViewer（图片查看器）
- 全屏遮罩，背景 `rgba(0,0,0,0.7)`
- 图片最大 90vw × 90vh，居中显示
- 右上角关闭按钮 + 右下角"复制图片"按钮
- 点击遮罩空白处关闭

### SettingsPanel（设置面板）
- 从右侧滑入的抽屉面板
- 宽度：320px
- 配置项：
  - 保留天数：3 个单选按钮（1天/3天/5天）
  - 最大条数：数字输入框（50-1000）
  - 开机自启：开关
  - 快捷键：只读显示 + "修改"按钮
  - 一键清空：红色按钮（需二次确认）
- 底部：保存 + 取消按钮

### Toast（提示）
- 固定在窗口底部居中
- 2 秒自动消失
- 成功：绿色，失败：红色
- 滑入 + 淡出动画

### ConfirmDialog（确认对话框）
- 居中弹窗，背景半透明遮罩
- 标题 + 描述文字 + 确认/取消按钮
- 确认按钮为红色（删除操作）

---

## 交互动效

| 元素 | 效果 |
|------|------|
| 卡片 hover | 阴影加深 + 微上移 2px，过渡 150ms |
| 按钮 hover | 背景色变化，过渡 100ms |
| 设置面板 | 右侧滑入，过渡 250ms ease-out |
| Toast | 底部滑入 + 2s 后淡出，过渡 300ms |
| 图片查看器 | 淡入，过渡 200ms |
| 搜索结果 | 卡片即时过滤，无动画（保证响应速度） |
