# Avatar Basic Tool Plus 中文菜单图标

![图标对照表](ABT-icons.png)

图标覆盖 18 个原始菜单的 102 个控件，共 86 种图形。相同功能在不同菜单中沿用同一图形。白色勾勒主要对象，青绿色突出动作、部位和状态。标记与传送入口使用红、蓝、黄三种对应色。

## 资源与索引

- `png/` 包含可直接用于 VRChat 菜单的 128 × 128 透明 RGBA 图标。
- `svg/` 包含以 64 × 64 为绘图坐标的矢量图形。
- `draw.cjs` 绘制图形，并读取 [简体中文标签](../Localization/zh-CN.json) 生成对照表。

文件名由原始菜单资产的文件名和控件序号组成，序号从 0 开始。例如 `MenuList_5.png` 对应主菜单的飞行入口，`Colider_2.png` 对应飞行菜单中的速度调整。为保证各版本可以复用资源，拆包时使用拆分前的控件序号。

## 修改与重新生成

日常导入图标可直接使用 PNG。需要更新图形时，先修改 `draw.cjs` 中的绘图函数和 `index`，再在本目录执行以下命令。首次安装渲染器需要联网和 Node.js。预览图的中文标签使用本机字体，图标本身由矢量路径组成。

```powershell
npm.cmd install --no-save --package-lock=false --ignore-scripts @resvg/resvg-js@2.6.2
node draw.cjs
```

重新生成会覆盖同名 SVG、PNG 与对照表。若更改菜单顺序，还要同步调整索引、中文标签和打包规则。发布源码时无需附带 `node_modules`。
