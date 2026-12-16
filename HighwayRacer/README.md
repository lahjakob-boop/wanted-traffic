# Highway Racer – endless highway racing (Unity, C#)

Popolnoma proceduralen Unity projekt: neskončna šestpasovna nočna avtocesta, promet, policijski pregoni, drift, 360° obrati, nitro, predmeti, točke s tremi multiplierji, HUD, nastavitve, Game Over, izvirni zvoki in glasba. Igralčev avto je `StylizedSedan.fbx` iz tega projekta.

> Unity 6.x: v `Packages/manifest.json` mora biti paket `com.unity.ugui`.

## Novo v v2

- **Garaža (začetni meni):** 5 avtov (Kiwi Hatch zastonj, Sunburst 77 2.500 $, Brute V8 6.000 $, Arrow GT 12.000 $, Phantom X 25.000 $). Vsak ima svoje statistike in 4 nadgradnje (motor, nitro, oklep, vodljivost, vsaka do stopnje 5). Denar iz voženj kupuje avte in nadgradnje; vse se shrani.
- **Nitro in health nista več 100:** kapaciteta je odvisna od avta in nadgradenj, loka na HUD-u sta temu primerno krajša.
- **Gladek drift obrat** namesto nenadnega 360°.
- **Policija:** popravljeno hitro levo-desno trzanje. Policija se odloča v presledkih, se gladko premika in te pusti mimo, če je pred tabo. Na višjih stopnjah pridejo še policijski SUV-ji (stopnja 3) in kombiji (stopnja 4).
- **Wanted level** raste počasneje in samo, ko je policija blizu.
- **Mapa:** izmenjujejo se četrti (mesto, predmestje s hišami in drevesi, industrija, podeželje z griči in vetrnicami), tuneli in skoki čez prepad z ene ceste na drugo (točke za skok in čist pristanek).
- Modeli avtov: `Assets/HighwayRacer/Models/*.fbx` (generator v `car-asset/cars/build_cars.py`).

## Namestitev (približno 5 minut)

1. **Unity 6 (6000.x) ali 2022.3 LTS**, nov projekt s predlogo **3D (Built-in)** ali **Universal 3D (URP)**. Obe delujeta.
2. Mapo `Assets/HighwayRacer` iz tega paketa skopiraj v mapo `Assets` svojega projekta.
3. Počakaj, da Unity uvozi datoteke (shaderji, zvoki, FBX).
4. V meniju izberi **Tools → Highway Racer → Build Game (scene, prefabs, materials)**.
   Skripta naredi materiale, mreže, vse prefabe, poveže Audio Mixer in zvoke, zgradi HUD in shrani sceno `Assets/HighwayRacer/Scenes/HighwayRacer.unity` (doda jo tudi v Build Settings).
5. Pritisni **Play**.

Builder lahko poženeš večkrat: posodobi obstoječe datoteke in ohrani povezave.

### Uporaba prek Unity MCP
Če imaš v Unityju nameščen MCP strežnik (npr. Unity MCP), lahko asistentu rečeš, naj izvede menijski ukaz `Tools/Highway Racer/Build Game (scene, prefabs, materials)` in nato zažene Play Mode. Vse ostalo je že v projektu.

## Upravljanje

| Tipka | Akcija |
|---|---|
| W | pospeševanje |
| S | zaviranje (nikoli pod osnovno hitrostjo, nikoli vzvratno) |
| A / D | premikanje in zavijanje levo / desno (prosto, brez preskakovanja pasov) |
| Left Shift | nitro |
| Space | drift |
| Space + A / D (drži med driftom) | gladek 360° obrat: avto se postopoma zavrti čez 150° in obrat se dokonča; če spustiš prej, se avto mehko vrne |
| Tab (ali Esc) | nastavitve in pavza |
| Enter | Play Again na Game Over zaslonu |
| A / D, puščice, Enter (v garaži) | izbira avta, nakup / izbira, DRIVE |

## Kaj je v projektu

