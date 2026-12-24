## [0.10.7](https://github.com/LaurensDeV/KSArmory/compare/v0.10.6...v0.10.7) (2026-12-24)

### Features

* **pantsir:** drive it on its wheels, with levelling legs on G ([a5ab918](https://github.com/LaurensDeV/KSArmory/commit/a5ab918f108e0846166a4803757bc384de774176))
* **pantsir:** replace the Pantsir-S1 with a realistic model ([e45c01c](https://github.com/LaurensDeV/KSArmory/commit/e45c01cefde7a0420c9d8d72c98d9ac995d52921))

### Fixes

* **f16:** brake on B and stay upright in fast turns on the wheels ([edbc6bb](https://github.com/LaurensDeV/KSArmory/commit/edbc6bb02a6fca1fcdd27bd2aa9c8e721a2c25ae))
* **guns:** flash once a round on a gun slower than the flash lasts ([49bde36](https://github.com/LaurensDeV/KSArmory/commit/49bde362f5679c585c11270afb983c394b0ba8dd))
* **mirv:** keep flying the bus when it loses its signal ([2eb23ba](https://github.com/LaurensDeV/KSArmory/commit/2eb23ba97c49de699b8429c08dacec8d1a5a7f79))
* **rounds:** draw missile fins at full size instead of growing them ([f6837a3](https://github.com/LaurensDeV/KSArmory/commit/f6837a3c19b6f4d82d2c2c76f3b7fcec04ad765d))
* **turret:** settle on a new designation before firing at it ([105cdc6](https://github.com/LaurensDeV/KSArmory/commit/105cdc6ced19bf06b2e8f5cf4ecdedc08fbca262))
* **weapons:** crew weapons when a save loads with the UI hidden ([353ce65](https://github.com/LaurensDeV/KSArmory/commit/353ce65649b2de63af4f339bfc878569deed1f76))

### Build and packaging

* **ksa:** retarget 2026.12.16.6121 ([9c5b988](https://github.com/LaurensDeV/KSArmory/commit/9c5b988157a284247bd6dd42afc46c3fd3a4ec57))

## [0.10.6](https://github.com/LaurensDeV/KSArmory/compare/v0.10.5...v0.10.6) (2026-12-12)

### Features

* **bombs:** add the Mk 82 Snakeye on its own ejector rack ([f42feed](https://github.com/LaurensDeV/KSArmory/commit/f42feed9ce70e737a1bb85c2429b26c3f06ce244))
* **f16:** draw a HUD on the F-16's combiner in the cockpit view ([d5d259c](https://github.com/LaurensDeV/KSArmory/commit/d5d259c67bb6ceaa3b624c2f8012a6aea30069ef))
* **f16:** fly an F-16 with an M61A1 in its wing root ([1f847d5](https://github.com/LaurensDeV/KSArmory/commit/1f847d5973c07d8e103f6bc10a782881ab6fb7d6))
* **gun:** hold auto fire while a designation lays the guns ([1bd86b1](https://github.com/LaurensDeV/KSArmory/commit/1bd86b11767b6b0acbbb6e4ff3bd2b66fbb0c07e))
* **gun:** mark where mouse aim lands, and where the barrel points ([bd458a6](https://github.com/LaurensDeV/KSArmory/commit/bd458a6c9b8ad94e3d21737192845e25e44b275d))
* **rounds:** lag a steering body behind its command and charge its turn ([dcd0053](https://github.com/LaurensDeV/KSArmory/commit/dcd00533839d21a9cb1892fe1927c90f36f41d4b))
* **rounds:** limit fin authority by the air's dynamic pressure ([2669eed](https://github.com/LaurensDeV/KSArmory/commit/2669eede4958d8ab036da5f676cab5bc88512744))
* **turret:** mark the cursor, the gun and the lead under mouse aim ([64395c0](https://github.com/LaurensDeV/KSArmory/commit/64395c028f7f7718078f9a573004b7ebc56b00c1))

### Fixes

* **clouds:** stop the cloud pass rebuilding and leaking every frame ([81a1a06](https://github.com/LaurensDeV/KSArmory/commit/81a1a066fd4c7a034d91df49fc1c6aa24d5d6649))
* **f16:** load the F-16 again on KSA 2026.12.7.6067 ([2259ee1](https://github.com/LaurensDeV/KSArmory/commit/2259ee189e736bc9c515356feaf175ffd36bc65d))
* **feedback:** keep the health check out of the rate limiter ([c59dcc8](https://github.com/LaurensDeV/KSArmory/commit/c59dcc867d13bdb3507169b29197bb0d3f97684b))
* **icbm:** null and turn a short shot's split above the air at cutoff ([f074207](https://github.com/LaurensDeV/KSArmory/commit/f0742070c8d91c22d1164197c1066a14ebff28e4))
* **mirv:** give the MIRV bus an antenna so it keeps control on KSA 6067 ([f52c420](https://github.com/LaurensDeV/KSArmory/commit/f52c42041a6294fc0b9aea6b2f9d9e9c48e37468))
* **model:** turn the inside-out shells on the ALE-47 and IRST outward ([b20970d](https://github.com/LaurensDeV/KSArmory/commit/b20970dd1e933764b4bdc5862028ad1fc436e4ac))
* **rails:** carry a released round about the craft's centre of mass ([6da8e97](https://github.com/LaurensDeV/KSArmory/commit/6da8e972eb51aa782957190968062d29d446201e))
* **visuals:** light a craft under a distant fireball in its own colours ([e2789dd](https://github.com/LaurensDeV/KSArmory/commit/e2789dd7b3be0590dfab1115c7eac5c40e3ad1a8))

### Build and packaging

* **ksa:** retarget 2026.12.7.6067 ([305b4c1](https://github.com/LaurensDeV/KSArmory/commit/305b4c173cfd568878495d7b1e0e0ba939ec8fa8))

## [0.10.5](https://github.com/LaurensDeV/KSArmory/compare/v0.10.4...v0.10.5) (2026-11-24)

### Features

* **icbm:** give a release kick over its cap at the cap, not refuse it ([33304a0](https://github.com/LaurensDeV/KSArmory/commit/33304a0a0df9835cfe19cd38e2aa8a3826cfbfde))
* **icbm:** give the post-boost correction back its clearance waits ([a9b959b](https://github.com/LaurensDeV/KSArmory/commit/a9b959bb9dfadaf2e7b85b4aeb2a446912ced3f6))
* **icbm:** keep every computer-flown rocket's stage figures current ([5d737fc](https://github.com/LaurensDeV/KSArmory/commit/5d737fc3ad6f573d389e62c512e0d89fcffbb584))
* **icbm:** stage past a row of decouplers rather than strand the climb ([419eaf3](https://github.com/LaurensDeV/KSArmory/commit/419eaf37eebb5fa1e77cb5aa1306abcf7a5e4819))
* **icbm:** stand down when somebody else takes the attitude ([1651485](https://github.com/LaurensDeV/KSArmory/commit/1651485eae6406b56d194bbaae580c605cf8c699))
* **mirv:** draw the divert reach the bus actually has ([0f4764b](https://github.com/LaurensDeV/KSArmory/commit/0f4764bdc2dac0cbfe7d412e91b6ee08cbf51abc))

### Fixes

* **sim:** close Lambert's bisection on a short hop across a small angle ([702f5b5](https://github.com/LaurensDeV/KSArmory/commit/702f5b5f6ab39643a9a9ad1bd6b5488bae4c57d2))

### Build and packaging

* **ksa:** retarget 2026.11.25.5949 ([ac1b3b3](https://github.com/LaurensDeV/KSArmory/commit/ac1b3b3d1e35e5a1ac1d1fbb922c941135876094))

## [0.10.4](https://github.com/LaurensDeV/KSArmory/compare/v0.10.3...v0.10.4) (2026-11-19)

### Features

* **mirv:** give each target a burst height, and aim the burst over it ([d6ac454](https://github.com/LaurensDeV/KSArmory/commit/d6ac454d1262fb5c3be644a588c208ebe3fc10ea))
* **mirv:** hold the bus's own engine off until a hop lights it ([c201162](https://github.com/LaurensDeV/KSArmory/commit/c2011624035e0ad0f2cffab110c3c6eb67a566af))
* **mirv:** plan the pad's walk on a coast and a reach the bus will get ([7df768b](https://github.com/LaurensDeV/KSArmory/commit/7df768b6231c474b4f5daff7733949434e5c4de6))
* **mirv:** walk seven targets hundreds of km apart, and say how far ([cfcc00e](https://github.com/LaurensDeV/KSArmory/commit/cfcc00eac03354d34becc09562943cbff94263a9))

### Fixes

* **mirv:** hand KSA's attitude hold back when the computer stands down ([2bfb317](https://github.com/LaurensDeV/KSArmory/commit/2bfb3172a659e685ee6afa4799fdae7f41cf8fcf))

## [0.10.3](https://github.com/LaurensDeV/KSArmory/compare/v0.10.2...v0.10.3) (2026-11-17)

### Features

* **stores:** declare carriages at full size, so part previews show them ([edcf968](https://github.com/LaurensDeV/KSArmory/commit/edcf968f2f975b1bf77c90ac069052bf62d5dbf5))
* **ui:** list a dead craft's rounds still falling, and chase them ([8095682](https://github.com/LaurensDeV/KSArmory/commit/80956824f449fca0d8b87464e9ce583eddc61ebc))

### Fixes

* **aim:** take the cursor into the size the camera unprojects against ([6637fc7](https://github.com/LaurensDeV/KSArmory/commit/6637fc7dfff3bf604e4bcf7da8ba2574f837655c))
* **guns:** lead a target on KSA's own aerodynamic loads ([6c70b33](https://github.com/LaurensDeV/KSArmory/commit/6c70b33c27f130b6e02b393e75850f0103e5aa52))
* **guns:** turn a target under its aerodynamic moment in the lead ([e901cce](https://github.com/LaurensDeV/KSArmory/commit/e901cce29637f79e7624cb20318099ac22975e17))
* **mirv:** start the burn's aim again at each staging in the climb ([6061ecf](https://github.com/LaurensDeV/KSArmory/commit/6061ecf96f937a2a103d3e73d2218ba9fd5eef64))

### Build and packaging

* **ksa:** retarget 2026.11.16.5901 ([3e98c7f](https://github.com/LaurensDeV/KSArmory/commit/3e98c7f3d901b1cbb56cb5669b0140afe469b170))

## [0.10.2](https://github.com/LaurensDeV/KSArmory/compare/v0.10.1...v0.10.2) (2026-11-09)

### Features

* **infra:** route servers.ksarmory.com to the multiplayer list ([4ebf850](https://github.com/LaurensDeV/KSArmory/commit/4ebf850859b22e6de9f3a028a531b31f0c300959))

## [0.10.1](https://github.com/LaurensDeV/KSArmory/compare/v0.10.0...v0.10.1) (2026-11-08)

### Features

* **clouds:** shade a nuclear cloud's folds and its shadow on the ground ([252949a](https://github.com/LaurensDeV/KSArmory/commit/252949ad0b2ad2a1a8944b497873a9b02f800a2b))
* **damage:** armour plates, judged by Lambert's ballistic limit ([f90df10](https://github.com/LaurensDeV/KSArmory/commit/f90df106af5b69991de5c3c1b0504aed934d7710))
* **damage:** hits a tank's wall stops still wear it down ([88ab270](https://github.com/LaurensDeV/KSArmory/commit/88ab27065363f64efc53711ae7cb09967b42f54d))
* **damage:** ram tanks behind others, the exit wall, fragments and duds ([77ce38f](https://github.com/LaurensDeV/KSArmory/commit/77ce38feb94b399c290347ae44c0fd75fa4285d6))
* **damage:** split a full tank by the liquid a round drives through it ([5ad1362](https://github.com/LaurensDeV/KSArmory/commit/5ad136252b0a6a0d693d0d6267b745887ad72548))
* **damage:** tank walls stop hits, and holed gas tanks burst ([80b6793](https://github.com/LaurensDeV/KSArmory/commit/80b679395532d10ccde3b87f6774f3531187a118))
* **tools:** show a moved craft where it will land ([a74e09f](https://github.com/LaurensDeV/KSArmory/commit/a74e09f9a234a4da9d2ae88a801a4d4b1bf53de7))
* **ui:** reopen the panel from StarMap's Mods menu, not a button ([e34042d](https://github.com/LaurensDeV/KSArmory/commit/e34042d4baf41ce3871f988ed0cdd1319222349d))

### Fixes

* **damage:** an inert dart's hole is little wider than the dart ([3eee4f7](https://github.com/LaurensDeV/KSArmory/commit/3eee4f72fdaefe5af2ff01de3fc1dec6f359763b))
* **damage:** judge a dart against a tank wall with holes switched off ([466a804](https://github.com/LaurensDeV/KSArmory/commit/466a8042125787a9eaea4ad866e68b1480b5c75f))
* **damage:** take 2014 aluminium's crack length for every tank wall ([462c84c](https://github.com/LaurensDeV/KSArmory/commit/462c84c01c3639e46c51f8bd17d18560ded04bff))
* **damage:** take thin sheet's fracture toughness for a tank's wall ([856d488](https://github.com/LaurensDeV/KSArmory/commit/856d488bca6662c670e31893f2bd20ace882a61b))
* **effects:** put Core's close crack back under a nuclear bang ([97a6a25](https://github.com/LaurensDeV/KSArmory/commit/97a6a253ba13f97f03d0691cce29ba7eb1a511c5))
* **leaks:** leak through a hole anywhere on a tank's skin ([3c9aed1](https://github.com/LaurensDeV/KSArmory/commit/3c9aed19ea98f5a3da1bb49e529fb878554e002c))
* **leaks:** send a tank's stream out square to the skin ([605e7b8](https://github.com/LaurensDeV/KSArmory/commit/605e7b8138a520282d09cb89be9252627b9c0c31))

### Performance

* **damage:** read each tank's wall once, not on every hit ([050db86](https://github.com/LaurensDeV/KSArmory/commit/050db8663e814fdc975ac121c15c0dbdf4367fcd))

### Build and packaging

* **deps:** require StarMap 0.5.3, the first that starts KSA 5801 ([980d814](https://github.com/LaurensDeV/KSArmory/commit/980d814db5e76add2de242b28273d12ca4ed6aec)), closes [StarMapLoader/StarMap#114](https://github.com/StarMapLoader/StarMap/issues/114)
* **ksa:** retarget 2026.11.10.5801 ([62c6c64](https://github.com/LaurensDeV/KSArmory/commit/62c6c64153e59857c595ca73ec678fe3b63770ba))

## [0.10.0](https://github.com/LaurensDeV/KSArmory/compare/v0.9.9...v0.10.0) (2026-10-29)

### Features

* **damage:** break parts by fragments and size, not by a radius ([cc01811](https://github.com/LaurensDeV/KSArmory/commit/cc01811919f2bf81253a9bade53027c1a98bc3cc))
* **damage:** carry a conventional blast by the air it went off in ([2774d8a](https://github.com/LaurensDeV/KSArmory/commit/2774d8a6f3ab7b37069df408bcb465eb0c9af80f))
* **damage:** hurt engines lose thrust, and hit tanks can catch fire ([81aef29](https://github.com/LaurensDeV/KSArmory/commit/81aef2909b71cf6a0c430b3a7fbcbc47ace95658))
* **damage:** let a burst hurt the craft that fired it and the one flown ([8b594f8](https://github.com/LaurensDeV/KSArmory/commit/8b594f8d7b1e89929085818f1bf2fe45f96d7695))
* **guns:** fire a tungsten dart from the Phalanx and HEI from the M197 ([4b3315b](https://github.com/LaurensDeV/KSArmory/commit/4b3315beb944db26380dbb9cb829deae332485c2))
* **leaks:** burn a burning tank's leak, boil a cryogen's, spray it out ([047ea11](https://github.com/LaurensDeV/KSArmory/commit/047ea1166b5e1cfeb9bd6fe9b953d1d486aabdbd))
* **leaks:** merge close holes into one leak, pour cryogens as liquid ([dc54da0](https://github.com/LaurensDeV/KSArmory/commit/dc54da0fdcc4bb9b6ae585fb77fa73b2e3437f74))
* **leaks:** vent a holed gas tank by its own pressure ([ce55d70](https://github.com/LaurensDeV/KSArmory/commit/ce55d70bcd8300a57e653a39000f8bbfa26aaa36))
* **model:** rebuild the LITENING pod and hang it on the ejector ([3e977dd](https://github.com/LaurensDeV/KSArmory/commit/3e977dd98216462590c4300b5caeed1bb4b411f9))
* **optic:** tuck a parked pod's windows into its nose ([ca0e78c](https://github.com/LaurensDeV/KSArmory/commit/ca0e78c4d017016edbcb5684ae6aa02f3fd76aca))
* **paintball:** mark hits with paint and harm nothing ([3300740](https://github.com/LaurensDeV/KSArmory/commit/3300740577e86a4b5e19cc6454a02fc9d5983ae7))
* **ui:** tidy the panel, the settings and the Teams window ([1c1c5ba](https://github.com/LaurensDeV/KSArmory/commit/1c1c5ba03021372e2c9b5be35d2beaff835f0319))

### Fixes

* **paintball:** paint only what a splat's spray actually reaches ([6d23898](https://github.com/LaurensDeV/KSArmory/commit/6d238989eeed70cbd2ee1032f132cf6cf962d616))
* **radiation:** fill a burst's belt with electrons and clear crew caches ([766f7b9](https://github.com/LaurensDeV/KSArmory/commit/766f7b9e484e09609f970483141b58bdd578e3a1))
* **radiation:** storm-scale a body's own outer belt, not a burst's ([233129c](https://github.com/LaurensDeV/KSArmory/commit/233129c83554264abb9ee8b6fcf9d967f008fc82))
* **rounds:** a round that hits something before its fuze arms is a dud ([877bd65](https://github.com/LaurensDeV/KSArmory/commit/877bd65d9198720e8bdcdcdd9d95430524e818e2))
* **visuals:** draw a burst's aurora in its body's own colours ([4322fd4](https://github.com/LaurensDeV/KSArmory/commit/4322fd4efb7c30c326e90b3e6bfdcf7fe5e5e89c))
* **visuals:** stop a fireball lighting the ground twice past 3 km ([66acef2](https://github.com/LaurensDeV/KSArmory/commit/66acef210ffbe0ba86542360d4f069a91a7226a5))
* **warp:** keep rounds in the air when something else lowers the speed ([e4a2f10](https://github.com/LaurensDeV/KSArmory/commit/e4a2f1072903f343f213b0e20e2d383bc43b1afe))

### Build and packaging

* **ksa:** retarget 2026.10.25.5707 ([8e754ad](https://github.com/LaurensDeV/KSArmory/commit/8e754ad270359d31144d36bdd812fd6b823df8be))
* **package:** copy asset folders whole, subfolders included ([8a11d35](https://github.com/LaurensDeV/KSArmory/commit/8a11d35f0e5039b81acc8566d89961f6d0bb51e5))

## [0.9.9](https://github.com/LaurensDeV/KSArmory/compare/v0.9.8...v0.9.9) (2026-10-27)

### Features

* **model:** give the AIM-120C and AGM-88 rail hangers ([ef01a05](https://github.com/LaurensDeV/KSArmory/commit/ef01a055832873578c277c7fb379429ed80354aa))
* **nuclear:** play the ANNIE film's bang and its flash pickup ([4e903f6](https://github.com/LaurensDeV/KSArmory/commit/4e903f6dbe23de1dd3e95edba5b20e8f6e64c0b7))
* **rails:** an empty Missile Rail that becomes the rail of its missile ([ce75cb4](https://github.com/LaurensDeV/KSArmory/commit/ce75cb4089cd61e86e12bef18824be3144f81c76))
* **rails:** carry an AIM-120C on a LAU-142 ejector ([cc6a86f](https://github.com/LaurensDeV/KSArmory/commit/cc6a86f735f596a87bd0d2ec7c80c2a6f68d0898))
* **rails:** carry each missile on its own rail, the pods on the pylon ([2f16503](https://github.com/LaurensDeV/KSArmory/commit/2f165031258fe2f957f86e5cc3096fe4fe18eec1))
* **rails:** give rocket pods their own rack, rename it Weapon Mount ([edaaabe](https://github.com/LaurensDeV/KSArmory/commit/edaaabe6c9fab490a7c7c6366019674566364cb9))
* **rails:** hang every missile and the B61 from one ejector ([0ff85fb](https://github.com/LaurensDeV/KSArmory/commit/0ff85fb87721ff193cf2c1042a0e57eae64b29b9))
* **rails:** hang the missile rails under a weapons pylon ([8972e70](https://github.com/LaurensDeV/KSArmory/commit/8972e70b199cbbf24f505c06f83f4ad471ba09dc))
* **rails:** show a missile alone until it is attached ([7d2684c](https://github.com/LaurensDeV/KSArmory/commit/7d2684ca2db27cf54084fe9ae539ba76ea4e93eb))
* **rails:** slide missiles off a launch rail, hang pods from the rack ([36ab235](https://github.com/LaurensDeV/KSArmory/commit/36ab2358efd540cdc44f9816a82039b0a1312c15))
* **rockets:** carry Zuni rockets in a LAU-10 and a six-round pod ([f88b7f2](https://github.com/LaurensDeV/KSArmory/commit/f88b7f2c6c6e9724224713b434594161d4926097))
* **rockets:** click the Zuni pods into the weapons pylon ([88b3745](https://github.com/LaurensDeV/KSArmory/commit/88b37455b4467d710292b23d9d7cfcc4a23a17da))

### Fixes

* **model:** rebuild the AIM-120C from a repaired source ([388888a](https://github.com/LaurensDeV/KSArmory/commit/388888a4dc33d18f7d8109955da3442f23cd3e13))
* **model:** stop the AIM-120C reading near-black ([b0ecda2](https://github.com/LaurensDeV/KSArmory/commit/b0ecda28d7546cb511302421921f6f89da3d7b26))
* **model:** turn the AIM-120C's mesh right side out ([f9bd6d4](https://github.com/LaurensDeV/KSArmory/commit/f9bd6d4a5943fe43ac9deba9fd473983bedfee3a))
* **pantsir:** carry the real 1,400 cannon rounds and fire 5,000 a minute ([c138556](https://github.com/LaurensDeV/KSArmory/commit/c138556f35eba603f9de60320a744852f5b3bd57))
* **rails:** click a pylon-free rail into the pylon's station ([d4d5d23](https://github.com/LaurensDeV/KSArmory/commit/d4d5d23915b4113765d80711a3913d7153fdf67c))
* **rails:** push a store over the ejector's stroke, with the arms on it ([4d48c44](https://github.com/LaurensDeV/KSArmory/commit/4d48c440e36c0cf5743c6d43e6fbb81fcb1fadb5))
* **rockets:** seat the Zuni pods on the Weapon Mount the right way round ([c2e33fa](https://github.com/LaurensDeV/KSArmory/commit/c2e33faebac65a9c04b4396b2fcc6d857980694f))
* **rounds:** hold a store straight until it is clear of its launcher ([fda6280](https://github.com/LaurensDeV/KSArmory/commit/fda628094781806a32ca37f3858f78a9a5c1044c))

## [0.9.8](https://github.com/LaurensDeV/KSArmory/compare/v0.9.7...v0.9.8) (2026-10-22)

### Features

* **packs:** declare a beam weapon; the YAL-1 moves to XML ([b80af98](https://github.com/LaurensDeV/KSArmory/commit/b80af9849dad3e13bc14bb8f8d9ef71893ae6db1))
* **packs:** declare a bus's trim, hop and spin; strategic moves to XML ([5eaa903](https://github.com/LaurensDeV/KSArmory/commit/5eaa9036d037ffd00604f9e6cd0d1d10cffd2f88))
* **packs:** declare a gun's drawn gear and sounds; guns move to XML ([10202df](https://github.com/LaurensDeV/KSArmory/commit/10202df897e5089877fc008d23f3b442ccc470af))
* **packs:** declare decoys and dispensers; countermeasures move to XML ([bf98959](https://github.com/LaurensDeV/KSArmory/commit/bf98959205eaa4a3c6366ccfb1a7054a6fa9725c))
* **packs:** declare directors, search sets, IR sensors; sights to XML ([e385c2b](https://github.com/LaurensDeV/KSArmory/commit/e385c2bd6f6ededf22383e57484e7c7d86f07f8a))
* **packs:** let a launcher name its fire-control row; rails move to XML ([39e01c3](https://github.com/LaurensDeV/KSArmory/commit/39e01c309c8464574a60b3d039acd368bce0b025))
* **packs:** let a pack name a round's burst and plume and a gun's flash ([dcd2eff](https://github.com/LaurensDeV/KSArmory/commit/dcd2eff379d158340ca9178b9f53c33c1840c066))
* **packs:** let a pack replace a switched-off built-in on its own part ([eecf7bd](https://github.com/LaurensDeV/KSArmory/commit/eecf7bd8e78e8759ce690dedfb0b016ae009712f))
* **packs:** register a code pack's texts as one unit, and read it once ([a1137e6](https://github.com/LaurensDeV/KSArmory/commit/a1137e6023fb53b8fc40657e9366443a20f646b9))
* **packs:** switch a built-in weapon family off ([ca0f7b4](https://github.com/LaurensDeV/KSArmory/commit/ca0f7b43ff3f4c4d5a801935e6cdb1eaa65ac459))
* **ui:** say restart to apply on the family that needs it ([5a86c16](https://github.com/LaurensDeV/KSArmory/commit/5a86c1607455c653f16bba260485d320d4c9fa9e))
* **ui:** switch every built-in family on or off at once ([09ce299](https://github.com/LaurensDeV/KSArmory/commit/09ce299c2bdaf2bc687df13818f03d74f5bfe3bc))

### Fixes

* **icbm:** say a post-boost miss in the unit that shows it ([166c987](https://github.com/LaurensDeV/KSArmory/commit/166c98765241bcc426f529c4517be1e39d35a0d5))
* **mod:** remove the cloud pass's hook when the mod lets go of the game ([331a21c](https://github.com/LaurensDeV/KSArmory/commit/331a21caa0a1573f58edca7e1c5dc297d6da7ca6))
* **packs:** read a pack's files as one unit ([26bb156](https://github.com/LaurensDeV/KSArmory/commit/26bb15682f8f7ec527ac7ce06a3f78c112c3a1b3))
* **turret:** decide the ring's claims from this frame's rung alone ([f141ae2](https://github.com/LaurensDeV/KSArmory/commit/f141ae2936dc1aa43f5459b3648880118eb76738))
* **ui:** say plainly when no weapon is registered ([f7e6eac](https://github.com/LaurensDeV/KSArmory/commit/f7e6eacd062ae537074b7d02d63fd7444dd970ab))

## [0.9.7](https://github.com/LaurensDeV/KSArmory/compare/v0.9.6...v0.9.7) (2026-10-20)

### Features

* **icbm:** a map window of our own to set targets on ([5b15684](https://github.com/LaurensDeV/KSArmory/commit/5b1568462f658f625e081cf3043b6921badcaebd))
* **icbm:** draw what a warhead does to the ground round each target ([ff4e0a4](https://github.com/LaurensDeV/KSArmory/commit/ff4e0a4eab8152d6433c9167c1032f3d5a4166b7))
* **icbm:** join each rocket's targets and label only the selected one ([9e90063](https://github.com/LaurensDeV/KSArmory/commit/9e90063808084656ca4ebce951362ab3a905bf20))
* **icbm:** make the map a tool you can actually aim with ([1210c35](https://github.com/LaurensDeV/KSArmory/commit/1210c35d4185fcaebce137a27feacf037aac77f9))
* **icbm:** set ballistic targets by clicking the ground-track map ([9294474](https://github.com/LaurensDeV/KSArmory/commit/929447439c09e946548db28e4af11df486df49e0))
* **icbm:** weight the warheads by clicking the map ([d1ea7c0](https://github.com/LaurensDeV/KSArmory/commit/d1ea7c032c2e6f2b77bcb9acb6de0233a869fc84))
* **mirv:** declare the heavy post-boost bus ([edc9256](https://github.com/LaurensDeV/KSArmory/commit/edc92569ea862cb35b0bf4f9bd8ba4598d5bbeee))
* **mirv:** let a bus be sent to seven places, one per post-boost RV ([1eb4ccd](https://github.com/LaurensDeV/KSArmory/commit/1eb4ccdad9d39b1cc007b7cad8737ded2b421ccf))
* **mirv:** release every RV nose-first along the airflow it will meet ([5dd6e44](https://github.com/LaurensDeV/KSArmory/commit/5dd6e4425a69dc19b8b02245dde880339f2f8163))
* **mirv:** replace the Heavy MIRV Bus with the seven-RV bus ([54a4868](https://github.com/LaurensDeV/KSArmory/commit/54a4868293decfaa1597f68aa77c0dd3b6e6afcb))
* **nuclear:** light a burst's aurora on KSA's own field, drawn as KSA's ([1d4f477](https://github.com/LaurensDeV/KSArmory/commit/1d4f4770fc36178429bf32c0fd699c7fc232901b))
* **nuclear:** make bursts radioactive on KSA's Radiation gauge ([c3ae81a](https://github.com/LaurensDeV/KSArmory/commit/c3ae81a08d4f527bdb132f5aab8991a60368f903))
* **optic:** add the YAL-1 nose turret as a roll-nod director ([d236fec](https://github.com/LaurensDeV/KSArmory/commit/d236fecf7f00245db333a267575804c8d7b7f627))
* **optic:** draw the YAL-1's beam as a green column on the GPU ([1a726fa](https://github.com/LaurensDeV/KSArmory/commit/1a726faf07eaf037be18d5e628bb49e005c0a9e7))
* **optic:** draw the YAL-1's beam as the light it scatters ([9f2f9e3](https://github.com/LaurensDeV/KSArmory/commit/9f2f9e36ea1d3ad0e8411a4461c9fec7a964afff))
* **optic:** fire the YAL-1's laser as a weapon from cued-only directors ([feb8cf6](https://github.com/LaurensDeV/KSArmory/commit/feb8cf6eb30dc9e4933f9d74e848c0b3c03c5d78))
* **optic:** fire the YAL-1's megawatt beam ([1559888](https://github.com/LaurensDeV/KSArmory/commit/1559888ca8e832ef731c18db00947ef0f5f95c42))
* **optic:** stop the YAL-1's beam in overcast and light the cloud base ([d71b1ae](https://github.com/LaurensDeV/KSArmory/commit/d71b1ae232324f10bb5c224654f945ae4b6f6f4d))
* **optic:** zoom the YAL-1's turret to its telescope's 1 mrad field ([ef004f7](https://github.com/LaurensDeV/KSArmory/commit/ef004f796089e0a914345aa118e18ed3d40a1805))
* **rounds:** light a reentry vehicle's spin motors clear of its bus ([9b380ad](https://github.com/LaurensDeV/KSArmory/commit/9b380ad188029cade0825ddabe40afd65d76dbec))
* **rounds:** spin the post-boost bus's RVs on their base motors ([aab4f11](https://github.com/LaurensDeV/KSArmory/commit/aab4f11205c4bae7d89c3327655535e1bf5ad03c))
* **sensor:** an infrared search part with a head that turns ([619ca93](https://github.com/LaurensDeV/KSArmory/commit/619ca93f98de3700e824d420eb109f6818df29af))
* **ui:** show what each IRST holds and where a director's cue came from ([3fa640d](https://github.com/LaurensDeV/KSArmory/commit/3fa640d6513797a9922ab1c500b1e5eabc04cdc7))

### Fixes

* **camera:** lean the chase off the axis KSA's camera cannot cross ([ad49f3b](https://github.com/LaurensDeV/KSArmory/commit/ad49f3bb436f2799c6225bf0b8ab435d5b71a298))
* **gun:** hold a designated craft's ground contact through a bounce ([231564a](https://github.com/LaurensDeV/KSArmory/commit/231564a5d2d869f22f999c702ff97accb958cfa2))
* **icbm:** fit the map to its shape instead of stretching it ([655f1f8](https://github.com/LaurensDeV/KSArmory/commit/655f1f8fbefc6aa9d1ba7e4e8b632e29201ca41d))
* **icbm:** judge the map's dateline against the world, not the zoom ([aa5c7fb](https://github.com/LaurensDeV/KSArmory/commit/aa5c7fb02dab6d31cc27c3ea7d75884a571b1441))
* **icbm:** let a drifting hold drop KSA's own attitude hold too ([dcdb5a7](https://github.com/LaurensDeV/KSArmory/commit/dcdb5a70b0f804d190923eb9dbaa695b75a15823))
* **icbm:** say when a click will replace the target set, not add to it ([1703ef9](https://github.com/LaurensDeV/KSArmory/commit/1703ef91b30aa7b1f3e3673cc77ff130edfe0d2a))
* **mirv:** hold the coast warp off while warheads are in the air ([43a28da](https://github.com/LaurensDeV/KSArmory/commit/43a28da411ecd451bf605b53a540edf009584bf3))
* **mirv:** judge the aim's departure before carrying it to the release ([a9de731](https://github.com/LaurensDeV/KSArmory/commit/a9de731a221bff5f009f11f66b35b2fc1ce2e981))
* **model:** bake the YAL-1's seam and markings without stair-steps ([b59a7a5](https://github.com/LaurensDeV/KSArmory/commit/b59a7a574b2a09006ea27f926b6af8e5ccf5f977))
* **model:** paint the YAL-1 window as a telescope, not an eye ([ebe5d3b](https://github.com/LaurensDeV/KSArmory/commit/ebe5d3b59ed7d5e3663538c8905d990d4906d5c6))
* **model:** take the orange off the reentry vehicle's outer skin ([006535c](https://github.com/LaurensDeV/KSArmory/commit/006535cda9b16727b321bc9b10633ab92588d448))
* **optic:** draw the YAL-1 beam into open sky and fade it with the air ([74cab97](https://github.com/LaurensDeV/KSArmory/commit/74cab97b1f310da081562d975af91f5d91823623))
* **optic:** draw the YAL-1's beam as a rod, not a wall ([a2ef94e](https://github.com/LaurensDeV/KSArmory/commit/a2ef94e5505aa94442d3ac11d67d4b92afa7d288))
* **optic:** hide the YAL-1 beam behind the cloud deck it climbs into ([16d494b](https://github.com/LaurensDeV/KSArmory/commit/16d494b9e08a787f2711729c85a8b8d541b05a64))
* **optic:** let a shift-click reach every director on the craft ([29be751](https://github.com/LaurensDeV/KSArmory/commit/29be7514468a27ee64985e942348ef9515b6cf3f))
* **packs:** name the refusal behind an unresolved pack reference ([6d8173a](https://github.com/LaurensDeV/KSArmory/commit/6d8173afb253a25f8538f237c4daf25c364daaa4))
* **parts:** list the YAL-1 turret under Weapons, not Sensors ([2405e31](https://github.com/LaurensDeV/KSArmory/commit/2405e31a13d50cefde97d8f66710798d4acaa191))
* **rounds:** draw a round far from its launcher placed off the camera ([f85f53f](https://github.com/LaurensDeV/KSArmory/commit/f85f53fd3927cb70264996146e9b1f07ea831703))
* **sensor:** show the IRST's head behind its glass ([2a1851b](https://github.com/LaurensDeV/KSArmory/commit/2a1851b0d2f12785437c7d8306cf68640687bf0d))
* **sight:** draw the sight's text on whole pixels ([5a3db50](https://github.com/LaurensDeV/KSArmory/commit/5a3db50d58327acb135de67995b95fed7f3d12a4))
* **ui:** call the YAL-1's beam supply chemicals, not a magazine ([24bda23](https://github.com/LaurensDeV/KSArmory/commit/24bda23b58f8601ba90a0ce778349f6e625f5c90))
* **ui:** list the YAL-1's turret once, not twice ([d7f45af](https://github.com/LaurensDeV/KSArmory/commit/d7f45afa4086ee6fb6122d98ac11329422ffc899))
* **ui:** spawn test targets past a craft with no weapons system ([feaf1d5](https://github.com/LaurensDeV/KSArmory/commit/feaf1d5b90ef0f89cd08be71d584d6fe98982a1d))
* **ui:** stand the lock cue down over a spent launcher's rounds ([218b863](https://github.com/LaurensDeV/KSArmory/commit/218b8631b988486684e842b63fa117e01df8cf46))

### Build and packaging

* **ksa:** retarget 2026.10.19.5638 ([f553c09](https://github.com/LaurensDeV/KSArmory/commit/f553c09177de6f36b31c1e3be078de1f2a8f7a10)), closes [StarMapLoader/StarMap#91](https://github.com/StarMapLoader/StarMap/issues/91)

## [0.9.6](https://github.com/LaurensDeV/KSArmory/compare/v0.9.5...v0.9.6) (2026-10-13)

### Features

* **icbm:** keep the computer's targets and settings in the save ([ab8c9ce](https://github.com/LaurensDeV/KSArmory/commit/ab8c9cea1ca7107eeca5129ab2fc427d6b2745d8))
* **icbm:** let the trim wait out the spent stack before closing on it ([5e8db1a](https://github.com/LaurensDeV/KSArmory/commit/5e8db1a0cfcf77d16724d086825d3c862f13d879))
* **icbm:** show what the shot needs against what the stack has ([542168e](https://github.com/LaurensDeV/KSArmory/commit/542168e3c52464083897bba02ad6a1e7b306dc15))
* **icbm:** wait out the spent stack, and trim through a held keyboard ([b78feb5](https://github.com/LaurensDeV/KSArmory/commit/b78feb562448dc089ebb30745b52538fcd1db902))
* **mirv:** spend the split reserve on a walk's later hops ([b9cac9f](https://github.com/LaurensDeV/KSArmory/commit/b9cac9f5ceabef0e213a942f1425b163708a133e))
* **ui:** say on the Ballistic tab where the warheads burst ([ca7c15c](https://github.com/LaurensDeV/KSArmory/commit/ca7c15ce1ab85851150f95b8723ba3d099198409))

### Fixes

* **effects:** pick warhead presets on Core's resized conflagration ([fd746eb](https://github.com/LaurensDeV/KSArmory/commit/fd746ebabda8993596dd7c25a06d231849932c14))
* **icbm:** add the release kick where it happens, keep a recent aim, on ([9e28640](https://github.com/LaurensDeV/KSArmory/commit/9e286404bd13b966e56536c0063575de823b692c))
* **icbm:** hand a stack outrunning its shot to the closed loop, on ([1586a87](https://github.com/LaurensDeV/KSArmory/commit/1586a87dd56398e60a98690a7177a03ca47782f8))
* **icbm:** hold for a burn window without losing it or the jets ([b2cd576](https://github.com/LaurensDeV/KSArmory/commit/b2cd5761e7d930815c5e3ce7b964ee317923df17))
* **icbm:** keep a hold's burn window, and light it only once turned ([d117411](https://github.com/LaurensDeV/KSArmory/commit/d1174117c1b321e5e31c8c36ac18f33d36499b14))
* **icbm:** land a long coast from orbit on its aim, not its clock ([39d7a4e](https://github.com/LaurensDeV/KSArmory/commit/39d7a4e0f1042c639b29d3f5a7b7388986c9dd23))
* **icbm:** latch a burn's arrival after its solids, from orbit too ([183c4ba](https://github.com/LaurensDeV/KSArmory/commit/183c4badcc5c1215ba2849858ea801a4b8f0a6c1))
* **icbm:** let a coast warp while nothing is correcting ([ad02a27](https://github.com/LaurensDeV/KSArmory/commit/ad02a273c1ca0da8aa2b8563169f9dd15cb4a8de))
* **icbm:** let an orbital hold warp to its burn window ([2066f3f](https://github.com/LaurensDeV/KSArmory/commit/2066f3fa1bda548b1b2a485605f84c9171929130))
* **icbm:** light a held burn at real time, not inside a warp ([64d411f](https://github.com/LaurensDeV/KSArmory/commit/64d411fe6d853c0ef1051d4e438bc90497cbe5c5))
* **icbm:** move a release staged too early to the end of the list ([02f37ba](https://github.com/LaurensDeV/KSArmory/commit/02f37ba62a3444990f079858f077d82d847e3362))
* **icbm:** pulse a throttle below the floor rather than break the stack ([5ac7e5d](https://github.com/LaurensDeV/KSArmory/commit/5ac7e5dba5ad31ea786b4b2e47179578f59dac38))
* **icbm:** push a liquid stack's stalled cutoff through at 25 km ([3d4f416](https://github.com/LaurensDeV/KSArmory/commit/3d4f416d251a5a48fc272ba56b995af5efe7fee2))
* **icbm:** retrim a refused bus onto the cheapest arrival, not none ([4a07bce](https://github.com/LaurensDeV/KSArmory/commit/4a07bceb5a40122add40c82bced0ec05b99d7c39))
* **icbm:** stop the stack wait holding long shots' post-boost correction ([516d301](https://github.com/LaurensDeV/KSArmory/commit/516d301f8e66859d6875af0e72d987e4df72c9db))
* **icbm:** turn a holding stack onto its burn just in time ([0905442](https://github.com/LaurensDeV/KSArmory/commit/090544254ba05c65a74baebdfc8127ea9d6c2bdc))
* **icbm:** turn into the airflow before dropping a spent stage in air ([87c6a29](https://github.com/LaurensDeV/KSArmory/commit/87c6a298b45de60655168337e7eace9cceac735f))
* **mirv:** end the stack wait once the first warhead has left ([ac92bca](https://github.com/LaurensDeV/KSArmory/commit/ac92bca0ef3d4931b4ac7ad735235ccad1885e0a))
* **mirv:** price a multi-target walk at what the bus actually spends ([016a5f3](https://github.com/LaurensDeV/KSArmory/commit/016a5f346433a7d8560b1bb06a4326c4516e6af7))
* **mirv:** stop the coast's warp early enough for a walk to hop ([ea87a76](https://github.com/LaurensDeV/KSArmory/commit/ea87a76cd83a1807432931a8537fae295feb1f9a))
* **rings:** stop stacked targeting rings compounding into a glow ([076a9ef](https://github.com/LaurensDeV/KSArmory/commit/076a9ef7ff73f18c467e0465a483d474502c42b2))
* **settings:** follow the save the game loaded and wrote ([c4196c9](https://github.com/LaurensDeV/KSArmory/commit/c4196c99f03caf09e121e4552acc23f82bcbda86))
* **ui:** say a holding bus's impact comes after its burn ([cf25c1e](https://github.com/LaurensDeV/KSArmory/commit/cf25c1e8acb3f116384ff6fb18c19557cb746423))

### Build and packaging

* **ksa:** retarget 2026.10.10.5554 ([ec1fe4e](https://github.com/LaurensDeV/KSArmory/commit/ec1fe4e6ce583d41bc47ad49618683d8ea7e4d61))
* **ksa:** retarget 2026.10.13.5602 ([c4528ee](https://github.com/LaurensDeV/KSArmory/commit/c4528ee5713ac3c611fc6d68f7f078a585837499))
* **saves:** remove the startup save repair after its one release ([5e1cab3](https://github.com/LaurensDeV/KSArmory/commit/5e1cab3a201584314aefbd685874c6f558cb7e08))

## [0.9.5](https://github.com/LaurensDeV/KSArmory/compare/v0.9.4...v0.9.5) (2026-10-06)

### Features

* **bombs:** painted sight rings, and steer the last bomb in its reach ([db8fdcb](https://github.com/LaurensDeV/KSArmory/commit/db8fdcb446f0be32f3f7585b95917939979ab125))
* **clouds:** a burst in dry air raises no white cloud and glows purple ([ca9ce16](https://github.com/LaurensDeV/KSArmory/commit/ca9ce167bf9591b69a6178e45f639be4cfc74a5c))
* **clouds:** air bursts, Tsar Bomba and the high-altitude sky ([a01f6b3](https://github.com/LaurensDeV/KSArmory/commit/a01f6b3237752a10ece81a5cd312650d03a5b73a))
* **clouds:** hold a burst's debris in the field above the air ([85353fa](https://github.com/LaurensDeV/KSArmory/commit/85353fa85fd7abf15ddfa34a399e88d73ed0034a))
* **clouds:** send Teak's red wave out from a burst high in the air ([5654983](https://github.com/LaurensDeV/KSArmory/commit/5654983b7c10efa826f427f0912c806e471a65c0))
* **countermeasures:** flare and chaff dispensers that decoy seekers ([336db7c](https://github.com/LaurensDeV/KSArmory/commit/336db7c34ce37ac5e3d3a57d993a170d7ad04bb5))
* **damage:** give every part health and a damage scale ([9e0f403](https://github.com/LaurensDeV/KSArmory/commit/9e0f4034eb802a985ccbec60666464285dbf98ee))
* **flash:** a burst's heat and light by the air it went off in ([b463c5f](https://github.com/LaurensDeV/KSArmory/commit/b463c5f5e89deb52bf31d437159b7c0b34d391af))
* **gun:** add the M197 chin turret ([83c5ca6](https://github.com/LaurensDeV/KSArmory/commit/83c5ca6ec1cb1552bd9c39d9cd9fe2b8772967d8))
* **gun:** draw every shell in the air, with no limit on how many ([3635e9a](https://github.com/LaurensDeV/KSArmory/commit/3635e9a0bbb2a982198781bda8b17478f8df8a63))
* **gun:** draw tracers in the shader pass, and smoke where shells burst ([864db56](https://github.com/LaurensDeV/KSArmory/commit/864db569f2138c803a5c017bc625ff92e0aa2089))
* **guns:** leave shell holes in the hulls they strike ([d03f445](https://github.com/LaurensDeV/KSArmory/commit/d03f445c4b6f85dcab36a758c172d44b2f90b6b4))
* **icbm:** keep the throttle moving while a window has the keyboard ([419b901](https://github.com/LaurensDeV/KSArmory/commit/419b9016098a019f94eb6c71ded60026d1b5bbcf))
* **icbm:** land short shots to millimetres, no spin after the boosters ([d76bfcc](https://github.com/LaurensDeV/KSArmory/commit/d76bfccfcb1eec1173697606371cc5cb11e665d0))
* **icbm:** paint the MIRV aim and target rings on the ground ([2c04de3](https://github.com/LaurensDeV/KSArmory/commit/2c04de3c05842dddc5a0bbf97d3189ff65e7a4bb))
* **icbm:** say when a short shot's cutoff has stalled ([696f509](https://github.com/LaurensDeV/KSArmory/commit/696f509f25bfd1a9bc3294fc34a7390f5c673707))
* **iff:** a craft's name no longer puts it on a team ([e3d6cfb](https://github.com/LaurensDeV/KSArmory/commit/e3d6cfbb63b6d7abf611623a113bf6a382e05d2e))
* **radar:** hostiles show their heading, and the scope fits the set ([c2e9fe5](https://github.com/LaurensDeV/KSArmory/commit/c2e9fe540389ea2670f7df43f6221a92e8098256))
* **rounds:** a destroyed launcher's rounds keep their bodies ([c3701e9](https://github.com/LaurensDeV/KSArmory/commit/c3701e904408d5926ae8b4ebbf71b960c647c2e4))
* **saves:** repair saves listing subparts a part no longer declares ([2f0f885](https://github.com/LaurensDeV/KSArmory/commit/2f0f88529599e2ec94695eb24cf9a4a781b7aa68))
* **stations:** one sight, one row and one mark per weapon ([aae1732](https://github.com/LaurensDeV/KSArmory/commit/aae1732930956759e9a6086a891fde89044e9ddd))
* **tanks:** leak fuel from holed tanks ([4329c5e](https://github.com/LaurensDeV/KSArmory/commit/4329c5eda2fe24a44da72557f09293fddf2e9935))
* **tuning:** cap the B61 at 340 kt and say charges in kt and Mt ([6c3db7b](https://github.com/LaurensDeV/KSArmory/commit/6c3db7b1e2a8ee19065271bd469de451d568e525))
* **turret:** sweep each gun's travel against its own craft ([d40a674](https://github.com/LaurensDeV/KSArmory/commit/d40a674a80788fffb1453f9bfa3e83c3130aec6a))
* **ui:** one section per weapon, a weapon picker beside FIRE, less text ([50eeec1](https://github.com/LaurensDeV/KSArmory/commit/50eeec15cdc805c492cd0349556cab0033f40b73))

### Fixes

* **blast:** judge a high burst's damage on what its air leaves of it ([842967b](https://github.com/LaurensDeV/KSArmory/commit/842967bec2c9bb3bed14ed1d216a8b2bc75c0459))
* **blast:** run each burst's front in the air it went off in ([38901d5](https://github.com/LaurensDeV/KSArmory/commit/38901d557c96deab391c7512412e7d3cade6aa69))
* **bombs:** publish the tail kit's reach only as a whole solve ([8e7e1bf](https://github.com/LaurensDeV/KSArmory/commit/8e7e1bf425a414d66ff7337c5b1e0b245eb5a914))
* **camera:** stop reporting the chase's cut to an observer as a fault ([45e6212](https://github.com/LaurensDeV/KSArmory/commit/45e6212e08ccdb892740d43e197a5203687b22e9))
* **clouds:** draw a nuclear cloud at the size the laws give it ([b1bf6ac](https://github.com/LaurensDeV/KSArmory/commit/b1bf6ac1c6e36b298d2f796115c35c399cc20ea9))
* **clouds:** draw every burst's sky, and stop the aurora jumping ([4b4a6db](https://github.com/LaurensDeV/KSArmory/commit/4b4a6dbeb29127a7eda7e3a798fa7980b44a45ad))
* **clouds:** keep the Wilson cloud, with its density set by its size ([b450914](https://github.com/LaurensDeV/KSArmory/commit/b4509140a0c79975d87d8250a7309d9bc131dded))
* **clouds:** let the fireball go out instead of switching it off ([98afcf6](https://github.com/LaurensDeV/KSArmory/commit/98afcf6397a7b250e18e3f3a6d4757fc0e4fb60e))
* **clouds:** one glow, aurora and fireball light for a bus's salvo ([df63dbd](https://github.com/LaurensDeV/KSArmory/commit/df63dbd15e963016c9ab508284d77ce3bde4f05b))
* **clouds:** place the X-ray layer and aurora by the air above them ([11bb14f](https://github.com/LaurensDeV/KSArmory/commit/11bb14fd2838fe9caf1d016aa69a0171e3be65fb))
* **clouds:** stand a nuclear cloud for eight minutes rather than four ([0633447](https://github.com/LaurensDeV/KSArmory/commit/0633447f757d852b9ee689dc3fbcea9e1f253097))
* **clouds:** stop drawing the Wilson cloud KSA's particles lit black ([f019988](https://github.com/LaurensDeV/KSArmory/commit/f019988cda65aeaa6d9dd929c414601dbb4a1644))
* **clouds:** thin an ageing nuclear cloud by 15% rather than 35% ([2df15c1](https://github.com/LaurensDeV/KSArmory/commit/2df15c106b8a121338b89b5ce475ada29953f0e2))
* **clouds:** widen a nuclear cloud as it rises, not with the blast ([e1ee98e](https://github.com/LaurensDeV/KSArmory/commit/e1ee98e256ba3654af43d35ace5ccb11edc3aac9))
* **fire:** a loaded bomb rack reads clear rather than holding fire ([0eb938d](https://github.com/LaurensDeV/KSArmory/commit/0eb938d18c62166345b2a5125d743c615dedb7f3))
* **gun:** fade the rounds between tracers with the sun ([4709f86](https://github.com/LaurensDeV/KSArmory/commit/4709f863624c379dca1e12ff6138faef506843b1))
* **gun:** find a gun's reach however far the aim point is ([20ac357](https://github.com/LaurensDeV/KSArmory/commit/20ac3578ac86663fd7e82a534bbf5556a60a5a1a))
* **gun:** let a burst fired by hand run on while the gun is swept ([7ad58fb](https://github.com/LaurensDeV/KSArmory/commit/7ad58fb89dc85113469b3b235e3b9c84ae3e6ed2))
* **guns:** test a gun's line of fire across its whole craft ([2548fb4](https://github.com/LaurensDeV/KSArmory/commit/2548fb48ed73e65e9b3061e5fc7de8c4049efedf))
* **icbm:** fly ballistic shots of any range by default ([56ecc03](https://github.com/LaurensDeV/KSArmory/commit/56ecc03b0dd991b695bc8e90438856602e8cc709))
* **icbm:** hold the flown rocket's aim correction until its solids burn ([87a4e02](https://github.com/LaurensDeV/KSArmory/commit/87a4e020f8a1dcb069f128cce9f8e3ec7cf55889))
* **icbm:** keep saying how short a burn ended after the first frame ([0483b59](https://github.com/LaurensDeV/KSArmory/commit/0483b59a7ca18703ad45433773e715763c62717e))
* **icbm:** kick a long shot off its probe miss up to 1 m/s ([110c56a](https://github.com/LaurensDeV/KSArmory/commit/110c56ac9ec7c17eefcf898ba4d9d59364e2635a))
* **icbm:** kick short shots off the probe miss after the trim too ([d1ec327](https://github.com/LaurensDeV/KSArmory/commit/d1ec327ca532c516811c5b800d6fc10a03cee333))
* **icbm:** let a bus with six targets walk between them ([a7f49a4](https://github.com/LaurensDeV/KSArmory/commit/a7f49a4c2ec3078be136715e5edfebc679900709))
* **icbm:** let a short shot's backstop hand up to 10 m/s to the trim ([3d5ea59](https://github.com/LaurensDeV/KSArmory/commit/3d5ea59bac1105b80fad064bafd0407e3b6ad881))
* **icbm:** read the ground at the aim, not ahead of it, after cutoff ([aa64d11](https://github.com/LaurensDeV/KSArmory/commit/aa64d111599af026dea510d0cfe8bd7c96b9fffe))
* **icbm:** release through the bus, not the weapon the panel selected ([5f76193](https://github.com/LaurensDeV/KSArmory/commit/5f76193a06676dc493ace751323147e7daf9c2c9))
* **icbm:** stop a walking bus spending its trim budget on overshoot ([3b4b4f6](https://github.com/LaurensDeV/KSArmory/commit/3b4b4f6ff5d2ceba0c302e166aaac3a6b84a5dfb))
* **icbm:** stop crewing a spare computer on a spent stage ([5812793](https://github.com/LaurensDeV/KSArmory/commit/581279374630ffe658cdfa876461fa27a17f7c2e))
* **log:** print a round's miss to a tenth of a metre ([90422a6](https://github.com/LaurensDeV/KSArmory/commit/90422a627ba003ad014a5b3a194cc7a76422a294))
* **radar:** let the Phalanx and the 5"/54 see as low as they can shoot ([3a0dba2](https://github.com/LaurensDeV/KSArmory/commit/3a0dba233656e2e3c1f9141ebb6c7bd9a93a3c72))
* **reload:** only the Pantsir refills itself ([a0f5f3c](https://github.com/LaurensDeV/KSArmory/commit/a0f5f3c306d5411a2f4257b721db948024f2a673))
* **render:** hide the fireball's glare behind whatever is in front of it ([062f330](https://github.com/LaurensDeV/KSArmory/commit/062f330169b19b573941bc0a1f15e47cbf30fa3d))
* **sound:** hear a burst at its body's speed of sound, shake by its gain ([baa4cca](https://github.com/LaurensDeV/KSArmory/commit/baa4cca627aaf6a55551d9008d912465dd3cd1da))
* **sound:** hear and feel a high burst when its front arrives ([5112f98](https://github.com/LaurensDeV/KSArmory/commit/5112f98570ba7f94942bd9ee049446f473d67896))
* **sound:** keep the guns audible through a string of explosions ([2dab040](https://github.com/LaurensDeV/KSArmory/commit/2dab040b85013fbac37b09eecad0e17f5bf94160))
* **ui:** let a click on the world act with the UI hidden ([1ef11f5](https://github.com/LaurensDeV/KSArmory/commit/1ef11f534fb78ae01adea3d09dc34334fae0bfbd))
* **ui:** stop telling players a craft's name decides its team ([9941a52](https://github.com/LaurensDeV/KSArmory/commit/9941a52e1c6e831f08cf3b0e49e894ac7a7d2e21))
* **weapons:** keep a destroyed craft's weapons on it until retired ([aadb9b1](https://github.com/LaurensDeV/KSArmory/commit/aadb9b13d71443f6603d183c5285ebc5d850032d))
* **weapons:** keep a launcher's magazine when its craft dies around it ([52a176f](https://github.com/LaurensDeV/KSArmory/commit/52a176f7b4b0e03cb8c29fd528786baf58268744))

### Performance

* **clouds:** draw at most four sky dispatches, each kind's best first ([7c536ac](https://github.com/LaurensDeV/KSArmory/commit/7c536acd7b06c2aa4bebc5474c2275bd4441d9f5))
* **clouds:** march a cloud's steps by the chord, not a fixed 48 ([bdd9ff6](https://github.com/LaurensDeV/KSArmory/commit/bdd9ff61c119dbe6498960bcc0bbe857caef1d17))
* **clouds:** march the aurora for a tenth of what it cost ([68e4a54](https://github.com/LaurensDeV/KSArmory/commit/68e4a544db274685ac1f25a81a0cbd9b0bef154e))
* **fire:** compile the kill path at load, off the frame ([aa48f97](https://github.com/LaurensDeV/KSArmory/commit/aa48f976a0bd94b4b44b76f6f3befb0142a9aff0))

### Build and packaging

* **ksa:** retarget 2026.10.7.5541 ([7bb32c5](https://github.com/LaurensDeV/KSArmory/commit/7bb32c558d932ab1145e6abc10eb996a3e1142b1))

## [0.9.4](https://github.com/LaurensDeV/KSArmory/compare/v0.9.3...v0.9.4) (2026-09-24)

### Fixes

* **clouds:** keep the cloud inside its own blast front ([c85e8c7](https://github.com/LaurensDeV/KSArmory/commit/c85e8c7506a7ac57ea02197dc2255c38149dc8e2))
* **fire:** hold fire on a lock past the seeker's gimbal limit ([54c1c42](https://github.com/LaurensDeV/KSArmory/commit/54c1c42d3bf3d064f4263206f44514150702f9cb))
* **icbm:** label the mid-burn prediction as the burn as planned ([ee0fc3e](https://github.com/LaurensDeV/KSArmory/commit/ee0fc3ebcda4d6d1b6bf0a76eaaf84194425081f))

## [0.9.3](https://github.com/LaurensDeV/KSArmory/compare/v0.9.2...v0.9.3) (2026-09-24)

### Build and packaging

* **ksa:** retarget 2026.9.22.5482 ([3a2f79c](https://github.com/LaurensDeV/KSArmory/commit/3a2f79c05ff12c48f3a5afb7cc51f84e6858c18c))

## [0.9.2](https://github.com/LaurensDeV/KSArmory/compare/v0.9.1...v0.9.2) (2026-09-23)

### Features

* **audio:** hear a bigger burst as a longer, deeper roll ([152e00f](https://github.com/LaurensDeV/KSArmory/commit/152e00fcc60c09cbace9be7ac4ab7b1c21a3a3c9))
* **camera:** watch a nuclear burst for as long as it is doing something ([5fbe109](https://github.com/LaurensDeV/KSArmory/commit/5fbe10978febd12054119672199fb43b63ce841e))
* **chase:** cut to an observer to watch a nuclear burst ([d8655a2](https://github.com/LaurensDeV/KSArmory/commit/d8655a2ab169049dae2f6311a3f1d8dcf3565d19))
* **damage:** break parts under fronts together, spare the tipped ([2782b4b](https://github.com/LaurensDeV/KSArmory/commit/2782b4bad789e22deb4267e768463f36460edf07))
* **damage:** dent a part once when several blast fronts reach it ([641f79c](https://github.com/LaurensDeV/KSArmory/commit/641f79c6868ef4f67b04f89d28015190fed83620))
* **damage:** dent and throw dust as the blast front arrives ([d9d0411](https://github.com/LaurensDeV/KSArmory/commit/d9d04117581a18f30fc4b08640811ce2fe621eed))
* **damage:** dent to the blast radius and shove craft with the wind ([67a7177](https://github.com/LaurensDeV/KSArmory/commit/67a7177f840d1f1ceae7675a0581819f3a39bc0e))
* **damage:** dent what a blast loads short of breaking ([b50dd21](https://github.com/LaurensDeV/KSArmory/commit/b50dd21e3e7dfe493f22b84e2fc90ed77c288567))
* **debug:** capture what you see for whoever is diagnosing it ([b255d62](https://github.com/LaurensDeV/KSArmory/commit/b255d62b48f0ebfdfa27f4a4161f48db45075bfa))
* **icbm:** a stalled pulse phase falls back to holding, on by default ([46ccb37](https://github.com/LaurensDeV/KSArmory/commit/46ccb372e1ca6a8c1a33158b91d3ff434bd42ad9))
* **icbm:** draw the bus's reach, and refuse a click outside it ([9b137dc](https://github.com/LaurensDeV/KSArmory/commit/9b137dc8f3b8029a1a908a3f164050c8447d6a85))
* **icbm:** fly the bus between targets and release each one's warheads ([49f62a7](https://github.com/LaurensDeV/KSArmory/commit/49f62a794a7fe8ac594e47f6d42415ada727d02f))
* **icbm:** list a bus's targets, and let a coasting one take more ([750eecd](https://github.com/LaurensDeV/KSArmory/commit/750eecd94e407ac36fd4c7fe013859356c831322))
* **icbm:** place a bus's targets before launch, aimed at the farthest ([9632d9e](https://github.com/LaurensDeV/KSArmory/commit/9632d9eb39c247809a17ff9c85dc4044cf66a457))
* **nuclear:** bend the light at the blast front ([2fd734a](https://github.com/LaurensDeV/KSArmory/commit/2fd734a6c725184a3cabd3817e421964fd5eaca7))
* **nuclear:** draw every blast front and feel every one pass ([ade3e52](https://github.com/LaurensDeV/KSArmory/commit/ade3e52099024a3b3fe3e9ebd50539b97ec0b26d))
* **nuclear:** shake the view as a blast front passes the camera ([a5c516c](https://github.com/LaurensDeV/KSArmory/commit/a5c516cfaaf70cd1f8dab09f4e8250e7401271fb))
* **radar:** black out a radar beam that crosses a fireball's air ([b1beaa2](https://github.com/LaurensDeV/KSArmory/commit/b1beaa23d39dde8290a67fa87cc2bf9776f4b4b2))
* **render:** a burst behind you is not a burst in your eyes ([96ca482](https://github.com/LaurensDeV/KSArmory/commit/96ca4820211debdff6deef54dc6a3def96719a47))
* **render:** a burst on the sea lifts spray, and burns nothing ([f165a3e](https://github.com/LaurensDeV/KSArmory/commit/f165a3e07c29137ff2327a61d3f4db05a576c445))
* **render:** a burst with no air blinds a viewer too ([29a1ccd](https://github.com/LaurensDeV/KSArmory/commit/29a1ccdfd15cda2e97aa31b9847abf83ab37779f))
* **render:** a cloud stands four minutes, spreading as it ages ([44330e2](https://github.com/LaurensDeV/KSArmory/commit/44330e20a25220a790b4578c621613c8c080e25a))
* **render:** a ring of dust races out behind the blast front ([22b93d0](https://github.com/LaurensDeV/KSArmory/commit/22b93d03a83da6c9a8a32ef21d7a786c21d071d1))
* **render:** a thinner stem, with dust drawn up into the cap ([16425e1](https://github.com/LaurensDeV/KSArmory/commit/16425e1ff43f5ffcbdbf8100a114d3ed57a57dc9))
* **render:** a white-hot ball that grows and burns for its real time ([68b9eee](https://github.com/LaurensDeV/KSArmory/commit/68b9eeeb088c51d9ee7e723ac6599ffd61cb686e))
* **render:** a young burst is dirty, and burns through its own smoke ([a009378](https://github.com/LaurensDeV/KSArmory/commit/a009378a1bef332914b8d1fee688d53360eb4ce7))
* **render:** an ageing cloud is drawn out downwind, not slid ([9402287](https://github.com/LaurensDeV/KSArmory/commit/94022875f97306ad5774917f8bc70b7c1a2ef901))
* **render:** burn the ground the fireball stood on ([24fc6b8](https://github.com/LaurensDeV/KSArmory/commit/24fc6b82840668ecfc50b7fa11ae0abbd49bc05b))
* **render:** condensation collars on the stem, and a white crown ([103097c](https://github.com/LaurensDeV/KSArmory/commit/103097c1e2b6f4e9ce6b2551c12522efc94e10e6))
* **render:** draw every standing cloud, and merge coincident bursts ([64d31b0](https://github.com/LaurensDeV/KSArmory/commit/64d31b085fd3031337cac7561864a5ff9a607cd8))
* **render:** draw the base surge again, as particles ([7e3a09f](https://github.com/LaurensDeV/KSArmory/commit/7e3a09f05181e4f0afd94d1fa0fbbcee6c37dba3))
* **render:** fallout hangs from the cap only once it can have fallen ([1ac9623](https://github.com/LaurensDeV/KSArmory/commit/1ac962308cfd330ec511155fa286e2f809fd9ba0))
* **render:** flash blindness lasts longer at night ([27dbc0e](https://github.com/LaurensDeV/KSArmory/commit/27dbc0e3af5579e0f9a3aa0103fea7fe4516361d))
* **render:** give the flash its second maximum ([6f1b32e](https://github.com/LaurensDeV/KSArmory/commit/6f1b32e726192fc2766bb435a135379fe6de0cb8))
* **render:** give the raymarched cloud a sky to be lit by ([62de76d](https://github.com/LaurensDeV/KSArmory/commit/62de76db2bd9f0b8e470ec57376f31a8f29a88ea))
* **render:** hang fallout streamers off the cap ([0179e49](https://github.com/LaurensDeV/KSArmory/commit/0179e49f0a4af8c8fa7f97bf63d7483ef8a83391))
* **render:** hold a glare halo round the fireball while it burns ([0978d69](https://github.com/LaurensDeV/KSArmory/commit/0978d697ed38a7ea4cae249e6d5ba7f09e7f0cfe))
* **render:** keep the ground burned after the cloud goes ([0b82467](https://github.com/LaurensDeV/KSArmory/commit/0b82467501dce0b2c026262f8bec893e1a4ad3ae))
* **render:** lay the fallout downwind instead of in a circle ([bdd81e9](https://github.com/LaurensDeV/KSArmory/commit/bdd81e9a70a7ef138285e738e64f8d4e2ba2d769))
* **render:** let the cloud dissolve instead of switching off ([74c1796](https://github.com/LaurensDeV/KSArmory/commit/74c17966ff74ea2a61723a61abc519971222983b))
* **render:** let the cloud sail off the ground it burned ([4acb374](https://github.com/LaurensDeV/KSArmory/commit/4acb374cfd099a08298421edbbe3ff92b0c27301))
* **render:** let the fireball light the cloud it is inside ([32a7358](https://github.com/LaurensDeV/KSArmory/commit/32a7358cc52574ca82b86f125ad3e6d84f53ae17))
* **render:** light the cloud with KSA's own atmosphere ([bf68b57](https://github.com/LaurensDeV/KSArmory/commit/bf68b57d212046cb04a736722f82d436489a532e))
* **render:** light the cloud with the sun the engine says reaches it ([6ec21b5](https://github.com/LaurensDeV/KSArmory/commit/6ec21b5a4cf0f80c290773c1b2495031c8169351))
* **render:** light the raymarched cloud ([8967ae3](https://github.com/LaurensDeV/KSArmory/commit/8967ae3a38d756fcae4266c735ae41e94573e301))
* **render:** make the cloud read as a mushroom rather than a column ([90bfa04](https://github.com/LaurensDeV/KSArmory/commit/90bfa045a3ca4a7c7b8c6129896642bb7066f2cb))
* **render:** raymarch the cloud instead of walking it with capsules ([27a05b9](https://github.com/LaurensDeV/KSArmory/commit/27a05b94917dd8d30f2083d89aca47d90e3d6b03))
* **render:** reach KSA's shader library from the mod's own shader ([b73e3ce](https://github.com/LaurensDeV/KSArmory/commit/b73e3ce96207b6625c7df7af769f6917547b5a3f))
* **render:** resolve the cloud's grain over frames ([70d43cd](https://github.com/LaurensDeV/KSArmory/commit/70d43cd51421e4f0289b0a800f1c782a31e0b107))
* **render:** retire the pen cloud; the raymarch is the cloud now ([3d585ff](https://github.com/LaurensDeV/KSArmory/commit/3d585ff0a55a02064b3841cf6a449f7546db20f4))
* **render:** run the mod's own compute shader inside KSA's frame ([06469f1](https://github.com/LaurensDeV/KSArmory/commit/06469f1f94fa3adb15bdf617f6b13027014e8876))
* **render:** shade the burst by KSA's weather, as the ground is ([288353a](https://github.com/LaurensDeV/KSArmory/commit/288353a8b3741a3228334880dd98d1faa8a9e154))
* **render:** shear the column, do not just lean it ([54f036f](https://github.com/LaurensDeV/KSArmory/commit/54f036fb6bed9816b607e037c81f1d412fde55c8))
* **render:** smoke rises from what the flash set burning ([9fc608b](https://github.com/LaurensDeV/KSArmory/commit/9fc608b629620ef87b6751d3af4b4d44597a3c20))
* **render:** spread a big burst's cap into an anvil at the tropopause ([5892e26](https://github.com/LaurensDeV/KSArmory/commit/5892e26d3f5a5879abc49ec54c5b9698d9010c0e))
* **render:** spread the stem's foot into a wide skirt ([81f2059](https://github.com/LaurensDeV/KSArmory/commit/81f2059b6a114192457a7a4780b0743c3783748a))
* **render:** taper the stem and grade the cloud's colour with height ([4d29123](https://github.com/LaurensDeV/KSArmory/commit/4d2912319d3975615aaf7e9147380f8a66407897))
* **render:** the bang arrives when it actually would ([a1f14e5](https://github.com/LaurensDeV/KSArmory/commit/a1f14e5a764c4f06c27985e8a942cd3b894fefb4))
* **render:** the condensation cloud over the first couple of seconds ([750f410](https://github.com/LaurensDeV/KSArmory/commit/750f410c4773c547a17bfb9721db4b04afb71fe7))
* **render:** the fire ring opens in the middle, seen from below ([918f357](https://github.com/LaurensDeV/KSArmory/commit/918f357e79d027827303d08c567962c018a254fd))
* **render:** the fire runs round the ring once the ball has hollowed ([7b5ae2e](https://github.com/LaurensDeV/KSArmory/commit/7b5ae2eebbece81961518477fc41ac759517bbb1))
* **render:** the fireball is the cap, not a second object ([658e2c1](https://github.com/LaurensDeV/KSArmory/commit/658e2c15fc6e17df33497015f647e3e475500b97))
* **render:** the flash blinds violet, and fades through lavender ([6c48ac7](https://github.com/LaurensDeV/KSArmory/commit/6c48ac74c6bd5b3c53bd01794bd991b75a4abcca))
* **render:** the view goes white when a burst goes off in front of you ([c60800e](https://github.com/LaurensDeV/KSArmory/commit/c60800ee1c204bfaa1e61137df022a5a88ea9605))
* **rounds:** send a falling store somewhere else after release ([fee274a](https://github.com/LaurensDeV/KSArmory/commit/fee274adfb3c2f1e453ec063a47575e524424352))
* **rounds:** throw ground where a burst has no air to grow a cloud ([1c9cfe9](https://github.com/LaurensDeV/KSArmory/commit/1c9cfe937d8dd388b621a9fa6329829ae1984fdb))
* **ui:** send the controlled craft to another body ([75e2166](https://github.com/LaurensDeV/KSArmory/commit/75e2166d524e21913e04a9c4db83d0dad69dc21c))
* **ui:** stop the burst tool's ring hiding the burst ([1bbd4d4](https://github.com/LaurensDeV/KSArmory/commit/1bbd4d44421c8e2d1a4bd6358de900714dc6ac6c))

### Fixes

* **audio:** mix the nuclear bang's rumble in, and bang for every burst ([f6ea164](https://github.com/LaurensDeV/KSArmory/commit/f6ea164582f4b97f928ce9af72330fb6a5835bea))
* **camera:** centre the hold on the cloud rather than on the crater ([d0418c5](https://github.com/LaurensDeV/KSArmory/commit/d0418c5d4e39afb3229d3ba3e10c01626dd0c1de))
* **camera:** leave room round a cloud instead of standing on its crown ([14f1f4c](https://github.com/LaurensDeV/KSArmory/commit/14f1f4c1e06bf04cb9b52aabea943efff47a5dfc))
* **camera:** watch a nuclear burst from far enough to see its cloud ([07b5cbe](https://github.com/LaurensDeV/KSArmory/commit/07b5cbec4eaffe9ea1e8fa80d50a553192177766))
* **chase:** ride a thrown-up store until it is nearly down ([c005f29](https://github.com/LaurensDeV/KSArmory/commit/c005f29a7b904fea5e06ec013e634b4a8b4b8ec6))
* **chase:** stop earlier for a bigger bomb, and keep its burst in frame ([8448a21](https://github.com/LaurensDeV/KSArmory/commit/8448a21931b3eeb6d9a62b2cddb6b944c02d146e))
* **damage:** anchor a blast where the ground it went off on is ([89e8251](https://github.com/LaurensDeV/KSArmory/commit/89e8251ca73d9d21fc60ebfa666d118a0ba1195f))
* **damage:** follow the blast front to a moving craft, cap its shove ([63139a0](https://github.com/LaurensDeV/KSArmory/commit/63139a05ecb90c3921c5ba6094751fbfe54fd6a0))
* **damage:** let the ground break a craft a blast throws ([bcb6f88](https://github.com/LaurensDeV/KSArmory/commit/bcb6f881984371e2e66e0ce4d27617a30f7a60ca))
* **debug:** captures stop showing the UI's windows as rectangles ([6b43bac](https://github.com/LaurensDeV/KSArmory/commit/6b43bac026eb50a70c5f5ebc029a319e90048b53))
* **icbm:** accept a hop on the trim's question, not the planner's ([f2d34df](https://github.com/LaurensDeV/KSArmory/commit/f2d34dff65724892fd71015c2b6dd0965dee3783))
* **icbm:** plan a walk on the coast's length, not what is left of it ([3ae8db6](https://github.com/LaurensDeV/KSArmory/commit/3ae8db6bffa1b04ac0bd6f41c72feb97ea2b78b7))
* **icbm:** walk a chain nearest-first, and stop when the budget is gone ([6b83417](https://github.com/LaurensDeV/KSArmory/commit/6b8341750f330eb10b489d0cdaa4ae524b41a753))
* **nuclear:** give a bomb dropped on a standing cloud its own burst ([27d5e07](https://github.com/LaurensDeV/KSArmory/commit/27d5e07c162ffe3d883448740df567dec6546374))
* **nuclear:** hide the cloud behind a deck the camera is looking through ([9f0f76d](https://github.com/LaurensDeV/KSArmory/commit/9f0f76ddf792a0dfc9e2a3fc37dcd65901496b4f))
* **radar:** read a craft's side off its flag, not off its name ([d0eb726](https://github.com/LaurensDeV/KSArmory/commit/d0eb726abbb38e8e8a676676e7887306d4c6764b))
* **radar:** stop a mount shooting at its neighbour's outgoing rounds ([ff5e58c](https://github.com/LaurensDeV/KSArmory/commit/ff5e58c4c660d86fa365c94ecec84d45fef8cd97))
* **render:** a pass nobody asked to build has not failed ([aa43dfb](https://github.com/LaurensDeV/KSArmory/commit/aa43dfb7b0418c46afc2ffecf2147281bb262696))
* **render:** bind the viewport's slot, not the frame index ([84de67e](https://github.com/LaurensDeV/KSArmory/commit/84de67e68c23b7711ed0577e844c955b9a9b2299))
* **render:** blind by the flash's power, on the eye's log scale ([9421bcb](https://github.com/LaurensDeV/KSArmory/commit/9421bcb43750dd199810061c9fee6618a3543a8c))
* **render:** centre the flash on the burst and warm it off-axis ([0333a4b](https://github.com/LaurensDeV/KSArmory/commit/0333a4be98db6358079a6de91353359da45fc997))
* **render:** clear a nuclear burst's effects when a save loads ([331c9fb](https://github.com/LaurensDeV/KSArmory/commit/331c9fb960facecc4696381377162b82be4cc8bf))
* **render:** draw the blast wave at the size the warhead says it is ([71e1403](https://github.com/LaurensDeV/KSArmory/commit/71e14031b394b4c57154d4edbd9630248f1462d2))
* **render:** draw the burst behind the weather clouds in front of it ([b96e4be](https://github.com/LaurensDeV/KSArmory/commit/b96e4be53f868ceb816f7f341a7d0fe99f9151f8))
* **render:** draw the fireball and its light when no overlay is on ([76a5025](https://github.com/LaurensDeV/KSArmory/commit/76a5025f2d6493bd1bcdb0c03bf63f84c86b4c52))
* **render:** fade weather occlusion in behind its distance ([9ebf4ec](https://github.com/LaurensDeV/KSArmory/commit/9ebf4ecd68990d59e4b22498247c018c7c29819a))
* **render:** hold an airless burst's dust together until it lands ([8c1a2d6](https://github.com/LaurensDeV/KSArmory/commit/8c1a2d6078d9bc33c38df7011d517d77a8b63e86))
* **render:** hold the cloud's lean through its stand ([e2adff6](https://github.com/LaurensDeV/KSArmory/commit/e2adff6c9cb78080fe50a918adfb16af2092a770))
* **render:** keep the cloud standing where it burst ([9463886](https://github.com/LaurensDeV/KSArmory/commit/9463886f9894616140b50aae8048bf93f5867a9a))
* **render:** keep the thrown dust a sheet as it spreads ([210f815](https://github.com/LaurensDeV/KSArmory/commit/210f8150826d5e2248bd522a688f2a4224516c7a))
* **render:** KSA's cirrus no longer punches holes in the cap ([2cf3a1b](https://github.com/LaurensDeV/KSArmory/commit/2cf3a1b87f0d17cad2f9074b0401884e3f1d6844))
* **render:** lay fallout down as a ragged cigar, not a ruled box ([7cbe8f4](https://github.com/LaurensDeV/KSArmory/commit/7cbe8f490c63b040d8210291273da76fff8d1968))
* **render:** let the eye recover while the fireball is still burning ([e4e3260](https://github.com/LaurensDeV/KSArmory/commit/e4e32608df710e594762e71c1c95e2eaf0425eff))
* **render:** let the raymarch draw the skirt, and drop the black collar ([9c5c27d](https://github.com/LaurensDeV/KSArmory/commit/9c5c27dcd2940720f4dda2ed4fdc4f98ed8a15aa))
* **render:** mark vacuum ground by radiation reach, with no plume ([b8fd102](https://github.com/LaurensDeV/KSArmory/commit/b8fd102579b2c89c2b630d31ad9fce9322e06e40))
* **render:** no dark ball in the cloud, and its glare rises with it ([4d4c629](https://github.com/LaurensDeV/KSArmory/commit/4d4c6299bd23e689b85d27f3979dc6cfaa9710be))
* **render:** shade the stem and the cap's underside by the cap above ([f90a945](https://github.com/LaurensDeV/KSArmory/commit/f90a945ff97d4a43aa3bfcc95810103f645d84ab))
* **render:** ship the shader, which nothing was copying ([4112020](https://github.com/LaurensDeV/KSArmory/commit/4112020516b580acebf72ebe5caf114c9f426879))
* **render:** size the fire plumes in metres, not by the yield ([c2951b4](https://github.com/LaurensDeV/KSArmory/commit/c2951b474c66f48a447c27e5829a158c6219f5f0))
* **render:** stop a burst's edge behind weather clouds from crawling ([fe46ebe](https://github.com/LaurensDeV/KSArmory/commit/fe46ebe7681feba79f0ab9fb9a7816b06f72daba))
* **render:** stop lighting the cloud when the sun is below the horizon ([a9a145c](https://github.com/LaurensDeV/KSArmory/commit/a9a145ccceddf28ba8260c19a3d727ccd797b1d3))
* **render:** stop logging an include error on every shader compile ([560f37c](https://github.com/LaurensDeV/KSArmory/commit/560f37cda93f94f1bc41132d2cd3ea239bfbca47))
* **render:** stop the burst's own volumes occluding its cloud ([2663394](https://github.com/LaurensDeV/KSArmory/commit/266339422dd8883ff57ff995b53f4fa871492e5c))
* **render:** take the black out of the foot of the cloud ([ed493b5](https://github.com/LaurensDeV/KSArmory/commit/ed493b5b5b63ce0ab239deb5f36d22da9b32ef6f))
* **rounds:** climb the cloud on the tracked curve, not a step response ([bc4b848](https://github.com/LaurensDeV/KSArmory/commit/bc4b848d2af54aab865b385d56055b474c7b8bff))
* **rounds:** darken the nuclear smoke enough to read as dirt ([e213015](https://github.com/LaurensDeV/KSArmory/commit/e2130158332b47c4d6183201d1df41fc082af1eb))
* **rounds:** draw the airless burst through the volumetric renderer ([c31e09a](https://github.com/LaurensDeV/KSArmory/commit/c31e09aeecb6216c7346a73888573a5d0c73fdac))
* **rounds:** ground-test a round against the body it is over ([d20ff63](https://github.com/LaurensDeV/KSArmory/commit/d20ff635c5b38dfb622b3589136105c919467cf8))
* **rounds:** keep a falling store through timewarp ([e84ea0a](https://github.com/LaurensDeV/KSArmory/commit/e84ea0a56701f2bc58ddb2f82139cea9dbee4037))
* **rounds:** measure burst height over the ground, not the mean sphere ([99afc01](https://github.com/LaurensDeV/KSArmory/commit/99afc012f077455cd78f6ccdc1937cb0b7aed4a7))
* **rounds:** stop Core's explosion smoke sitting under the mushroom ([cfcbe99](https://github.com/LaurensDeV/KSArmory/commit/cfcbe9993c1f98b449d8d50209eb6cbe849d5dfd))
* **rounds:** throw dust on an airless body, not smoke ([4a64139](https://github.com/LaurensDeV/KSArmory/commit/4a6413949e9f63be1356fe1fedac1cccffc9628d))
* **sight:** hold the store's rings through a failed solve ([41e0c09](https://github.com/LaurensDeV/KSArmory/commit/41e0c097180cd0ca711237ba425bfd583b053b45))
* **sight:** keep the store's reach rings on the ground between solves ([86b33bb](https://github.com/LaurensDeV/KSArmory/commit/86b33bb2bcac89cb69cb75800111bc3a5f73226e))
* **sight:** stop predicting a release the rack cannot make ([d591196](https://github.com/LaurensDeV/KSArmory/commit/d5911962c1d973deaa7bff742d47a87e5c0c8e66))
* **sim:** a body with no atmosphere has no air ([e741261](https://github.com/LaurensDeV/KSArmory/commit/e741261eb44d910d2c09941c0b1c619a23f4d2bb))
* **ui:** keep developer tools off a player's install ([95efbe5](https://github.com/LaurensDeV/KSArmory/commit/95efbe5becc3b68b4b7a735890c36d5b2b7096f7))

### Performance

* **nuclear:** stop bending the view for a front that has passed it ([93137fd](https://github.com/LaurensDeV/KSArmory/commit/93137fddc92450f8d5d62a1e4d514d110ad7222f))
* **overlay:** keep a draped ring instead of draping it every frame ([a1cf5a1](https://github.com/LaurensDeV/KSArmory/commit/a1cf5a145c9f7aff0ee8fb7208b79bc4bc93d15c))
* **render:** dispatch a ground mark over its own footprint ([41a58fd](https://github.com/LaurensDeV/KSArmory/commit/41a58fd723a81468d626eed4192b2e2d0d962f31))
* **render:** reject a sample before its noise, not after ([68ac01b](https://github.com/LaurensDeV/KSArmory/commit/68ac01b991e2b506814811547e18a82f5472fb24))
* **render:** stop the shadow march paying for detail it cannot show ([c3a3d4b](https://github.com/LaurensDeV/KSArmory/commit/c3a3d4b9642cacb358dc7df8871ed1834cb294a7))
* **sight:** stop redrawing the store's rings from scratch every frame ([d6ec479](https://github.com/LaurensDeV/KSArmory/commit/d6ec479b469a3525ee3de83c0154bb0e47a6b28a))

## [0.9.1](https://github.com/LaurensDeV/KSArmory/compare/v0.9.0...v0.9.1) (2026-09-19)

### Features

* **fire-control:** select the cannon, and fire on a shift-clicked craft ([4aeac40](https://github.com/LaurensDeV/KSArmory/commit/4aeac40d4d25c464557aa0619a262ee611a9c6ba))

### Fixes

* **assets:** ship no character, so a launch through Borea does not crash ([f8b52ab](https://github.com/LaurensDeV/KSArmory/commit/f8b52ab7dae5226940a86d7392d1a7ce56bff26c))
* **chase:** hold the view still while the game is paused ([e9f7110](https://github.com/LaurensDeV/KSArmory/commit/e9f71105aafaadafa8b7f52c94f57b2228957b2e))
* **model:** size the Mk 42 and CIWS stack nodes so they sit on a tank ([3203d14](https://github.com/LaurensDeV/KSArmory/commit/3203d14e80cfc34dfa8a04912841b0d02a79c304))
* **rounds:** burst a loose round without its launcher's velocity ([05eac33](https://github.com/LaurensDeV/KSArmory/commit/05eac336f56947fa69e9e60aa4b4c651989291be))

### Build and packaging

* build against StarMap 0.4.7 ([8d3b8ab](https://github.com/LaurensDeV/KSArmory/commit/8d3b8ab88cc48f413ee1e38647006651322fd712))

## [0.9.0](https://github.com/LaurensDeV/KSArmory/compare/v0.8.44...v0.9.0) (2026-09-19)

### Features

* **arsenal:** an AGM-88 HARM that homes on whatever is transmitting ([076a098](https://github.com/LaurensDeV/KSArmory/commit/076a098d02daa78a31157d0be90b3b3b3cc86f3e))
* **camera:** look around a chased round with the orbit drag ([c2f6361](https://github.com/LaurensDeV/KSArmory/commit/c2f6361550a08d40b0e5684658fd80f6b7409c52))
* **camera:** stop a chase short of the arrival and watch it go in ([82b78fa](https://github.com/LaurensDeV/KSArmory/commit/82b78fa346b4bb13675b139af8295e9c6a12fc09))
* **camera:** turn the chase onto the target, and let go of a lost round ([90b75ea](https://github.com/LaurensDeV/KSArmory/commit/90b75ea55ba8afeadc809156b8a1adbda6404020))
* **effects:** a mushroom cloud through the booster-plume renderer ([dccfd42](https://github.com/LaurensDeV/KSArmory/commit/dccfd424848ee15f1a0f5c26b9cc392dbc27cc60))
* **effects:** a nuclear burst - flash, fireball and a cloud that rises ([9aec1a0](https://github.com/LaurensDeV/KSArmory/commit/9aec1a075ba7b5bb8cd70bd9e47700f9f7766aa4))
* **effects:** lay a smoke trail behind a burning round ([84f5d75](https://github.com/LaurensDeV/KSArmory/commit/84f5d75eeebd335375bf396749fa156135968f72))
* **effects:** set warheads off as KSA's own explosions ([4eaee21](https://github.com/LaurensDeV/KSArmory/commit/4eaee213c52ec6cb607d98a06d076fa71f52ebc1))
* **fire-control:** fire without arming, and let auto-engage decide ([6b7e75c](https://github.com/LaurensDeV/KSArmory/commit/6b7e75c628f70ed46746d618aa7d627375242386))
* fly any rocket to a target designated on the map ([1e24ec7](https://github.com/LaurensDeV/KSArmory/commit/1e24ec7f0f106e49e7dcc9695db1572aae5ce391))
* **gun:** add the 5"/54 Mk 42, led on the engine's own drag ([954b684](https://github.com/LaurensDeV/KSArmory/commit/954b6846e31fda6d21eaf1a8a8ef0d102484eed5))
* **gun:** throw a shell as far as it goes at a place beyond its reach ([41d5c28](https://github.com/LaurensDeV/KSArmory/commit/41d5c28e8d28fd42dcaa5d31d8d1711e66695757))
* hook the attitude command in, so the computer can actually fly ([2f264c1](https://github.com/LaurensDeV/KSArmory/commit/2f264c196adfbd51c433d211f5eb1724dd9bb460))
* **icbm:** aim a salvo's warheads at a ring, not all at one point ([6382e2a](https://github.com/LaurensDeV/KSArmory/commit/6382e2a5a25cce2e95c831bdc1f4ac1fcf6b5482))
* **icbm:** fly one flight per rocket in the world ([ea5e83e](https://github.com/LaurensDeV/KSArmory/commit/ea5e83ed3de80afd853ea70dc7d5a8a053e8e8a5))
* **icbm:** fly the warheads' real drag, and solve their kicks in air ([70b5760](https://github.com/LaurensDeV/KSArmory/commit/70b5760c9cca37f7f2ef1bdc0d7ecd08add51f8b))
* **icbm:** give a ballistic computer only to a craft carrying the bus ([0b3c25f](https://github.com/LaurensDeV/KSArmory/commit/0b3c25fcfbc75c8e0377839bca5b80b042ff1a80))
* **icbm:** give up an arrival the trim cannot possibly fly ([3d9cb55](https://github.com/LaurensDeV/KSArmory/commit/3d9cb5563b7d7e9b24a843a2a1e265ac89913dda))
* **icbm:** judge a target's ground before a night is spent on it ([97c3153](https://github.com/LaurensDeV/KSArmory/commit/97c3153793435cdd5d563a1df3486c108038724e))
* **icbm:** let the aim correction be switched off ([1c9fa78](https://github.com/LaurensDeV/KSArmory/commit/1c9fa78be0d36a1d45ff8be35c3a9507a7932f5f))
* **icbm:** log what the ground under the aim actually does ([43fb796](https://github.com/LaurensDeV/KSArmory/commit/43fb7969753123a8d6ceb1f8288978c5cfbb4382))
* **icbm:** refuse a trim direction that closes on the spent stack ([990365a](https://github.com/LaurensDeV/KSArmory/commit/990365ae541f9a1950bb5d4d5d48e4890dc063c1))
* **icbm:** say how near the bus came to the stage it dropped ([7535135](https://github.com/LaurensDeV/KSArmory/commit/75351356a7f8b7bc8653e9c3edb19b40c3ec5cbc))
* **icbm:** say how squarely a delivered pulse landed on what was asked ([339fedf](https://github.com/LaurensDeV/KSArmory/commit/339fedf34a2cc58b4a3ab4d04e14e7060f2aff05))
* **icbm:** say what a trim's pulses asked for and what arrived ([133d746](https://github.com/LaurensDeV/KSArmory/commit/133d74610e7e67be61a85ac66bc2cc7028f87521))
* **icbm:** say when the arrival asked for cannot be afforded ([dc13528](https://github.com/LaurensDeV/KSArmory/commit/dc135281ad4127fd0527be62d6770dac3f60ad41))
* **icbm:** say which way the split debt points ([c1aa4e3](https://github.com/LaurensDeV/KSArmory/commit/c1aa4e34fe0ffad1ea7c5f127f451b21a6eccc69))
* **icbm:** ship the arrival preference the night resolved ([de9f81c](https://github.com/LaurensDeV/KSArmory/commit/de9f81c6a063f9ce7ded0f9294909e378f0cbc0a))
* **icbm:** stop a prediction on the terrain, as the round already does ([34e96ca](https://github.com/LaurensDeV/KSArmory/commit/34e96ca8d605a0751440f3b633fa3f0ec4e91748))
* **icbm:** stop every prediction on the terrain, not a chord of it ([e7ae587](https://github.com/LaurensDeV/KSArmory/commit/e7ae587f707a29af7c53c2678654aec01e0130de))
* **icbm:** take spent ascent stages out of the world ([872f561](https://github.com/LaurensDeV/KSArmory/commit/872f56176fed5d449cf970a37527ef52878ac709))
* **icbm:** two switches for the long-range trim stall, both off ([b55958f](https://github.com/LaurensDeV/KSArmory/commit/b55958f453eee1101e9541763ce32ed5bfc17fa9))
* **map:** the ground under a director, with its contacts on it ([c76b47e](https://github.com/LaurensDeV/KSArmory/commit/c76b47eab315ceaeef35dbe72ff6cb4fc478b6bf))
* **model:** author the B61-12 and its MAU-12 ejector rack ([29e23cb](https://github.com/LaurensDeV/KSArmory/commit/29e23cb9a22684361ce4b7b84e41ad0205a9a4a1))
* **model:** deflect the B61's fins with the steering command ([5054220](https://github.com/LaurensDeV/KSArmory/commit/5054220735c7228ec49c0b8bc2b6635c7c387699))
* **model:** point the MIRV bus's six tubes the same way ([ab6584d](https://github.com/LaurensDeV/KSArmory/commit/ab6584d2ef9ace131ef07c5fa1d614472028698c))
* **model:** put the bus's small attitude thrusters back ([8a864d3](https://github.com/LaurensDeV/KSArmory/commit/8a864d3b4a6a920978861ce2ec282c64bccf710e))
* **model:** quarter the MIRV bus's minimum thruster pulse ([f1cddda](https://github.com/LaurensDeV/KSArmory/commit/f1cdddab0ab38f5de37dba48a067a2fdd9b88efb))
* **model:** remake the Mk 15 Phalanx as authored art ([a1af99a](https://github.com/LaurensDeV/KSArmory/commit/a1af99ab115d378c2f3165de0b652163589766f5))
* **model:** seat the bus mass in its thruster ring ([98e48e5](https://github.com/LaurensDeV/KSArmory/commit/98e48e569204231c9f4ba4e524bec3ba28e07af7))
* **model:** size the bus attitude thrusters as attitude thrusters ([fef2b1b](https://github.com/LaurensDeV/KSArmory/commit/fef2b1b5d8ea6cd3856b92d9ac52cf2249af40d0))
* **model:** square the bus roll jets and add the radial four ([dbbbd30](https://github.com/LaurensDeV/KSArmory/commit/dbbbd3084209c53b9cc775dd85d236671c73274f))
* **model:** sweep a seated round's fins for testing ([fb39028](https://github.com/LaurensDeV/KSArmory/commit/fb39028436be00a76889bab83a93516719329beb))
* move the Mk 82 bomb rack out into a weapon pack ([cb83873](https://github.com/LaurensDeV/KSArmory/commit/cb838736a6a01775763f736c6dc306546f0876d9))
* **optic:** a LITENING targeting pod on a roll-nod gimbal ([687c9e1](https://github.com/LaurensDeV/KSArmory/commit/687c9e118839d556a810d949599f61c4f38d98ae))
* pick the flight up from any state, and count down to impact ([38d7143](https://github.com/LaurensDeV/KSArmory/commit/38d71435dc4a3b48ede6d6875c1b6d9aa0f04f06))
* **radar:** a PPI scope on the Radar tab ([1090541](https://github.com/LaurensDeV/KSArmory/commit/1090541425e996a443ae102469059dc9088f1454))
* **radar:** draw north and the array's believed bearing on the vehicle ([140e40c](https://github.com/LaurensDeV/KSArmory/commit/140e40c8e972357d08dc2736d3c266974f99dc37))
* **radar:** offer a scope only for a set that presents one ([6239dff](https://github.com/LaurensDeV/KSArmory/commit/6239dffcd070f59c7f6673db0acaee81f483f408))
* **radar:** sweep off the real array, one trace per face, and a pop-out ([b52fed2](https://github.com/LaurensDeV/KSArmory/commit/b52fed268ebf7a61a964ba2d80e47adf9bddd9aa))
* **radar:** symbology on the scope -- what a contact is, not just where ([5704171](https://github.com/LaurensDeV/KSArmory/commit/5704171f8e30ca23f920b0ba7c3fe6f4f875d6c9))
* **radar:** turn the CIWS sweep at 90 rpm and draw the lock ([59696bc](https://github.com/LaurensDeV/KSArmory/commit/59696bcad5c3ab5ff54818e5bc5f314879a57492))
* **rounds:** an AIM-120C AMRAAM on a LAU-128 rail ([831f469](https://github.com/LaurensDeV/KSArmory/commit/831f46977d26d0a343322349af9657bbec5cbf1e))
* **rounds:** break individual parts, not whole craft ([77534de](https://github.com/LaurensDeV/KSArmory/commit/77534de324ab287e07f1682c0bebd36cbba56805))
* **rounds:** drag a round by its mass, calibre and coefficient ([e2b1350](https://github.com/LaurensDeV/KSArmory/commit/e2b1350fb39f934a306cb9802f6ea4a41589c805))
* **rounds:** fly on when the launcher that fired them is destroyed ([bceff3f](https://github.com/LaurensDeV/KSArmory/commit/bceff3ff620fb1e01853d62930b73481a43d8afe))
* **rounds:** release a guided store onto what is designated ([5375a64](https://github.com/LaurensDeV/KSArmory/commit/5375a64a925c4457b8f45969436522f9abb95524))
* **rounds:** report how far a round landed from what it was aimed at ([0b8b796](https://github.com/LaurensDeV/KSArmory/commit/0b8b796ff7d976fc529ac99c94ac04cb8414a913))
* **rounds:** report where a round landed, not just how far off ([ef0e7f1](https://github.com/LaurensDeV/KSArmory/commit/ef0e7f14408d268f88f569b30227a977bb454301))
* **rounds:** steer the B61's tail kit ([a3f53ef](https://github.com/LaurensDeV/KSArmory/commit/a3f53efad1ebc223febbb0f2ede8552999bea3be))
* **sensors:** give the Pantsir a director that rides its turret ([d0c092b](https://github.com/LaurensDeV/KSArmory/commit/d0c092b562ca71d22f0c5f1d8353c8c1c1afd57d))
* **sensors:** lock an installation onto anything with shift-click ([7c3ce78](https://github.com/LaurensDeV/KSArmory/commit/7c3ce78f923d6a98a4fad13f2da04b532f54bdc8))
* **sight:** say why the head is not on what it has bracketed ([c9fdfc5](https://github.com/LaurensDeV/KSArmory/commit/c9fdfc57169566ca027e0c4f4059fce8c31f86bf))
* **sim:** aim each tube before it fires, and let go of the stack ([1b6e658](https://github.com/LaurensDeV/KSArmory/commit/1b6e6582f60b334152921da68bb8833f5868267e))
* **sim:** aim each tube before it fires, by default ([b0aa37a](https://github.com/LaurensDeV/KSArmory/commit/b0aa37a9c0a77c390d9e64dbb535698ee0ecc604))
* **sim:** aim for the instant the correction will be flown, not for now ([15a3d07](https://github.com/LaurensDeV/KSArmory/commit/15a3d0723bc76ca9b122a72bd6f56ebb7d0f5953))
* **sim:** aim the scenario at what is defending, and watch it arrive ([3342185](https://github.com/LaurensDeV/KSArmory/commit/334218507a14d4a5c83c131a6fabfd02c56379a0))
* **sim:** check that what registered can actually be found ([fcdb394](https://github.com/LaurensDeV/KSArmory/commit/fcdb39452ffff2f34666b57f65e8c63fc15fdb51))
* **sim:** coast the warhead at the frame its errors cancel nearest ([f619daa](https://github.com/LaurensDeV/KSArmory/commit/f619daaba2d64b56c31c28980b63a694dd87a138))
* **sim:** drop mushroom clouds on a scripted shot, gate on frame time ([1459eae](https://github.com/LaurensDeV/KSArmory/commit/1459eae5c49952975d586d937bdd483b98673511))
* **sim:** find the decoupler holding a launcher on ([0c775f5](https://github.com/LaurensDeV/KSArmory/commit/0c775f532846b9a04b129673667f074adfa03ca6))
* **sim:** follow a launcher onto the craft a decoupler left it on ([e2b6adb](https://github.com/LaurensDeV/KSArmory/commit/e2b6adbbbd3f5899a1a2e29123bf5fc830aa423d))
* **sim:** follow the warheads when the launcher lets go ([dc09b6e](https://github.com/LaurensDeV/KSArmory/commit/dc09b6e5ed26b88ee86c2af1c855e41fc9ebe536))
* **sim:** hold the warhead's coast at the step its profile names ([23422a3](https://github.com/LaurensDeV/KSArmory/commit/23422a3908ae76479c9f7362edaf4a1722cff965))
* **sim:** judge the reach on the stack, and fly what it can afford ([1be43cc](https://github.com/LaurensDeV/KSArmory/commit/1be43cc6f57b6960087926b9794e6dd2a4418238))
* **sim:** let a warhead re-read the ground as it meets it ([0af6da3](https://github.com/LaurensDeV/KSArmory/commit/0af6da363c8c1f1a9242b49849234c3727a1c33d))
* **sim:** let a weapon pack be assets only, with no code at all ([bbce5bf](https://github.com/LaurensDeV/KSArmory/commit/bbce5bfd8124c89756781c354b9d05997dca9d7e))
* **sim:** let another mod register its own weapons ([421fedc](https://github.com/LaurensDeV/KSArmory/commit/421fedc6dd68d7c25435d29c904615881043b878))
* **sim:** let the bus correct its own aim after the engines stop ([51a9a6e](https://github.com/LaurensDeV/KSArmory/commit/51a9a6ef4a61d520e3182bf015da445c12e16bee))
* **sim:** let the operator ask a shot to arrive steeply ([a105476](https://github.com/LaurensDeV/KSArmory/commit/a105476cc02c1226d335d5299f8e022400e20522))
* **sim:** put a speed on each system row, and the site on the aim point ([57062bb](https://github.com/LaurensDeV/KSArmory/commit/57062bb9f3f306d4be69396accf430b723c37af7))
* **sim:** quieten the Mk 21's ejection kick to a quarter ([7f0f84e](https://github.com/LaurensDeV/KSArmory/commit/7f0f84e7c76f823dc70093d5383fc35c66b5988b))
* **sim:** ring the aim point on the ground instead of balling it over ([316da5e](https://github.com/LaurensDeV/KSArmory/commit/316da5eb3395ef087104bed7dd08ecf31301d284))
* **sim:** trim the bus back onto its solution before the warheads go ([65d73d6](https://github.com/LaurensDeV/KSArmory/commit/65d73d6db290f5df43859a5e9360ee5e0a8d603e))
* **sim:** wait for the planet to bring a target under the orbit ([9c44717](https://github.com/LaurensDeV/KSArmory/commit/9c44717fc4457794244f1a3da58d5c3297de5ec9))
* **sim:** weapons on one craft share a target count ([bb4ad2b](https://github.com/LaurensDeV/KSArmory/commit/bb4ad2bf15f15ce663e0758171439d2af1ad6ba1))
* **ui:** a lock cue on the glass, closing as the lock matures ([bf35502](https://github.com/LaurensDeV/KSArmory/commit/bf35502611defeb25bf12906b70e15a6fc3a33f0))
* **ui:** fold the ballistic computer's engineering settings away ([743457d](https://github.com/LaurensDeV/KSArmory/commit/743457d1ce9516128c9458e1894f1aa7af3f706d))
* **ui:** mark what an installation is designated on ([3785ace](https://github.com/LaurensDeV/KSArmory/commit/3785acee613560150b644c3370be3fec46978229))
* **ui:** move the panel's explanations into tooltips ([7cabe16](https://github.com/LaurensDeV/KSArmory/commit/7cabe16460a79d31cedaa8bb8f45980fe8bd96fc))
* **ui:** only show a scope for a set that presents one ([c555e15](https://github.com/LaurensDeV/KSArmory/commit/c555e1520a8152d854b21b322d2556cf3bcc168c))
* **ui:** open a camera window from the director's row, and name it ([4dfafd3](https://github.com/LaurensDeV/KSArmory/commit/4dfafd3a569cc5e674f8b714f9e2a6502647cb7a))
* **ui:** pick a craft's team from its flag, declare teams in settings ([9b82741](https://github.com/LaurensDeV/KSArmory/commit/9b82741ca6309eb63550ae7695e37ff8cabf1ff8))
* **ui:** replace the system list with a vessel switcher ([a395c0c](https://github.com/LaurensDeV/KSArmory/commit/a395c0cc938abcd4687bae91954b4c672961b7c2))
* **ui:** say what a director is watching, and let go of it ([f4637e0](https://github.com/LaurensDeV/KSArmory/commit/f4637e0566064e754c09dd66d640da1c03736785))
* **ui:** say when a target is off the orbital plane ([4a9ee0d](https://github.com/LaurensDeV/KSArmory/commit/4a9ee0d5cfc1fa683ef02188fc80b72ceccca433))
* **ui:** say whether an off-plane target is a wait or a dead end ([c9f72c3](https://github.com/LaurensDeV/KSArmory/commit/c9f72c3e6ad322adc97b3fdd07888c903ecf5735))
* **ui:** stations carrying the same store are one weapon ([a770237](https://github.com/LaurensDeV/KSArmory/commit/a770237cb22217821db32a94d16852930fa1d809))
* **ui:** surface the controls that were three folds down ([af10a04](https://github.com/LaurensDeV/KSArmory/commit/af10a04528c1e0d1877565c571fdc451c9ac6e80))
* **ui:** switch between the weapons on one craft ([fd46f0e](https://github.com/LaurensDeV/KSArmory/commit/fd46f0edd2e65f402b17f4ccf6b70440e2124bf0))
* **weapons:** a B61 on a rack, and a warhead law that survives it ([109eef9](https://github.com/LaurensDeV/KSArmory/commit/109eef99b89111fdb2113be324a98e392cbefdc2))
* **weapons:** a heavy ICBM MIRV bus with six reentry vehicles ([31862fe](https://github.com/LaurensDeV/KSArmory/commit/31862fe27f3e4658bcc2d044430d759c5c4ebf85))

### Fixes

* **camera:** draw a long shot's rounds past their launcher's cull ([a3e9bbe](https://github.com/LaurensDeV/KSArmory/commit/a3e9bbe25fa6703c44bc63c2d8c9815fbceed2d1))
* **camera:** hand the view back when the craft dies or vessel changes ([7db21aa](https://github.com/LaurensDeV/KSArmory/commit/7db21aacd6d1c3d84f0cc3c38c17cd697e5cf48e))
* **camera:** keep a chased round in frame, and keep driving the view ([4857501](https://github.com/LaurensDeV/KSArmory/commit/4857501f3c7c5fb4d969c66cf71cfadcaa32532a))
* **camera:** keep the chase's view recording when a hand-back is refused ([a2ad9fa](https://github.com/LaurensDeV/KSArmory/commit/a2ad9fa7daf3ac2335d90c92bba2dc4bca2f685f))
* **camera:** put the mode back when a chase is taken over by hand ([dfa025c](https://github.com/LaurensDeV/KSArmory/commit/dfa025c36a4278a80b4e362b41f9260bf7a46741))
* **camera:** ride a falling bomb down to its burst without flipping ([94482cf](https://github.com/LaurensDeV/KSArmory/commit/94482cf633bd55e24300329f5fb1127782e25a6a))
* **camera:** steady the chase aim, and hold it on the target to impact ([810e44b](https://github.com/LaurensDeV/KSArmory/commit/810e44b5e19278ae7beebc8e001a5eded0e32448))
* **camera:** step before the planet is prepared, not after ([05c7292](https://github.com/LaurensDeV/KSArmory/commit/05c72929e7fd7b2518b3151e8e04d4d9e7f1acaf)), closes [#11](https://github.com/LaurensDeV/KSArmory/issues/11) [#7](https://github.com/LaurensDeV/KSArmory/issues/7)
* **camera:** stop the ground clamp shaking a low chase ([9c7259e](https://github.com/LaurensDeV/KSArmory/commit/9c7259e9cc3d28a5b11639b37ca748b6a4a78a8f))
* **ci:** clear the build warnings, and guard build.sh's argument ([8e834ab](https://github.com/LaurensDeV/KSArmory/commit/8e834ab1d3e460f980605bfd015544f875a67c0d))
* **damage:** move the blast reference strength to KSA's 9 MPa base ([3aff15f](https://github.com/LaurensDeV/KSArmory/commit/3aff15f6a98b025fcf2d55b19209f2deefa87077))
* **effects:** burst a store whose craft has already been destroyed ([992d6f2](https://github.com/LaurensDeV/KSArmory/commit/992d6f2fb82f505bd4a508e9f65284ef84676077))
* **effects:** flash at each barrel cluster, not at their mean ([3737487](https://github.com/LaurensDeV/KSArmory/commit/37374879958caaad5d92e4a2b49a1d3e38df7b48))
* **effects:** float the burst smoke and tracers on KSA's buoyancy ([74b69a1](https://github.com/LaurensDeV/KSArmory/commit/74b69a1809532957ed8c9902531496e828b87bd4))
* **effects:** grow the smoke instead of shrinking it to nothing ([b00212e](https://github.com/LaurensDeV/KSArmory/commit/b00212e0314484dbbb77128df940ca824a1766f1))
* **effects:** keep the plume and tracer on a loose round ([f2ad8f8](https://github.com/LaurensDeV/KSArmory/commit/f2ad8f89de2b3fcac6fe8fc6dca77c9e76276bf5))
* **effects:** lay rocket smoke white, not black ([9f0f2ac](https://github.com/LaurensDeV/KSArmory/commit/9f0f2ac009885664a221421d454de1946ce53eb7))
* **effects:** start the smoke at the tube mouth, not inside the launcher ([d280e4c](https://github.com/LaurensDeV/KSArmory/commit/d280e4c324326cadfa83a9e79bfca8d3e9d5de5e))
* **effects:** thin the rocket smoke trail, and make its width a slider ([05ffa73](https://github.com/LaurensDeV/KSArmory/commit/05ffa73815a1396d8e461398c99547b4c3967c39))
* **gun:** carry the planet's centre under a long shot's lay ([562f0d2](https://github.com/LaurensDeV/KSArmory/commit/562f0d2af9b86ff4ff0fb3b5ffb8c9fa87890208))
* **gun:** land ground shots where they are aimed ([5a219a8](https://github.com/LaurensDeV/KSArmory/commit/5a219a864d6cd7cecc7cdb9ffc971908ead799bd))
* **gun:** lay a gun on a designated craft to land on it ([6d12bb3](https://github.com/LaurensDeV/KSArmory/commit/6d12bb31ae4944096cad2dd287c9f246b5b4432b))
* **gun:** lay a lobbed shell onto the whole of its reach ([dcaf374](https://github.com/LaurensDeV/KSArmory/commit/dcaf37449dc96fa6bc78dcca674b877d833e319c))
* **gun:** let a shell the ground stops land, however long it stays up ([1d8f01e](https://github.com/LaurensDeV/KSArmory/commit/1d8f01ed16f961c6f73ad87c18074b00778a9e6a))
* **gun:** search beyond reach over the ground, where the target is on it ([01a8beb](https://github.com/LaurensDeV/KSArmory/commit/01a8beb8e64649c95f49e189d0a5cfe184b9792a))
* **guns:** lay a 20 mm lead on a close target ([c817eed](https://github.com/LaurensDeV/KSArmory/commit/c817eed2fd039e9a37397332b2dd40e001ed82e4))
* **guns:** lay a shell through the air that turns with the ground ([0f82e05](https://github.com/LaurensDeV/KSArmory/commit/0f82e05e9bd6ffaf843ed0cd98d708ce8810a6f0))
* **guns:** let a gun-only mount fire at ground it is pointing at ([043f590](https://github.com/LaurensDeV/KSArmory/commit/043f59036c742bc9e3040d7c051140f0627bbb59))
* **guns:** re-solve a lay from nothing before calling it out of reach ([9c61d37](https://github.com/LaurensDeV/KSArmory/commit/9c61d372682c931b89658851773aceed6295b954))
* **guns:** stop a burst when there is nothing left to put it on ([8cbd517](https://github.com/LaurensDeV/KSArmory/commit/8cbd5173b55839f0dfdd2c8abdf7ee6bfe639108))
* **icbm:** a budget of nothing is not an arrival floor of nothing ([b95cd37](https://github.com/LaurensDeV/KSArmory/commit/b95cd37b226e3ad5927df2d7c519b028fbd4a843))
* **icbm:** a cycle that takes no reading must report none ([ac3d4e3](https://github.com/LaurensDeV/KSArmory/commit/ac3d4e3ae8645497b9065568c0c17fd8bce316db))
* **icbm:** a scoring run must not let the target shoot the warheads down ([ebcd1a1](https://github.com/LaurensDeV/KSArmory/commit/ebcd1a1a339f6ab4c69266ee6ef39653d553f936))
* **icbm:** ask the ground at the warhead's own instant, on by default ([0ab54ea](https://github.com/LaurensDeV/KSArmory/commit/0ab54ea8234759e66d51b5af1aaae0beee6b3ce9))
* **icbm:** budget the trim against what the bus carries, not a literal ([e0a4237](https://github.com/LaurensDeV/KSArmory/commit/e0a4237d119c9650d405e414e89e098402f93033))
* **icbm:** cancel each warhead's release probe miss, on by default ([5fafad0](https://github.com/LaurensDeV/KSArmory/commit/5fafad0d97736d2355ab40179035345ee6090f60))
* **icbm:** credit a pulse only for an interval it was in force for ([78e0ee5](https://github.com/LaurensDeV/KSArmory/commit/78e0ee5b16b79ad3274c7ecc64b6bf4fb184031a))
* **icbm:** crew a flight only for a craft whose weapon can reach ([335d822](https://github.com/LaurensDeV/KSArmory/commit/335d8220c0ab10eea5c355805b77879559fafeb7))
* **icbm:** do not adopt another rocket's stage as your own ([e602bea](https://github.com/LaurensDeV/KSArmory/commit/e602bea345a0b10e0e9f0e31e1f8e7926282232a))
* **icbm:** do not ask the world for a step it cannot give ([470017f](https://github.com/LaurensDeV/KSArmory/commit/470017f88f3488cee96caea39e1bd187496d6bdb))
* **icbm:** do not correct an aim off a prediction flown from sea level ([0a2dfe8](https://github.com/LaurensDeV/KSArmory/commit/0a2dfe804704efc8739a0c0c0746af6a93b33d8a))
* **icbm:** do not warp the world while another rocket is still burning ([d7345f8](https://github.com/LaurensDeV/KSArmory/commit/d7345f89f5eec251d837e8cd35707a0193264fb5))
* **icbm:** finish the trim's null in pulses, on by default ([6b11a8b](https://github.com/LaurensDeV/KSArmory/commit/6b11a8b6072c42f24d781f51ba604eb4f5e5de6e))
* **icbm:** fly the shot end to end, ignition to corrected release ([383a6dd](https://github.com/LaurensDeV/KSArmory/commit/383a6dda932bf7e45be63b73feb3b76cddb2caf0))
* **icbm:** give each warhead back its thrown spin, on by default ([37511a8](https://github.com/LaurensDeV/KSArmory/commit/37511a8810715c09b7cb22ca629008e4e736a203))
* **icbm:** hold the target disarmed, do not set it once ([80ad60f](https://github.com/LaurensDeV/KSArmory/commit/80ad60f972de4c7114cfe1d7cb4fb9c58fdfe703))
* **icbm:** hold the world down for the aim measurement too ([bc9c06e](https://github.com/LaurensDeV/KSArmory/commit/bc9c06e6ed769f7544f728047c6254d3936fdbad))
* **icbm:** hold the world down for the trim, not for the whole coast ([7c25770](https://github.com/LaurensDeV/KSArmory/commit/7c25770d45768bfcd45ae54cc0a2619575301998))
* **icbm:** keep the best aim the correction found, not the last ([6b1e61d](https://github.com/LaurensDeV/KSArmory/commit/6b1e61de4f604dcc60aa92fdb49c48b9fa6c115b))
* **icbm:** keep the clearance once the gap has been measured ([39f5a55](https://github.com/LaurensDeV/KSArmory/commit/39f5a55108845fb483464def5d87fb637f482bed))
* **icbm:** keep the separation readable for the whole coast ([b309e67](https://github.com/LaurensDeV/KSArmory/commit/b309e67687f54045eb545651ac0c3041901ff1a8))
* **icbm:** kick a warhead whose release probe failed from a sibling's ([14e65e9](https://github.com/LaurensDeV/KSArmory/commit/14e65e9f418a49f5099241465336ad27d5a59c24))
* **icbm:** land a bus's six warheads on one point, on by default ([9ff3a4e](https://github.com/LaurensDeV/KSArmory/commit/9ff3a4ebc0b09f1e50482519f6b79175d2862a76))
* **icbm:** let a target be named to a centimetre, not to eleven metres ([e6405fa](https://github.com/LaurensDeV/KSArmory/commit/e6405faa28db7c4e00697ecb8dcbf2236eec0d73))
* **icbm:** let the keep-out cover the clearance, on by default ([288170a](https://github.com/LaurensDeV/KSArmory/commit/288170a776d440275b6a6c8d7c709b3cd35afdcf))
* **icbm:** let the keep-out cover what the clearance timeout did ([d4623ae](https://github.com/LaurensDeV/KSArmory/commit/d4623aea047d1c14a2a8a57390efc1a128ce95f1))
* **icbm:** let the post-boost correction finish the run it started ([3edbe64](https://github.com/LaurensDeV/KSArmory/commit/3edbe64bfaefcb265f9e40b494ba6384db6cc993))
* **icbm:** measure the holding cost by default, 110 m to 30 m ([ac60ce8](https://github.com/LaurensDeV/KSArmory/commit/ac60ce8de520951e82e1fc59e0acdce980717cc3))
* **icbm:** measure the kicked miss over the ground, on by default ([95a5137](https://github.com/LaurensDeV/KSArmory/commit/95a513767ba574b7d5a3510287f3416584fc085c))
* **icbm:** name the craft on the trace's probe line ([3bc3701](https://github.com/LaurensDeV/KSArmory/commit/3bc37019e5bd0c1a12513208d62653d51ba5da40))
* **icbm:** name the directions a give-up struck off ([2c9492f](https://github.com/LaurensDeV/KSArmory/commit/2c9492f29b9bdd6eb15aba6dfc2822e486feddfd))
* **icbm:** never leave the jets in pulse mode during a hold ([7569b0a](https://github.com/LaurensDeV/KSArmory/commit/7569b0a94eb511afad65961647937eb9be831d87))
* **icbm:** one flight takes the camera, not all of them ([d520edd](https://github.com/LaurensDeV/KSArmory/commit/d520eddc2c97e26ef29d243fadec78c95688d6ef))
* **icbm:** predict a warhead's flight through the air, not the ocean ([1e5b45c](https://github.com/LaurensDeV/KSArmory/commit/1e5b45c706fe1c730f688833989b4648010cc19d))
* **icbm:** read the aim off a correction that has been flown ([62946c2](https://github.com/LaurensDeV/KSArmory/commit/62946c2badfcebaae2be21890111d18e63d69e6e))
* **icbm:** read the air a warhead flies through at each sub-step ([ae050d8](https://github.com/LaurensDeV/KSArmory/commit/ae050d8cf12c0f1b7d1a4430ae5939bb779965f8))
* **icbm:** read the probe's stop height at the ground-fixed point ([81afbff](https://github.com/LaurensDeV/KSArmory/commit/81afbff82d74db35b66e87b30ecfb37fd3dd4d12))
* **icbm:** refuse a demand that grows, not one that is merely large ([dd18e1a](https://github.com/LaurensDeV/KSArmory/commit/dd18e1aadb3abcf86500d01647ea55f7e8af392e))
* **icbm:** release on a reading the trim cannot improve, on by default ([865dd10](https://github.com/LaurensDeV/KSArmory/commit/865dd109b6f7f555b1bd544512929cb3c077b47e))
* **icbm:** say when the clearance opens, not only when it fails ([d820739](https://github.com/LaurensDeV/KSArmory/commit/d8207397737659dc2376289c4f89e97bda473a8f))
* **icbm:** show the trim's sentence on the panel, not its comparison key ([54b959f](https://github.com/LaurensDeV/KSArmory/commit/54b959fbcc09e4fedcda0b11fd471c58bcd93383))
* **icbm:** size the trim's ceiling by the job, not by a constant ([9b48bd1](https://github.com/LaurensDeV/KSArmory/commit/9b48bd17427835cfb741dd3b7704020a6b277508))
* **icbm:** stage from the worker's window, not from the GUI pass ([71dd651](https://github.com/LaurensDeV/KSArmory/commit/71dd651303c63a426ce6b378cfff906d500ebb33))
* **icbm:** stop a warhead on the terrain rather than a chord of it ([0c5341b](https://github.com/LaurensDeV/KSArmory/commit/0c5341b561241ae3bc3942872f15c33f38c71d4f))
* **icbm:** stop every prediction on the surface, on by default ([9806e49](https://github.com/LaurensDeV/KSArmory/commit/9806e49046d41683a2a83ddc1213cb5e3362193e))
* **icbm:** strike off a dead thruster, not a live one losing a race ([369bb42](https://github.com/LaurensDeV/KSArmory/commit/369bb426e761581adb2775477e736724580c0e82))
* **icbm:** take a warhead's drag at the sub-step's midpoint speed ([cc57b2a](https://github.com/LaurensDeV/KSArmory/commit/cc57b2a3be05e4f4bb17d115dcfff86299220876))
* **icbm:** the coast warp never fired, because the magazine refills ([7d72f24](https://github.com/LaurensDeV/KSArmory/commit/7d72f24fa8ad4a45d35d362c2d8f41dc39db4a84))
* **icbm:** the forcing flag has to travel by file, not by environment ([c418226](https://github.com/LaurensDeV/KSArmory/commit/c418226b773e6c451d09b4b3275e247e46a1a2ff))
* **icbm:** the ground-sample diagnostic had the sign backwards ([77d8ac7](https://github.com/LaurensDeV/KSArmory/commit/77d8ac747ad1487d8c1b1a831bbb1809a595362a))
* **icbm:** the holding cost was reading the hillside, not the arc ([3c5ce5d](https://github.com/LaurensDeV/KSArmory/commit/3c5ce5d0da68ff4894cad68e7f0bd37ba0d50540))
* **icbm:** the proximity watch measured the split, not a re-approach ([2b81e89](https://github.com/LaurensDeV/KSArmory/commit/2b81e890923a7f403abc1126f9ec64a54e3ef70c))
* **icbm:** warp the ballistic coast by default ([47ccb90](https://github.com/LaurensDeV/KSArmory/commit/47ccb90ed499e1f6dd9030b3ebdd11c4154fd3fd))
* keep stepping when the launcher dies, and hold the cutoff attitude ([6da281c](https://github.com/LaurensDeV/KSArmory/commit/6da281c4c190762d499c4d2c107e0dedeff61a12))
* **ksa:** elect a control part when a craft has none ([e64f099](https://github.com/LaurensDeV/KSArmory/commit/e64f09986b7a1fde66629c73d9c859a168aa92ee))
* **ksa:** keep the pre-release coast at 1x, it is worth 470 m ([723b30e](https://github.com/LaurensDeV/KSArmory/commit/723b30e9653a0fbfc2c695cb955f745c2beb9021))
* **ksa:** read the primary through IParentBody, not Celestial ([364c689](https://github.com/LaurensDeV/KSArmory/commit/364c689f3a741f856ffb5ba72941a195e75a5361))
* **log:** stop warning about a turret a rack never had ([f32da4a](https://github.com/LaurensDeV/KSArmory/commit/f32da4a7f02ef1a808742fd07b8d925c391510a8))
* **model:** dilate the HARM's atlas so its mips stop bleeding black ([cccd47b](https://github.com/LaurensDeV/KSArmory/commit/cccd47b3544ea07f3e18354229edb919d54b4843))
* **model:** draw the cloud's stem narrower against its cap ([fc736cd](https://github.com/LaurensDeV/KSArmory/commit/fc736cd236342154188df29ff6404ff47be43f62))
* **model:** give the bus back the thrust it needs to clear its stack ([9e3a3dd](https://github.com/LaurensDeV/KSArmory/commit/9e3a3ddf67abbdb64f1fd19934996589166ac18f))
* **model:** give the MIRV bus the mass six Mk 21s actually come to ([0002713](https://github.com/LaurensDeV/KSArmory/commit/00027132593576e1e0d22a120acf4b81e4ff7501))
* **model:** give the mushroom cloud a lean, a waist and a crown ([f84ce7b](https://github.com/LaurensDeV/KSArmory/commit/f84ce7b853817397366645398da73dea8a653815))
* **model:** hide the bare rail, and name a store after the store ([e57ef89](https://github.com/LaurensDeV/KSArmory/commit/e57ef89c8c29b0d86d7b9a837196bc00b3eba891))
* **model:** keep the leaning cap over the column holding it up ([5dc0a8d](https://github.com/LaurensDeV/KSArmory/commit/5dc0a8dd89322767d52b698124a5adfd4fb8a292))
* **model:** put the fireball out before it climbs out of itself ([4bd3e03](https://github.com/LaurensDeV/KSArmory/commit/4bd3e03548429b8c963ed0d1d7db041b1dde4ad0))
* **model:** seat the B61's blades on their hinge, not inside the bomb ([67af00d](https://github.com/LaurensDeV/KSArmory/commit/67af00dfa623a62c21949bba4aeb0088091adafc))
* **model:** sharpen the B61's tail and machine its aft cap ([cadee9e](https://github.com/LaurensDeV/KSArmory/commit/cadee9e225277ba413c02809ce47bc779d443239))
* **model:** start the burst tool's cloud on the ground, not a radius above it ([6c1e3b5](https://github.com/LaurensDeV/KSArmory/commit/6c1e3b583932a7ce02a52a0af0fb1a5b4973e20e))
* **optic:** hold the view where mouse aim leaves the head ([9f96f7a](https://github.com/LaurensDeV/KSArmory/commit/9f96f7a5b68fd0b473a4b17addd6aa79fb497915))
* **panel:** stop offering guidance controls to a rack that drops iron ([1cd5abc](https://github.com/LaurensDeV/KSArmory/commit/1cd5abc5a527ccec8f8bab819c4147265c7c84e4))
* **radar:** boresight a seeker along the rail, not its mount ([580c01a](https://github.com/LaurensDeV/KSArmory/commit/580c01af197bdc791dcf48332843f71e5ad12d48))
* **radar:** leave the pieces a burst breaks off out of the picture ([427d194](https://github.com/LaurensDeV/KSArmory/commit/427d194b6f8e596d5d34d72f444933f3f0e0160f))
* **radar:** let a director see everywhere it can point ([6b6aaa4](https://github.com/LaurensDeV/KSArmory/commit/6b6aaa444a32203fca3b26c78c44fe7fcdda8b84))
* **radar:** turn the sweep the way the dish actually turns ([7c19107](https://github.com/LaurensDeV/KSArmory/commit/7c191078d7a646271bb6fb61f8b2ff59fae28de2))
* **rounds:** allow for the planet's turn in the bomb sight ([9a877a1](https://github.com/LaurensDeV/KSArmory/commit/9a877a117c01221cc782cac2c7b02e2616873814))
* **rounds:** an anti-radiation round needs a target that radiates ([4ad4bb0](https://github.com/LaurensDeV/KSArmory/commit/4ad4bb0d1481224b589f3e5f106770150c2535f7))
* **rounds:** ask a round what step it needs, not its profile ([e6ce91a](https://github.com/LaurensDeV/KSArmory/commit/e6ce91ac57e4e24adb403be03dac35323d5f7f58))
* **rounds:** ask the ground where the round is, not a frame ahead ([559fef8](https://github.com/LaurensDeV/KSArmory/commit/559fef8c5da84549e9a7f34d6d03ae0fd3aa3b51))
* **rounds:** boost along the round, not along what it inherited ([c98283a](https://github.com/LaurensDeV/KSArmory/commit/c98283a26856bca32dac8d33ff680229aae479ad))
* **rounds:** burst on the sea rather than on the seabed under it ([0e74e7a](https://github.com/LaurensDeV/KSArmory/commit/0e74e7a24df549f6908ec643c57400aa5b0fcf63))
* **rounds:** call a shell a shell, not a negative tube ([894e2c9](https://github.com/LaurensDeV/KSArmory/commit/894e2c9d7371de739dff7c6e3283e320d2522d30))
* **rounds:** carry a round body's roll from where it left ([3bacf40](https://github.com/LaurensDeV/KSArmory/commit/3bacf401d61ff1e81e03e0e792265977f141dd57))
* **rounds:** carry the ground centre with the body across the frame ([0eaf0c4](https://github.com/LaurensDeV/KSArmory/commit/0eaf0c451107f6629fea891090ddd030ab480ea7))
* **rounds:** fly a guided round on its own profile, not the 57E6's ([6bcda00](https://github.com/LaurensDeV/KSArmory/commit/6bcda008a2aa56570d660d1b7beb75c4d3674f5d))
* **rounds:** give the reentry vehicle the sub-step its accuracy needs ([065907a](https://github.com/LaurensDeV/KSArmory/commit/065907a6095f2fa6b9415271e87e2489fad1262e))
* **rounds:** guard both counts when placing round bodies ([730ecd3](https://github.com/LaurensDeV/KSArmory/commit/730ecd338b92eaf5c8ed87faf0dfa96856e83033))
* **rounds:** hold the world to the short step, do not shorten the round ([e85e25a](https://github.com/LaurensDeV/KSArmory/commit/e85e25acc60f14439cd7d64d970f6e784de745f1))
* **rounds:** integrate the clock the planets are placed on ([ec38004](https://github.com/LaurensDeV/KSArmory/commit/ec3800402871ec7ff0c8044e53141c6469259314))
* **rounds:** integrate the frame a screenshot skips ([dcef98c](https://github.com/LaurensDeV/KSArmory/commit/dcef98c8a17dc32af90eac92fc8623468d6dab11))
* **rounds:** let a round be shot down, and stop tying one to its launcher ([b133e2b](https://github.com/LaurensDeV/KSArmory/commit/b133e2bceeaf7233c46dded1b21281597e6df4a2))
* **rounds:** let the clock run where there is no air to start it ([6d3e144](https://github.com/LaurensDeV/KSArmory/commit/6d3e1449fb286c87e0f9f500809e522909624d85))
* **rounds:** measure a round's airspeed where the round is ([04755dd](https://github.com/LaurensDeV/KSArmory/commit/04755dd8434101528f815bdcdd676a3617a56f75))
* **rounds:** re-base rounds when their platform changes ([451bde3](https://github.com/LaurensDeV/KSArmory/commit/451bde3041a9295b93ca6c3bbeb73e5d6685d7b8))
* **rounds:** read a missile's air at its own instant, not a frame off ([fd0b236](https://github.com/LaurensDeV/KSArmory/commit/fd0b236427defbee3de86a7655a93438e326c609))
* **rounds:** read the air where the planet was, not where it will be ([faca978](https://github.com/LaurensDeV/KSArmory/commit/faca978effed0510757e8b65d67ecfe423154c7b))
* **rounds:** read the air where the round is, every sub-step ([dad60c7](https://github.com/LaurensDeV/KSArmory/commit/dad60c751c620445f82360e287e7be3baf725d0c))
* **rounds:** reap a falling store on the fall, not on the flight ([cd35f16](https://github.com/LaurensDeV/KSArmory/commit/cd35f16673cff32f4f801981b7f305a003a8fc80))
* **rounds:** release a store along the rack, not along the launch bias ([3fa1e43](https://github.com/LaurensDeV/KSArmory/commit/3fa1e430cd189766aa28b9bb330a42a514117c39))
* **rounds:** sample the air behind the frame, not ahead of it ([85eb8c3](https://github.com/LaurensDeV/KSArmory/commit/85eb8c3d399b509b1fe3bfb5ba655f3eef468ff6))
* **rounds:** sample the world at the instant the world is at ([dd158cd](https://github.com/LaurensDeV/KSArmory/commit/dd158cd4ab14a012d1c8468f1c9e3dcfd2023a1e))
* **rounds:** sample the world without carrying the round forward ([e41f57f](https://github.com/LaurensDeV/KSArmory/commit/e41f57f8a93e52148633fe72fc1e57556883b0ce))
* **rounds:** score a burst against the target at the instant it burst ([f1b4cf0](https://github.com/LaurensDeV/KSArmory/commit/f1b4cf03940874c30845f2f35dab82f98c6b41a5))
* **rounds:** size a magazine once, not whenever the launcher blinks ([fd42ce1](https://github.com/LaurensDeV/KSArmory/commit/fd42ce1fea35f83d865d87f5f12f3a7c7e86b07c))
* **rounds:** steer a tail kit onto the landing it predicts ([016c40b](https://github.com/LaurensDeV/KSArmory/commit/016c40bc781740d70d9be7060af3d3954b50a274))
* **rounds:** stop a salvo outliving the world it was fired in ([3a5b56a](https://github.com/LaurensDeV/KSArmory/commit/3a5b56aa8cec08b24c220678cb455eb146780082))
* **rounds:** strike what a shell touches before its fuze arms ([ef25c50](https://github.com/LaurensDeV/KSArmory/commit/ef25c5026f69890250c9910f36d40a455af699c8))
* **rounds:** turn a store's body on from its last frame ([5a9e82d](https://github.com/LaurensDeV/KSArmory/commit/5a9e82d1a6975da86e3abf58e449d98f75f56906))
* **sensors:** let a director watch what it cannot shoot ([0078d6c](https://github.com/LaurensDeV/KSArmory/commit/0078d6c562e4f56b04a1e92ac017fd5f1537f33d))
* **sensors:** stop a set watching its own launcher's rounds ([9f0ed32](https://github.com/LaurensDeV/KSArmory/commit/9f0ed32fde7e10f40e61da507a2f2fbee48a2571))
* **sight:** fly the bomb sight in the ground's frame, not the ecliptic ([5bae1b2](https://github.com/LaurensDeV/KSArmory/commit/5bae1b255fb7cdc06f50713873b7ea56e90042f6))
* **sight:** keep the camera in phase with the frame it is drawn in ([3c02ded](https://github.com/LaurensDeV/KSArmory/commit/3c02ded469a9cc9272203e5fb97bc38c1e23aef3))
* **sight:** paint on the window the head is driving, not the main view ([e6903b4](https://github.com/LaurensDeV/KSArmory/commit/e6903b4b50a8231897491f9cc154af3404753471))
* **sight:** solve the ring from the release the rack actually makes ([abd9ccd](https://github.com/LaurensDeV/KSArmory/commit/abd9ccdd2d1ad93dbce2cb242f2f195a3292d77d))
* **sight:** steady the readout and make the track order total ([de5b651](https://github.com/LaurensDeV/KSArmory/commit/de5b65117e7d2128ce933e3156dc592af9f81b1d))
* **sim:** a reloaded launcher does not get a second salvo ([550489a](https://github.com/LaurensDeV/KSArmory/commit/550489acc671b5ad9eb7a45926706a8a7d94a489))
* **sim:** a store lying on the ground is not a weapons system ([77e76d2](https://github.com/LaurensDeV/KSArmory/commit/77e76d2b55a944260a6c9c39b52ed7c993df1e8f))
* **sim:** aim a round's gravity per sub-step, not once a frame ([aea3e2a](https://github.com/LaurensDeV/KSArmory/commit/aea3e2ad0cff78dd729d07f439524af4b8ab4299))
* **sim:** aim a round's gravity where the body is, not where it will be ([fe1df49](https://github.com/LaurensDeV/KSArmory/commit/fe1df49ad65f2d26b9bea91553d7e65fa2c7ff4f))
* **sim:** aim at the waterline over sea, not at the seabed ([55b73a7](https://github.com/LaurensDeV/KSArmory/commit/55b73a7fb77f557409be194d5060844cf68735aa))
* **sim:** arm the weapon too, and warp the coast rather than the burn ([0e4a37a](https://github.com/LaurensDeV/KSArmory/commit/0e4a37aaec7a390404b6121bc6eb0576fa04cc2e))
* **sim:** ask the part library through the call that answers ([041032f](https://github.com/LaurensDeV/KSArmory/commit/041032fd6e15833f68c99ad8651b547b89deffac))
* **sim:** bound the bus's trim by the rate it is leaving the stack at ([a29c5b3](https://github.com/LaurensDeV/KSArmory/commit/a29c5b3409affc9cff7035d9ba394cfb7054430d))
* **sim:** coast clear of the spent stack before trimming the bus ([a2f561f](https://github.com/LaurensDeV/KSArmory/commit/a2f561f670c9bdee2fbd8a97b1ca65347b67f934))
* **sim:** correct the aim against the arc it will actually fly ([a3251fa](https://github.com/LaurensDeV/KSArmory/commit/a3251faecd025f190b74c9957fa2ddc890d6b2d8))
* **sim:** correct the aim by what the flown arc actually loses ([b902dc9](https://github.com/LaurensDeV/KSArmory/commit/b902dc94390f60219bc5ef4ad9ff3d0a2b584e97))
* **sim:** count a run of worse passes, not a flight's worth ([fdfd325](https://github.com/LaurensDeV/KSArmory/commit/fdfd32551bfd02a63ed815d77380ae07f8ed479f))
* **sim:** count the arrival down, and record what capping the step cost ([a7a4995](https://github.com/LaurensDeV/KSArmory/commit/a7a4995fbf1f72a862eac945cf2bcffa3899a896))
* **sim:** decide each post-boost pass on its reading, on by default ([c59745c](https://github.com/LaurensDeV/KSArmory/commit/c59745cc6a3d268c76548dfd19c16b00abb21605))
* **sim:** default re-pointing off again, on flown evidence this time ([5e1694e](https://github.com/LaurensDeV/KSArmory/commit/5e1694ea09db793f06cde7d44c3d2b4c26d7b278))
* **sim:** default tube re-pointing off until the vehicle can hold it ([0ccc30e](https://github.com/LaurensDeV/KSArmory/commit/0ccc30efda40a8945b0f4c0d231626670abe9688))
* **sim:** do not trim the bus into the stack it just dropped ([19fe0c9](https://github.com/LaurensDeV/KSArmory/commit/19fe0c94319cb5ea1ae245e7cbba12efb9d51dce))
* **sim:** do not warn about rounds lagging when none are flying ([4bbb223](https://github.com/LaurensDeV/KSArmory/commit/4bbb223832ff87f829f9a47e6b6ecafe794aa4e5))
* **sim:** drop a stray probe file and correct the sight's stale cost ([eb20390](https://github.com/LaurensDeV/KSArmory/commit/eb20390de4e8e3ff9504c4e750d18a39d073aed6))
* **sim:** find the stack the bus dropped, instead of guessing at a clock ([1fef399](https://github.com/LaurensDeV/KSArmory/commit/1fef39900bebe6deab52c461844897890c3fb41d))
* **sim:** follow a director onto the craft a decoupler took it to ([992dfd8](https://github.com/LaurensDeV/KSArmory/commit/992dfd8573358b67b122a9476230f9c7d1b7f943))
* **sim:** grow a nuclear cloud on the step, not on the draw ([d330286](https://github.com/LaurensDeV/KSArmory/commit/d330286fbb1b3da7e2cde1a84c53ed042e87dba8))
* **sim:** hold a floored shot to its floor past the arrival latch ([0bacf20](https://github.com/LaurensDeV/KSArmory/commit/0bacf20d8085199953a6302160989c1e3ab59231))
* **sim:** hold the aim correction out for the whole clearance wait ([3da8f7e](https://github.com/LaurensDeV/KSArmory/commit/3da8f7e65e7b89ef68c3e4083205f8e79449b158))
* **sim:** hold the burn's direction frames before cutoff, not seconds ([881e85f](https://github.com/LaurensDeV/KSArmory/commit/881e85f5a31352f13bf1bf4aff4cdd34a8ee66b1))
* **sim:** hold the warheads while the bus is still turning ([c4aa40a](https://github.com/LaurensDeV/KSArmory/commit/c4aa40a95aa4f70926838b0dc45a749eee9d81c4))
* **sim:** hold timewarp down while a guided burn is running ([26de5ed](https://github.com/LaurensDeV/KSArmory/commit/26de5ed4fcb6fbce51f1428d0c85a0cb3ce6dc98))
* **sim:** integrate a warhead's fall to second order, on by default ([7ca89a7](https://github.com/LaurensDeV/KSArmory/commit/7ca89a776bef99c578d84818ed107eac0b37b4ab))
* **sim:** keep the bus trim solving while it waits to clear the stack ([c187504](https://github.com/LaurensDeV/KSArmory/commit/c187504cad729ab786b200e5bcedab894c527b56))
* **sim:** keep the panel on a weapon that changed craft ([4938dce](https://github.com/LaurensDeV/KSArmory/commit/4938dce81e77d121c0addba9d12fa37d274b536c))
* **sim:** keep the tubes' sweep out of the guidance loop ([189e9a2](https://github.com/LaurensDeV/KSArmory/commit/189e9a2a200c511120eeb814f7a11e5aa21bf3b3))
* **sim:** latch the warheads' arrival when they leave ([631f0ac](https://github.com/LaurensDeV/KSArmory/commit/631f0aceeb7791afeb10f69afbd5c33bd4744619))
* **sim:** let a night set a pass bar without naming an aim ([e0b8323](https://github.com/LaurensDeV/KSArmory/commit/e0b83232d5395517ed3ee1b17c2f193089037b70))
* **sim:** let a round fall with the ground under it ([8519c5d](https://github.com/LaurensDeV/KSArmory/commit/8519c5dd7cd18707d20197a88f09589f0869fb18))
* **sim:** let re-pointing start on a bus that never fully settles ([434cf16](https://github.com/LaurensDeV/KSArmory/commit/434cf16f238a97a86aac069c6c25ab5b362874a1))
* **sim:** let the aim correction walk past its own best ([4eb7306](https://github.com/LaurensDeV/KSArmory/commit/4eb730608e93eff1ce534ade3233d64781cff48d))
* **sim:** let the post-boost aim converge, not run out of passes ([e4bbdb4](https://github.com/LaurensDeV/KSArmory/commit/e4bbdb476f9ff9a23825e586ed62a8003fee34dd))
* **sim:** let the scenario pick up a flight already under way ([1eec184](https://github.com/LaurensDeV/KSArmory/commit/1eec184a87d35c303623bc90172eabc7ebb9799b))
* **sim:** let the trim finish on its budget, so the warheads go ([2d7b878](https://github.com/LaurensDeV/KSArmory/commit/2d7b878cd0b7f412c86bdad8ecb285b365ebe2b2))
* **sim:** measure a round's altitude against a planet that is moving ([bdd1f94](https://github.com/LaurensDeV/KSArmory/commit/bdd1f94418e9d3a8184431579050f4217707c2d9))
* **sim:** measure the world against a clock, not against the engine ([7bd76d2](https://github.com/LaurensDeV/KSArmory/commit/7bd76d25ca58796dfb93d1de92cb0d34aa967fc4))
* **sim:** never ask the world to run below real time ([bd82f08](https://github.com/LaurensDeV/KSArmory/commit/bd82f085aa59aeb68953c28b232850c1ed9113bb))
* **sim:** never move the aim further than the miss it is removing ([d7b002d](https://github.com/LaurensDeV/KSArmory/commit/d7b002d02fb1432a5e3e61a85d233690191da31f))
* **sim:** pace the planning on the wall clock, and warp in hops ([fdc2707](https://github.com/LaurensDeV/KSArmory/commit/fdc2707f9766115dc6622ca239f8d45c8382944d))
* **sim:** persist the four system settings that were silently dropped ([3fa3cbc](https://github.com/LaurensDeV/KSArmory/commit/3fa3cbc685403b23da2ddd1148fe2b211b10929f))
* **sim:** predict from where the round starts, not where the craft is ([7d0fb41](https://github.com/LaurensDeV/KSArmory/commit/7d0fb41b013d4ac6ef74462fa2d05e0ef7324af0))
* **sim:** predict the line a re-pointed round actually leaves on ([ca337bf](https://github.com/LaurensDeV/KSArmory/commit/ca337bf958354e0c107381b575c4503b1293e017))
* **sim:** predict the warhead's flight, not the bus's ([292e824](https://github.com/LaurensDeV/KSArmory/commit/292e8249ddb6a0f01de93353db67c3c408a4ec31))
* **sim:** predict the warhead's release, not the bus's coast ([3c2c8e3](https://github.com/LaurensDeV/KSArmory/commit/3c2c8e3e112fdc928d6d40cf91310d83c8785102))
* **sim:** print the group to a metre, not to ten ([105ca4f](https://github.com/LaurensDeV/KSArmory/commit/105ca4f87460f560100c71abcd40a326e66c1320))
* **sim:** re-derive the pointing deadband from the thrusters aboard ([f3fb138](https://github.com/LaurensDeV/KSArmory/commit/f3fb13802dabd301cdaa4651b99dc86d2d90f003))
* **sim:** re-read the ground as a warhead meets it, on by default ([e936e37](https://github.com/LaurensDeV/KSArmory/commit/e936e372115a16ccf1bf3be1aedefb56dcfebc79))
* **sim:** reach the master arm where it actually lives ([314277a](https://github.com/LaurensDeV/KSArmory/commit/314277ad225c73384a6d32e6478f35a2c2fc8281))
* **sim:** read the atmosphere KSA has, not the one IsValid admits to ([36e7d07](https://github.com/LaurensDeV/KSArmory/commit/36e7d0751a46e9d4a1a000dfbc6b1b70dcca0906))
* **sim:** read the bus's nose when it will not hold still ([b08e6aa](https://github.com/LaurensDeV/KSArmory/commit/b08e6aa290ba61462b0b2b494f69644a776b20fe))
* **sim:** read the post-boost aim only off a bus that is holding still ([fbc556f](https://github.com/LaurensDeV/KSArmory/commit/fbc556fb0dccd64cfe1fadee98b4ddcebb73449f))
* **sim:** refuse a ballistic solution that never converged ([7a7576f](https://github.com/LaurensDeV/KSArmory/commit/7a7576f344e575edb5cf0051efb7231ccac4c79b))
* **sim:** report every craft's verdict when the scenario is waiting ([7e8e506](https://github.com/LaurensDeV/KSArmory/commit/7e8e506e4effe52677ddd3d34595610a16770a12))
* **sim:** restore the aim-bias accessor the revert took with it ([d8268d2](https://github.com/LaurensDeV/KSArmory/commit/d8268d26a76246245927fe74ca2e1b78fb516f58))
* **sim:** sample arrival terrain in the epoch the prediction departs in ([5643caa](https://github.com/LaurensDeV/KSArmory/commit/5643caaa21bd4f91ccdf8b4667df0f26b2b6e844))
* **sim:** sample terrain the way the round that stops on it does ([fddd2b2](https://github.com/LaurensDeV/KSArmory/commit/fddd2b22a464e64fee2c29820fa5bbd8ec46ef45))
* **sim:** say why the aim correction stopped correcting ([6161482](https://github.com/LaurensDeV/KSArmory/commit/6161482d40281dcdbebcf7177ac36f260cc25e4f))
* **sim:** score the predicted impact in the epoch the target is known in ([2119f16](https://github.com/LaurensDeV/KSArmory/commit/2119f165bbf27ce9a69c4ab38b54100c8610c8e4))
* **sim:** spend one lateral budget on the release, not two gates ([3da3765](https://github.com/LaurensDeV/KSArmory/commit/3da3765b139793fbff611a3d478304ecd7b57598))
* **sim:** stage past the booster, and not before it has burned ([42fee35](https://github.com/LaurensDeV/KSArmory/commit/42fee359f4e2d78f95eaacdd86079886e0842d0f))
* **sim:** stage the view change for the frame sync point ([e76b255](https://github.com/LaurensDeV/KSArmory/commit/e76b25554a15afb72be34cf89e04f4049e839432))
* **sim:** step the mod from whichever hook the frame calls ([81a4874](https://github.com/LaurensDeV/KSArmory/commit/81a48744071f7139bfbb25d18d34b9576624f58c))
* **sim:** stop asking the engine to rebuild a part tree nobody changed ([059c282](https://github.com/LaurensDeV/KSArmory/commit/059c2824b94ebd78a131d471858c7ed90c8cf6ce))
* **sim:** stop correcting the aim once the arrival is committed ([41dc88d](https://github.com/LaurensDeV/KSArmory/commit/41dc88d04c9e6a5ff6a20600cdc3078f456defe8))
* **sim:** stop predicting an impact the bus was never going to make ([8080a28](https://github.com/LaurensDeV/KSArmory/commit/8080a289ea37b325e2ff6f6b42cc00b1aab43031))
* **sim:** stop the aim correction when it stops helping ([932e416](https://github.com/LaurensDeV/KSArmory/commit/932e416d0609be37ed95c1f5c0ebc072bcf72c49))
* **sim:** stop the arrival latch committing more than the arrival ([985743e](https://github.com/LaurensDeV/KSArmory/commit/985743ea75e5e6f91069b9054262ec2347137643))
* **sim:** stop the burn along the line it is actually thrusting ([eed5c0e](https://github.com/LaurensDeV/KSArmory/commit/eed5c0e0a37edafac310bc87a53acc5d3e85e0de))
* **sim:** stop the bus trim and the aim correction winding each other up ([7f8f5cb](https://github.com/LaurensDeV/KSArmory/commit/7f8f5cbf0b2cdd75fa8b31eba57d668494a22483))
* **sim:** stop the cutoff backstop ending a burn tens of m/s early ([7f1ddf7](https://github.com/LaurensDeV/KSArmory/commit/7f1ddf73420f114cde9807eba74fe8af632d75a5))
* **sim:** stop the impact countdown returning after the warheads land ([bd564bb](https://github.com/LaurensDeV/KSArmory/commit/bd564bb8e5dddc683298df13dbc93e752f247cc4))
* **sim:** stop the post-boost passes on the best, and on the tank ([53ff056](https://github.com/LaurensDeV/KSArmory/commit/53ff056ad01101aba35b0298fd3917fe01f9a9b2))
* **sim:** stop the vehicle rolling, and point it while it waits ([fb81694](https://github.com/LaurensDeV/KSArmory/commit/fb816944c0aa2a2abb335354e87dd26d4eb128f8))
* **sim:** stop the warp hold pausing the game and cancelling the burn ([db16aaf](https://github.com/LaurensDeV/KSArmory/commit/db16aaffa3bf195264cdbb047db08bc3a7c2121b))
* **sim:** stop waiting out evidence the release sequencer already has ([f6ec306](https://github.com/LaurensDeV/KSArmory/commit/f6ec306cda2ae5c59bd7287083ad6fc44498f845))
* **sim:** take the screening split back out of dev ([6e6c6af](https://github.com/LaurensDeV/KSArmory/commit/6e6c6af2ac22de81ffcd6976cf946634815b1e0e))
* **sim:** the mod must not read its own warp request as a competitor ([ec1fd6a](https://github.com/LaurensDeV/KSArmory/commit/ec1fd6a48a9eb97758159a14a3d8a24ed527b6fc))
* **sim:** throw the warhead along the tubes, not along the command ([cbb2451](https://github.com/LaurensDeV/KSArmory/commit/cbb2451043fa878231b358b136502b17545e5e54))
* **sim:** trim the bus against the arc it flew, not a fresh solve ([dd248d3](https://github.com/LaurensDeV/KSArmory/commit/dd248d3994804ae74204c23593a9007a9a96b80d))
* **sim:** turn each tube off where the launcher is, not off its command ([c6d1fe4](https://github.com/LaurensDeV/KSArmory/commit/c6d1fe413bcaab13d034abe52d54af271ee4a9f7))
* **sim:** unpause for the scenario, and say which test it is waiting on ([302c4a5](https://github.com/LaurensDeV/KSArmory/commit/302c4a5ecb2b49eb3eee15e03d8852c0e542eb87))
* stop warping the world unasked, and let the warheads go at range ([6c57dd7](https://github.com/LaurensDeV/KSArmory/commit/6c57dd73665e7ed880b6f5c4f27ffaedd4bba56a))
* **targeting:** pick the ground where the pointer first meets it ([5a724b4](https://github.com/LaurensDeV/KSArmory/commit/5a724b4d8de5efd3ab1d47faa3a6cd64a0d743f4))
* **tools:** read <Rotation> the way KSA actually does ([92dd7ca](https://github.com/LaurensDeV/KSArmory/commit/92dd7cac70f29b64680319e59f86b3b74cb41340))
* **tools:** report the walk signed, and off the landing line ([366037b](https://github.com/LaurensDeV/KSArmory/commit/366037bd00501768750d8e2384ebb9643077d15c))
* **ui:** auto-engage is a mode, not a reason to hold fire ([e876026](https://github.com/LaurensDeV/KSArmory/commit/e876026d8831a4f20707a7542cb8d8a00864846d))
* **ui:** call the bomb rack's armament bombs ([e4ad35e](https://github.com/LaurensDeV/KSArmory/commit/e4ad35e359fd371c7af4822b1e4530c3a2e7d5c5))
* **ui:** designate a target by clicking the world, not a button ([e22ca1c](https://github.com/LaurensDeV/KSArmory/commit/e22ca1c9987bf9b3f44afb8085fc2aaf199e768c))
* **ui:** fire the second rail, from the button people actually press ([0edbeae](https://github.com/LaurensDeV/KSArmory/commit/0edbeae7a60d94957145d710073e97e4f281f1bc))
* **ui:** give every launcher its fire-control row back ([a774369](https://github.com/LaurensDeV/KSArmory/commit/a774369417e367e050731533c42d7540cf16e9f8))
* **ui:** keep a way back into the panel that does not rest on ModMenu ([f91fa79](https://github.com/LaurensDeV/KSArmory/commit/f91fa7937c41d01436e58ec9e19a464f1809763f))
* **ui:** lock the craft under the pointer, not the ground behind it ([263bec5](https://github.com/LaurensDeV/KSArmory/commit/263bec58f2238bd692e79f427defcff017fb025e))
* **ui:** point the on-glass lock cue at the station the trigger reaches ([f5021a5](https://github.com/LaurensDeV/KSArmory/commit/f5021a5872460d4c6ea116040d9d531313e4f765))
* **ui:** reach the switcher, the map and the scope with the panel shut ([774a7ae](https://github.com/LaurensDeV/KSArmory/commit/774a7aea5562d0be2d774db580c9a837442f5aa6))
* **ui:** report the station the trigger will reach, not the one selected ([d425d66](https://github.com/LaurensDeV/KSArmory/commit/d425d66870cfe99b3d4c1193d8316d2b5dfa43b5))
* **ui:** say what the ballistic readouts mean ([df34b09](https://github.com/LaurensDeV/KSArmory/commit/df34b0923e709f1c1cef171a2257a97030756b52))
* **ui:** separate holds that stop the trigger from auto-engage's own ([69d675c](https://github.com/LaurensDeV/KSArmory/commit/69d675cb54b7394df371094505cc0b5dae5e95f7))
* **ui:** show a rack only the controls that describe it ([9800a8e](https://github.com/LaurensDeV/KSArmory/commit/9800a8e3e4215df25c1e12638fe9fdabee1ff908))
* **ui:** stop the director minting a second row for itself ([dbf79e9](https://github.com/LaurensDeV/KSArmory/commit/dbf79e95854c54756f43338d566bec07deb43c57))
* **ui:** stop the panel calling a working cannon "fitted, not run" ([7a89e60](https://github.com/LaurensDeV/KSArmory/commit/7a89e605855f7c9c0dbd9f087fb53c9d031dceb4))
* **ui:** stop the style stack unbalancing on a toggle button ([07660cf](https://github.com/LaurensDeV/KSArmory/commit/07660cf514f3bd5d71f8fb3457f73ebb87e5c75b))
* **ui:** tell a held lock apart from one still maturing ([c3f0537](https://github.com/LaurensDeV/KSArmory/commit/c3f053795e9a64ee939274e79ce3dc081fb1b657))

### Performance

* **icbm:** keep the aim ring's shape instead of re-draping it ([0e6e1df](https://github.com/LaurensDeV/KSArmory/commit/0e6e1df31c234f714a9bdd8fb06ef2e5ae601397))
* **icbm:** pace the impact readout on the wall clock, not the world ([302ad69](https://github.com/LaurensDeV/KSArmory/commit/302ad69f570255cd8a3d5fe73ac185594506e023))
* **icbm:** park the view 25,000 km up, not on the far ground ([b2d7a40](https://github.com/LaurensDeV/KSArmory/commit/b2d7a404b3b0e1035c6631148e6314c74144188d))
* **icbm:** park the view off the planet while a scripted shot flies ([4c62ae8](https://github.com/LaurensDeV/KSArmory/commit/4c62ae84ef0c46925a8719ffd9294ba596a69de4))
* **icbm:** the parked view is worth 7 per cent, and say so ([f3203cb](https://github.com/LaurensDeV/KSArmory/commit/f3203cbd1cc83299fc1464dfe25406dbef9af756))
* **ksa:** stop writing a log line per frame, and let the coast warp ([7205207](https://github.com/LaurensDeV/KSArmory/commit/7205207197b15382594ad9fe51954e313ebbd840))
* **sim:** cache which body a ground lookup is over ([ee0ed8e](https://github.com/LaurensDeV/KSArmory/commit/ee0ed8e24e49efcca231946658281839117b9084))
* **sim:** close the ballistic miss to tens of metres ([de435ad](https://github.com/LaurensDeV/KSArmory/commit/de435ad4b6abf0c40f62c923c23711f3197b3960))
* **sim:** no bomb pipper on a rocket a ballistic computer is flying ([3bcadaa](https://github.com/LaurensDeV/KSArmory/commit/3bcadaa5baaf01d95dc8e9eb30c0d96047ee87f1))
* **sim:** rate-limit the bomb sight and skip stores it cannot sight ([e95f347](https://github.com/LaurensDeV/KSArmory/commit/e95f3477f42fec9deefdcffc2b7f4ea99d25fd02))
* **sim:** stop walking the system twice for every draped point ([ce4cb50](https://github.com/LaurensDeV/KSArmory/commit/ce4cb50bb7d0a727090b03f3664ec7a67fcce34a))

### Build and packaging

* **ksa:** retarget 2026.8.22.5348 ([a4442a3](https://github.com/LaurensDeV/KSArmory/commit/a4442a37877d88cf44fac9f1a6495bf82280da54))
* **ksa:** retarget 2026.9.10.5438 ([72b6f21](https://github.com/LaurensDeV/KSArmory/commit/72b6f21958d8082c6c565a45bfb60ababf5ea77d))
* **ksa:** retarget 2026.9.4.5400 ([d3fc7f5](https://github.com/LaurensDeV/KSArmory/commit/d3fc7f55598a4735177e09c67343a86746f3020f))
* **ksa:** retarget 2026.9.7.5402 ([2cd2433](https://github.com/LaurensDeV/KSArmory/commit/2cd243376603701d1a93d4b3764b73679f85ff31))

## [0.8.44](https://github.com/LaurensDeV/KSArmory/compare/v0.8.43...v0.8.44) (2026-08-11)

### Features

* **model:** build the optical head as a part of its own ([680d2ed](https://github.com/LaurensDeV/KSArmory/commit/680d2ed335d8b17889458c5a5afc4d10b4bbb2d2))
* **model:** take the gun off the kitten ([fa48b51](https://github.com/LaurensDeV/KSArmory/commit/fa48b5158a92375c83554a1f1bd2fe9806e9aceb))
* **model:** take the optical head off the Pantsir ([bf39bca](https://github.com/LaurensDeV/KSArmory/commit/bf39bcae4886004db7bf956cc386ed1e3938f01f))
* **parts:** declare the EO director as a part anything can carry ([8e1c842](https://github.com/LaurensDeV/KSArmory/commit/8e1c842f93289ce5a9b67a42d9cf476ae16ead0f))
* **parts:** give sensors their own tab, beside weapons ([7236a27](https://github.com/LaurensDeV/KSArmory/commit/7236a2785445c25a7fc32e59da4e6e0e99062bf2))
* **parts:** give the weapons their own tab in the editor ([5aa41b7](https://github.com/LaurensDeV/KSArmory/commit/5aa41b752dbf708a4661c4775fd8684756824269))
* **parts:** let the Pantsir start a craft, and carry a director ([c026cc8](https://github.com/LaurensDeV/KSArmory/commit/c026cc8e32836f34cd87b011df1a4a1252e8ba14))
* **radar:** look over the real skyline, and say what it costs ([5370f8d](https://github.com/LaurensDeV/KSArmory/commit/5370f8d6fcdb98f175e9ef20bcaec76b354e421e))
* **radar:** tell targets apart by what they are ([1f80f8f](https://github.com/LaurensDeV/KSArmory/commit/1f80f8fcca7f7ec138b29d2a8ee57ac8e8880b50))
* **rounds:** show where a bomb would land ([cc7540a](https://github.com/LaurensDeV/KSArmory/commit/cc7540a8d935a19617b1a7d952afece6096f8b98))
* **sensors:** crew an optical director that aims itself ([36af8e5](https://github.com/LaurensDeV/KSArmory/commit/36af8e598905d4243eac36bd097ab99eda306568))
* **sensors:** the sight belongs to the director, not to the launcher ([3eb528b](https://github.com/LaurensDeV/KSArmory/commit/3eb528b6c34377bb021657908dfe4518639ae7a7))
* **sight:** let the drag speed build from the edge of the rest area ([edb61db](https://github.com/LaurensDeV/KSArmory/commit/edb61db3fffaf28f27587d72293057db6d027ca4))
* **sight:** magnify, and show the lead being taken ([e4bd2da](https://github.com/LaurensDeV/KSArmory/commit/e4bd2da46a199b00550ae55ad3ede6140d13bd68))
* **sight:** make levelling the horizon a choice ([c1191ec](https://github.com/LaurensDeV/KSArmory/commit/c1191ecba2d9bbb043cff5ba276856ab498e0fe7))
* **sight:** point the director with the mouse ([d1536aa](https://github.com/LaurensDeV/KSArmory/commit/d1536aa9a256d9394b626904ee388ed0ee4b4676))
* **sight:** show the drag, and give the cursor somewhere to rest ([30312a1](https://github.com/LaurensDeV/KSArmory/commit/30312a1c8f2a2f17a4723617ea04ae2df4623bb7))
* **ui:** give every component its own state and controls ([cdf70d0](https://github.com/LaurensDeV/KSArmory/commit/cdf70d093d999b1fd1e916f95de882a1431823bf))
* **ui:** move what belongs to the session out of the craft's window ([40494f7](https://github.com/LaurensDeV/KSArmory/commit/40494f7e4eac0c870a64454f4425d7695faf0ee6))
* **ui:** put each director under its own component row ([bd8ef85](https://github.com/LaurensDeV/KSArmory/commit/bd8ef852ce0afed611826e5cb6ebc0d71d5cc277))
* **ui:** put the fire-control answer above the tabs ([ffaa616](https://github.com/LaurensDeV/KSArmory/commit/ffaa6169a32af21782d8c0362e7ce63c1397e5ad))

### Fixes

* **assets:** stop a subpart and a mesh sharing one id ([57a61d8](https://github.com/LaurensDeV/KSArmory/commit/57a61d87fa98ba68753c5ab289ab6390ddaeaa13))
* **camera:** fly the chase at the player's field, not the sight's ([a0df348](https://github.com/LaurensDeV/KSArmory/commit/a0df3482896eed55698bc903814557d04cf79a19))
* **parts:** stop a camera alone making a craft a weapons system ([a884fc9](https://github.com/LaurensDeV/KSArmory/commit/a884fc9949b0515c1499eab74887836df5fb1fd0))
* **rounds:** point a released store along the tube it left ([f3ecd4a](https://github.com/LaurensDeV/KSArmory/commit/f3ecd4ab0902a80de41878ac7c246feffda634c6))
* **sensors:** choose the head's roll instead of inferring it ([9ef4cbd](https://github.com/LaurensDeV/KSArmory/commit/9ef4cbd842359bde32cf72491885204a2701ca6d))
* **sensors:** level the horizon, and keep the head out of its own mast ([4c8d467](https://github.com/LaurensDeV/KSArmory/commit/4c8d4671e0353aaf9c15c9cae903bbcedfe76dd5))
* **sight:** aim the camera in phase with the frame it is drawn in ([d02cbe1](https://github.com/LaurensDeV/KSArmory/commit/d02cbe14e8c2340a7c37cb23648cdede90bf00cb))
* **sight:** aim the optical head from the head, not from the hull ([a61dead](https://github.com/LaurensDeV/KSArmory/commit/a61deade35936c3818e45a736ded7362354c1d17))
* **sight:** carry the camera's roll through straight down ([7ece0e6](https://github.com/LaurensDeV/KSArmory/commit/7ece0e60e3499ed02928018b4673c9eacec80780))
* **sight:** correct a levelled roll instead of choosing it ([416c72a](https://github.com/LaurensDeV/KSArmory/commit/416c72a531dd27eb181c0e642556758f734c7680))
* **sight:** draw under the panel, and on the target not beside it ([fd67f2e](https://github.com/LaurensDeV/KSArmory/commit/fd67f2ec95b4be4f1059521387bc6110c114b1cc))
* **sight:** keep the horizon on screen, and centre what the head watches ([673f928](https://github.com/LaurensDeV/KSArmory/commit/673f9281cb803446963b2fde3560405f66e19fef))
* **sight:** make the cursor's rest area hold the head, not park it ([faa2585](https://github.com/LaurensDeV/KSArmory/commit/faa258579807f5ceed867d4e5c80064c9ec51bb7))
* **sight:** roll with the head by default instead of levelling ([4e5bcfa](https://github.com/LaurensDeV/KSArmory/commit/4e5bcfab20afd0ebed3818c5e7e3f40cc29ae4ff))
* **sight:** stop building the roll where the answer is worthless ([0e52998](https://github.com/LaurensDeV/KSArmory/commit/0e52998a926e3535d10f4036f794da53b366baed))
* **sight:** stop the roll probe reporting a take as a jump ([a6bb5e3](https://github.com/LaurensDeV/KSArmory/commit/a6bb5e31773ad6ad748a958a415457e665d20f33))
* **turret:** slew the drives on an even clock ([6b38bfa](https://github.com/LaurensDeV/KSArmory/commit/6b38bfaa526caeda025507399f9042a0d449b6bb))
* **ui:** do not read a weapons system from a craft that has none ([6ccc218](https://github.com/LaurensDeV/KSArmory/commit/6ccc21883c217034a32f58bb86573f1b69de7f72))
* **ui:** give the director its own IFF and its own protected craft ([c4cb58e](https://github.com/LaurensDeV/KSArmory/commit/c4cb58ef0562dd5fd4cce2e0da204b9f7777b234))
* **ui:** keep a director-only craft selected when it is managed ([15ef3dc](https://github.com/LaurensDeV/KSArmory/commit/15ef3dc4863f7bcfc6aa7b148ede4ed4333ba343))
* **ui:** list a craft that carries only a director ([583937f](https://github.com/LaurensDeV/KSArmory/commit/583937f55947b59fcbc9adb44847f7c298a64f92))
* **ui:** show the bomb sight on what drops, not on what has no missiles ([ba12bfc](https://github.com/LaurensDeV/KSArmory/commit/ba12bfc8f33aef8724d0930dd70f05cc0eb36017))
* **ui:** stop the panel crashing on a craft that carries no weapon ([f6422f2](https://github.com/LaurensDeV/KSArmory/commit/f6422f2196016cd670f3fb42e69a2449ac7a5639))

### Build and packaging

* **ksa:** retarget 2026.8.19.5261 ([3af5598](https://github.com/LaurensDeV/KSArmory/commit/3af5598ea2255dead87d123f392ab16d90f7ea2f))

## [0.8.43](https://github.com/LaurensDeV/KSArmory/compare/v0.8.42...v0.8.43) (2026-08-09)

### Features

* **rounds:** drop a bomb ([da35ac2](https://github.com/LaurensDeV/KSArmory/commit/da35ac27756dcea6680284ace91bbbf4fdce32cd))

### Fixes

* **camera:** measure the chase transition at one instant ([96dec54](https://github.com/LaurensDeV/KSArmory/commit/96dec54c74286dd9f558812bae8e4c8f11dcb72e))
* **camera:** put the chased round in the engine's epoch ([15021cb](https://github.com/LaurensDeV/KSArmory/commit/15021cb1b2a080cb8532a0b1511a84bc21713a7b))
* **radar:** turn the search array on an even clock ([0da3634](https://github.com/LaurensDeV/KSArmory/commit/0da36345e392b5b0c8a9a4fb050dac0fcf825a31))

## [0.8.42](https://github.com/LaurensDeV/KSArmory/compare/v0.8.41...v0.8.42) (2026-08-08)

### Features

* **camera:** level the horizon on a view the mod is driving ([1eac3ca](https://github.com/LaurensDeV/KSArmory/commit/1eac3ca2bc3b9b43e9bacd920771900bbf7a0d77))
* **camera:** put the optic on the main view, and fly onto a round ([1d05ebd](https://github.com/LaurensDeV/KSArmory/commit/1d05ebd5e9597c8a6061b1d012796c8135ae4ae0))
* **radar:** let a sensor see a round in the air ([3ffad80](https://github.com/LaurensDeV/KSArmory/commit/3ffad80deaed6ab4da953ea59c7d47dc71263ecb))
* **rounds:** let a round burn in stages ([59967d7](https://github.com/LaurensDeV/KSArmory/commit/59967d74d4664ae0b6086926b34bbc2dc025255a))
* **rounds:** let a round say what step it can be flown at ([4b638fa](https://github.com/LaurensDeV/KSArmory/commit/4b638fa87f616d8388175c8a7e53cf77cb2bd19a))

### Fixes

* **aim:** let the cursor land on a craft with no mesh ([2a54bec](https://github.com/LaurensDeV/KSArmory/commit/2a54beca5d7a2b00843f35323808720f881d26ba))
* **aim:** put the cursor's aim point where the cursor is ([63ad0ca](https://github.com/LaurensDeV/KSArmory/commit/63ad0cae1fcc5f5aa8edb4945655b20eec39ae83))
* **effects:** draw cannon fire as a stream, not as beads ([0806555](https://github.com/LaurensDeV/KSArmory/commit/08065550a24b553177e195ba9e333a95d88117f8))
* **effects:** stop each system tearing down every other system's effects ([91c15ca](https://github.com/LaurensDeV/KSArmory/commit/91c15ca6c609492737ea93f70c0590feca2f640a))
* **rounds:** make a designated ground shot do something ([70578f5](https://github.com/LaurensDeV/KSArmory/commit/70578f5b22c7a72c92f1feda503476c310cb379f))
* **rounds:** make a gun round hit what it strikes, and only that ([8cf6aa4](https://github.com/LaurensDeV/KSArmory/commit/8cf6aa44cdfe36fbfb2f656a5942dce58f365ecb))
* **sim:** bring team names back with the systems that name them ([8dec444](https://github.com/LaurensDeV/KSArmory/commit/8dec444aa113a5a055a3c16f6a708992ae3068cc))

## [0.8.41](https://github.com/LaurensDeV/KSArmory/compare/v0.8.40...v0.8.41) (2026-08-08)

### Features

* **rounds:** add the Mk 15 Phalanx CIWS, a gun that stacks ([2e0ab41](https://github.com/LaurensDeV/KSArmory/commit/2e0ab41d37348dd92efcbb8987b5dfa024ddb9e8))
* **rounds:** give the cannon a trigger, a flash, tracers and a voice ([9e3f191](https://github.com/LaurensDeV/KSArmory/commit/9e3f191d0cb0bf3cc1d443e56595ee01bf105489))
* **ui:** let ModMenu list us, without depending on it ([0a0ed94](https://github.com/LaurensDeV/KSArmory/commit/0a0ed944c6d594513e2679ecda30009dc64f3028))
* **ui:** name our menu KSArmory rather than Mods ([2ef65e0](https://github.com/LaurensDeV/KSArmory/commit/2ef65e04e17d28b5f71c0c93664af7ffc697cadf))
* **ui:** open the panel from the game's menu bar ([b8be350](https://github.com/LaurensDeV/KSArmory/commit/b8be3500195d7147c6e40c031e4aecacd28d922d))

### Fixes

* **effects:** stop a pooled emitter rather than only unregistering it ([5e6cc1d](https://github.com/LaurensDeV/KSArmory/commit/5e6cc1d05d04c10a07ee2bdf9491804dd8af0f3a))
* **model:** swing the CIWS radome with its gun ([7b1e5b9](https://github.com/LaurensDeV/KSArmory/commit/7b1e5b9e398786ee5d3a74b5f66b08d80a480730))
* **rounds:** resolve the CIWS drives, and stop it reloading forever ([4076215](https://github.com/LaurensDeV/KSArmory/commit/4076215bc96a9d1e461f57e8861db83edb55b31d))
* **rounds:** say why a gun-only system holds fire, and arm its fuse ([e74fba9](https://github.com/LaurensDeV/KSArmory/commit/e74fba93816f3afa69f19f42f912831a23a3d045))
* **rounds:** stop a burst outliving the belt ([6c80fd6](https://github.com/LaurensDeV/KSArmory/commit/6c80fd6786c37a6d0b30ec349e18154bdc201c23))
* **turret:** aim the cursor from the mount, not from the camera ([4a0f82c](https://github.com/LaurensDeV/KSArmory/commit/4a0f82cb5e5f96c4a3a559f32b5d12789cf7145b))
* **turret:** aim through the launcher's own mounting ([7b9c765](https://github.com/LaurensDeV/KSArmory/commit/7b9c765c9ff76f2459c1bdb4c010379732f599dd))

## [0.8.40](https://github.com/LaurensDeV/KSArmory/compare/v0.8.39...v0.8.40) (2026-08-07)

### Features

* **rounds:** add the LAU-7 Sidewinder rail, and mouse designation ([d96ae69](https://github.com/LaurensDeV/KSArmory/commit/d96ae699cb1e8b71aad91f33d8d943d06dcca031))
* **sim:** rocket motors you can hear and see, and a bang at the burst ([ad13bef](https://github.com/LaurensDeV/KSArmory/commit/ad13bef60ef394c3b4c33d7f243783f318e6c46d))
* **tools:** drape the placement markers and make them a torus ([6981d4b](https://github.com/LaurensDeV/KSArmory/commit/6981d4bca99646d2cd79f689a51a8c9a2d2ed5d8))
* **tools:** fly a scripted engagement with nobody watching ([c0a262a](https://github.com/LaurensDeV/KSArmory/commit/c0a262a72bdf1f29c0b38582ac37040cf90f962d))
* **tools:** load a save from the mod, so a scenario needs no clicks ([2a981a7](https://github.com/LaurensDeV/KSArmory/commit/2a981a7488487cca846f0082ec65c2096da045ef))

### Fixes

* **build:** ship every asset folder, not just Meshes and Textures ([02382a2](https://github.com/LaurensDeV/KSArmory/commit/02382a2a1f2d4444cd813d49fcedbb4c6cc6b963))
* **sim:** make Safe all actually make the battery safe ([2ea992c](https://github.com/LaurensDeV/KSArmory/commit/2ea992c5cf440772a907d5c1e5383012c934bf89))
* **sim:** notice a save before the player can load it ([32d42a2](https://github.com/LaurensDeV/KSArmory/commit/32d42a212e5225685ebb012e9039c884db542632))
* **ui:** grey out (+) for the craft already being looked at ([d019778](https://github.com/LaurensDeV/KSArmory/commit/d0197780faae115766d69d9b8657777200091410))

## [0.8.39](https://github.com/LaurensDeV/KSArmory/compare/v0.8.38...v0.8.39) (2026-08-06)

### Features

* **tools:** draw the placement markers as smooth bands ([e9eedf1](https://github.com/LaurensDeV/KSArmory/commit/e9eedf15e9be04ef0b535549a95443ac1cba4613))

### Fixes

* **tools:** ring the craft's feet instead of burying it in a sphere ([e000ebb](https://github.com/LaurensDeV/KSArmory/commit/e000ebb19df948a69ff0de4cc3d112be1ff24191))

## [0.8.38](https://github.com/LaurensDeV/KSArmory/compare/v0.8.37...v0.8.38) (2026-08-06)

### Fixes

* **tools:** stop the craft mover moving a craft that was not moved ([9cc2750](https://github.com/LaurensDeV/KSArmory/commit/9cc275043ff6c50bccdb080f28d2c3ebd7bac695))
* **ui:** draw corners only when the sight is small ([67646f3](https://github.com/LaurensDeV/KSArmory/commit/67646f38f287570f377c1853a7d77273fb597f9f))

## [0.8.37](https://github.com/LaurensDeV/KSArmory/compare/v0.8.36...v0.8.37) (2026-08-06)

### Features

* **ui:** let the target brackets grow all the way in ([c4e31ea](https://github.com/LaurensDeV/KSArmory/commit/c4e31eadf679a3515ae5df76fcadd07f26bb64fb))
* **ui:** size the target brackets by the closing, not the target ([2adbcb3](https://github.com/LaurensDeV/KSArmory/commit/2adbcb3821e48bffbfd9620a62cbdfbbe84e3d9c))

## [0.8.36](https://github.com/LaurensDeV/KSArmory/compare/v0.8.35...v0.8.36) (2026-08-06)

### Fixes

* **ui:** only take the view for the craft it is already on ([6140aa4](https://github.com/LaurensDeV/KSArmory/commit/6140aa4a3bf047fce9dc044ec005b836e912ca73))

## [0.8.35](https://github.com/LaurensDeV/KSArmory/compare/v0.8.34...v0.8.35) (2026-08-06)

### Fixes

* **ui:** shrink the chase brackets and drop the ranging ladder ([b2eee3e](https://github.com/LaurensDeV/KSArmory/commit/b2eee3e79c13b23fd4fe4593fdf515e756211ba0))

## [0.8.34](https://github.com/LaurensDeV/KSArmory/compare/v0.8.33...v0.8.34) (2026-08-06)

### Features

* **ui:** bracket the target while chasing a round ([ddf2e41](https://github.com/LaurensDeV/KSArmory/commit/ddf2e414a74dab1a5b77c1472ac64373341fa6cf))

## [0.8.33](https://github.com/LaurensDeV/KSArmory/compare/v0.8.32...v0.8.33) (2026-08-06)

### Fixes

* **ui:** keep the camera closing until the round goes off ([56ba3fb](https://github.com/LaurensDeV/KSArmory/commit/56ba3fba247128b161a2d9b6ce17ff9517c52c26))

## [0.8.32](https://github.com/LaurensDeV/KSArmory/compare/v0.8.31...v0.8.32) (2026-08-06)

### Features

* **ui:** accelerate the chase camera into the impact ([1784bfb](https://github.com/LaurensDeV/KSArmory/commit/1784bfbb00d18a1a8efd13dff93010306a52f1dd))

## [0.8.31](https://github.com/LaurensDeV/KSArmory/compare/v0.8.30...v0.8.31) (2026-08-06)

### Features

* **ui:** close the camera on time to impact ([c0f5a9c](https://github.com/LaurensDeV/KSArmory/commit/c0f5a9c4d8f453a5ec262fe5c389c7f4b4ed95e0))

## [0.8.30](https://github.com/LaurensDeV/KSArmory/compare/v0.8.29...v0.8.30) (2026-08-06)

### Fixes

* **ui:** measure the closing range against the target, not the aimpoint ([cb1f42f](https://github.com/LaurensDeV/KSArmory/commit/cb1f42fc60bffd218e9c3fcfef91e2de8bf50ec3))

## [0.8.29](https://github.com/LaurensDeV/KSArmory/compare/v0.8.28...v0.8.29) (2026-08-06)

### Features

* **ui:** close the chase camera in as the round arrives ([232adee](https://github.com/LaurensDeV/KSArmory/commit/232adee4ff4b968800b04761f49ae507e295aabb))

## [0.8.28](https://github.com/LaurensDeV/KSArmory/compare/v0.8.27...v0.8.28) (2026-08-06)

### Features

* **ui:** start the chase once the round is clear of the launcher ([a9dadfd](https://github.com/LaurensDeV/KSArmory/commit/a9dadfdf3e03574c93d918e658c5860a02dab82d))

## [0.8.27](https://github.com/LaurensDeV/KSArmory/compare/v0.8.26...v0.8.27) (2026-08-06)

### Fixes

* **ui:** follow the next launch after a burst, not never again ([48070c2](https://github.com/LaurensDeV/KSArmory/commit/48070c2a7d452fdd77a20e7070c234eb96ef8c51))

## [0.8.26](https://github.com/LaurensDeV/KSArmory/compare/v0.8.25...v0.8.26) (2026-08-06)

### Fixes

* **ui:** hold the burst against the ground, not against the ecliptic ([1f580ce](https://github.com/LaurensDeV/KSArmory/commit/1f580ceaaa770a6f6e318943845a9536d8386540))

## [0.8.25](https://github.com/LaurensDeV/KSArmory/compare/v0.8.24...v0.8.25) (2026-08-06)

### Fixes

* **ui:** follow the round itself instead of computing a camera offset ([f07dde2](https://github.com/LaurensDeV/KSArmory/commit/f07dde2f12bdb35dc1662c2563b0b1ec252deb8c))

## [0.8.24](https://github.com/LaurensDeV/KSArmory/compare/v0.8.23...v0.8.24) (2026-08-06)

### Fixes

* **ui:** keep the chase view off the reference axis ([cf3f6cc](https://github.com/LaurensDeV/KSArmory/commit/cf3f6cc5d0717af6d1c725a171fdd7e7e73553ae))

## [0.8.23](https://github.com/LaurensDeV/KSArmory/compare/v0.8.22...v0.8.23) (2026-08-06)

### Fixes

* **ui:** hold the burst still, and stop taking the view straight back ([8cbd3d0](https://github.com/LaurensDeV/KSArmory/commit/8cbd3d01058ac107b81bf9de654610dd0617da32))

## [0.8.22](https://github.com/LaurensDeV/KSArmory/compare/v0.8.21...v0.8.22) (2026-08-06)

### Fixes

* **ui:** stop the chase shivering, grabbing back, and cutting away ([572a516](https://github.com/LaurensDeV/KSArmory/commit/572a516e382cfdaa3bc226e668e07077077e7ac6))

## [0.8.21](https://github.com/LaurensDeV/KSArmory/compare/v0.8.20...v0.8.21) (2026-08-06)

### Fixes

* **ui:** drive the camera the way Fixed mode expects ([4095a91](https://github.com/LaurensDeV/KSArmory/commit/4095a917791a9738be5306e3ed7695e89bad04e8))

## [0.8.20](https://github.com/LaurensDeV/KSArmory/compare/v0.8.19...v0.8.20) (2026-08-06)

### Fixes

* **ui:** finish the camera restore before re-attaching the follow ([0687f27](https://github.com/LaurensDeV/KSArmory/commit/0687f2789db9f2462f19ec144bca0a9fd6a5ddf3))

## [0.8.19](https://github.com/LaurensDeV/KSArmory/compare/v0.8.18...v0.8.19) (2026-08-06)

### Fixes

* **ui:** stop the chase camera crashing the game ([26be9c8](https://github.com/LaurensDeV/KSArmory/commit/26be9c8872355acfa23a2bf2e0c41874a184800e))

## [0.8.18](https://github.com/LaurensDeV/KSArmory/compare/v0.8.17...v0.8.18) (2026-08-06)

### Features

* **ui:** ride the camera behind a round in flight ([468271f](https://github.com/LaurensDeV/KSArmory/commit/468271f84c1b06abc0fe3a05e178b6821ba19a59))

## [0.8.17](https://github.com/LaurensDeV/KSArmory/compare/v0.8.16...v0.8.17) (2026-08-06)

### Features

* **ui:** make the timed airburst reachable ([158f446](https://github.com/LaurensDeV/KSArmory/commit/158f446f434a787c1083df4ec9c9dc52b5deb127))

## [0.8.16](https://github.com/LaurensDeV/KSArmory/compare/v0.8.15...v0.8.16) (2026-08-06)

### Features

* **radar:** stop the radar seeing through the planet ([2222f02](https://github.com/LaurensDeV/KSArmory/commit/2222f02fa0f7e0dd0bfcb59bd35711dd0eaa27d7))

## [0.8.15](https://github.com/LaurensDeV/KSArmory/compare/v0.8.14...v0.8.15) (2026-08-06)

### Features

* **rounds:** burst the cannon shells on a timed fuse ([3bd441a](https://github.com/LaurensDeV/KSArmory/commit/3bd441a8ff2a688e7380770ab60122ec8c8eef4c))

## [0.8.14](https://github.com/LaurensDeV/KSArmory/compare/v0.8.13...v0.8.14) (2026-08-06)

### Features

* **api:** only accept reports against the newest release ([9a3edb5](https://github.com/LaurensDeV/KSArmory/commit/9a3edb5a40899a8def9180e63fcb732b1f009634))
* **ui:** hide reporting on a game build this was not made for ([7a761e6](https://github.com/LaurensDeV/KSArmory/commit/7a761e6285468a00355c39328fd6e344cd79a9d6))
* **ui:** say which KSA build reporting was decided against ([c6d2bbd](https://github.com/LaurensDeV/KSArmory/commit/c6d2bbd18bf2de88faef4b1510642efae192c126))

### Fixes

* **api:** stop thanking people for reports that were dropped ([0d7a0f1](https://github.com/LaurensDeV/KSArmory/commit/0d7a0f1a631b88c547bad8d331bf7ac5343396ca))
* **ci:** grant the release workflow packages: read ([1b04662](https://github.com/LaurensDeV/KSArmory/commit/1b04662c919c81242783e6202cf4eb75e55a6bdf))
* **ui:** drop the buttons silently on an unsupported build ([940d634](https://github.com/LaurensDeV/KSArmory/commit/940d634cd160f854041b532b8765af817646b83e))

## [0.8.13](https://github.com/LaurensDeV/KSArmory/compare/v0.8.12...v0.8.13) (2026-08-06)

### Fixes

* **api:** stop refusing short English as foreign ([b62af57](https://github.com/LaurensDeV/KSArmory/commit/b62af578dde6f6a59609368d8b4f452b85926709))

## [0.8.12](https://github.com/LaurensDeV/KSArmory/compare/v0.8.11...v0.8.12) (2026-08-06)

### Features

* **ui:** report a bug or send feedback from the panel ([18cd754](https://github.com/LaurensDeV/KSArmory/commit/18cd7540e8ed1af3bbdb25cf0b0a698a0ac95dba))

### Fixes

* **ui:** read the response status by reflection ([9276e94](https://github.com/LaurensDeV/KSArmory/commit/9276e94a069efb41f5b2eba9878d14117eaadd6d)), closes [#3](https://github.com/LaurensDeV/KSArmory/issues/3)

## [0.8.11](https://github.com/LaurensDeV/KSArmory/compare/v0.8.10...v0.8.11) (2026-08-06)

### Fixes

* **api:** let the service see the real client address ([7b892ac](https://github.com/LaurensDeV/KSArmory/commit/7b892ac8be87b38fc95af1c20c1ea92a67d3571c))

## [0.8.10](https://github.com/LaurensDeV/KSArmory/compare/v0.8.9...v0.8.10) (2026-08-05)

### Features

* **sim:** keep a system's settings inside the save it belongs to ([5afd27f](https://github.com/LaurensDeV/KSArmory/commit/5afd27fa737ee5b7646031fefbf58b513a519b11))
* **ui:** let a system's remembered settings be reset ([8463de5](https://github.com/LaurensDeV/KSArmory/commit/8463de552f742cc559480259eb7e659cdc389490))

### Fixes

* **rounds:** floor how small a warhead effect is drawn ([c08055d](https://github.com/LaurensDeV/KSArmory/commit/c08055d6f28cddfe55212d6617d971fd3fb7e59c))
* **rounds:** put the burst where the round is drawn, not where it is ([5a98fea](https://github.com/LaurensDeV/KSArmory/commit/5a98fea9ce214d59b4973514a59798584c03a918))
* **rounds:** stop the airburst compounding two reductions to nothing ([7414605](https://github.com/LaurensDeV/KSArmory/commit/7414605e68d3ccdaea059bfa2e6bea38b97c483d))
* **sim:** opening a save is a read, not a write ([1b96bad](https://github.com/LaurensDeV/KSArmory/commit/1b96bada971d96ab6a1323ce85f158d9b2964900))

### Internal

* **ui:** drop the Kittens pane and the Session group with it ([3b016bc](https://github.com/LaurensDeV/KSArmory/commit/3b016bca823a265b92fc6ed64efe56e5c35e9570))
* **ui:** split the panel into Ksa/Ui/ along the pane seam ([51b0a6f](https://github.com/LaurensDeV/KSArmory/commit/51b0a6fe84efbe2aed025eebe697f6341c805c5c))

## [0.8.9](https://github.com/LaurensDeV/KSArmory/compare/v0.8.8...v0.8.9) (2026-08-05)

### Features

* **sim:** scope each system's settings to the save it was set in ([990f015](https://github.com/LaurensDeV/KSArmory/commit/990f015f8ff1650ed301554eb386e14b117a6377))

## [0.8.8](https://github.com/LaurensDeV/KSArmory/compare/v0.8.7...v0.8.8) (2026-08-05)

### Features

* **model:** give the kitten a shoulder cannon ([35e9404](https://github.com/LaurensDeV/KSArmory/commit/35e94040beb8e9b103ec7b4c94635404ed4325ae))
* **rounds:** draw the fallback smoke as soft billboards, not spheres ([57ca05d](https://github.com/LaurensDeV/KSArmory/commit/57ca05d7362001e88a3d2a8ed6c2c92a6bb7737b))
* **rounds:** give a warhead a charge, and read its reach off it ([56ea053](https://github.com/LaurensDeV/KSArmory/commit/56ea0531ecf9f051e30868b8faf1ec4afe732580))
* **rounds:** let the fireball linger instead of blinking ([763f244](https://github.com/LaurensDeV/KSArmory/commit/763f244f63a328e39a3e394491a15a17edba6dcd))
* **rounds:** render the smoke volumetrically instead of as spheres ([d8b9d92](https://github.com/LaurensDeV/KSArmory/commit/d8b9d9284ee0029eeddf0853396a00c3e0f1948c))
* **rounds:** show a fireball where the warhead goes off ([67b6eb2](https://github.com/LaurensDeV/KSArmory/commit/67b6eb2623c7a90a70b5d7e51d2c78fe8e1649bf))
* **sim:** classify a camera as its own role, not a sensor ([dd8110c](https://github.com/LaurensDeV/KSArmory/commit/dd8110cec23dedea37614efbc996127d4aa4081b))
* **sim:** give every weapons system its own battery ([ab033e0](https://github.com/LaurensDeV/KSArmory/commit/ab033e01739495e38c4589634ed48e5493055c02))
* **sim:** keep each system's settings between sessions ([c7b3626](https://github.com/LaurensDeV/KSArmory/commit/c7b3626bbe85ed5efdafa7e632c884f647bc00d9))
* **sim:** report the roles a prefab carries inside itself ([3a713c2](https://github.com/LaurensDeV/KSArmory/commit/3a713c288bd6e3d5c451724739f74e05e2ada143))
* **sim:** survey a craft for the weapons installed on it ([764e8b6](https://github.com/LaurensDeV/KSArmory/commit/764e8b624a2e14be3e4b23773f35312c245aaaf2))
* **turret:** aim the launcher with the mouse, from a panel toggle ([aa9fff7](https://github.com/LaurensDeV/KSArmory/commit/aa9fff72d8b59946db6a1835edaf8e5ee1204a29))
* **ui:** bracket every weapons system on screen, with range on hover ([9de62e1](https://github.com/LaurensDeV/KSArmory/commit/9de62e1aac2758d0dd422c577197d27324d76a86))
* **ui:** click the world to set off a warhead there ([098f5f1](https://github.com/LaurensDeV/KSArmory/commit/098f5f1825fc3a49a5a855fb600a4d4c009eef7b))
* **ui:** draw the world overlay for one system, and add a master switch ([2ad96bc](https://github.com/LaurensDeV/KSArmory/commit/2ad96bc429f7fa7e91a6db6e20030e647bd8426a))
* **ui:** drop a system's marker once it fills the view ([f4fc27a](https://github.com/LaurensDeV/KSArmory/commit/f4fc27a5139b052af224b85897b542623b168337))
* **ui:** go to a weapons system from the list ([9fce592](https://github.com/LaurensDeV/KSArmory/commit/9fce5920b5042f216b83324149d8251e27d19aa4))
* **ui:** group a system's components by role, foldable ([9a08d18](https://github.com/LaurensDeV/KSArmory/commit/9a08d1854300ad2dfc33203549287c371cdb1c04))
* **ui:** hold the main view on a system, from where you are ([be20b65](https://github.com/LaurensDeV/KSArmory/commit/be20b652b64ecc37acaabae33c87a6050864bc8e))
* **ui:** let go of the view the moment the player moves it ([c37f82c](https://github.com/LaurensDeV/KSArmory/commit/c37f82c7da019c1257f7154358826c5ba15f6248))
* **ui:** let the panel arm a kitten, and say which character it wears ([ed16726](https://github.com/LaurensDeV/KSArmory/commit/ed16726af9ee9d49464a6046248246fe1755459c))
* **ui:** let the weapons-system markers be turned off ([69d4548](https://github.com/LaurensDeV/KSArmory/commit/69d45489dae0ae1e1b4af4fb14bc61b2341f1198))
* **ui:** look at a system from the list, and mark it ([2220295](https://github.com/LaurensDeV/KSArmory/commit/2220295114c89e8f21ab2ac93f47dd97f342b05e))
* **ui:** mark a system the planet is in the way of ([5b8a933](https://github.com/LaurensDeV/KSArmory/commit/5b8a933433dd31a5cbe3a4d370c0e4f3977515c7))
* **ui:** nudge the view towards a system instead of seizing it ([87b2b64](https://github.com/LaurensDeV/KSArmory/commit/87b2b6463d71d953ac9529a3930ce299042894ad))
* **ui:** one row per system, and a window per system to manage it ([90e9b64](https://github.com/LaurensDeV/KSArmory/commit/90e9b641e9aa0347a841c1b03c350e9e434b740f))
* **ui:** pick a craft anywhere on it, and place onto it squarely ([0f81693](https://github.com/LaurensDeV/KSArmory/commit/0f816933424c3f7e8f090f15c0140b25ac94fd3a))
* **ui:** pick a craft up and set it down somewhere else ([6f9242e](https://github.com/LaurensDeV/KSArmory/commit/6f9242e1062f6d6ab6db47b408b82621c23e7b52))
* **ui:** pick which system the panel configures, and move IFF onto it ([6ce0505](https://github.com/LaurensDeV/KSArmory/commit/6ce0505fd9fd603462b77d7827b577dfaedfe68c))
* **ui:** pin a system's label from the panel, and drop the ping ([4f99c8b](https://github.com/LaurensDeV/KSArmory/commit/4f99c8bc97b249387c3eda84d7406d9567e3b7b5))
* **ui:** point an edge arrow at a system that is out of view ([660a43a](https://github.com/LaurensDeV/KSArmory/commit/660a43a0c8280b3c38efd6170d7e9400bba3670a))
* **ui:** put a lock on a marker's label to keep it up ([0b205f2](https://github.com/LaurensDeV/KSArmory/commit/0b205f2c8740df00e5f7700d50e51ef95f16eb20))
* **ui:** put the world overlay behind one debug switch, off by default ([0e73086](https://github.com/LaurensDeV/KSArmory/commit/0e73086a038de59d67014511c402af06217129a4))
* **ui:** report the character a flown kitten is actually wearing ([ac27609](https://github.com/LaurensDeV/KSArmory/commit/ac276090cc04b83a4c88fd14663fa85cca07f943))
* **ui:** ring the craft under the cursor, and land on the terrain ([0b3a302](https://github.com/LaurensDeV/KSArmory/commit/0b3a302dbea2507344cd2c966c905bb486d9b22e))
* **ui:** say why the battery is holding fire ([8c5d03c](https://github.com/LaurensDeV/KSArmory/commit/8c5d03cd7f9dc0be6d3200052a42fdbd9213cda5))
* **ui:** show which link of the armed-kitten chain resolved ([6504ed9](https://github.com/LaurensDeV/KSArmory/commit/6504ed9f46dffe8f126f9b27937f31b797d18262))

### Fixes

* **model:** allow the gun's embedded material to be used ([56075de](https://github.com/LaurensDeV/KSArmory/commit/56075dedfedc9c43ad7ab751dd2b7a9810ff7539))
* **model:** drop AllowEmbedded, whose stated reason was wrong ([6b23d32](https://github.com/LaurensDeV/KSArmory/commit/6b23d321309c32b490d4325d3a464d7e4ed254db))
* **model:** export the kitten gun in character space, not metres ([2b9ae32](https://github.com/LaurensDeV/KSArmory/commit/2b9ae323f5c07240d42c377b4a6425ff13aede2b))
* **model:** load the character XML, and stop the panel crashing the game ([1c1bc28](https://github.com/LaurensDeV/KSArmory/commit/1c1bc28c795dca0d2d5e0cc62b2990295feddadd))
* **model:** permute the gun into rig axes, so it stops pointing sideways ([87fa3bf](https://github.com/LaurensDeV/KSArmory/commit/87fa3bf4c379ef703457b805e740709d0353880d))
* **model:** reference the gun attachment as the deserialiser reads it ([f74e2ac](https://github.com/LaurensDeV/KSArmory/commit/f74e2acb28bd378db720768423b470c361569ec4))
* **rounds:** make the burst radial, not a cone in a fixed direction ([0fc2e2e](https://github.com/LaurensDeV/KSArmory/commit/0fc2e2e3e5292f8c16464883376d0f2068136b3b))
* **rounds:** nest the burst stages inline rather than by Id ([fad77b0](https://github.com/LaurensDeV/KSArmory/commit/fad77b0f380ec630f3d07d3f46fa9f9ee52e7b64))
* **rounds:** ship a fireball that draws without screen-space particles ([a472e98](https://github.com/LaurensDeV/KSArmory/commit/a472e980004831e6a4cb9492f42e88a4428e1b39))
* **rounds:** stop the whole burst falling out of the sky ([b616ff8](https://github.com/LaurensDeV/KSArmory/commit/b616ff83c3d3f33aa0993b79b0c1490ebf5d5f35))
* **sim:** let the warp stand-down budget survive a good frame ([186ac0a](https://github.com/LaurensDeV/KSArmory/commit/186ac0a59abe768b03b2193103509edb495945db))
* **sim:** stop the warp hold oscillating and fighting the player ([82a8eb5](https://github.com/LaurensDeV/KSArmory/commit/82a8eb5a823a49815397acf59ce1918e586d1d9b))
* **ui:** build the cursor ray from a single camera ([83eff0e](https://github.com/LaurensDeV/KSArmory/commit/83eff0e3c86b8e3183a2b913d82e3b13ac27c3e7))
* **ui:** drive the orbit view's angles, not the controller's copy ([6c67345](https://github.com/LaurensDeV/KSArmory/commit/6c673455872bac7dc0619f6a29409090626f4b25))
* **ui:** put the landing marker on the pad rather than under it ([6926608](https://github.com/LaurensDeV/KSArmory/commit/6926608931041619bb39014941dfdb462837f25d))
* **ui:** report the kitten off the controlled vehicle, not the platform ([e1d60ed](https://github.com/LaurensDeV/KSArmory/commit/e1d60ed43f4e4fc815f860903b7a457acb6213f7))
* **ui:** scale the cursor into framebuffer pixels, not viewport pixels ([a8a086d](https://github.com/LaurensDeV/KSArmory/commit/a8a086dd6ebb1f1c7eab6e7852986d555118a454))
* **ui:** solve the placement point on the cursor ray, not above it ([fbf5183](https://github.com/LaurensDeV/KSArmory/commit/fbf518354d9e38224673a26a0491ad55dbef904a))
* **ui:** unfollow before Fixed, which was crashing the game ([a16e6e3](https://github.com/LaurensDeV/KSArmory/commit/a16e6e3a6a29cceadb2970f9f02c78f2501e5c27))
* **ui:** watch a system by following it, not by rotating the camera ([721cb9b](https://github.com/LaurensDeV/KSArmory/commit/721cb9b8c07b8cf280c772799cc5c5564c23e499))

### Internal

* **sim:** make BallisticLead difference its own inputs ([34a08e2](https://github.com/LaurensDeV/KSArmory/commit/34a08e24fa15953e258d09b5fc844f048834334b)), closes [#4](https://github.com/LaurensDeV/KSArmory/issues/4)
* **sim:** split a battery's own settings out of Config ([2cae242](https://github.com/LaurensDeV/KSArmory/commit/2cae2422300e597c9f85c6f138846429921f6ee9))
* **ui:** make the survey a system's component list ([4ab5cb6](https://github.com/LaurensDeV/KSArmory/commit/4ab5cb68e31e94308a03dad0074e056446cb46bb))
* **ui:** open on the weapons systems, not the craft in view ([def5f33](https://github.com/LaurensDeV/KSArmory/commit/def5f339e5840554eed1b061afc2371078159dba))
* **ui:** open panes with buttons rather than tick boxes ([c80e6ac](https://github.com/LaurensDeV/KSArmory/commit/c80e6ac71b1ac1936f356668a77ea175cd841ca7))
* **ui:** say "not crewed" rather than naming the mod's internals ([1e3317e](https://github.com/LaurensDeV/KSArmory/commit/1e3317e0b216afd6833eab2894a845a2638ffc87))
* **ui:** split the panel into a main window and pop-out panes ([2bac915](https://github.com/LaurensDeV/KSArmory/commit/2bac9158f88a8fe221a91f7d3d8c236315062134))

### Documentation

* correct MODULARITY.md and make it cite symbols ([b79523e](https://github.com/LaurensDeV/KSArmory/commit/b79523e69bda44969f09b9585ba5dce76d55a361))
* record that a character attachment cannot be aimed ([e0347b5](https://github.com/LaurensDeV/KSArmory/commit/e0347b57c3aef619512614907cb2b532534507e3))
* record that a kitten cannot be launched from a vehicle save ([1d213a3](https://github.com/LaurensDeV/KSArmory/commit/1d213a35190ce3197bdf7f0c9d25c56ce781bb57))
* record two more character-attachment traps ([7d36df8](https://github.com/LaurensDeV/KSArmory/commit/7d36df88056fd2ea9a4efbe14d6a7afc1c1b943c))

## [0.8.7](https://github.com/LaurensDeV/KSArmory/compare/v0.8.6...v0.8.7) (2026-08-05)

### Features

* **sim:** hold timewarp down while rounds are in the air ([2e42236](https://github.com/LaurensDeV/KSArmory/commit/2e4223615bde076ba0c1b8b1f5ff4836fdeed276))

### Fixes

* **sim:** stop the cannon and the missiles fighting over one bearing ([7a09938](https://github.com/LaurensDeV/KSArmory/commit/7a09938abd73a5b8f6f9af4bef7aef6d4b89376c))

### Internal

* stop hardcoding one weapon system; fix two comments ([865e232](https://github.com/LaurensDeV/KSArmory/commit/865e23278e0a7434509f702962310aefe52a7c5b))

### Documentation

* repair the drift the audit found in CLAUDE.md ([b45a6cf](https://github.com/LaurensDeV/KSArmory/commit/b45a6cf90f122ec89dcde9f411528bab855a2f9d))

## [0.8.6](https://github.com/LaurensDeV/KSArmory/compare/v0.8.5...v0.8.6) (2026-08-05)

### Fixes

* **guns:** stop a burst outliving its lock from crashing fire control ([aab4c57](https://github.com/LaurensDeV/KSArmory/commit/aab4c5717c67d5b8c474914a8d28d5c3d07ef8d8))

### Documentation

* confirm the retarget in flight, and round bodies at 79 km ([09e0a19](https://github.com/LaurensDeV/KSArmory/commit/09e0a19cb9447febf6b571a6ed430de93d72d388))

## [0.8.5](https://github.com/LaurensDeV/KSArmory/compare/v0.8.4...v0.8.5) (2026-08-05)

### Build and packaging

* **ksa:** retarget 2026.8.5.5168 ([80fb957](https://github.com/LaurensDeV/KSArmory/commit/80fb957b6ad54dd0d6e6d348b300407b79255139))

### Documentation

* record that the retarget has not been flown ([da83bf8](https://github.com/LaurensDeV/KSArmory/commit/da83bf8de75e154e11df05e801461c0da6dfb596))

## [0.8.4](https://github.com/LaurensDeV/KSArmory/compare/v0.8.3...v0.8.4) (2026-08-05)

### Features

* **ui:** make teams and IFF reachable ([7c15b2c](https://github.com/LaurensDeV/KSArmory/commit/7c15b2c78a737ba27be23a48eb1174050a78eb71))

### Fixes

* **sim:** report the simulated time the frame hook throws away ([93c7e01](https://github.com/LaurensDeV/KSArmory/commit/93c7e01dd28e395ae3901ff9da64ebf5de90c457))

### Documentation

* lead the README with the mod rather than with the Pantsir ([a8e0253](https://github.com/LaurensDeV/KSArmory/commit/a8e0253e08d68e44adc367784d42d618946a3115))
* mark the model repairs confirmed in flight ([44fd7a8](https://github.com/LaurensDeV/KSArmory/commit/44fd7a89aac2531d12bafd2ce523d3aa58e3f294))
* record the August audit and its ranked backlog ([7cc7f48](https://github.com/LaurensDeV/KSArmory/commit/7cc7f481c92d9e79aa4991305545bf2f5f54214e))

## [0.8.3](https://github.com/LaurensDeV/KSArmory/compare/v0.8.2...v0.8.3) (2026-08-04)

### Features

* **rounds:** fit the 30 mm cannon, and an optical head to watch through ([cd0c721](https://github.com/LaurensDeV/KSArmory/commit/cd0c72142152acf9e6b5a6179ba0b7f273894d10))

### Fixes

* **model:** repair the pod frame, the turntable and the gun sponsons ([86a0784](https://github.com/LaurensDeV/KSArmory/commit/86a0784a37a9ae2a0963fd7b8ce319bd1780ca2f))
* **ui:** name the files the mod actually writes and ships ([e7a0384](https://github.com/LaurensDeV/KSArmory/commit/e7a03843bbea68244d0d6e840f9aa03c3cccd565))

### Documentation

* record what is blocked on KSA, and the atlas loader's contract ([48138ec](https://github.com/LaurensDeV/KSArmory/commit/48138ec2d6bba585d9f012349c3e429f8ec40317))

## [0.8.2](https://github.com/LaurensDeV/KSArmory/compare/v0.8.1...v0.8.2) (2026-08-04)

### Features

* **turret:** elevate the cannon with the launcher ([8035fba](https://github.com/LaurensDeV/KSArmory/commit/8035fbab33156ebaec40f7530cf904ac5f928a9e))

### Fixes

* **model:** mount the cannon on sponsons and give them daylight ([1fc641c](https://github.com/LaurensDeV/KSArmory/commit/1fc641c0b05a7a3cc82d72c6ee203972700770ca))
* **model:** place the cannon where their mesh was recentred ([a9682b6](https://github.com/LaurensDeV/KSArmory/commit/a9682b62a9a03012175ade89ab2dc9beb487161b))
* **model:** raise the cannon clear of the turret body ([14668ab](https://github.com/LaurensDeV/KSArmory/commit/14668ab08109d728da85679cd83acaec0357c9b7))
* **model:** unbury the cannon and give them their own body ([371866c](https://github.com/LaurensDeV/KSArmory/commit/371866c5d9cd50732d38e08df8450758e1b753c3))

### Documentation

* correct the versioning docs to match what the config now does ([f2444b7](https://github.com/LaurensDeV/KSArmory/commit/f2444b716c1c65168afb746bdf1a6fe3dff1002b))
* hold the copyright as KSArmory, and repair the changelog links ([bc57e39](https://github.com/LaurensDeV/KSArmory/commit/bc57e39de3923de9a74d1ec0c0138186b90edb08))
* write down what a different mod loader would have to provide ([26f434a](https://github.com/LaurensDeV/KSArmory/commit/26f434a1e158d72ea0584197d1fd0986696e2d9b))

## [0.8.1](https://github.com/LaurensDeV/KSArmory/compare/v0.8.0...v0.8.1) (2026-08-04)

### Features

* **radar:** let teams form coalitions rather than only mine-versus-all ([bf45225](https://github.com/LaurensDeV/KSArmory/commit/bf452256b3e9f14fa284998442876b89a3a8d6a2))

### Build and packaging

* cut patches for features too, and tag minors by hand ([7e5afe6](https://github.com/LaurensDeV/KSArmory/commit/7e5afe611e3974f98878dda07ec3103fafa4cc8f))
* name the assembly and its assets KSArmory too ([527520d](https://github.com/LaurensDeV/KSArmory/commit/527520dfcd7632914572bad79b8074fc67355a96))
* rename the in-game panel to KSArmory ([0f3177d](https://github.com/LaurensDeV/KSArmory/commit/0f3177d59b02961191544a3f62b64f5ea0b5600a))
* rename the project to KSArmory ([a3576b8](https://github.com/LaurensDeV/KSArmory/commit/a3576b8ccd2eaf76c8ea6de50981d94fe969e5d8))

### Documentation

* commits carry no attribution trailer ([e7e6038](https://github.com/LaurensDeV/KSArmory/commit/e7e6038040d7fcfa47fdfac7b65ad3c5ed51c6b8))
* feat means observable in the archive, not merely enabled ([4ecdef3](https://github.com/LaurensDeV/KSArmory/commit/4ecdef3db331fd556a89bb6b71a3f53d0a01a8bf))

## [0.8.0](https://github.com/LaurensDeV/KSArmory/compare/v0.7.0...v0.8.0) (2026-08-04)

### Features

* **radar:** identify contacts by team before engaging them ([94da4d8](https://github.com/LaurensDeV/KSArmory/commit/94da4d8e74be55187b4cd037ee8f0127041f7ca7))
* **rounds:** fly through any medium, including water ([8dde3f7](https://github.com/LaurensDeV/KSArmory/commit/8dde3f70bb4e03ec61a64c39e566930b5d015c69))
* **sim:** decouple magazine depth from tube count ([82a1e0b](https://github.com/LaurensDeV/KSArmory/commit/82a1e0ba70c6ee3b50dd17c7d95fad25d16b1e16))
* **sim:** let a round aim at a part or a point, not only a craft ([4e83b23](https://github.com/LaurensDeV/KSArmory/commit/4e83b234853f45165c40536df2891dad9a5abd0f))

### Documentation

* audit modularity against torpedoes, RPGs, aircraft and submarines ([aab95dd](https://github.com/LaurensDeV/KSArmory/commit/aab95ddeb3aaf75dc3f9eba33a7f1fdcc0970184))
* comments state the fact, not the history ([59b6cf0](https://github.com/LaurensDeV/KSArmory/commit/59b6cf0dce2969077fbe92f69a9525b87433d600))
* record what the four changes unblocked, and what is still open ([31349fa](https://github.com/LaurensDeV/KSArmory/commit/31349fa19b4e967426a1a8969ce3a7673d8989d9))
* strip history and narrative from comments ([a7ed136](https://github.com/LaurensDeV/KSArmory/commit/a7ed13633a759ed856f929a58979a686f4f483fb))
* write down the rules for comments and keeping docs true ([85c8ae6](https://github.com/LaurensDeV/KSArmory/commit/85c8ae63c99f96dd5e824cce1c85f05f1a568424))

## [0.7.0](https://github.com/LaurensDeV/KSArmory/compare/v0.6.0...v0.7.0) (2026-08-04)

### Features

* **radar:** let a sensor choose where its search cone points ([c184fb9](https://github.com/LaurensDeV/KSArmory/commit/c184fb9bc7cd0201cad46ba86c3ddff490f5d6cf))
* **rounds:** scale drag by air density so vacuum launches work ([da005cb](https://github.com/LaurensDeV/KSArmory/commit/da005cb21e5fc037505ae944b530beab735e97c9))
* **sim:** give each tube its own launch direction ([3a6416b](https://github.com/LaurensDeV/KSArmory/commit/3a6416b71f59f5ba73bc16987c1f5adac4093da8))
* **ui:** add slow-motion simulation speed buttons ([90f1c80](https://github.com/LaurensDeV/KSArmory/commit/90f1c8011c0d76a7a540e2418ca0d0995f1fcd2a))

### Fixes

* **rounds:** aim at the target's own instant, not one step ahead of it ([9ed1b06](https://github.com/LaurensDeV/KSArmory/commit/9ed1b0649c059df617282c6f091f28f0bb8da7ae))
* **rounds:** draw rounds from the frame that simulated them ([e7548c1](https://github.com/LaurensDeV/KSArmory/commit/e7548c145f0ef4ace3b560d7d5b2efaac8bfa0bf))
* **rounds:** measure the drawn offset against its own frame's platform ([bea84a6](https://github.com/LaurensDeV/KSArmory/commit/bea84a6fd7ebf1826d094937626c26b011a3eeeb))
* **rounds:** measure the tube muzzle from the centre of mass ([589c49b](https://github.com/LaurensDeV/KSArmory/commit/589c49b44b9b4948d779599c1126991d4236b5c8))
* **rounds:** seat every body so none can flash at the vehicle origin ([4140846](https://github.com/LaurensDeV/KSArmory/commit/41408461139f57038b2fd0373406aeeea14ef24a))
* **rounds:** stop a launching round pointing along Earth's orbit ([6ae0753](https://github.com/LaurensDeV/KSArmory/commit/6ae07530643946c32392c538fd8b04ae39f0ef15))
* **rounds:** track loaded tubes instead of deriving them from ammo ([628d57a](https://github.com/LaurensDeV/KSArmory/commit/628d57afe0cd3a7909144cbd71e9fb8172559c73))
* **sim:** join KSA's vehicle solvers before destroying a target ([e3be8ea](https://github.com/LaurensDeV/KSArmory/commit/e3be8ea11327e376278bb18618c7a706410c9f6c))
* **sim:** step on what the engine applied, not on the pause flag ([48d7ef6](https://github.com/LaurensDeV/KSArmory/commit/48d7ef6149afb6c9a367238c123f790f19d8bbd4))
* **testtarget:** spawn kittens as KittenEva so they can be flown ([770244d](https://github.com/LaurensDeV/KSArmory/commit/770244df8845ac5309445d1227e16eac66167f25))

### Internal

* **sim:** lift the launcher's tube geometry out of LauncherPart ([90a892f](https://github.com/LaurensDeV/KSArmory/commit/90a892fcd7a4d6449afd980f76dd3334de267d1c))
* **sim:** lift the sim-step dedup into a testable gate ([c78d541](https://github.com/LaurensDeV/KSArmory/commit/c78d541520c1a96109b2104dc43a11660ab099f1))
* **sim:** lift tube bookkeeping into a testable Magazine ([3ca5ba1](https://github.com/LaurensDeV/KSArmory/commit/3ca5ba178ec0a27adf343007664be510a1f55156))
* **sim:** make the projectile an abstraction, not one class ([df18e45](https://github.com/LaurensDeV/KSArmory/commit/df18e45b4c32ec1f242f63f5831239489f0c2359))

### Documentation

* correct the modularity audit after the extraction moved it ([159bd46](https://github.com/LaurensDeV/KSArmory/commit/159bd46ab1971fe357b0284d4249f82b0ddcdc96))
* record how far the weapon-system split generalises ([4ded6a3](https://github.com/LaurensDeV/KSArmory/commit/4ded6a390fb50d1415e5a8ef3540024ee3ea8c1c))

## [0.6.0](https://github.com/LaurensDeV/KSArmory/compare/v0.5.2...v0.6.0) (2026-08-03)

### Features

* **model:** fold clipped-delta fins out after launch ([4c2062d](https://github.com/LaurensDeV/KSArmory/commit/4c2062dfc22733355bde035bc39c1b3606649983))
* **rounds:** seat loaded rounds in their tubes ([01678fa](https://github.com/LaurensDeV/KSArmory/commit/01678fa21e7de101f27a8b37c6716544bd0faf83))
* **ui:** put the tube markers behind a debug toggle ([19b7940](https://github.com/LaurensDeV/KSArmory/commit/19b794012ba24f77cea41307c73d6ccaab1db00f))

### Documentation

* **model:** record the three traps that only bite hand-built meshes ([980a285](https://github.com/LaurensDeV/KSArmory/commit/980a285d9f0e64753b03dd30d771bb9a8395960f))

## [0.5.2](https://github.com/LaurensDeV/KSArmory/compare/v0.5.1...v0.5.2) (2026-08-03)

### Fixes

* **sim:** step on this frame's interval, expressed in simulated seconds ([b6ad885](https://github.com/LaurensDeV/KSArmory/commit/b6ad885d5ba77fb568cb76d8b41e47ab54fc12be))

## [0.5.1](https://github.com/LaurensDeV/KSArmory/compare/v0.5.0...v0.5.1) (2026-08-03)

### Fixes

* **draw:** step on the frame delta the platform sample moved over ([05dc512](https://github.com/LaurensDeV/KSArmory/commit/05dc512a33f7639cb827262bef1220ac0acc080f))

## [0.5.0](https://github.com/LaurensDeV/KSArmory/compare/v0.4.4...v0.5.0) (2026-08-03)

### Features

* **radar:** engage only what the round can actually reach ([585b318](https://github.com/LaurensDeV/KSArmory/commit/585b3182c7656de19562f93080c8b94205423bef))
* **rounds:** fly the 57E6 as the command-guided weapon it is ([9060854](https://github.com/LaurensDeV/KSArmory/commit/9060854d260ddaab5f7739e447782c5381b21867))

## [0.4.4](https://github.com/LaurensDeV/KSArmory/compare/v0.4.3...v0.4.4) (2026-08-03)

### Fixes

* **rounds:** accumulate travel rather than difference ecliptic positions ([c17735c](https://github.com/LaurensDeV/KSArmory/commit/c17735c3e1fc0b37d62a9c7980f4ae9ba4cc6aa7))

## [0.4.3](https://github.com/LaurensDeV/KSArmory/compare/v0.4.2...v0.4.3) (2026-08-03)

### Fixes

* **rounds:** stop extrapolating the platform a frame past where it is ([b422d39](https://github.com/LaurensDeV/KSArmory/commit/b422d3974f8f1a033a96a91aed3d3e60f09477de))

## [0.4.2](https://github.com/LaurensDeV/KSArmory/compare/v0.4.1...v0.4.2) (2026-08-03)

### Fixes

* **rounds:** fuse on proximity, not on the seeker holding the target ([5b9e68e](https://github.com/LaurensDeV/KSArmory/commit/5b9e68e3a1ddc5c9f1256846318564885377bf7f))

### Documentation

* do not commit a behaviour fix until it is verified in game ([28b2d14](https://github.com/LaurensDeV/KSArmory/commit/28b2d1474d5efe6bdc2fa05726aab7cc85cc3c0f))

## [0.4.1](https://github.com/LaurensDeV/KSArmory/compare/v0.4.0...v0.4.1) (2026-08-03)

### Fixes

* **sim:** step on the delta KSA applied, not one measured around it ([80023e4](https://github.com/LaurensDeV/KSArmory/commit/80023e492418a38b128eb10bf6981b4664386a19))

## [0.4.0](https://github.com/LaurensDeV/KSArmory/compare/v0.3.2...v0.4.0) (2026-08-03)

### Features

* **rounds:** add a round-body toggle and placement tracing ([0735022](https://github.com/LaurensDeV/KSArmory/commit/0735022262b1f6edd1f1ca4b2879797d7ab49510))

### Fixes

* **build:** silence the two nullable warnings in TestTarget ([a2bcb04](https://github.com/LaurensDeV/KSArmory/commit/a2bcb041214327742ec95425152d1fcc85c122d1))

## [0.3.2](https://github.com/LaurensDeV/KSArmory/compare/v0.3.1...v0.3.2) (2026-08-03)

### Fixes

* **rounds:** place round bodies every frame, not every simulation step ([609d783](https://github.com/LaurensDeV/KSArmory/commit/609d783846ba6763740f7666a58ffe4e6da1c554))

## [0.3.1](https://github.com/LaurensDeV/KSArmory/compare/v0.3.0...v0.3.1) (2026-08-03)

### Fixes

* **sim:** step on simulation time, not wall-clock player time ([21f07e7](https://github.com/LaurensDeV/KSArmory/commit/21f07e71af994846b8fd603e12bed3e88555ed92))

### Internal

* **radar:** move threat ranking into Sim/ so it can be tested ([5876c61](https://github.com/LaurensDeV/KSArmory/commit/5876c6119af7ad61400f52efda76244b79becb18))

## [0.3.0](https://github.com/LaurensDeV/KSArmory/compare/v0.2.0...v0.3.0) (2026-08-03)

### Features

* **tools:** mirror and decompile the whole KSA SDK ([4bf7ed7](https://github.com/LaurensDeV/KSArmory/commit/4bf7ed7811fa2e05a6dfabe30342149ce11a63fa))
* **tools:** narrow a KSA update to the changes that touch this mod ([cd3fe6b](https://github.com/LaurensDeV/KSArmory/commit/cd3fe6b21d23783d6cddf8c887fd24aabce14c83))
* **tools:** record the KSA API surface this mod binds to ([e5f9c87](https://github.com/LaurensDeV/KSArmory/commit/e5f9c87d653d72753d85ecabc9b9d9a836ce0117))

### Documentation

* add an upgrade-ksa skill and record the new workflow ([1142ca4](https://github.com/LaurensDeV/KSArmory/commit/1142ca49cbf0363aa539a73adc15b3af1a53df75))

## [0.2.0](https://github.com/LaurensDeV/KSArmory/compare/v0.1.1...v0.2.0) (2026-08-03)

### Features

* **model:** compare two mesh atlases by geometry, not by bytes ([212418e](https://github.com/LaurensDeV/KSArmory/commit/212418e8f54d5bfe1c92382fd28394222c18fb01))
* **tools:** notice a KSA update on the first build after it ([04a1746](https://github.com/LaurensDeV/KSArmory/commit/04a1746f86090664a25507ce3098bc5aec045635))
* **tools:** watch RocketWerkz's version endpoint for KSA updates ([89ba25f](https://github.com/LaurensDeV/KSArmory/commit/89ba25f9bb2fbbdf9f3f92e1585cfc9c427bb45c))

### Documentation

* cross-reference the KSA update procedure from the commands list ([f0aec7c](https://github.com/LaurensDeV/KSArmory/commit/f0aec7c188a5ebe3088e389ee755e9689044bc87))

## [0.1.1](https://github.com/LaurensDeV/KSArmory/compare/v0.1.0...v0.1.1) (2026-08-03)

### Build and packaging

* **release:** add publish-release.sh for machines with KSA ([6af1bed](https://github.com/LaurensDeV/KSArmory/commit/6af1bed582c9f30048b215100cd8f3f52d4d1f1d))
* resolve the KSA assembly folder in tiers ([a7f72e7](https://github.com/LaurensDeV/KSArmory/commit/a7f72e7a08313a597f30cf8268387ffb538593e5))
