# 合书封面 · V0.6.7

[原始封皮](../../Assets/Resources/Press/Binding.png) 使用内置 image_gen 生成。城门、拱桥和钥匙呼应盐闸手抄本，中央留空。运行时 [ClosingBoard](../../Assets/Scripts/ClosingBoard.cs) 将图像贴到书板外侧，书板合定后由 [CloseVolume](../../Assets/Scripts/CloseVolume.cs) 使用现有中文字体和金箔材质单独排出「断界」。文件没有内嵌字样。素材与脚本均保存在项目内。

<details>
<summary>原始生成提示词</summary>

```text
Use case: stylized-concept. A production texture for the FRONT BOARD of an original medieval dark fantasy game manuscript. Nearly square, upright 8:9 aspect ratio. An orthographic, PERFECTLY FRONT-ON fine art scan. The entire image from edge to edge is the texture of the front cover of an exceptionally beautiful, old 15th-century ducal gate ledger in very dark oxblood brown calfskin with fine authentic timeworn leather grain. The board fills 100% of the canvas exactly. Four edges parallel to borders. NO background around it, no table, no surrounding space. Very slight ridged hinge detail near the far left edge. No visible three-dimensional book sides or pages.
Exceptionally skilled, materially plausible Gothic bookbinding. Burnished aged gilded brass pierced corner guards with small round raised studs and tiny dark lapis cabochons. Narrow gold-tooled double border, tiny hand stamped acanthus and quatrefoil corner vines, finely embossed blind tooling. A modest finely engraved antique gold silhouette of a medieval GATEHOUSE on a stone arched bridge, central gate tower between two smaller towers, centered horizontally at y=25% high on the board. Below, a solitary small golden old ward key pointing down with a trefoil bow between subtle symmetrical tracery at y=77%. IMPORTANT: across the full middle third from y=36% to 65%, reserve a generous plain unbroken expanse of deep almost black burgundy leather for my game to typeset its title later. Sophisticated, quiet and expensive. Restrained glints of warm candlelight rake across the patinated gold and worn raised relief from upper left. Museum-quality realistic aged surface and craftsmanship. Keep a consistent, balanced design. No humans, no skulls, no text, no letters, no numbers, no glyphs, no logos, absolutely no written characters or symbols resembling writing. No perspective or tilt.
```

</details>

# 盐闸手抄本 · V0.6.3

本次为标题、通用窗口和对话区生成了四张原创插画。每张独立绘制，使用内置 image_gen，未把外部游戏画面、图标、素材或文字送入生成器。下表记录构图和项目用法。PNG 保留原始透明度，文字、按钮、状态和图标均在 Unity 运行时绘制。

| 图层 | 美术方向与使用位置 |
| --- | --- |
| [盐闸跨页](../../Assets/Resources/Press/Chronicle.png) | 正俯视摊开的手抄本，左页预留无字纸心，右页以哥特尖拱围合夜间过桥队伍，塔下脚手架和工人的灯火落在下半页。标题页与从标题打开的遮罩使用同一幅画。 |
| [册页](../../Assets/Resources/Press/Scribe.png) | 四隅有花饰的浅暖犊皮纸，蓝金细线。设置、历史、存档、图录及结局整页使用，对话区与物件签只采样中间无画的部分。 |
| [翠鸟与卷草](../../Assets/Resources/Press/Marginalia.png) | 胭脂色与群青色卷草、花朵、金果和一只翠鸟。透明竖条左右对置，鸟头朝向正文。 |
| [三拱桥封蜡](../../Assets/Resources/Press/Seal.png) | 两座塔、三道拱与蓝色织带的深红蜡封，用在封面和结局。不替换原有公文印章。 |

[织物生成程序](../../Tools/UI/illuminate.cjs) 可从零生成 Livery 的织物纹理与 Headband 的菱纹织边。运行时按状态着色，保留原热区。旧封面和旧版界面材料仍可回退。

# 旧版素材与沿用立绘 · V0.6.2

两张装饰插画与六张对话立绘由内置 image_gen 生成，透明通道直接交给 Unity 导入。未提供他作截图或素材作为生成输入。

## [桥闸铜版画](../../Assets/Resources/Press/Bridge.png)