```
Assets/HighwayRacer/
  Scripts/Core      GameManager, SaveSystem, CurrencyManager, CarDefinition, GameAssets, InputReader
  Scripts/Player    PlayerCarController, CameraController, DriftSystem, StuntSystem, NitroSystem,
                    HealthSystem, CarDamageVisuals
  Scripts/Traffic   TrafficManager, TrafficVehicleAI
  Scripts/Police    PoliceManager, PoliceVehicleAI, WantedLevelManager
  Scripts/Score     ScoreManager, MultiplierSystem
  Scripts/Pickups   PickupManager, Pickup
  Scripts/World     RoadGenerator, ObjectPoolManager, PooledObject, BuildingProp, SkidMarks, WorldFollower
  Scripts/UI        UIManager, HUDBuilder, UIArc (ukrivljeni indikatorji), UIShape (vektorske ikone)
  Scripts/Audio     AudioManager
  Scripts/Utils     MeshBuilder, VfxFactory, MaterialUtil
  Editor            HighwayRacerBuilder (zgradi vse z enim klikom)
  Shaders           nočne stavbe z okni, sij luči, delci, sledi gum (delujejo v Built-in in URP)
  Audio             21 izvirnih zvočnih efektov, 2 izvirni skladbi (synthwave, phonk), GameMixer.mixer
  Models            StylizedSedan.fbx (igralčev avto)
Tools/generate_audio.py   skripta, ki je ustvarila vse zvoke in glasbo (numpy/scipy)
```

### Kako sistemi delujejo (kratko)
- **Avto**: arkadna fizika z Rigidbody. Hitrost vedno naprej po +Z, minimalna hitrost 70 km/h, brez gasa se hitrost vrača proti osnovni. Zasuk karoserije je le vizualen, zato drift in 360° nikoli ne spremenita smeri vožnje.
- **Drift / 360°**: Space sproži drift (nagib, dim, sledi gum, zvok, točke na sekundo). Space + A/D dovolj dolgo sproži poln obrat, ki se vedno dokonča do 360°. Kamera gleda vzdolž ceste in se ne vrti z avtom.
- **Promet**: 5 civilnih tipov + policija, naključne barve in hitrosti, menjava pasov z utripalkami, varnostna razdalja, brez prekrivanja ob nastanku in vedno vsaj 2 prosta pasova. Vsako vozilo se šteje kot prehiteno samo enkrat.
- **Policija**: patrulje vozijo kot običajen promet. Dotik policije sproži pregon do konca igre: luči, sirena, Wanted Level (1–5 zvezdic) raste s časom, prihajajo močnejši tipi (Cruiser → Interceptor → Heavy), ki zapirajo pot in se zaletavajo.
- **Health**: škoda glede na tip vozila in jakost trka, kratka zaščita po trku, udrtine na karoseriji, temnejša barva, dim in ogenj pri nizkem življenju.
- **Točke in multiplierji**: Overtakes / Stunts / Speed, vsak s svojim časovnikom, brez zgornje meje, padajo postopoma (5x → 4x → …). Prehitevanje 100, drift 50/s, 360° 500, visoka hitrost (vse nastavljivo v Inspectorju).
- **Denar**: trajno shranjen (PlayerPrefs, deluje tudi v WebGL). Health in nitro se ob novi igri napolnita. High score se shrani.
- **Svet**: modularni segmenti po 40 m, stavbe z osvetljenimi okni, neon, cestne svetilke, betonske ograje, nadvozi, tuneli, oddaljena panorama, megla. Vse iz Object Poola, floating origin premakne svet nazaj vsakih 1000 m.
- **Zvok**: Audio Mixer z izpostavljenimi parametri `MasterVolume`, `SFXVolume`, `MusicVolume`; nastavitve se shranijo.
- **Za prihodnost**: `CarDefinition` (statistike avta + nadgradnje), `SaveData` že vsebuje seznam avtomobilov in nadgradenj, `CurrencyManager.TrySpend` za trgovino.

## Nastavljanje
Skoraj vse vrednosti so v Inspectorju: hitrosti in pospeški (PlayerCarController / CarDefinition), drift in 360° (DriftSystem, StuntSystem), škoda (HealthSystem), gostota prometa in težavnost (TrafficManager, GameManager), policija (PoliceManager, WantedLevelManager), točke (ScoreManager), multiplierji (MultiplierSystem), predmeti (PickupManager), okolje (RoadGenerator), kamera (CameraController).

## WebGL
Projekt ne uporablja niti, datotečnega sistema ali zunanjih knjižnic; shranjevanje gre prek PlayerPrefs. Za objavo: File → Build Settings → WebGL. Za šibkejše naprave zmanjšaj `activeVehiclesHard` (TrafficManager), `segmentsAhead` (RoadGenerator) in `neonChance`.

## Opcijsko
- **Bloom** (lepši neon): v URP dodaj Global Volume z Bloom (threshold ~1, intensity ~0.6). V Built-in namesti Post Processing paket.
- **Input System**: koda dela s starim Input Managerjem in z novim Input System paketom.
