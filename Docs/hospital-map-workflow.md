# Карта больницы: как работать вдвоём и больше

Этот файл — инструкция по **игровой карте больницы**. Геометрию, мебель и текстуры здесь не меняют: только описывают, как уже устроен проект.

Если вы пишете код игрока, ИИ или UI, смотрите ещё `Docs/code-collab.md`.

---

## Где лежит карта

Главная сцена, которую открывают, чтобы **увидеть всю больницу сразу**, называется клей (glue):

`Assets/Maps/Hospital/HospitalMap.unity`

Это не «черновик» и не SampleScene. Сюда **не кладут новую мебель руками** и **не правят YAML сцены в git**, если можно обойтись префабом своего этажа.

Не кладите работу по карте в:

- `Assets/Scenes/SampleScene.unity` — это маленький шаблон URP, не карта;
- демо-сцены паков (`Abandoned_Asylum/Show.unity` и похожие).

Рядом с клей-сценой:

| Что | Путь | Зачем |
|-----|------|--------|
| Префабы этажей | `Assets/Maps/Hospital/Prefabs/` | `Floor1`, `Floor2`, `Basement`, `Archive` — **сюда** ставят объекты |
| Сцены владельцев | `Assets/Maps/Hospital/Sections/` | Открываете **свою** секцию, не всю больницу |
| Каталог секций | `Assets/Maps/Hospital/HospitalSectionCatalog.asset` | Список секций и флаги загрузки |
| Снимки исходников | `Source_Floors12.unity`, `Source_Basement.unity`, `Source_Archive.unity` | История сборки, не рабочий стол |
| Меши архива | `Assets/Mesh/` | Модели корпуса архива |

---

## Как устроена клей-сцена

В `HospitalMap.unity` уже стоят экземпляры префабов. **Не открывайте те же секции аддитивно поверх** — получите двойников.

```
Hospital
  Lighting/
  Floors/
    Floor1/      → Prefabs/Floor1.prefab
    Floor2/      → Prefabs/Floor2.prefab
    Basement/    → Prefabs/Basement.prefab
                   сдвиг родителя (−604.82, −3.73, −1572.83)
  Archive/       → Prefabs/Archive.prefab
                   сдвиг родителя (−610.38, −1.97, −1580.01)
```

Сдвиги подвала и архива подогнаны к этажам 1–2. Их не меняйте «на глаз», если не договаривались со всей командой.

---

## Секции (сцены владельцев)

Каждый этаж — это **пара**: префаб + своя сцена. Правите префаб (или объекты внутри своей секции), сохраняете. Клей-сцена при этом не обязана перезаписываться.

| Сцена владельца | Префаб | Как в каталоге сейчас |
|-----------------|--------|------------------------|
| `Sections/Floor1.unity` | `Prefabs/Floor1.prefab` | уже в клее (`alreadyInGlueScene`), **не** грузить аддитивно |
| `Sections/Floor2.unity` | `Prefabs/Floor2.prefab` | то же |
| `Sections/Basement.unity` | `Prefabs/Basement.prefab` | то же; задан `glueParentOffset` |
| `Sections/Archive.unity` | `Prefabs/Archive.prefab` | то же; задан `glueParentOffset` |
| `Sections/Section_Template.unity` | пустой `SectionRoot` + `_README` | шаблон для **нового** крыла |

В каталоге сейчас у Floor1–Archive поле `owner: unassigned`. Когда берёте этаж в работу, запишите туда свой ник, чтобы другие видели занятость.

**Пункт меню «Load Extra Sections Additive» для Floor1–Archive ничего не делает.** Они уже внутри `HospitalMap`. Аддитивная загрузка — только для **новых** строк каталога, где `loadAdditivelyOnGlue = true` и `alreadyInGlueScene = false`.

---

## Как работать нескольким людям

1. **Один человек — один этаж (одна пара префаб + `Sections/<Id>.unity`).**  
   PR по Floor1 и PR по Basement почти не пересекаются по файлам.

2. **Не правьте `HospitalMap.unity` ради мебели.**  
   Меняйте `Prefabs/Floor1.prefab` (или свой этаж). Клей только собирает уже существующие префабы.

