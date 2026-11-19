# Совместная работа над кодом и репозиторием (Deadlock)

Этот файл — **код**, пакеты и git. Как ставить мебель, что такое префаб, чем HospitalMap отличается от Sections и как жать меню — в `Docs/hospital-map-workflow.md`.

Инфраструктура коллаба (сборки, меню, каталог) **не должна** менять геометрию, трансформации и текстуры в `HospitalMap.unity`.

---

## Две зоны: карта и код

| Зона | Куда класть | Кто правит |
|------|-------------|------------|
| Карта (мебель, стены этажа) | `Assets/Maps/Hospital/Prefabs/` и `Sections/<Id>.unity` | Владелец этажа |
| Клей всей больницы | `Assets/Maps/Hospital/HospitalMap.unity` | Почти никто: смотреть целиком, не расставлять стулья |
| Снимки «как привезли» | `Source_Floors12.unity`, `Source_Floors12_Later.unity`, `Source_Basement.unity`, `Source_Archive.unity`, `Source_ToiletKitchen.unity` | Не рабочий стол; не править каждый день |
| Геймплей | `Assets/Code/Gameplay/` | Игрок, ИИ, UI |
| Логика секций | `Assets/Code/Map/` | Каталог и загрузчик |
| Меню редактора | `Assets/Code/Map/Editor/` | **Deadlock → Hospital Map** |

Скрипты игрока **не** кладут в `Assets/Maps/` и не в папки паков (`Abandoned_Asylum`, `Dnk_Dev`, `VNB - Home Set`). Для C# в git включён `diff=csharp`.

Кратко про карту (подробности и примеры — в workflow-файле):

- **Префаб** — файл-чертёж этажа. Экземпляры этого чертежа стоят в HospitalMap.
- **Секция** — маленькая сцена одного человека.
- **Новое крыло** — меню Create Section From Template, потом префаб перетаскиванием корня в `Prefabs/`.
- **Существующий этаж** — Open Section, правка внутри префаба или Overrides → Apply All.

---

## Как нескольким людям не мешать друг другу

1. Один владелец — одна пара префаб + `Sections/<Id>.unity`. Floor1–Archive и ToiletKitchen уже в клее (`alreadyInGlueScene`): **не** грузить их аддитивно поверх HospitalMap.
2. Новое крыло: Create Section From Template (`loadAdditivelyOnGlue`). Клей-YAML не трогать.
3. Код только в `Assets/Code/**`. PR с геймплеем и PR со стулом на Floor1 — разные.
4. `HospitalMap.unity` и `Source_*.unity` (включая `Source_ToiletKitchen` и `Source_Floors12_Later`): `merge=ours` (первый родитель, без склейки YAML). Остальные сцены и префабы — UnityYAMLMerge.

Драйвер на этой Linux-машине:

```
git config merge.unityyamlmerge.driver "'/home/algoapi/Unity/Hub/Editor/6000.4.7f1/Editor/Data/Tools/UnityYAMLMerge' merge -p %O %A %B %L %P"
```

Карту **не** коммитят в `Assets/Scenes/SampleScene.unity`.

---

## Сборки (asmdef)

| Сборка | Папка | Ссылки | Что внутри |
|--------|-------|--------|------------|
| `Deadlock.Gameplay.Runtime` | `Assets/Code/Gameplay/` | `Deadlock.Map.Runtime` | Игрок, ИИ, UI. Сейчас пустой маркер `GameplayAssembly.cs` |
| `Deadlock.Map.Runtime` | `Assets/Code/Map/` | нет | `HospitalSectionCatalog`, `HospitalSectionLoader`. autoReferenced |
| `Deadlock.Map.Editor` | `Assets/Code/Map/Editor/` | `Deadlock.Map.Runtime` | Меню. Только Editor (`includePlatforms: Editor`) |

Так C# и YAML карты реже встречаются в одном конфликте.

`HospitalSectionLoader` в Play Mode грузит только строки каталога с `loadAdditivelyOnGlue` и без `alreadyInGlueScene`. Не вешайте его на HospitalMap «для всех этажей». Новые сцены — в File → Build Settings.

---

## Пакеты IvanMurzak Unity-MCP

В `Packages/manifest.json` с **OpenUPM**:

- `com.ivanmurzak.unity.mcp` **1.13.0**
- дополнительно **2.1.1**: `animation`, `inputsystem`, `navigation`, `probuilder`

Scoped registry:

- URL: `https://package.openupm.com`
- области: `com.ivanmurzak`, `extensions.unity`

После clone выполните `git lfs pull`, откройте проект в Unity и дождитесь Resolve. Первый раз нужен интернет до OpenUPM. Закрывайте Unity перед переключением веток: при изменении ассетов или пакетов редактору может потребоваться повторный импорт. Для частого переключения используйте отдельные Git worktree с собственными папками Library.

DLL и `.meta` в `Assets/Plugins/NuGet/` вместе с `.nuget-installed.json` хранятся в репозитории: они соответствуют установленной версии Unity-MCP и флагам в Project Settings. Без них чистая копия может попытаться компилировать MCP до восстановления зависимостей и предложить Safe Mode. При обновлении MCP обновляйте этот набор вместе с пакетом и проверяйте чистое открытие проекта. Другие локальные файлы `Assets/Plugins/` остаются исключёнными из Git.

**Не коммитьте:**

- `.cursor/mcp.json` (порт, путь к бинарнику, authorization);
- локальные плагины вне `Assets/Plugins/NuGet/`;
- любые ключи.

Unity берёт пакеты из манифеста. Cursor на каждой машине читает **свой** `.cursor/mcp.json`.

---

## Что игнорирует `.gitignore` (не пушить)

Unity-шаблон уже скрывает `Library/`, `Temp/`, `Logs/`, `UserSettings/`.

Дополнительно в корневом `.gitignore`:

| Путь | Почему |
|------|--------|
| `.cursor/` | секретный `mcp.json` и сгенерированные skills |
| `.vscode/` | локальные launch/settings |
| `/Assets/Plugins/` и `.meta` | dll MCP, не карта |
| `/SampleScene_map_transfer/` и `.zip` | сырой архив; карта уже в `Assets/Maps/` |
| `/Dead_lock_ключ_от_выхода.md` | личные заметки |
| `/dead_lock.slnx` | сгенерированное решение IDE |
| `/ProjectSettings/Packages/` | локальные настройки пакетов |

**`Assets/Maps/` не в gitignore.** Префабы и секции нужно коммитить. `HospitalMap.unity` — только если меняли осознанно (не из‑за случайного открытия). `Source_*.unity` обычно не входят в повседневный PR с мебелью.

Если `git status` показывает `.cursor/mcp.json` или `Assets/Plugins/` — не делайте `git add` по этим путям.
