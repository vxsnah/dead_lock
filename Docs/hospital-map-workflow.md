# Карта больницы: как работать вдвоём и больше

> **Переходная интеграция:** в локальной версии карты отдельные Floor1, Floor2 и
> ToiletKitchen заменены объединённым `Prefabs/Floors12_Integrated.prefab`.
> Рабочая сцена — `Sections/Floors12_Integrated.unity`, меню — **Open Section →
> Floors12 Integrated**. Отдельные предметы из ветки находятся в префабе
> `HospitalBranchInterior.prefab`. Старые секции сохранены для сравнения, но их
> изменения не появятся на текущей карте. Крыша и башни добавлены как
> `TowerRoof.prefab`, забор, ворота и фонари — `TowerExterior.prefab`.
> Инструкция ниже описывает прежнюю организацию и будет обновлена после сборки.

Этот файл — подробная инструкция по **игровой карте больницы**. Здесь нет правок мебели и текстур: только как устроен проект и как им пользоваться.

Код игрока, пакеты MCP и gitignore: `Docs/code-collab.md`.

---

## Самое короткое правило

- **Мебель и стены этажа** живут в **префабе** (`Assets/Maps/Hospital/Prefabs/Floor1.prefab` и т.д.).
- **Рабочий стол одного человека** — сцена секции (`Assets/Maps/Hospital/Sections/Floor1.unity`).
- **Вся больница сразу** — клей-сцена `Assets/Maps/Hospital/HospitalMap.unity`. В неё **не** расставляют новую мебель руками.
- **Source_*.unity** — старые снимки «как привезли». Их **не** открывают как рабочий стол.

Если запомнить только это, дальше будет проще.

---

## Что такое префаб (простыми словами)

**Префаб** — это сохранённый объект (или целое дерево объектов) в файле `.prefab`. Его можно много раз ставить в разные сцены. Поменяли префаб — поменялись все его **экземпляры** (копии, связанные с этим файлом).

Аналогия: префаб — чертёж шкафа. В `HospitalMap` стоит шкаф по этому чертежу. Вы правите чертёж (`Floor1.prefab`), а не каждый шкаф по отдельности в огромной сцене.

В этом проекте префаб этажа — не один стул, а **весь этаж**: стены, пол, мебель, которые относятся к Floor1 / Floor2 / Basement / Archive / ToiletKitchen.

Файлы:

```
Assets/Maps/Hospital/Prefabs/Floor1.prefab
Assets/Maps/Hospital/Prefabs/Floor2.prefab
Assets/Maps/Hospital/Prefabs/Basement.prefab
Assets/Maps/Hospital/Prefabs/Archive.prefab
Assets/Maps/Hospital/Prefabs/ToiletKitchen.prefab
```

В клей-сцене под объектами `Hospital/Floors/Floor1` (и остальными) стоят **экземпляры** этих префабов. Поэтому правка `Floor1.prefab` видна и в секции Floor1, и в HospitalMap — **если** вы не «распаковали» (Unpack) экземпляр и не превратили его в обычные объекты.

**Не путать:**

| Это | Это не префаб |
|-----|----------------|
| `Floor1.prefab` | Сцена `Floor1.unity` (рабочий стол) |
| Экземпляр префаба в сцене (синие/золотые имена в Hierarchy) | Обычный GameObject, который никуда не сохранён как `.prefab` |
| Модель `.fbx` из пака | Готовая модель; её ещё нужно поставить в префаб этажа |

---

## HospitalMap и Sections — в чём разница

### HospitalMap.unity — клей (вся больница)

Путь: `Assets/Maps/Hospital/HospitalMap.unity`

Открываете, когда нужно **посмотреть здание целиком**: этажи, подвал, архив, свет. Это то, что ближе всего к «уровню в игре».

Сюда **не** тащат стулья из пака и **не** правят YAML в git «потому что сцена открылась». Git для этого файла стоит `merge=ours`: при конфликте побеждает одна сторона целиком, ручная склейка YAML почти невозможна.

