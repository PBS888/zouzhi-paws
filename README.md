<div align="center">

# 走之神兽桌宠键盘 · Zouzhi Paws

**认真上班，也认真出发。**

[查看 24 只真实神兽相册](https://www.zouzhi.world/general/company-pets/public/)　·　[走之旅行官网](https://www.zouzhi.world/)

<img src="docs/typing.gif" alt="不梨跟着敲键盘，左右爪轮流点亮键帽，摸摸头还会冒出爱心" width="330">

Windows x64 · macOS Apple Silicon / Intel · C# · .NET 10 · Avalonia

[下载安装](#下载安装) · [从源码运行](#从源码运行) · [MIT](LICENSE)

</div>

打开桌宠，田螺就坐在任务栏上方。你敲键盘，它跟着拍爪子。你停下来想事情，它也慢慢打起盹。等今天的工作收尾，还能把一起敲过的键数做成一张旅行明信片。

## 下载安装

按电脑型号选择一份即可。首次离线打开时显示插画，联网后可加载神兽照片。

| 系统 | 下载 | 安装方式 |
| --- | --- | --- |
| Windows 10 / 11 · x64 | [Windows 1.0.5](https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.5/ZouzhiTravel-Setup-Windows-x64.exe) | 运行 EXE，选择「安装到当前用户并打开」 |
| macOS · Apple 芯片（M 系列） | [Apple Silicon 1.0.6](https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.6/ZouzhiTravel-1.0.6-macOS-AppleSilicon.zip) | 退出旧版，解压后将应用拖到「应用程序」 |
| macOS · Intel 处理器 | [Intel 1.0.6](https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.6/ZouzhiTravel-1.0.6-macOS-Intel.zip) | 退出旧版，解压后将应用拖到「应用程序」 |

不确定 Mac 用哪一版？打开苹果菜单 →「关于本机」，查看「芯片」或「处理器」。如果曾下载 1.0.5 的 Mac 版，请改用 1.0.6。

> Mac 1.0.6 已完成本地签名，未经 Apple Developer ID 签名或公证。Windows 1.0.5 尚未签名。操作系统可能阻止打开。若提示「已损坏」，请停止运行并核对校验值，勿关闭系统防护。参阅 [Apple 的说明](https://support.apple.com/zh-cn/102445) 和[隐私说明](#隐私与屏幕分享)。

[Mac 发布说明](https://github.com/PBS888/zouzhi-paws/releases/tag/v1.0.6) · [Mac 校验值](https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.6/SHA256SUMS-macOS.txt) · [Windows 发布说明](https://github.com/PBS888/zouzhi-paws/releases/tag/v1.0.5) · [Windows 校验值](https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.5/SHA256SUMS.txt) · [第三方许可声明](https://github.com/PBS888/zouzhi-paws/releases/download/v1.0.5/ThirdPartyNotices.zip)

**Windows 卸载**　从系统托盘退出桌宠，然后删除 `%LOCALAPPDATA%\Programs\ZouzhiTravel\ZouzhiTravel.exe`。如需一并清除偏好、统计和头像缓存，可另行删除 `%LOCALAPPDATA%\ZouzhiTravel`。请先备份需要保留的数据。

## Code signing policy

The Windows installer in v1.0.5 is **unsigned**. We are applying to the [SignPath Foundation](https://signpath.org/) for future Windows releases. No signing service has been granted yet.

- **Author, reviewer and signing approver** — [pbs (@PBS888)](https://github.com/PBS888). Each signing request requires manual review and approval.
- **Builds** — [GitHub Actions](https://github.com/PBS888/zouzhi-paws/actions/workflows/windows.yml) builds the Windows installer from this repository with locked dependencies. Only this project's own installer is in scope.
- **Planned attribution upon acceptance** — Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).
- **Privacy policy** — [Privacy and screen sharing](#隐私与屏幕分享). Keyboard animations and aggregate counts stay on the device. The app requests public configuration and photo resources from `www.zouzhi.world`. These requests expose the IP address to the server. No typing data is sent.

## 和小同事过一天

- **早上选个搭子**　点桌宠，按名字搜索或翻页换宠。内置 24 位小同事的名单，可以从公开相册随机换头像，也可以每天零点自动换一张。
- **工作时一起敲键盘**　对应键帽短暂亮起。拖动桌宠就能换位置，开会时可在托盘选择「演示隐身」或关闭单键亮灯。
- **休息时摸摸头**　给它喂条小鱼干，给自己设个喝水提醒。怕误触时打开「锁定防误触」，在托盘里可以解除。
- **下班时寄张明信片**　选择保存 PNG 或复制图片，分享给今天一起忙碌的人。所有数字按本地自然日计算，「攒旅费」是趣味文案，不涉及资金或兑换。

| 今日敲击 | 旅行主题 | 随身小物 |
| ---: | --- | --- |
| 出发 | 川西雪山 | 冰晶徽章 |
| 1,000 | 新疆阿勒泰 | 小草帽 |
| 3,000 | 云南洱海 | 胶片相机 |
| 8,000 | 海岛落日 | 落日墨镜 |

## 关于走之旅行

[走之旅行](https://www.zouzhi.world/aboutus)为喜欢结伴出发的年轻人设计旅行路线。去一个地方，除了看沿途的风景，也可以走进当地人的日常。比如在祁连山脚下，和牧民聊聊天，尝一碗自家酿的酸奶。路上刚认识的同行者，也许就成了下一次相约出发的朋友。

这款桌宠把走之的毛茸茸小同事和旅途中的风景带到电脑旁。还没空出发的日子，也可以先来[公开相册](https://www.zouzhi.world/general/company-pets/public/)认识它们。

## 从源码运行

安装 [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)，在对应平台的桌面环境中执行以下命令。首次构建需联网还原 NuGet 依赖。

```sh
git clone https://github.com/PBS888/zouzhi-paws.git
cd zouzhi-paws
dotnet build -c Release
dotnet run -c Release --no-build
```

首次启动请阅读隐私说明，选择「同意并开启」。macOS 如需授权，请在「系统设置 → 隐私与安全性 → 输入监控」中允许相应程序，然后重启桌宠。如果窗口移到了屏幕外，可在托盘选择「复位到主屏右下角」。

源码版不打包真实相册照片。第一次离线打开时使用插画，联网选宠后可加载公开头像，后续可使用本机缓存。相册、活动和更新依赖站点可用性，网络中断不影响本地陪伴。

## 隐私与屏幕分享

- 开启陪伴后，系统级键盘事件在本机驱动动画。物理位置用于短暂点亮键帽。程序不将按键转换成输入文本，不记录按键序列，不读取剪贴板或窗口标题。
- 主分支的「常用键」展示本次运行中亮灯次数最多的键帽，例如「空格」。只在内存里汇总亮灯次数，午夜或退出后清除，可在「旅行装扮与福利口令」关闭。只把当日敲击和摸摸总次数写入统计文件。已发布的 Windows 1.0.5 和 macOS 1.0.6 仍按四个区域汇总。
- **旁人能从亮灯位置看到你按了哪个键。** 共享屏幕或输入敏感信息前，建议在托盘暂停陪伴或关闭单键亮灯。演示隐身会隐藏窗口。
- 无需登录。程序会向 `www.zouzhi.world` 请求公开版本、活动、名单及相册资源，站点可见常规网络请求信息（如 IP）。敲击数据不随请求发送。复制明信片只会在你点击时向剪贴板写入图片。
- 设置、当日合计和缩略图保存在系统本地应用数据目录的 `ZouzhiTravel` 文件夹。源码运行与同名安装版共用配置，调试前请先退出已运行的版本。

## 开发与自测

[Desktop/](Desktop/) 负责窗口、键盘映射与绘制。[Travel.cs](Travel.cs) 处理本地换日和里程碑，[Avatars.cs](Avatars.cs) 负责头像轮换，[Postcard.cs](Postcard.cs) 生成明信片。[site.json](site.json) 指定公开站点，内置名单和活动样例在 [web/](web/) 中。

在有桌面会话的 Windows x64 上运行以下 PowerShell 命令。测试版使用模拟事件、合成图片和临时目录，不会开启全局键盘监听。结果与渲染预览写入 `out/proof/`。

```powershell
dotnet publish -c Release -r win-x64 --self-contained true -p:VerifyPublic=true -o out/proof
if ($LASTEXITCODE) { throw "测试版构建失败" }
$test = Start-Process ./out/proof/ZouzhiTravel.exe -PassThru -Wait
Get-Content ./out/proof/result.txt
if ($test.ExitCode) { throw "桌宠自测失败" }
```

可选参数 `--live-album` 会额外联网验证田螺的两张公开缩略图。普通构建不包含测试入口。按目标架构构建本地运行目录时，将下方的 `win-x64` 换成 `osx-arm64` 或 `osx-x64` 即可。

```sh
dotnet publish -c Release -r win-x64 --self-contained true -o out/win-x64
```

### 在 Mac 上构建本地签名版

在对应架构的干净 macOS 桌面会话中运行 [macOS 工作流](.github/workflows/macos.yml)。本地复现需要 Xcode 命令行工具、.NET 10 SDK 和 Python 3。脚本从 1.0.5 发布页下载并校验未变化的第三方许可声明，安装包写到 `out/mac/`。

```sh
python3 tools/mac.py "$(uname -m)"
python3 tools/mac.py "$(uname -m)" --proof
```

第一条命令会解压并启动实际应用，检查首次授权窗口，验证资源改动会让签名失效。请在没有桌宠历史设置的测试账户运行。第二条使用模拟键盘事件，不需要授予输入监控权限。

## 作者与许可

**作者 · [pbs](https://github.com/PBS888)**　｜　[18224493028@163.com](mailto:18224493028@163.com)

项目源码采用 [MIT 许可证](LICENSE)。走之旅行的品牌标识与在线相册照片由各自权利人保留权利。第三方依赖遵循各自许可，详见 [Avalonia 许可](docs/Avalonia-MIT.txt) 和各平台 NuGet 锁文件所列软件包。