An ORIGINAL isolated illustrated print asset on true transparent background, no words. A wide, beautifully engraved gold printer's ornament for the title page of an austere dark medieval fantasy story about an ancient bridge keeper. The entire intricate illustration is a single long, low, perfectly readable silhouette on a 3:1 wide landscape canvas, viewed straight-on from the side: a massive stone bridge with three open gothic pointed arches, in the middle above the bridge one tall crenellated fortified gatehouse with two narrow spires and a lowered portcullis whose gates are split by a thin vertical sliver of light. A shallow handful of shimmering horizontal river ripples underneath. To each side stone masonry and tapering engraved pen strokes fade out into nothing. Over the central spires, behind the gate, a single thin celestial HALF circle of rays, sparse long short alternating hairlines. Fine historical late-gothic woodcut crosshatching and rough broken lithograph gold leaf on black, visibly hand-inked, strong bold carved silhouette with controlled hatching. Only warm pale antique gold and darker burnished brown-gold inks; it will print on nearly black. Bright golden highlights. All spaces between the lines, around the arches, between the spires and around the subject are transparent negative space. No solid background, no framing badges, no surrounding border, no circle around entire scene, no shields, no floating particles, no fog, no characters, no landscape, no letters, no numbers, no text whatsoever. Balanced, iconic, luxurious antique printed detail, no CGI gloss. Make it legible as a small decorative engraving. Centered horizontally and vertically, use almost all of the canvas width with all edges of the art inside the frame.

## [当班钥匙](../../Assets/Resources/Press/Key.png)

Original inventory art for a premium somber medieval narrative game. Single isolated PNG cutout with real alpha transparency, tall portrait canvas. A ruined brass gatekeeper's skeleton key, oversized Gothic quatrefoil pierced brass bow at the top, an intricate elegant long darkened metal stem with two brass collars, thick rectangular stepped iron teeth towards the right at bottom, and a short torn ribbon of deep oxblood silk knotted through the top of the key, frayed ends hanging down its left side. Extremely readable silhouette. Antique etched print rendered in exquisite painterly detail, fine engraved hatching with a few bright glints of worn gold and chiaroscuro, gilded historical book illustration, patina and scratched metal. Strong contrast of light and dark. Front elevation. The key is vertical, centered, floating, do not crop. The whole object should occupy at least 91% of the height. Warm candlelight from upper left. Small flecks of verdigris. Noble and realistic. No floating debris, no background, no tabletop, no cast shadow, no letters, no UI frame, no text, no logo, no symbols in the background, no skulls, no scenery, only one historic key with a knotted wine red strip of cloth.

## 版面用材

[印刷纹理生成程序](../../Tools/UI/print.cjs) 由确定性噪声、织纹、金箔磨损与干刷轮廓生成 Hide、Margin、Foil、Swash、Ribbon 、Bookmark 和 Gilding。手绘矢量图形在 [Filigree.cs](../../Assets/Scripts/Filigree.cs) 中按 Canvas 坐标构造。场景、封面、纸张与印章沿用本项目文件。字体沿用 GateSerif 的 Noto Serif SC 530，授权见 [FONT-LICENSE](../../Assets/StreamingAssets/FONT-LICENSE.txt)。

## 人物

本次沿用项目内六张旧立绘的角色槽、朝向和服装配色。参考输入为本项目旧稿，后五张另用本次生成的首张人物图统一光影。每张 PNG 均为 1086 × 1448、透明背景，按原始比例导入，不改人物触发、站位与光照预设。原画保留在 Resources/Art，覆盖层依照 RoomArt 的原有优先级加载。提示中的具体年龄和细部是画面描述，以剧本文字为准。

### 共用提示

