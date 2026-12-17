# prefab1 —— 从 STILLTIME 迁移过来的三个效果

来源工程：`D:\stilltime`（Unity 2022.3.62f3c1 / URP 14.0.12）
目标工程：本工程（Signverse，同版本 Unity + URP，Input System 新版）

所有资源都保留了原工程的 `.meta`（GUID），所以 prefab 内部对贴图、材质、着色器、脚本、
嵌套 prefab、模型、动画的引用都是完整的，不需要手动重连。

---

## 1. 线索纸片（CluePaper）

**Prefab**：`Assets/prefab1/CluePaper/CluePaper.prefab`

包含效果：
- 纸面漂浮 + 面向相机固定倾斜（`PageFloat`）
- 纸边 HDR 辉光（`PageEdge.shader` / `PageEdge.mat`）
- 最多 20 个向上飘的微光点（`PageMotes` / `PageMote.shader` / `PageMote.mat`）
- 背部光晕（`Assets/prefab1/Glow/GlowAura.prefab`，由 `GlowEffect` 驱动）

### 与原工程的差异（重要）

原 prefab 上挂的是 `ThreeTimeNotebookPickup`，它继承 `ThreeTimeFragmentPickup` → `ThreeTimePickup`，
强依赖 STILLTIME 的整套 `PlayerController` / `PlayerInteractions` / `ThreeTime` 框架。
那套框架和 Signverse 自己的玩家系统不兼容（会重名、会互相打断），无法直接搬。

所以这里换成了自包含的 **`CluePaperPickup`**：

| 字段 | 说明 |
|---|---|
| 残片编号 `fragmentId` | 原值保留（1） |
| 拾取半径 `pickupRadius` | 原值保留（0.6） |
| 场景模型 `sceneVisual` | 原值保留（空） |
| 拾取按键 `pickupKey` | 默认 E（新版 Input System 的 Key 枚举） |
| 拾取后隐藏 `hideOnPickup` | 拾取后 SetActive(false) |
| 玩家标签 `playerTag` | 默认 "Player"（本工程已有该标签） |
| `onCollected` | UnityEvent，拾取时派发，可挂音效 / UI / 计数 |

行为：玩家（tag = Player）进入半径内按 E 触发；也可以从代码里直接调用 `Collect()`。
如果不想用它，删掉这个组件即可，纯视觉效果（漂浮 / 辉光 / 光点）不受影响。

> 注意：本工程 `activeInputHandler = 1`（仅新版 Input System），
> 旧版 `UnityEngine.Input` 会抛异常，所以脚本里用的是 `Keyboard.current`。

---

## 2. 鸟群敌人（BirdFlock）

**Prefab**：`Assets/prefab1/BirdFlock/BirdFlock.prefab`

- `BirdFlock.prefab` —— 鸟群控制器（`BirdFlockController`）
- `Bird.prefab` —— 单只乌鸦（`BirdAgent` + `Raven.fbx` + `RavenFly.anim` + `BirdBlack.mat`）
- `BirdLitStencil.shader` —— 带描边的乌鸦着色器

`BirdFlockController` 只用 `GameObject.FindGameObjectWithTag("Player")` 找玩家，
不依赖 STILLTIME 的任何自定义类型，可直接使用。

---

## 3. 水面焦散贴花（CausticDecal）

**Prefab**：`Assets/prefab1/CausticDecal/CausticDemoDecal.prefab`

- `WaterCausticDecal.shader` + `floor.mat`（发光材质）
- `CausticPattern.png` / `CausticFlow.png`

### 已做的工程级改动（否则贴花不显示）

URP 的 Decal 必须由 **Decal Renderer Feature** 驱动。原工程三个 renderer 都有，本工程没有，
所以已经给这三个 renderer 都加上了 `Decal` 特性（Screen Space）：

- `Assets/Settings/URP-HighFidelity-Renderer.asset`
- `Assets/Settings/URP-Balanced-Renderer.asset`
- `Assets/Settings/URP-Performant-Renderer.asset`

用的时候把 `CausticDemoDecal` 拖进场景，调整 Decal Projector 的
Width / Height / Projection Depth 覆盖到墙面上即可。

> 参数说明见 `CausticDecal` 对应 shader 的材质面板（Intensity / TextureTiling / UVScale /
> Distortion / Contrast / GroundY / HeightRange 等）。

---

## 4. 目录结构

```
Assets/prefab1/
  CluePaper/    线索纸片 prefab + 材质 + 着色器 + 贴图 + 脚本 + Editor GUI
  Glow/         GlowAura 光晕（线索纸片用）
  BirdFlock/    鸟群 prefab + 单鸟 prefab + 模型 + 动画 + 材质 + 着色器 + 脚本
  CausticDecal/ 焦散贴花 prefab + 着色器 + 贴图 + 材质
```

---

## 5. 导入后自检

打开 Unity 后确认：

1. Console 无 `CS` 编译错误（本目录脚本已用工程自带 Roslyn 编译验证通过）。
2. 三个 prefab 的 Inspector 里没有 `Missing (Mono Script)`。
3. `Project Settings > Graphics` 用的 URP 资产对应的 Renderer 里能看到 `Decal` 特性。

如果 Unity 还没有刷新，按 **Ctrl+R**（Assets > Refresh）即可。

---

## 6. 已发现的既有问题（与本次迁移无关）

`Assets/Settings/URP-HighFidelity-Renderer.asset` 和 `URP-Balanced-Renderer.asset`
里各有一个特性（`atureokRenderFeature` / `Cel LookRenderFeatureture`）引用的脚本
GUID `ddae481090a97754ba7cdcd1e5724b54` **在本工程中不存在**。

这会导致这两个 renderer 每次重新导入时在 Console 打印：

```
URP-HighFidelity-Renderer is missing RendererFeatures
This could be due to missing scripts or compile error.
```

这是**迁移前就存在的问题**（本次新增的 `Decal` 特性脚本 GUID 能正常解析）。
如果要消除，二选一：

1. 找到 `atureokRenderFeature` 脚本补回工程；
2. 在 URP Renderer Data 面板里删掉那个空的 Missing 特性。