Иерархия уже в сцене:

```
Hospital
  Lighting/
  Floors/
    Floor1/           экземпляр Prefabs/Floor1.prefab
    Floor2/           экземпляр Prefabs/Floor2.prefab
    Basement/         экземпляр Prefabs/Basement.prefab
                      сдвиг родителя (−604.82, −6.1, −1572.83)
    ToiletKitchen/    экземпляр Prefabs/ToiletKitchen.prefab
                      сдвиг родителя (0, 0, 0) — уже в мировых координатах больницы
  Archive/            экземпляр Prefabs/Archive.prefab
                      сдвиг родителя (−610.38, −1.97, −1580.01)
```

Эти пять частей **уже вклеены**. Не грузите их аддитивно второй раз — появятся двойники стен.

Не кладите работу по карте в:

- `Assets/Scenes/SampleScene.unity` — маленький шаблон URP, не больница;
- демо паков (`Abandoned_Asylum/Show.unity` и похожие).

### Sections — сцены владельцев (ваш рабочий стол)

Папка: `Assets/Maps/Hospital/Sections/`

| Сцена | Связанный префаб | Уже в HospitalMap? |
|-------|------------------|---------------------|
| `Floor1.unity` | `Prefabs/Floor1.prefab` | да |
| `Floor2.unity` | `Prefabs/Floor2.prefab` | да |
| `Basement.unity` | `Prefabs/Basement.prefab` | да |
| `Archive.unity` | `Prefabs/Archive.prefab` | да |
| `ToiletKitchen.unity` | `Prefabs/ToiletKitchen.prefab` | да |
| `Section_Template.unity` | нет (пустой корень `SectionRoot` + `_README`) | нет, это шаблон |

Секция маленькая: один этаж. Два человека могут править Floor1 и Basement **в разных файлах** и почти не сталкиваться в git.

Список секций лежит в каталоге:

`Assets/Maps/Hospital/HospitalSectionCatalog.asset`

Там для каждой строки: `id`, `owner`, путь к сцене, путь к префабу, флаги `alreadyInGlueScene` и `loadAdditivelyOnGlue`, сдвиг `glueParentOffset`. Сейчас у Floor1–Archive и ToiletKitchen `owner: unassigned`. Когда берёте этаж — впишите ник.

**Аддитивно** (поверх клей-сцены) грузятся только **новые** крылья, у которых `loadAdditivelyOnGlue = true` и `alreadyInGlueScene = false`. Для Floor1–Archive и ToiletKitchen меню «Load Extra Sections Additive» ничего не добавляет.

---

## Что такое файлы Source_*.unity

Это **снимки исходников**, из которых когда-то собрали префабы. Они нужны как архив «как было», а не как место для новой мебели.

