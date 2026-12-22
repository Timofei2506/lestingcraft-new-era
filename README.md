# LestingCraft: New Era

**First-Person Open-World Voxel Survival Sandbox на Unity 6 (URP)**  
*Воксельная песочница от первого лица: один живой естественный мир с биомами, горами,
пещерами, реками и озёрами, выживание, крафт, фауна и кооператив до 8 игроков —
на ПК (Windows x64) и Android ARM64.*

> Текущая ветка `rework/foundation-cleanup-aaa` — этап фундамента: проект очищен от
> сюжета, космоса, готовых структур и старого интерфейса; остался один естественный
> мир и целостный интерфейс: главное меню с вкладками «Одиночная игра», «Мультиплеер»
> и «Настройки», игровой HUD и меню паузы по **Esc**.

<p align="center">
  <a href="https://lestingcraft.kroterallitir.workers.dev/#download"><b>Сайт и загрузка</b></a> ·
  <a href="https://github.com/Timofei2506/lestingcraft-new-era/releases/latest"><b>GitHub Releases</b></a>
</p>

---

## English Summary (For Publishers & Technical Reviewers)

**LestingCraft: New Era** (Unity `6000.3.29f1`, URP `17.3.0`) is an original first-person
voxel survival sandbox for **PC (Windows x64)** and **Android ARM64**, playable solo or in
**online co-op up to 8 players**.

### What is in the foundation build
- **One natural voxel world**: streamed greedy-meshed chunks, heightfield terrain with
  biomes, mountains, plains, valleys, rivers, lakes, caves and natural vegetation. No
  pre-authored settlements or structures — the world is generated naturally.
- **Survival & crafting**: first-person controller, body-part health, hunger/thirst/stamina,
  thermal insulation, 2×2 inventory and 3×3 workbench crafting with a recipe book, furnace
  and fuel, tools, weapons and equipment with durability.
- **Living world**: dropped items, flowing fluids and falling blocks are simulated in-world;
  no creatures or bosses spawn.
- **Unity 6 URP visual stack**: 109 surface PBR layers packed into 1024² texture arrays
  (albedo + normal + metallic/AO/height/smoothness mask), 11 custom URP shaders
  (atmospheric sky, volumetric atmosphere, grass, water with reflection/refraction/foam,
  crystal glass, precipitation, particles, avatar/voxel PBR), SSAO, ACES tonemapping,
  bloom, SMAA and 5 quality presets (`Mobile` → `Balanced` → `High` → `Ultra` →
  `Cinematic`/`Extreme`).
- **Co-op**: host a room over the browser or a standalone Node server, server-authoritative
  block deltas, LAN discovery and a published server book.
- **UI**: a dark cold-steel interface built in code (no prefabs) — a tabbed main menu
  (singleplayer with continue/new-world and mode select, multiplayer with the server
  book / published worlds / quick join, and a live graphics & audio settings screen),
  an in-game HUD (crosshair, vitals, hotbar, clock/weather, notices) and an **Esc**
  pause menu with continue / save / settings / exit.

---

## Быстрый старт (RU)

| Платформа | Пакет релиза | Запуск |
|---|---|---|
| **Windows x64** | `build-StandaloneWindows64.zip` | Распаковать архив целиком в отдельную папку и запустить `LestingCraft.exe` |
| **Android ARM64** | `LestingCraft-Android-arm64.apk` | Установить APK на устройство с Android 8.0+ |

Одиночная игра и прямое подключение к кооперативным серверам работают сразу после запуска,
без Unity Hub и .NET.

---

## Что реализовано в текущей сборке

- **Мир:** процедурная генерация одного естественного мира — биомы, горы, равнины,
  долины, реки, озёра, пещеры, рудные жилы, природная растительность; потоковая
  загрузка чанков с greedy-мешингом и небесным освещением (`VoxelSkylight`).
- **Выживание и ремёсла:** управление от первого лица, здоровье по зонам тела, голод,
  жажда, силы, температура, инвентарь 2×2, верстак 3×3, печь и топливо, инструменты,
  оружие и экипировка с износом.