Paint ONE new, original, finely detailed narrative game dialogue portrait as a portrait orientation PNG on a genuinely TRANSPARENT background. The flat geometric reference is a placeholder for POSE, costume color and proportions ONLY. Completely repaint it as a believable human with individualized, expressive anatomy. A realistic old-master oil and ink painting for an austere late medieval dark fantasy game. Realistic, earthy, restrained and textured, deliberately visible painter's brush marks, nuanced values in deep shadow, hand-etched dark contours and dry brush, touches of rich umber, muted ochre and cold steel, crisp face, worn materials that tell a story. Strong but soft high window light from viewer's LEFT illuminating the left side of the face, subtle amber rim on viewer's right. Calm natural expression, gaze at a person just to viewer's left, head in three-quarter view toward the LEFT, both eyes visible, torso slightly turned, shoulders down. NO action pose. Exact 3:4 aspect ratio (1152 x 1536). Upper body cutout fills the canvas from just above the head to the natural waist. Hair fully in frame with 5 percent empty transparent headroom. Eyes about 27 percent down from top. Both shoulders fit inside the edges. Bottom edge MUST cut through a solid torso and sleeves, clothing continues off the bottom, NO fading, no vignette and no padding or cutout at waist. No tangible surrounding scene, no interior, no ground shadow, no swirling smoke, no frame, no lettering, no logos. No modern costume, no cosplay, no fantasy armor flourishes or magic, no perfectly polished beauty styling. A living, working person.

后五张另附以下渲染约束。

Reference 2 is a different character, used ONLY to match the finished rendering style, framing and quality. Do not copy that face, age, hair or clothing.

### [POR_CELINE](../../Assets/Resources/RoomArt/Portraits/POR_CELINE.png)

A middle-aged woman, the experienced senior bridge clerk: distinctive narrow high cheekbones, fine weathered smile-lines, a knowing watchful look, grey streaked dark hair swept into a neat practical bun, small strands silver in window light. A well-used heavy muted slate-teal wool overgown, deep dark collar and high grey linen neckline, fastened with a very small lozenge shaped brass clasp. Well mended, plain, no adornments. Hands down out of frame.

### [POR_MARE](../../Assets/Resources/RoomArt/Portraits/POR_MARE.png)

A 21-year-old woman who repairs mechanical joints under the bridge. Earthy youthful female face with light freckles, short untidy cropped chestnut hair and strong reddish brows, bright assured expression with the very faintest half smile. A worn burnt sienna brown work shirt with a rough ochre collar, a scuffed dark brown leather toolbag strap crossing the chest diagonally, small rectangular brass buckle. A few small streaks of dark machine grease on her cheek and collar. Hands down and out of frame.

### [POR_NOEL](../../Assets/Resources/RoomArt/Portraits/POR_NOEL.png)

A young adult male newly enlisted bridge sentry. Lanky, young clean-shaven face with a long nose, tousled light brown fringe, attentive eyes and a vulnerable, slightly unsure expression. Modest faded blue padded gambeson, high folded dark collar with a small lozenge brass fastening, a single simple dull steel shoulder guard with scratches and a brass rivet. No helmet. Hands down out of frame.

### [POR_RISA](../../Assets/Resources/RoomArt/Portraits/POR_RISA.png)

An adult displaced woman, a soap maker and mother. Broad warm olive-brown weatherbeaten face, dark brown eyes, thick dark hair partly gathered at the nape and falling over the shoulders, determined and guarded gaze, shoulders a little hunched. Muted sea-green layered rough homespun dress, dark green shawl over a faded high linen collar, a worn thick tan brown leather carrying strap diagonally across chest. Humble, patched, travel worn. No jewelry. Hands down out of frame.

### [POR_DONA](../../Assets/Resources/RoomArt/Portraits/POR_DONA.png)

Adult woman sail-mender, in her thirties, hollow tired brown eyes and a concerned, questioning, quietly resilient expression. A muted dusty rose kerchief loosely hooding her dark hair and tied behind her head, dark strands of hair visible around the temples and ears. Simple muted burgundy wool dress with a high charcoal linen collar. Her forearms are gently holding folded thick buff sailcloth close against the lower part of the torso, some cloth cropped at bottom, absolutely NO papers, no letter or envelope visible, no other accessories.

### [POR_OLEN](../../Assets/Resources/RoomArt/Portraits/POR_OLEN.png)

A 38-year-old male river defense officer, sturdy wide shoulders, rugged square face with a short full dark beard, tired deep-set eyes, dark hair neatly short with the very first silver at temples. Very solemn, facing a difficult responsibility. He wears a weathered charcoal and iron-grey military padded coat, a high collar fastened with a small lozenge brass clasp, and a plain utilitarian dark steel pauldron on viewer's right, brass rivets. No helmet or badges, no weapon. Hands down out of frame.
