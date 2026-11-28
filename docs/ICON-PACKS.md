# 本地图标包

图标包是 ZIP，根目录必须有 `manifest.json`，图片为同级 PNG。不支持脚本、可执行文件或网络加载。

```json
{
  "SchemaVersion": 1,
  "Id": "my-original-icons",
  "Name": "我的原创图标",
  "Icons": [
    {"Id":"my-editor","Name":"My Editor","NameZh":"编辑器","File":"my-editor.png","Aliases":["editor.exe","editor"]}
  ]
}
```

`Id` 仅允许字母、数字、连字符和下划线，最长80字符；文件名必须为 `Id.png`，不允许目录或路径跳转。最多512个图标，单个文件不超过8MB，总解压大小不超过64MB，图片最大2048×2048。

用户可在设置的图标选择器导入。新包替换当前活动包，应用动作配置保持不变；保存设置后核心刷新。包位于用户目录 `icon-packs/active`。不下载任何素材，使用者自行确保素材授权。

应用通过名称、程序名和 `Aliases` 匹配；同 ID 的用户图标覆盖内置匹配元数据。无图标时回退系统图标。