- **Живой мир:** выпавшие предметы, текучие жидкости и падающие блоки; существа и боссы
  не появляются.
- **Графика (Unity 6 URP):** 109 слоёв PBR-поверхностей в текстурных массивах 1024²,
  11 собственных URP-шейдеров, объёмное небо и атмосфера, вода с отражениями,
  преломлением, пеной и каустикой, преломляющее стекло, SSAO, ACES, bloom, SMAA и
  5 пресетов качества.
- **Кооператив:** совместная игра до 8 человек, создание комнаты из браузера или
  standalone-сервера, LAN-обнаружение, адресная книга серверов, авторитетные дельты
  блоков на сервере.
- **Интерфейс:** тёмный «холодный» интерфейс, собираемый кодом (без префабов): главное
  меню с вкладками «Одиночная игра», «Мультиплеер» и «Настройки», игровой HUD (прицел,
  полосы состояния, хотбар, часы/погода, уведомления) и меню паузы по **Esc**.

---

## Архитектура репозитория

```text
Assets/
  Art/PBR/              # PBR-текстуры поверхностей (109 слоёв) и покрытия фауны
  Editor/               # Точки облачной сборки и генерации ресурсов (BuildScript)
  Resources/            # URP-шейдеры, воксельные каталоги (.bytes), шрифт, иконки
  Scripts/
    Gameplay/           # Выживание, крафт, экипировка, фауна, симуляция мира
    Networking/         # Сетевой клиент комнат и адресная книга серверов
    Presentation/       # Контроллеры атмосферы, освещения, постобработки и моделей
    Runtime/            # Игровой цикл, контроллер от первого лица, смоук-пробы
    World/              # Генерация биомов и рельефа, чанки, мешинг, небесный свет
  Tests/EditMode/       # Автоматические NUnit EditMode-тесты ядра и графики
Server/                 # Кооперативный сервер (Cloudflare Workers / Durable Objects и standalone Node)
Supabase/               # SQL-схемы серверных сервисов
Launcher/               # Опциональный десктопный лаунчер с проверкой SHA-256
Website/                # Официальный сайт, пресс-кит и API релизов
Tools/                  # Генераторы ассетов и кросс-проверки C# / JS / Python без редактора
Docs/                   # Проектная и техническая документация по подсистемам
.github/workflows/      # Конвейер CI/CD: EditMode-тесты, сборки Windows/Android, деплой
```

---

## Автоматическая проверка качества (CI)

1. **Детерминированные проверки без редактора (`Tools/check_*.py` + Mono C#):** целостность
   каталога из 134 воксельных моделей и прозрачных иконок, 109 слоёв PBR, 65 расширенных
   блоков, 30 видов фауны, периодичность швов и карты нормалей/масок.
2. **Тесты сайта (`Website/`):** модульные проверки API/честности текстов (`npm test`) и
   браузерные сквозные тесты на Chromium (`Playwright`).
3. **Облачные тесты и сборки Unity 6 (`.github/workflows/`):** прогон NUnit
   `EditMode`-тестов, сборка релизов `Windows x64` + `Android ARM64` и смоук-проба
   реального EXE со скриншотами.

---

## Интеллектуальная собственность и лицензия

- **100% Original IP:** весь исходный код, игровые системы, шейдеры, текстуры и воксельные
  модели разработаны специально для **LestingCraft: New Era** (автор и правообладатель:
  **Timofei · `EHOT_EHOTbI4.music`**). Материалы сторонних коммерческих игр не используются.
- Сторонние шрифты и библиотеки сопровождаются открытыми лицензиями в каталоге
  [`Docs/ThirdParty`](Docs/ThirdParty).
- Код репозитория открыт для публичного просмотра и технического ревью на условиях
  ограничительной source-available лицензии — подробности в файле [`LICENSE`](LICENSE).

**Контакты для прессы и издателей:** `ehotehotich.music@gmail.com` ·
[Пресс-кит на сайте](https://lestingcraft.kroterallitir.workers.dev/press/)
