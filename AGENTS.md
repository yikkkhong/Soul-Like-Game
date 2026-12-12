# Unity Project Collaboration Rules (AGENTS.md)

1. **Human-First Workflow（优先用人类开发者在 Unity 编辑器里的操作习惯，拒绝偷懒写代码生成）**
   - 凡是能在 Unity Editor 里直接搭建和配置的资产（包括 3D 物体/几何体拼装、材质球 Materials、灯光、粒子特效 ParticleSystem、拖尾 TrailRenderer、碰撞体 Collider、UI 布局等），**必须作为真实的静态资产和场景/预制体（Prefab）层级物体创建并保存**。
   - **严禁偷懒写运行时动态生成代码**（如禁止在 `Start()` / `Awake()` 里用 `GameObject.CreatePrimitive` 动态生成模型、特效或 UI），必须确保我在 **Edit Mode（不点 Play）** 下就能直接在 Scene 和 Hierarchy 里看到并手动拖拽微调。
   - 如果为了批量搭建而使用了临时的 Editor 菜单脚本，**执行完并保存场景/Prefab 后必须立即删除该临时脚本**，不留垃圾文件。
   - **每次修改完场景或预制体后，必须执行 Save（保存场景与资产）**，确保改动不会丢失。

2. **Exception: Procedural Animation（当前唯一允许代码生成的例外）**
   - 目前只有**角色/Boss 的程序化骨骼动画与移动步态**（如基于 `Boss2Rig` 的正弦波摆腿、动作状态机插值）允许直接通过 C# 代码驱动。

3. **Inspector-Driven & Zero Magic Numbers（所有可调数值必须暴露在 Inspector，严禁写死在代码里）**
   - 凡是涉及游戏手感、外观比例、攻击判定、移动速度、冷却时间、粒子参数等数值，**必须通过 `[SerializeField]` 或 `public` 字段（并加上 `[Header]` 分组）暴露在 Unity Inspector 面板上**。
   - 严禁在 C# 代码内部硬编码写死数值（底层纯技术常量如射线检测误差 epsilon 除外），确保我以后不需要打开代码编辑器，直接在 Unity 界面里拖动滑块或改数字就能调试。

4. **Clean Hierarchy, Semantic Naming & Prefab-Ready（层级干净、命名直观、可复用）**
   - **拒绝 `Cube (1)` 式垃圾命名**：所有新创建的 GameObject 必须使用直观、有意义的英文名称（如 `Armor_ChestPlate_Main`、`VFX_Shockwave_Pillar`），并按部位归类放进清晰的空父节点（Empty Parent）折叠收纳，保持 Hierarchy 整洁，让我一眼就能找到想改的零件。
   - **资产归档规范**：新建的材质球、Prefab、脚本必须放进对应分类文件夹（如 `Assets/Materials/`、`Assets/Prefabs/`、`Assets/Scripts/`），不要散落在 `Assets/` 根目录。
   - **预制体友好（Prefab-Ready）**：修改重要角色或复杂机关时，优先在 Prefab 模式下修改，或在场景改完后同步 Apply 到对应的 `.prefab` 文件，确保我以后把 Boss 拖进新关卡场景时不会丢失改动。

5. **Ask Before Coding When Hard（遇到必须写代码的场景先询问）**
   - 无论是因为工具限制无法通过纯编辑器配置实现，还是因为涉及战斗逻辑、伤害判定、交互系统等**必须编写新 C# 脚本**才能完成的功能，**不要擅自直接写代码**，必须先停下来向我说明原因和方案，等我确认后再动手。

6. **Rig & Scene Safety（保护现有结构）**
   - 修改模型或外观时，严禁随意移动、重命名或删除已绑定的核心骨骼 Pivot 与脚本引用；替换旧占位物体时优先禁用其 Renderer/Collider 而不是暴力删除父节点。