3. **Не открывайте чужую секцию «поверх» своей**, если не договорились.  
   Меню «Open Section» открывает **только** выбранную сцену.

4. **Новое крыло** (ещё нет в клее):  
   Unity → **Deadlock → Hospital Map → Create Section From Template**.  
   Появится копия шаблона и строка в каталоге (`alreadyInGlueScene = false`, `loadAdditivelyOnGlue = true`).  
   YAML клей-сцены при этом **не** меняется.

5. **Код игрока / ИИ** кладите в `Assets/Code/`, не в `Assets/Maps/` и не в папки магазинных паков.

6. Карту и геймплей лучше слать **разными PR**, чтобы Git не мешал YAML сцены с C#.

---

## Меню в редакторе (Deadlock → Hospital Map)

Скрипты меню живут в сборке `Deadlock.Map.Editor`.

| Пункт | Что делает |
|-------|------------|
| Open Glue Scene (HospitalMap) | Открывает только клей-сцену |
| Open Section → Floor1 / Floor2 / Basement / Archive | Открывает одну сцену секции |
| Load Extra Sections Additive | Клей + аддитивно **новые** секции из каталога (не Floor1–Archive) |
| Create Section From Template | Новое крыло, каталог обновляется, клей не трогается |
| Rebuild Owner Scenes From Prefabs | Пересобирает `Sections/*.unity` из префабов со сдвигом. **HospitalMap не пишет.** |
| Ensure Catalog Asset | Создаёт `HospitalSectionCatalog.asset`, если его нет |

В рантайме аддитивную догрузку делает `HospitalSectionLoader` (те же флаги каталога). **Не вешайте его на HospitalMap для этажей, которые уже в клее.** Сцены, которые грузятся в Play Mode аддитивно, должны быть в File → Build Settings.

Пример (только для **нового** крыла, не для Floor1):

```csharp
EditorSceneManager.OpenScene("Assets/Maps/Hospital/HospitalMap.unity", OpenSceneMode.Single);
EditorSceneManager.OpenScene("Assets/Maps/Hospital/Sections/Section_New.unity", OpenSceneMode.Additive);
SceneManager.LoadScene("Assets/Maps/Hospital/Sections/Section_New.unity", LoadSceneMode.Additive);
```

---

## Git: как сливаются сцены

В `.gitattributes` для клей-сцены и снимков стоит `merge=ours`: при конфликте Git **не склеивает YAML**, побеждает первый родитель. Поэтому мебель и должна жить в префабах / секциях владельца.

Так помечены:

- `Assets/Maps/Hospital/HospitalMap.unity`
- `Assets/Maps/Hospital/Source_Floors12.unity`
- `Assets/Maps/Hospital/Source_Basement.unity`
- `Assets/Maps/Hospital/Source_Archive.unity`

Остальные `*.unity` и `*.prefab` идут через `UnityYAMLMerge`. Один раз на машине:

```
git config merge.unityyamlmerge.name "Unity YAML merge"
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

Путь к `UnityYAMLMerge` подставьте свой, если редактор стоит в другом каталоге.

Не сливайте руками несвязанные сцены. Крупные модели (`*.fbx`, `*.png`, `*.tga`, `*.psd`) идут через Git LFS.

Что **не** пушить в репозиторий (секреты, архив, dll) — в `Docs/code-collab.md`, раздел про `.gitignore`.

---

## Откуда взялась карта (уже собрано, не пересобирать)

- Этажи 1–2: ветка `sozdal-bolnitsy-pervie-2-etaja` (`больница.unity` → `Source_Floors12.unity`). Дамп в SampleScene откатили.
- Подвал: ветка `Basement` (`Show_Assets` → `Source_Basement.unity`).
- Архив: распаковка `SampleScene_map_transfer` (`Source_Archive.unity`, `Assets/Mesh/`). Саму SampleScene из того набора в проект **не** копировать.
- Материалы переведены на URP Lit (в том числе палитры VNB; `Map1stFloor.fbx` привязан к `Map1stFloor.mat` / `MapFrame.mat`).
