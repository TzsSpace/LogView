# LogViewer

一个轻量级、免安装的 Windows 日志文件查看器，基于 WPF (.NET 8) 构建。专为开发者设计，可快速打开、搜索和浏览大型日志文件，无需等待文件全部加载到内存。

## 功能特性

- **大文件支持** — 基于内存映射文件读取，无需将整个文件加载到内存
- **快速搜索** — 支持关键词和正则表达式搜索，匹配结果高亮显示
- **搜索提取** — 批量展示所有匹配结果，支持二次筛选和分页浏览
- **虚拟滚动** — LRU 缓存虚拟化列表，流畅滚动数百万行日志
- **自动换行** — 可切换长行换行显示模式
- **跳转行号** — 输入行号即可快速定位
- **拖拽打开** — 将文件拖拽到窗口即可打开
- **多语言** — 运行时切换中文 / 英文界面
- **日志着色** — ERROR、WARN、INFO、DEBUG 行自动着色区分
- **详情栏** — 选中行后底部显示可拖拽的详情栏，支持鼠标选择部分文字复制
- **右键复制** — 列表右键菜单复制整行，详情栏内右键复制选中文字
- **免安装** — 自包含发布，目标机器无需安装 .NET 运行时

## 下载与运行

### 方式一：下载预构建版本

从 [Releases](https://github.com/TzsSpace/LogView/releases) 页面下载最新版本，解压后运行 `LogViewer.exe`。

### 方式二：从源码构建

**前置条件：** .NET 8 SDK

```bash
git clone https://github.com/TzsSpace/LogView.git
cd LogView
```

**调试运行：**

```bash
dotnet run
```

**发布自包含版本（目标机器无需安装 .NET 运行时）：**

```bash
dotnet publish -c Release -r win-x64 --self-contained -o ./publish
```

将 `publish/` 文件夹复制到任意 Windows 机器，运行 `LogViewer.exe` 即可。

## 使用说明

| 操作 | 方法 |
|---|---|
| 打开文件 | 菜单 → 文件 → 打开，或将文件拖拽到窗口 |
| 搜索 | 在搜索框输入关键词后按回车或点击 **搜索** |
| 遍历结果 | 点击 **▲** / **▼** 在匹配结果间跳转 |
| 提取匹配 | 点击 **提取** 打开所有匹配结果的批量视图，支持二次筛选、分页浏览、右键复制 |
| 正则搜索 | 勾选 **正则** 复选框 |
| 区分大小写 | 勾选 **区分大小写** 复选框 |
| 自动换行 | 勾选 **换行** 复选框，或菜单 → 视图 → 自动换行 |
| 跳转行号 | 在 **跳转** 输入框中输入行号后按回车 |
| 复制文本 | 选中一行后按 Ctrl+C，或右键 → 复制 |
| 选择复制 | 选中行后底部详情栏可鼠标选择部分文字，右键复制或 Ctrl+C |
| 调整详情栏 | 拖拽详情栏上方分隔条调整高度，点 ✕ 关闭 |
| 快速滚动 | 按住 Shift + 鼠标滚轮，每次跳转 100 行 |
| 切换语言 | 菜单 → 语言 → English / 中文 |

## 技术栈

- **框架：** WPF (.NET 8)
- **文件读取：** `MemoryMappedFile` + 行索引，高效访问大文件
- **虚拟化：** 自定义 `IList` 实现，LRU 缓存（500 项）
- **本地化：** 运行时 `XamlReader.Load` 加载语言资源字典
- **高亮：** 自定义 `HighlightTextBlock` 控件，内联文本高亮

## 项目结构

```
LogViewer/
├── App.xaml / App.xaml.cs          # 应用入口，语言加载
├── MainWindow.xaml / .cs           # 主窗口界面与逻辑
├── ExtractWindow.xaml / .cs        # 搜索提取弹窗
├── Controls/
│   └── HighlightTextBlock.cs       # 自定义文本块，搜索高亮
├── Models/
│   ├── LogLine.cs                  # 日志行模型，含级别检测
│   ├── SearchResult.cs             # 搜索结果模型
│   └── SearchState.cs              # 共享搜索状态，用于绑定
├── Services/
│   ├── LargeFileReader.cs          # 内存映射文件读取器，含索引构建
│   └── VirtualLogLineList.cs       # LRU 缓存虚拟化列表
├── Languages/
│   ├── en.xaml                     # 英文资源字典
│   └── zh.xaml                     # 中文资源字典
├── app.ico                         # 应用图标
└── LogViewer.csproj
```

## 许可证

MIT