| Файл | Откуда снимок |
|------|----------------|
| `Assets/Maps/Hospital/Source_Floors12.unity` | этажи 1–2 (ветка `sozdal-bolnitsy-pervie-2-etaja`, сцена `больница.unity` на момент PR #1) |
| `Assets/Maps/Hospital/Source_Floors12_Later.unity` | та же `больница.unity` с ветки `tualet-i-kuhnya` (правки после PR #1: стены/окна) |
| `Assets/Maps/Hospital/Source_Basement.unity` | подвал (ветка `Basement`, сцена Show_Assets) |
| `Assets/Maps/Hospital/Source_Archive.unity` | архив (распаковка `SampleScene_map_transfer`, меши в `Assets/Mesh/`) |
| `Assets/Maps/Hospital/Source_ToiletKitchen.unity` | туалет и кухня (ветка `tualet-i-kuhnya`, сцена `туалет кухня.unity`) |

Как с ними жить:

1. **Не открывайте Source_ как повседневную карту.** Не ставьте туда новые объекты «потому что так удобнее».
2. **Не копируйте** содержимое `SampleScene` из архива поверх `Assets/Scenes/SampleScene.unity`.
3. Если потеряли объект: можно **подсмотреть** в Source_, потом **перенести нужное в свой префаб / секцию**, а не коммитить правки Source_.
4. В git у Source_ тоже `merge=ours`. Их не склеивают трёхсторонним merge.

Карта уже собрана. Source_ **не пересобирают** «с нуля», если команда об этом не договорилась.

---

## Как сделать префаб из сцены (пошагово)

Нужно, когда в секции вы настроили объекты и хотите, чтобы это стал файл `.prefab` (или обновился уже существующий).

### Вариант А. Этаж уже есть (Floor1, Floor2, …)

Обычный путь — **править существующий префаб**, а не создавать второй.

1. Unity → меню **Deadlock → Hospital Map → Open Section → Floor1** (или свой этаж).
2. В Hierarchy найдите корень этажа / экземпляр префаба (часто имя как у префаба, цвет имени не серый).
3. Дальше один из способов:
   - **Prefab Mode:** дважды щёлкните префаб в Project (`Prefabs/Floor1.prefab`) или нажмите стрелку у экземпляра в Hierarchy. Правите внутри, **Save**.
   - **Overrides:** поставили новый стул **на экземпляр** в секции. В Inspector у корня префаба: **Overrides → Apply All** (или Apply у конкретного объекта). Стул попадёт в `Floor1.prefab`.
4. Сохраните сцену (Ctrl+S). Проверьте git: должны измениться в первую очередь `Prefabs/Floor1.prefab` и, возможно, `Sections/Floor1.unity`. **HospitalMap.unity лучше не должно меняться** от одной мебели.

Если Unity предлагает Unpack Prefab — **не распаковывайте** без причины. Распаковка рвёт связь с файлом `.prefab`, и клей-сцена перестанет подхватывать ваши правки.

### Вариант Б. Новый набор объектов, префаба ещё нет

Так делают для **нового крыла** (после Create Section From Template) или если собрали группу в пустой сцене.

1. Откройте свою секцию (не HospitalMap, не SampleScene).
2. Соберите объекты под **одним корнем**. Пример: пустой GameObject `Garden`, внутрь — стены и мебель. Корень должен быть тем, что вы хотите таскать целиком.
3. В Project откройте `Assets/Maps/Hospital/Prefabs/`.
4. Перетащите корень `Garden` из Hierarchy **в эту папку**. Unity создаст `Garden.prefab`. В сцене объект станет экземпляром (синяя иконка).
5. Если файл уже есть и Unity спрашивает Replace — это замена всего префаба. Для существующего этажа почти всегда лучше Apply, а не новый файл `Floor1 1.prefab`.
6. Откройте `HospitalSectionCatalog.asset` и проверьте поле **Prefab Path** у своей строки: `Assets/Maps/Hospital/Prefabs/Garden.prefab`. Меню Create Section уже подставляет этот путь заранее; если вы назвали файл иначе — поправьте каталог.
7. Не кладите префаб этажа в `Assets/Abandoned_Asylum/` или в корень `Assets/`. Только `Assets/Maps/Hospital/Prefabs/`.

### Вариант В. Обновить сцену секции из префаба

Если префаб правили, а сцена секции «отстала»:

**Deadlock → Hospital Map → Rebuild Owner Scenes From Prefabs**

Меню заново записывает `Sections/*.unity` из префабов и ставит корень в `glueParentOffset`. **HospitalMap не трогает.** Используйте, когда секции разъехались с префабами, не как ежедневный Save.

---

## Пример 1. Поставить стул на уже существующий 1-й этаж

Цель: на Floor1 появляется стул. Другие этажи не трогаем. HospitalMap не правим руками.

1. В каталоге в строке Floor1 поставьте `owner` = ваш ник, чтобы никто параллельно не взял тот же этаж.
2. **Deadlock → Hospital Map → Open Section → Floor1.** Должна открыться только `Sections/Floor1.unity`.
3. Из пака (например VNB или Dnk_Dev) перетащите стул **внутрь** иерархии префаба Floor1, не в корень сцены рядом «просто так».
4. Выровняйте Transform. Apply в префаб (Overrides → Apply All) **или** правьте сразу в Prefab Mode.
5. Ctrl+S. Play не обязателен для проверки вида: можно открыть клей **отдельно** (Open Glue Scene) и убедиться, что стул виден на 1-м этаже.
6. Коммит **только** `Prefabs/Floor1.prefab` (+ сцена секции, если она изменилась). Не добавляйте `.cursor/`, `Library/`, SampleScene.
7. PR лучше назвать вроде «Floor1: стул у окна», без правок Basement и без C# игрока в том же PR.

Ошибки, которых избегать:

- Открыли HospitalMap и бросили стул в `Hospital/Lighting` — стул не в префабе этажа, конфликт клей-сцены.
- Открыли Floor1 **аддитивно вместе с HospitalMap** — можете править не тот экземпляр.
- Сделали `Floor1_copy.prefab` и оставили каталог на старом пути — клей показывает старое.

---

## Пример 2. Новое крыло, которого ещё нет в клее

Цель: секция `Garden` (имя любое латиницей), её можно смотреть поверх больницы, не вшивая в YAML HospitalMap.

1. **Deadlock → Hospital Map → Create Section From Template.**
2. Диалог сохранения: папка должна быть `Assets/Maps/Hospital/Sections/`. Имя файла, например `Garden.unity` (получится id `Garden`). **Не сохраняйте поверх HospitalMap.unity.**
3. Unity скопирует шаблон (`SectionRoot` + `_README`) и добавит строку в каталог:
   - `alreadyInGlueScene = false`
   - `loadAdditivelyOnGlue = true`
   - `prefabPath` = `Assets/Maps/Hospital/Prefabs/Garden.prefab` (файла префаба пока может не быть)
   - `glueParentOffset = (0,0,0)` — пока ноль; сдвиг зададите, когда прижмёте крыло к зданию
4. Стройте геометрию под корнем в этой сцене.
5. Сделайте префаб (вариант Б выше): перетащите корень в `Prefabs/Garden.prefab`.
6. Чтобы увидеть крыло **вместе** с больницей в редакторе: **Load Extra Sections Additive**. Floor1–Archive не дублируются; Garden откроется второй сценой.
7. В Play Mode аддитивная загрузка сработает, только если:
   - сцена Garden в **File → Build Settings**;
   - на бутстрапе висит `HospitalSectionLoader` с этим каталогом;
   - **не** вешайте загрузчик на HospitalMap «для всех этажей» — старые этажи уже в клее и задублируются.
8. Когда крыло окончательно вклеят в HospitalMap (это отдельное решение команды), в каталоге ставят `alreadyInGlueScene = true` и снимают `loadAdditivelyOnGlue`. До тех пор **не** копируйте объекты Garden в YAML HospitalMap вручную.

Имя секции латиницей, без пробелов: так проще путям и git.

---

## Меню Deadlock → Hospital Map

Скрипты: `Assets/Code/Map/Editor/HospitalMapCollabMenus.cs` (сборка `Deadlock.Map.Editor`). Если меню нет — дождитесь компиляции, проверьте Console.

| Пункт | Когда нажимать | Что происходит |
|-------|----------------|----------------|
| **Open Glue Scene (HospitalMap)** | Посмотреть всю больницу | Закрывает текущие сцены (спросит Save) и открывает только клей |
| **Open Section → Floor1 / Floor2 / Basement / Archive / ToiletKitchen** | Работать над одним этажом | Открывает только `Sections/<Id>.unity`. Если файла нет — сначала пытается Rebuild из префаба |
| **Load Extra Sections Additive** | Проверить **новое** крыло на фоне больницы | Открывает клей, затем аддитивно все строки каталога с `loadAdditivelyOnGlue` и **без** `alreadyInGlueScene` |
| **Create Section From Template** | Создать новое крыло | Диалог Save, копия шаблона, новая строка каталога, открывает новую сцену. Клей не меняет |
| **Rebuild Owner Scenes From Prefabs** | Секции разъехались с префабами | Пересоздаёт `Sections/*.unity` из `.prefab` + `glueParentOffset`. Пишет лог, что HospitalMap не менялся. Пропускает секции без файла префаба |
| **Ensure Catalog Asset** | Каталог пропал | Создаёт или заполняет `HospitalSectionCatalog.asset` значениями по умолчанию (Floor1–Archive) |

Техническая оговорка: пункт Ensure Catalog Asset висит на методе, который возвращает каталог (так в коде сейчас). Если пункт в меню не видно — каталог уже лежит по пути `Assets/Maps/Hospital/HospitalSectionCatalog.asset`; его можно открыть в Project.

Примеры кода только для **нового** крыла, не для Floor1:

```csharp
EditorSceneManager.OpenScene("Assets/Maps/Hospital/HospitalMap.unity", OpenSceneMode.Single);
EditorSceneManager.OpenScene("Assets/Maps/Hospital/Sections/Garden.unity", OpenSceneMode.Additive);
SceneManager.LoadScene("Assets/Maps/Hospital/Sections/Garden.unity", LoadSceneMode.Additive);
```

---

## Как работать нескольким людям

1. Один человек — один этаж: пара `Prefabs/<Id>.prefab` + `Sections/<Id>.unity`.
2. Мебель не кладут правкой `HospitalMap.unity`.
3. Не открывайте чужую секцию поверх своей без договорённости.
4. Новое крыло — только шаблон + каталог, не «вшить YAML в клей».
5. Код игрока — в `Assets/Code/`, не в `Assets/Maps/` и не в папки паков.
6. Карта и геймплей — разные PR.
7. В каталоге заполняйте `owner`.

---

## Git: как сливаются сцены

`merge=ours` (не трёхсторонний YAML) у:

- `Assets/Maps/Hospital/HospitalMap.unity`
- `Assets/Maps/Hospital/Source_Floors12.unity`
- `Assets/Maps/Hospital/Source_Floors12_Later.unity`
- `Assets/Maps/Hospital/Source_Basement.unity`
- `Assets/Maps/Hospital/Source_Archive.unity`
- `Assets/Maps/Hospital/Source_ToiletKitchen.unity`

Остальные `*.unity` и `*.prefab` — `UnityYAMLMerge`. Один раз на Linux-ПК:

```
git config merge.unityyamlmerge.name "Unity YAML merge"
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

Путь к редактору подставьте свой. Крупные `*.fbx` / `*.png` / `*.tga` / `*.psd` — Git LFS.

Что не пушить: `Docs/code-collab.md`, раздел `.gitignore`.

---

## Откуда взялась карта (уже собрано)

- Этажи 1–2: `больница.unity` → `Source_Floors12.unity`. Дамп в SampleScene откатили.
- Поздние стены на этажах: `tualet-i-kuhnya` → `Source_Floors12_Later.unity` (не дублировать геометрию PR #1).
- Туалет и кухня: `туалет кухня.unity` → `Source_ToiletKitchen.unity` → `Prefabs/ToiletKitchen.prefab` (без копий Floor1/Floor2).
- Подвал: `Source_Basement.unity`.
- Архив: `Source_Archive.unity` + `Assets/Mesh/`. SampleScene из архива в проект не копировать.
- Материалы на URP Lit (палитры VNB; `Map1stFloor.fbx` → `Map1stFloor.mat` / `MapFrame.mat`; новые плитки `T_Tile*` и `FridgeRusty` уже Lit).
