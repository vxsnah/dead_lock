# Совместная работа над кодом и репозиторием (Deadlock)

Этот файл — как делить **код** и **карту**, какие пакеты ставить, и что нельзя коммитить. Саму геометрию больницы он не описывает подробно: это `Docs/hospital-map-workflow.md`.

Инфраструктура коллаба (сборки, меню, каталог) **не должна** менять геометрию, трансформации и текстуры в `HospitalMap.unity`.

---

## Две зоны: карта и код

| Зона | Куда класть | Кто правит |
|------|-------------|------------|
| Карта | `Assets/Maps/Hospital/` — префабы и `Sections/<Id>.unity` | Владелец этажа |
| Клей всей больницы | `Assets/Maps/Hospital/HospitalMap.unity` | Почти никто: только сборка префабов, не расстановка мебели |
| Геймплей | `Assets/Code/Gameplay/` | Программисты игрока, ИИ, UI |
| Логика секций | `Assets/Code/Map/` | Каталог и загрузчик секций |
| Меню редактора | `Assets/Code/Map/Editor/` | Меню **Deadlock → Hospital Map** |

Скрипты игрока **не** кладут в `Assets/Maps/` и не в папки магазинных паков (`Abandoned_Asylum`, `Dnk_Dev`, `VNB - Home Set` и т.д.). YAML карты остаётся в `Assets/Maps/Hospital/`.

Для C# в git включён `diff=csharp`.

---

## Как нескольким людям не мешать друг другу

1. **Карта:** один владелец — один префаб и одна сцена `Sections/<Id>.unity`. Этажи 1–2, подвал и архив **уже стоят** в клей-сцене (`alreadyInGlueScene`). Их **не** грузят аддитивно поверх `HospitalMap`.
2. **Новое крыло:** меню Deadlock → Hospital Map → Create Section From Template. Клей-YAML не трогать.
3. **Код:** только `Assets/Code/**`. PR с геймплеем и PR с мебелью лучше не смешивать в одном наборе файлов.
4. Конфликты огромных сцен: для `HospitalMap.unity` и снимков `Source_*.unity` стоит `merge=ours` (побеждает первый родитель, YAML не склеивают вручную). Остальные сцены и префабы — через UnityYAMLMerge.

Драйвер на этой Linux-машине:

```
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

Карту **не** коммитят в `Assets/Scenes/SampleScene.unity`.

Подробности меню, флагов каталога и иерархии: `Docs/hospital-map-workflow.md`.

---

## Сборки (asmdef)

| Сборка | Папка | Ссылки | Что внутри |
|--------|-------|--------|------------|
| `Deadlock.Gameplay.Runtime` | `Assets/Code/Gameplay/` | `Deadlock.Map.Runtime` | Игрок, ИИ, UI. Сейчас есть пустой маркер `GameplayAssembly.cs` |
| `Deadlock.Map.Runtime` | `Assets/Code/Map/` | нет | `HospitalSectionCatalog`, `HospitalSectionLoader`. autoReferenced |
| `Deadlock.Map.Editor` | `Assets/Code/Map/Editor/` | `Deadlock.Map.Runtime` | Меню редактора. Только Editor (`includePlatforms: Editor`) |

Так C# геймплея и YAML карты реже попадают в один конфликт.

---

## Пакеты IvanMurzak Unity-MCP

Чтобы агент и редактор говорили по MCP, в `Packages/manifest.json` стоят пакеты с **OpenUPM**:

- `com.ivanmurzak.unity.mcp` **1.5.0** — основной плагин;
- дополнительно **2.0.2**: `animation`, `inputsystem`, `navigation`, `probuilder`.

Scoped registry уже прописан:

- URL: `https://package.openupm.com`
- области: `com.ivanmurzak`, `extensions.unity`

После `git clone` откройте проект в Unity и дождитесь Resolve. Первый раз нужен интернет до OpenUPM.

**Не коммитьте** локальную настройку Cursor:

- `.cursor/mcp.json` (токены, порт, путь к бинарнику MCP);
- dll из `Assets/Plugins/` (NuGet-сборки плагина);
- любые ключи и `authorization=...`.

Каждый ставит MCP у себя: Unity тянет пакеты из манифеста, Cursor читает **локальный** `.cursor/mcp.json`.

---

## Что игнорирует `.gitignore` (не пушить)

Шаблон Unity уже скрывает `Library/`, `Temp/`, `Logs/`, `UserSettings/` и типичный мусор IDE.

Дополнительно для этой машины / этой команды **нельзя пушить** (правила в корневом `.gitignore`):

| Путь | Почему |
|------|--------|
| `.cursor/` | в том числе секретный `mcp.json` и сгенерированные skills |
| `.vscode/` | локальные launch/settings |
| `/Assets/Plugins/` и `.meta` | dll MCP, не исходники карты |
| `/SampleScene_map_transfer/` и `.zip` | сырой архив; карта уже в `Assets/Maps/` |
| `/Dead_lock_ключ_от_выхода.md` | личные заметки |
| `/dead_lock.slnx` | сгенерированное решение IDE |
| `/ProjectSettings/Packages/` | локальные настройки ProBuilder / пакетов |

**Карта больницы в `Assets/Maps/` в gitignore не входит.** Её как раз нужно коммитить (префабы и секции владельцев; клей-сцену — только если меняли осознанно, не из‑за случайного открытия в редакторе).

Если `git status` показывает `.cursor/mcp.json` или `Assets/Plugins/` — не делайте `git add` по этим путям.
