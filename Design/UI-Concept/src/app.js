/* ==========================================================================
   app.js — LestingCraft: New Era · UI concept «Ember»
   Экраны: Главная · Одиночная игра · Мультиплеер · Магазин · Настройки ·
   Профиль · Игра (HUD) · Пауза (ESC) · Инвентарь (E)
   ========================================================================== */
(function () {
  'use strict';

  /* ---------------------------------------------------------------- иконки */
  const I = {
    home: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M3 10.5 12 3l9 7.5"/><path d="M5.5 9.5V20h13V9.5"/><path d="M10 20v-5h4v5"/></svg>',
    single: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="3" width="18" height="18" rx="4"/><path d="M11 8.5 16 12l-5 3.5z"/></svg>',
    multi: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3c2.5 2.6 2.5 15.4 0 18M12 3c-2.5 2.6-2.5 15.4 0 18"/></svg>',
    shop: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M5 8h14l-1.2 12H6.2z"/><path d="M9 8V6a3 3 0 0 1 6 0v2"/></svg>',
    gear: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="3.2"/><path d="M12 2.8v2.4M12 18.8v2.4M4.5 12H2.1M21.9 12h-2.4M6.2 6.2 4.5 4.5M19.5 19.5l-1.7-1.7M17.8 6.2l1.7-1.7M4.5 19.5l1.7-1.7"/></svg>',
    exit: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M14 4h5v16h-5"/><path d="M10 8l-4 4 4 4"/><path d="M6 12h9"/></svg>',
    back: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M15 5l-7 7 7 7"/></svg>',
    bell: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M6.5 9a5.5 5.5 0 0 1 11 0c0 4 1.5 5.5 1.5 5.5H5S6.5 13 6.5 9z"/><path d="M10 18a2 2 0 0 0 4 0"/></svg>',
    min: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round"><path d="M5 12h14"/></svg>',
    max: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><rect x="5.5" y="5.5" width="13" height="13" rx="1.5"/></svg>',
    close: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round"><path d="M6 6l12 12M18 6L6 18"/></svg>',
    play: '<svg viewBox="0 0 24 24"><path d="M8 5.2v13.6L19 12z"/></svg>',
    dots: '<svg viewBox="0 0 24 24" fill="currentColor"><circle cx="12" cy="5.5" r="1.7"/><circle cx="12" cy="12" r="1.7"/><circle cx="12" cy="18.5" r="1.7"/></svg>',
    pencil: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.8"><path d="M4 20h4L20 8l-4-4L4 16z"/><path d="M14.5 5.5 18.5 9.5"/></svg>',
    trash: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.8"><path d="M4 7h16M9 7V5h6v2M6.5 7l.9 12.5h9.2L17.5 7"/></svg>',
    star: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linejoin="round" stroke-width="1.7"><path d="m12 3.6 2.7 5.6 6.1.9-4.4 4.3 1 6.1-5.4-2.9-5.4 2.9 1-6.1L3.2 10l6.1-.9z"/></svg>',
    starF: '<svg viewBox="0 0 24 24" fill="currentColor"><path d="m12 3.6 2.7 5.6 6.1.9-4.4 4.3 1 6.1-5.4-2.9-5.4 2.9 1-6.1L3.2 10l6.1-.9z"/></svg>',
    pause: '<svg viewBox="0 0 24 24" fill="currentColor"><rect x="6" y="4.5" width="4" height="15" rx="1.4"/><rect x="14" y="4.5" width="4" height="15" rx="1.4"/></svg>',
    bag: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M4 8.5h16V20H4z"/><path d="M8.5 8.5V6a3.5 3.5 0 0 1 7 0v2.5"/><path d="M4 13h16"/></svg>',
    save: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M5 4h11l3 3v13H5z"/><path d="M8.5 4v5h7V4"/><rect x="8.5" y="13" width="7" height="6" rx="1"/></svg>',
    trophy: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M8 4h8v5a4 4 0 0 1-8 0z"/><path d="M8 5H5.5v2A3.5 3.5 0 0 0 8.5 10.5M16 5h2.5v2a3.5 3.5 0 0 1-3 3.5"/><path d="M12 13v4M9 20h6"/></svg>',
    clock: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="8.5"/><path d="M12 7.5V12l3 2"/></svg>',
    sword: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M14 4h6v6L11 19H5v-6z"/><path d="M8.5 8.5 15 15"/></svg>',
    pick: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M4 20 15 9"/><path d="M9 4.5c4-.8 9.5 1 10.5 5.5-2.5-2-6-2-9 0"/></svg>',
    blocks: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="m12 3 8 4.5v9L12 21l-8-4.5v-9z"/><path d="M4 7.5 12 12l8-4.5M12 12v9"/></svg>',
    users: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><circle cx="9" cy="8.5" r="3.2"/><path d="M3.5 20c0-3 2.5-5 5.5-5s5.5 2 5.5 5"/><path d="M16 5.4a3.2 3.2 0 0 1 0 6.2M17.5 15.2c1.9.6 3 2.3 3 4.8"/></svg>',
    flame: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3s5 4.2 5 9a5 5 0 0 1-10 0c0-2 1-3.4 2.2-4.6C10 8.9 12 6 12 3z"/></svg>',
    shield: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M12 3 19 6v6c0 4-3 7-7 9-4-2-7-5-7-9V6z"/></svg>',
    heart: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20s-7-4.3-7-9.1A3.9 3.9 0 0 1 12 8a3.9 3.9 0 0 1 7 2.9C19 15.7 12 20 12 20z"/></svg>',
    rotate: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M20 11a8 8 0 1 0-2.6 6.1"/><path d="M20 4v7h-7"/></svg>',
    chevron: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="2.2"><path d="M9 6l6 6-6 6"/></svg>',
    arrow: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="2"><path d="M5 12h14M13 6l6 6-6 6"/></svg>',
    plus: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-width="2"><path d="M12 5v14M5 12h14"/></svg>',
    helmet: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M5 13a7 7 0 0 1 14 0v4H5z"/><path d="M9 17v-2h6v2"/></svg>',
    chest: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M8 7 5 9v3h14V9l-3-2"/><path d="M5 12v7h14v-7"/><path d="M12 10v9"/></svg>',
    legs: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M7 4h10v6l-1.5 10h-3L12 12l-.5 8h-3L7 10z"/></svg>',
    boots: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><path d="M8 4v9H5v7h9v-4h2v4h3v-7l-4-3V4z"/></svg>',
    craft: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><rect x="4" y="4" width="7" height="7" rx="1"/><rect x="13" y="4" width="7" height="7" rx="1"/><rect x="4" y="13" width="7" height="7" rx="1"/><rect x="13" y="13" width="7" height="7" rx="1"/></svg>',
    coin: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round"><ellipse cx="12" cy="7" rx="7" ry="3.2"/><path d="M5 7v10c0 1.8 3.1 3.2 7 3.2s7-1.4 7-3.2V7"/><path d="M5 12c0 1.8 3.1 3.2 7 3.2s7-1.4 7-3.2"/></svg>',
    search: '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-linecap="round"><circle cx="11" cy="11" r="6.5"/><path d="m16 16 4 4"/></svg>'
  };

  const LOGO = `<svg class="cube" viewBox="0 0 64 64" fill="none" xmlns="http://www.w3.org/2000/svg">
    <defs>
      <linearGradient id="lg1" x1="0" y1="0" x2="1" y2="1">
        <stop offset="0" stop-color="#ffb057"/><stop offset=".55" stop-color="#ff7a18"/><stop offset="1" stop-color="#c94c07"/>
      </linearGradient>
      <linearGradient id="lg2" x1="0" y1="0" x2="1" y2="1">
        <stop offset="0" stop-color="#ff8a2b"/><stop offset="1" stop-color="#8f3405"/>
      </linearGradient>
      <linearGradient id="lg3" x1="0" y1="0" x2="0" y2="1">
        <stop offset="0" stop-color="#ffd08a"/><stop offset="1" stop-color="#f07a12"/>
      </linearGradient>
    </defs>
    <path d="M32 8 56 21.5v20L32 55 8 41.5v-20z" fill="url(#lg1)" opacity=".18"/>
    <path d="M32 10.5 54 22.3v10.4L32 44.5 10 32.7V22.3z" fill="url(#lg3)"/>
    <path d="M10 32.7 32 44.5v10.2L10 42.9z" fill="#b74305"/>
    <path d="M54 32.7 32 44.5v10.2l22-11.8z" fill="#e2620a"/>
    <path d="M32 10.5 54 22.3 32 34.1 10 22.3z" fill="url(#lg2)"/>
    <path d="M32 15.6 45 22.4 32 29.2 19 22.4z" fill="#7d2c04" opacity=".62"/>
    <path d="M24.5 19.2v9.4l4 2.2v-9.5z" fill="#ffcf95" opacity=".55"/>
    <path d="M39.5 19.2v9.4l-4 2.2v-9.5z" fill="#3d1202" opacity=".28"/>
  </svg>`;

  const CROWN = `<svg viewBox="0 0 120 120" xmlns="http://www.w3.org/2000/svg">
    <defs><linearGradient id="cg" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="#ffe6a8"/><stop offset=".45" stop-color="#ffc247"/><stop offset="1" stop-color="#e07d10"/></linearGradient></defs>
    <path d="M18 88h84l-6-52-25 20-21-34-21 34-25-20z" fill="url(#cg)" stroke="#a85705" stroke-width="3" stroke-linejoin="round"/>
    <circle cx="22" cy="30" r="7" fill="#ffd76e" stroke="#a85705" stroke-width="3"/>
    <circle cx="60" cy="16" r="8" fill="#ffd76e" stroke="#a85705" stroke-width="3"/>
    <circle cx="98" cy="30" r="7" fill="#ffd76e" stroke="#a85705" stroke-width="3"/>
    <rect x="28" y="62" width="64" height="12" rx="3" fill="#fff0c2" opacity=".72"/>
  </svg>`;

  const CRYSTAL = `<svg viewBox="0 0 120 120" xmlns="http://www.w3.org/2000/svg">
    <defs><linearGradient id="cr1" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#d9a6ff"/><stop offset=".5" stop-color="#9b4dff"/><stop offset="1" stop-color="#5a1ba8"/></linearGradient></defs>
    <path d="M60 12 92 46 70 106 50 106 28 46z" fill="url(#cr1)" stroke="#3d1173" stroke-width="3"/>
    <path d="M60 12 60 106M28 46h64" stroke="#f0dcff" stroke-width="2.5" opacity=".55"/>
    <path d="M60 12 70 106 92 46z" fill="#fff" opacity=".18"/>
  </svg>`;

  const DRAGON = `<svg viewBox="0 0 120 120" xmlns="http://www.w3.org/2000/svg">
    <defs><linearGradient id="dr1" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#ffd27a"/><stop offset=".4" stop-color="#ff7a18"/><stop offset="1" stop-color="#a51f06"/></linearGradient></defs>
    <path d="M60 14c14 16 30 18 34 34 4 16-6 24-6 34 0 10-8 20-15 20-9 0-10-9-13-9s-4 9-13 9c-7 0-15-10-15-20 0-10-10-18-6-34C30 32 46 30 60 14z" fill="url(#dr1)" stroke="#7c1703" stroke-width="3"/>
    <path d="M45 62c6-8 24-8 30 0-8 6-22 6-30 0z" fill="#fff2cf" opacity=".8"/>
    <path d="M60 40v34" stroke="#ffd9a1" stroke-width="3" opacity=".6"/>
  </svg>`;

  const CLOAK = `<svg viewBox="0 0 120 120" xmlns="http://www.w3.org/2000/svg">
    <defs><linearGradient id="cl1" x1="0" y1="0" x2="1" y2="1"><stop offset="0" stop-color="#ffe9c0"/><stop offset=".45" stop-color="#e8c48f"/><stop offset="1" stop-color="#8a5a24"/></linearGradient></defs>
    <path d="M42 16h36l16 88H26z" fill="url(#cl1)" stroke="#5c3a12" stroke-width="3" stroke-linejoin="round"/>
    <path d="M60 16v88M42 16l6 88M78 16l-6 88" stroke="#5c3a12" stroke-width="2" opacity=".45"/>
    <circle cx="60" cy="24" r="6" fill="#ffd76e" stroke="#5c3a12" stroke-width="3"/>
  </svg>`;

  /* ------------------------------------------------------------- предметы */
  function item(id, name, type, opts) {
    return Object.assign({ id, name, type, stack: 64, dur: 0, maxDur: 0, food: 0, ins: 0, cls: 'tt-common', desc: '' }, opts || {});
  }
  const ITEMS = {};
  [
    item(1, 'Камень', 'Блок', { desc: 'Прочный блок основания. Из него получается печь.' }),
    item(2, 'Земля', 'Блок', { desc: 'Плодородный слой. На нём растёт трава.' }),
    item(3, 'Дёрн', 'Блок', { desc: 'Верхний слой почвы с травой.', cls: 'tt-uncommon' }),
    item(4, 'Древесина', 'Блок', { desc: 'Ствол дерева. Основа любого крафта.' }),
    item(5, 'Листва', 'Блок', { desc: 'Густая крона. Хорошо горит.' }),
    item(6, 'Песок', 'Блок', { desc: 'Сыпучий блок берегов и пустынь.' }),
    item(11, 'Кристалл', 'Блок', { cls: 'tt-rare', desc: 'Светится в темноте. Освещает пещеры.', stack: 16 }),
    item(12, 'Эфирный камень', 'Блок', { cls: 'tt-epic', desc: 'Мерцает. Встречается у разломов.', stack: 16 }),
    item(13, 'Руда', 'Блок', { desc: 'Каменная порода с вкраплениями металла.' }),
    item(16, 'Верстак', 'Блок', { desc: 'Открывает крафт 3 × 3.', stack: 16 }),
    item(17, 'Печь', 'Блок', { desc: 'Плавит руду и готовит еду.', stack: 16 }),
    item(54, 'Факел', 'Блок', { desc: 'Слабый источник света. Держится на стене.', stack: 64 }),
    item(100, 'Деревянная кирка', 'Инструмент', { stack: 1, maxDur: 60, dur: 41, desc: 'Добывает камень. Быстро изнашивается.' }),
    item(101, 'Каменная кирка', 'Инструмент', { stack: 1, maxDur: 140, dur: 116, desc: 'Надёжнее деревянной.' }),
    item(102, 'Каменный топор', 'Инструмент', { stack: 1, maxDur: 120, dur: 88, desc: 'Валит деревья в два раза быстрее.' }),
    item(103, 'Каменный меч', 'Оружие', { stack: 1, maxDur: 160, dur: 132, desc: 'Урон 5. Даёт отпор ночным гостям.' }),
    item(104, 'Тёплая накидка', 'Одежда', { stack: 1, ins: 10, cls: 'tt-uncommon', desc: 'Греет в снежных биомах.' }),
    item(105, 'Рудный шлем', 'Броня', { stack: 1, maxDur: 180, dur: 152, cls: 'tt-rare', desc: 'Защита головы.' }),
    item(106, 'Рудный нагрудник', 'Броня', { stack: 1, maxDur: 260, dur: 214, cls: 'tt-rare', desc: 'Лучшая защита корпуса.' }),
    item(107, 'Рудные поножи', 'Броня', { stack: 1, maxDur: 220, dur: 176, cls: 'tt-rare', desc: 'Защита ног.' }),
    item(108, 'Рудные сапоги', 'Броня', { stack: 1, maxDur: 180, dur: 141, cls: 'tt-rare', desc: 'Меньше урона от падения.' }),
    item(110, 'Лесные ягоды', 'Еда', { stack: 32, food: 16, desc: 'Кисло-сладкие. Восстанавливают сытость.' }),
    item(111, 'Походный хлеб', 'Еда', { stack: 32, food: 30, desc: 'Сытный. Любимая еда в дороге.' }),
    item(112, 'Печёные ягоды', 'Еда', { stack: 32, food: 24, desc: 'Тёплые и сладкие.' }),
    item(113, 'Дикое зерно', 'Ресурс', { desc: 'Собирается в поле. Мельчится в тесто.' }),
    item(114, 'Тесто', 'Ресурс', { desc: 'Полуфабрикат для хлеба.' }),
    item(120, 'Доски', 'Блок', { desc: 'Строительный материал из древесины.' }),
    item(121, 'Палки', 'Ресурс', { desc: 'Основа инструментов и факелов.' }),
    item(122, 'Волокно', 'Ресурс', { desc: 'Растительное волокно для ткани.' }),
    item(123, 'Древесный уголь', 'Ресурс', { desc: 'Топливо и крафт факелов.' }),
    item(130, 'Тканевый капюшон', 'Одежда', { stack: 1, ins: 3, desc: 'Плотная ткань от ветра.' }),
    item(131, 'Походные штаны', 'Одежда', { stack: 1, ins: 4, desc: 'Удобные и тёплые.' }),
    item(132, 'Кожаные ботинки', 'Одежда', { stack: 1, ins: 3, desc: 'Мягкая кожа. Не натирают.' }),
    item(135, 'Сырое мясо', 'Еда', { stack: 32, food: 4, desc: 'Лучше приготовить в печи.' }),
    item(136, 'Сырая шкура', 'Ресурс', { desc: 'Снимается с добычи. Выделывается в кожу.' }),
    item(138, 'Жареное мясо', 'Еда', { stack: 32, food: 28, desc: 'Горячее, с дымком.' }),
    item(139, 'Кожа', 'Ресурс', { desc: 'Материал для брони и сумок.' }),
    item(140, 'Железный слиток', 'Ресурс', { cls: 'tt-uncommon', desc: 'Выплавлен из руды.' }),
    item(141, 'Медный слиток', 'Ресурс', { cls: 'tt-uncommon', desc: 'Проводит сигнал. Нужен механизмам.' }),
    item(142, 'Золотой слиток', 'Ресурс', { cls: 'tt-rare', desc: 'Мягкий металл. Ценится торговцами.' }),
    item(148, 'Факел в руке', 'Блок', { desc: 'Держится во второй руке и освещает путь.' }),
    item(149, 'Алмаз', 'Ресурс', { cls: 'tt-rare', desc: 'Твёрже любого камня. Награда за глубину.' }),
    item(150, 'Железная кирка', 'Инструмент', { stack: 1, maxDur: 450, dur: 388, cls: 'tt-uncommon', desc: 'Копает почти всё.' }),
    item(151, 'Алмазная кирка', 'Инструмент', { stack: 1, maxDur: 1500, dur: 1266, cls: 'tt-rare', desc: 'Самая быстрая кирка в игре.' }),
    item(165, 'Стрелы', 'Боеприпас', { desc: 'Для лука. Летят далеко и точно.' })
  ].forEach(it => ITEMS[it.id] = it);

  const icon = id => 'assets/icons/item' + id + '.png';

  /* ---------------------------------------------------------------- данные */
  const WORLDS = [
    { id: 'w1', name: 'Мой мир', mode: 'Выживание', date: '22.12.2026, 14:32', thumb: 'assets/icons/thumb1.jpg', art: 'assets/valley.jpg', size: '512 × 512', diff: 'Нормальная', day: 214, playtime: '62 ч 12 мин' },
    { id: 'w2', name: 'Постройка базы', mode: 'Творческий', date: '20.12.2026, 19:17', thumb: 'assets/icons/thumb3.jpg', art: 'assets/hero.jpg', size: '512 × 512', diff: 'Мирная', day: 88, playtime: '41 ч 05 мин' },
    { id: 'w3', name: 'Новый мир', mode: 'Выживание', date: '18.12.2026, 12:10', thumb: 'assets/icons/thumb2.jpg', art: 'assets/valley.jpg', size: '256 × 256', diff: 'Нормальная', day: 3, playtime: '48 мин' },
    { id: 'w4', name: 'Деревня мечты', mode: 'Выживание', date: '15.12.2026, 21:45', thumb: 'assets/icons/thumb4.jpg', art: 'assets/hero.jpg', size: '512 × 512', diff: 'Сложная', day: 156, playtime: '27 ч 30 мин' },
    { id: 'w5', name: 'Красный каньон', mode: 'Сложное выживание', date: '11.12.2026, 09:03', thumb: 'assets/icons/thumb5.jpg', art: 'assets/hero.jpg', size: '1024 × 1024', diff: 'Сложная', day: 45, playtime: '12 ч 18 мин' }
  ];

  const SERVERS = [
    { name: 'MfiSerli Network', ver: 'Выживание · 1.2.4', players: 124, max: 500, ping: 2, fav: true, badge: 'MfiSerli', title: 'MfiSerli NETWORK', desc: 'Лучший сервер для тебя! Выживание, мини-игры, и многое другое.', thumb: 'assets/icons/thumb3.jpg', art: 'assets/hero.jpg' },
    { name: 'LestingCraft Official', ver: 'Выживание · 1.2.0.1', players: 72, max: 200, ping: 2, fav: false, badge: 'LC', title: 'LestingCraft Official', desc: 'Официальный сервер игры. Обновления, ивенты и кооператив до 8 игроков.', thumb: 'assets/icons/thumb1.jpg', art: 'assets/valley.jpg' },
    { name: 'MineLand', ver: 'Мини-игры · 1.2.1', players: 36, max: 100, ping: 1, fav: true, badge: 'ML', title: 'MineLand', desc: 'Мини-игры: гонки, арены, прятки. Быстрые раунды по 10 минут.', thumb: 'assets/icons/thumb2.jpg', art: 'assets/valley.jpg' },
    { name: 'SkyBlock Pro', ver: 'Скайблок · 1.2.0.4', players: 28, max: 100, ping: 1, fav: false, badge: 'SB', title: 'SkyBlock Pro', desc: 'Остров в пустоте, экономика и рейтинг игроков.', thumb: 'assets/icons/thumb6.jpg', art: 'assets/hero.jpg' },
    { name: 'Cave Haven', ver: 'Выживание · 1.2.2', players: 51, max: 150, ping: 0, fav: false, badge: 'CH', title: 'Cave Haven', desc: 'Мир пещер и рудников. PvE, квесты и редкие руды.', thumb: 'assets/icons/thumb5.jpg', art: 'assets/valley.jpg' }
  ];

  const FRIENDS = [
    { n: 'ЕНОТ_228', on: true }, { n: 'Lera', on: true }, { n: 'Vlad', on: false },
    { n: 'MrSlime', on: true }, { n: 'Sofik', on: true }, { n: 'Kirya', on: false }
  ];

  const SETTINGS = {
    'Графика': [
      { k: 'Качество графики', d: 'Пресет детализации мира', t: 'select', v: 'Ультра', o: ['Низкое', 'Среднее', 'Высокое', 'Ультра'] },
      { k: 'Разрешение', d: 'Размер кадра рендера', t: 'select', v: '1920 × 1080', o: ['1280 × 720', '1600 × 900', '1920 × 1080', '2560 × 1440'] },
      { k: 'Лимит FPS', d: 'Ограничение частоты кадров', t: 'select', v: 'Без ограничений', o: ['30', '60', '120', '144', 'Без ограничений'] },
      { k: 'Вертикальная синхронизация', d: 'Убирает разрывы кадра', t: 'switch', v: false },
      { k: 'Тени', d: 'Каскадные тени солнца и луны', t: 'switch', v: true },
      { k: 'Дальность прорисовки', d: 'Радиус видимых чанков', t: 'select', v: '16 чанков', o: ['8 чанков', '12 чанков', '16 чанков', '24 чанка', '32 чанка'] }
    ],
    'Звук': [
      { k: 'Общая громкость', d: '', t: 'range', v: 85, min: 0, max: 100, unit: '%' },
      { k: 'Музыка', d: 'Спокойные темы меню и мира', t: 'range', v: 60, min: 0, max: 100, unit: '%' },
      { k: 'Эффекты мира', d: 'Шаги, ветер, дождь', t: 'range', v: 92, min: 0, max: 100, unit: '%' },
      { k: 'Приглушение в фоне', d: 'Тише, когда окно не активно', t: 'switch', v: true }
    ],
    'Управление': [
      { k: 'Чувствительность мыши', d: '', t: 'range', v: 64, min: 10, max: 200, unit: '%' },
      { k: 'Поле зрения', d: 'FOV', t: 'range', v: 75, min: 60, max: 100, unit: '°' },
      { k: 'Инверсия оси Y', d: '', t: 'switch', v: false },
      { k: 'Автоподъём на ступени', d: 'Плавный шаг 0.25 м', t: 'switch', v: true }
    ],
    'Игра': [
      { k: 'Язык интерфейса', d: '', t: 'select', v: 'Русский', o: ['Русский', 'English', 'Українська'] },
      { k: 'Сложность', d: 'Выбирается для каждого мира', t: 'select', v: 'Нормальная', o: ['Мирная', 'Нормальная', 'Сложная', 'Хардкор'] },
      { k: 'Подсказки новичку', d: 'Советы в первых игровых днях', t: 'switch', v: true },
      { k: 'Автосохранение', d: 'Каждые 5 минут', t: 'switch', v: true }
    ],
    'Сеть': [
      { k: 'Регион серверов', d: '', t: 'select', v: 'Авто (EU)', o: ['Авто (EU)', 'Европа', 'Азия', 'Америка'] },
      { k: 'Разрешить LAN-игру', d: 'Хостинг мира в локальной сети', t: 'switch', v: true },
      { k: 'Максимум игроков', d: 'Для своего мира', t: 'select', v: '8', o: ['2', '4', '6', '8'] },
      { k: 'Сжатие трафика', d: 'Меньше данных, чуть больше задержка', t: 'switch', v: false }
    ]
  };

  const SHOP = [
    { n: 'Премиум+', price: '299 ₽', art: CROWN, badge: { t: 'Жет', c: 'jet' }, bg: 'radial-gradient(70% 70% at 50% 42%,rgba(255,180,60,.28),rgba(255,138,52,0) 70%)' },
    { n: 'Набор V.I.P.', price: '499 ₽', art: CRYSTAL, badge: { t: 'New', c: 'new' } },
    { n: 'Косметика «Огненный дракон»', price: '149 ₽', art: DRAGON, badge: { t: '−25%', c: 'hot' } },
    { n: 'Набор плащей', price: '199 ₽', art: CLOAK }
  ];

  /* ------------------------------------------------------------- состояние */
  const S = {
    screen: 'home', tabSingle: 'Миры', tabMulti: 'Серверы', tabShop: 'Все', tabSettings: 'Графика',
    world: 'w1', server: 'MfiSerli Network', inGame: false, paused: false, invOpen: false, invTab: 'Инвентарь',
    hotbarSel: 0, sessionStart: Date.now(), hiddenHud: false
  };

  const $ = s => document.querySelector(s);
  const el = (tag, cls, html) => { const n = document.createElement(tag); if (cls) n.className = cls; if (html != null) n.innerHTML = html; return n; };

  /* ---------------------------------------------------------------- скины */
  function paintFace(canvas, hue, flip) {
    const skin = window.SKIN_IMG;
    const g = canvas.getContext('2d');
    canvas.width = 8; canvas.height = 8;
    g.imageSmoothingEnabled = false;
    g.save();
    if (flip) { g.translate(8, 0); g.scale(-1, 1); }
    g.drawImage(skin, 8, 8, 8, 8, 0, 0, 8, 8);
    g.restore();
    if (hue) {
      g.globalCompositeOperation = 'source-atop';
      g.fillStyle = hue; g.globalAlpha = .38;
      g.fillRect(0, 0, 8, 8);
    }
  }

  /* ------------------------------------------------------------ навигация */
  const NAV = [
    { id: 'home', label: 'Главная', icon: I.home },
    { id: 'single', label: 'Одиночная игра', icon: I.single },
    { id: 'multi', label: 'Мультиплеер', icon: I.multi },
    { id: 'shop', label: 'Магазин', icon: I.shop },
    { id: 'settings', label: 'Настройки', icon: I.gear },
    { id: 'exit', label: 'Выход', icon: I.exit }
  ];

  function renderSidebar() {
    const nav = $('#nav');
    nav.innerHTML = '';
    NAV.forEach(n => {
      const b = el('button', 'nav-item' + (S.screen === n.id ? ' active' : ''));
      b.innerHTML = n.icon + '<span>' + n.label + '</span>';
      b.onclick = () => {
        if (n.id === 'exit') { toast('Выход — подтвердите в окне игры'); return; }
        S.screen = n.id; render();
      };
      nav.appendChild(b);
    });
    $('.side-back').classList.toggle('hide', S.screen === 'home');
    $('.version').classList.toggle('hide', S.screen !== 'home');
  }

  function render() {
    renderSidebar();
    ['home', 'single', 'multi', 'shop', 'settings', 'profile'].forEach(k => {
      $('#screen-' + k).classList.toggle('active', S.screen === k);
    });
    if (S.screen === 'single') renderSingle();
    if (S.screen === 'multi') renderMulti();
    if (S.screen === 'settings') renderSettings();
    if (S.screen === 'profile') renderProfile();
    if (S.screen === 'shop') renderShop();
  }

  /* ---------------------------------------------------------------- Главная */
  function renderHome() { }

  /* ------------------------------------------------------ Одиночная игра */
  function tabs(items, active, onPick) {
    const box = el('div', 'tabs');
    items.forEach(t => {
      const b = el('button', 'tab' + (t === active ? ' active' : ''), t);
      b.onclick = () => onPick(t);
      box.appendChild(b);
    });
    return box;
  }

  function renderSingle() {
    const host = $('#single-body');
    const w = WORLDS.find(x => x.id === S.world) || WORLDS[0];
    host.innerHTML = '';

    const left = el('div', 'col-list');
    left.appendChild(tabs(['Миры', 'Совместный режим', 'Шаблоны'], S.tabSingle, t => { S.tabSingle = t; renderSingle(); }));
    const scroll = el('div', 'scroll');

    if (S.tabSingle === 'Миры') {
      WORLDS.forEach(wd => {
        const row = el('div', 'row-card' + (wd.id === S.world ? ' selected' : ''));
        row.innerHTML = `
          <div class="thumb"><img src="${wd.thumb}" alt=""></div>
          <div class="body">
            <div class="title">${wd.name}</div>
            <div class="meta-line"><span>${wd.mode}</span><i class="sep"></i><span>${wd.date}</span></div>
          </div>
          <div class="side">
            <button class="row-play" title="Играть">${I.play}</button>
            <button class="row-more" title="Ещё">${I.dots}</button>
          </div>`;
        row.onclick = e => {
          if (e.target.closest('.row-play')) { enterGame(wd.name); return; }
          S.world = wd.id; renderSingle();
        };
        scroll.appendChild(row);
      });
    } else if (S.tabSingle === 'Совместный режим') {
      [['Мой мир', '2 игрока онлайн · код 5F2K-9AQ'], ['Деревня мечты', '1 игрок онлайн · закрытая комната']].forEach(([n, m]) => {
        const row = el('div', 'row-card');
        row.innerHTML = `<div class="thumb"><img src="assets/icons/thumb2.jpg" alt=""></div>
          <div class="body"><div class="title">${n}</div>
          <div class="meta-line"><span>${m}</span></div></div>
          <div class="side"><button class="row-play">${I.play}</button></div>`;
        row.onclick = () => enterGame(n);
        scroll.appendChild(row);
      });
    } else {
      const box = el('div', 'empty', 'Шаблонов пока нет. Сохраните мир как шаблон, чтобы начать с той же точки.');
      scroll.appendChild(box);
    }

    left.appendChild(scroll);
    host.appendChild(left);

    const card = el('aside', 'side-card');
    card.innerHTML = `
      <div class="art"><span class="tag">${w.mode}</span><img src="${w.art}" alt=""></div>
      <div class="info">
        <h3>${w.name}</h3>
        <div class="kv"><span>Режим</span><b>${w.mode}</b></div>
        <div class="kv"><span>Сложность</span><b>${w.diff}</b></div>
        <div class="kv"><span>Дата создания</span><b>${w.date}</b></div>
        <div class="kv"><span>Размер мира</span><b>${w.size}</b></div>
        <div class="kv"><span>День</span><b>${w.day}</b></div>
        <div class="kv"><span>В игре</span><b>${w.playtime}</b></div>
        <p style="margin:4px 0 0;font-size:11.5px;color:#b9aba7;line-height:1.5">Мир с озером, замком на скале и сосновым лесом. Точка возрождения — у дома на берегу.</p>
      </div>
      <div class="foot">
        <button class="btn btn-icon" title="Переименовать">${I.pencil}</button>
        <button class="btn btn-icon danger" title="Удалить">${I.trash}</button>
        <button class="btn btn-primary" id="play-world">Играть ${I.play}</button>
      </div>`;
    host.appendChild(card);
    card.querySelector('#play-world').onclick = () => enterGame(w.name);
  }

  /* ----------------------------------------------------------- Мультиплеер */
  function bars(level, cls) {
    let h = '<div class="bars ' + (cls || '') + '">';
    const heights = [6, 9, 12, 15];
    for (let i = 0; i < 4; i++) h += '<i class="' + (i <= level ? 'on' : '') + '" style="height:' + heights[i] + 'px"></i>';
    return h + '</div>';
  }

  function renderMulti() {
    const host = $('#multi-body');
    const sv = SERVERS.find(x => x.name === S.server) || SERVERS[0];
    host.innerHTML = '';

    const left = el('div', 'col-list');
    left.appendChild(tabs(['Серверы', 'Добавить сервер', 'Избранное'], S.tabMulti, t => { S.tabMulti = t; renderMulti(); }));
    const scroll = el('div', 'scroll');

    if (S.tabMulti === 'Добавить сервер') {
      const f = el('div', 'add-server');
      f.innerHTML = `<label>Название</label><input class="field" placeholder="Мой сервер" value="">
        <label>Адрес (IP:порт)</label><input class="field" placeholder="play.example.com:25565">
        <div style="display:flex;gap:8px;margin-top:4px"><button class="btn btn-primary">Добавить ${I.plus}</button>
        <button class="btn btn-ghost">Отмена</button></div>`;
      scroll.appendChild(f);
    } else {
      const list = S.tabMulti === 'Избранное' ? SERVERS.filter(s => s.fav) : SERVERS;
      list.forEach(s => {
        const row = el('div', 'row-card' + (s.name === S.server ? ' selected' : ''));
        row.innerHTML = `
          <span class="row-star ${s.fav ? 'on' : ''}" title="В избранное">${s.fav ? I.starF : I.star}</span>
          <div class="thumb"><img src="${s.thumb}" alt=""></div>
          <div class="body">
            <div class="title">${s.name}</div>
            <div class="meta-line"><span>${s.ver}</span></div>
          </div>
          <div class="side">
            <span class="players">${s.players}/${s.max}</span>
            ${bars(s.ping, s.ping === 2 ? '' : s.ping === 1 ? 'warn' : 'bad')}
            <button class="row-more">${I.dots}</button>
          </div>`;
        row.onclick = e => {
          if (e.target.closest('.row-star')) {
            s.fav = !s.fav; renderMulti(); return;
          }
          S.server = s.name; renderMulti();
        };
        scroll.appendChild(row);
      });
    }
    left.appendChild(scroll);
    host.appendChild(left);

    const card = el('aside', 'side-card');
    card.innerHTML = `
      <div class="art" style="display:grid;place-items:center;background:radial-gradient(70% 70% at 50% 45%,rgba(255,138,52,.22),#120d0f 72%)">
        <img src="${sv.art}" style="position:absolute;inset:0;width:100%;height:100%;object-fit:cover;opacity:.28" alt="">
        <div style="position:relative;text-align:center">
          <div style="font-family:Unbounded;font-size:20px;font-weight:700;letter-spacing:-.5px">${sv.title.split(' ')[0]}</div>
          <div style="font-size:9.5px;letter-spacing:3.6px;color:#d9b79b;margin-top:3px">${sv.title.split(' ').slice(1).join(' ') || ''}</div>
        </div>
      </div>
      <div class="info">
        <h3>${sv.name}</h3>
        <div class="kv"><span>Игроки</span><b>${sv.players} / ${sv.max}</b></div>
        <div class="kv"><span>Версия</span><b>${sv.ver.split(' · ')[1]}</b></div>
        <p style="margin:6px 0 0;font-size:11.5px;color:#bfb1ad;line-height:1.5">${sv.desc}</p>
      </div>
      <div class="foot"><button class="btn btn-primary" id="connect">Подключиться ${I.arrow}</button></div>`;
    host.appendChild(card);
    card.querySelector('#connect').onclick = () => enterGame('Сервер · ' + sv.name, true);
  }

  /* -------------------------------------------------------------- Настройки */
  function renderSettings() {
    const host = $('#settings-body');
    host.innerHTML = '';
    const left = el('div', 'settings-wrap');
    left.appendChild(tabs(Object.keys(SETTINGS), S.tabSettings, t => { S.tabSettings = t; renderSettings(); }));

    const sc = el('div', 'scroll');
    const group = el('div', 'settings-group');
    SETTINGS[S.tabSettings].forEach(row => {
      const r = el('div', 'setting-row');
      const label = `<div class="label"><b>${row.k}</b>${row.d ? '<span>' + row.d + '</span>' : ''}</div>`;
      let control = '';
      if (row.t === 'select') {
        control = `<select class="select">${row.o.map(o => `<option${o === row.v ? ' selected' : ''}>${o}</option>`).join('')}</select>`;
      } else if (row.t === 'switch') {
        control = `<button class="switch${row.v ? ' on' : ''}" role="switch" aria-checked="${row.v}"><i></i></button>`;
      } else {
        control = `<div class="slider"><input type="range" min="${row.min}" max="${row.max}" value="${row.v}" style="--fill:${(row.v - row.min) / (row.max - row.min) * 100}%"><output>${row.v}${row.unit}</output></div>`;
      }
      r.innerHTML = label + '<div class="control">' + control + '</div>';
      const sw = r.querySelector('.switch');
      if (sw) sw.onclick = () => { row.v = !row.v; sw.classList.toggle('on', row.v); };
      const rg = r.querySelector('input[type=range]');
      if (rg) rg.oninput = () => {
        r.querySelector('output').textContent = rg.value + row.unit;
        rg.style.setProperty('--fill', ((rg.value - row.min) / (row.max - row.min) * 100) + '%');
      };
      group.appendChild(r);
    });
    sc.appendChild(group);
    left.appendChild(sc);

    const foot = el('div', 'panel-foot');
    foot.innerHTML = `<span class="hint">Настройки сохраняются локально. Применение не перезапускает мир.</span>
      <button class="btn btn-ghost" id="reset-set">Сбросить</button>
      <button class="btn btn-primary" id="apply-set">Применить ${I.chevron}</button>`;
    foot.querySelector('#reset-set').onclick = () => { toast('Настройки сброшены к пресету «Ультра»'); renderSettings(); };
    foot.querySelector('#apply-set').onclick = () => toast('Настройки применены');
    left.appendChild(foot);
    host.appendChild(left);

    const card = el('aside', 'side-card');
    card.innerHTML = `<div class="art"><span class="tag">Пресет</span><img src="assets/valley.jpg" alt=""></div>
      <div class="info">
        <h3>Ультра</h3>
        <p style="margin:0;font-size:11.5px;color:#bfb1ad;line-height:1.5">PBR-материалы 512 px, 4× MSAA, каскадные тени, объёмная атмосфера, трава на дёрне и мягкая вода.</p>
        <div class="kv" style="margin-top:2px"><span>Render scale</span><b>100 %</b></div>
        <div class="kv"><span>Тени</span><b>2048 · 2 каскада</b></div>
        <div class="kv"><span>Радиус чанков</span><b>3</b></div>
        <div class="kv"><span>FOV</span><b>75°</b></div>
      </div>
      <div class="foot"><span style="font-size:11px;color:var(--dim-2)">Пресет применяется к текущему миру</span></div>`;
    host.appendChild(card);
  }

  /* --------------------------------------------------------------- Профиль */
  function renderProfile() {
    const host = $('#profile-body');
    host.innerHTML = '';

    const c1 = el('div', 'pcard');
    c1.innerHTML = `
      <div class="player-head">
        <div class="big-ava"><canvas width="8" height="8" id="prof-face"></canvas></div>
        <div>
          <div class="nick">EHOT_ЕНОТЫ4 <i></i></div>
          <div class="uid">ID: LC-784728</div>
          <button class="edit">${I.pencil} Редактировать</button>
        </div>
      </div>
      <div>
        <div class="level-line"><span>Уровень: <span class="num">42</span></span><span class="lvl-xp">12 500 / 28 000 ОП</span></div>
        <div class="progress" style="margin-top:7px"><i style="width:44%"></i></div>
      </div>
      <div class="chips">
        <div class="chip"><span class="k">${I.trophy} Достижений</span><span class="v">1 248</span></div>
        <div class="chip"><span class="k">${I.sword} Побед</span><span class="v">12</span></div>
        <div class="chip"><span class="k">${I.clock} Время в игре</span><span class="v">312 ч</span></div>
      </div>
      <div>
        <h4 style="display:flex">Ежедневный вход <span class="r">3 / 7 дней</span></h4>
        <div class="progress" style="margin-top:8px"><i style="width:43%"></i></div>
        <div style="display:flex;align-items:center;gap:8px;margin-top:9px">
          <span style="font-size:11.5px;color:var(--dim-2)">Награда за неделю: 250 жетов</span>
          <button class="btn btn-ghost" style="margin-left:auto;height:30px;padding:0 12px;font-size:11.5px">Забрать</button>
        </div>
      </div>
      <div>
        <h4 style="display:flex">Ближайшее достижение <span class="r">78 %</span></h4>
        <div style="display:flex;align-items:center;gap:9px;margin-top:8px">
          <span class="ic" style="width:26px;height:26px;border-radius:8px;display:grid;place-items:center;background:rgba(255,122,24,.14);color:#ffb37a">${I.pick}</span>
          <div style="flex:1;min-width:0">
            <div style="font-size:12px;font-weight:700">Шахтёр глубины</div>
            <div style="font-size:10.5px;color:var(--dim-2)">Осталось добыть 12 руды на глубине −40</div>
          </div>
        </div>
        <div class="progress" style="margin-top:8px"><i style="width:78%"></i></div>
      </div>
      <div style="margin-top:auto;display:flex;flex-direction:column;gap:8px">
        <h4 style="display:flex">Скин и внешний вид <span class="r">4 варианта</span></h4>
        <div class="friends">
          ${['#ff7a18', '#4fbf5f', '#6fb2ff', '#c58cff'].map((c, i) => `<div class="friend" style="background:${c}22"><canvas width="8" height="8" class="mini-face"></canvas></div>`).join('')}
        </div>
      </div>`;
    host.appendChild(c1);

    const c2 = el('div', 'pcard');
    c2.innerHTML = `<h4 style="display:flex">Статистика <span class="r">за всё время</span></h4>
      <div class="stat-list">
        <div class="stat-row"><span class="ic">${I.clock}</span><span class="nm">Выживание</span><span class="vl">612 ч</span></div>
        <div class="stat-row"><span class="ic">${I.blocks}</span><span class="nm">Творческий</span><span class="vl">241 ч</span></div>
        <div class="stat-row"><span class="ic">${I.sword}</span><span class="nm">Мини-игры</span><span class="vl">123 ч</span></div>
        <div class="stat-row"><span class="ic">${I.users}</span><span class="nm">Серверы</span><span class="vl">97 ч</span></div>
        <div class="stat-row"><span class="ic">${I.blocks}</span><span class="nm">Блоков поставлено</span><span class="vl">48 213</span></div>
        <div class="stat-row"><span class="ic">${I.pick}</span><span class="nm">Блоков добыто</span><span class="vl">131 004</span></div>
        <div class="stat-row"><span class="ic">${I.craft}</span><span class="nm">Скрафчено предметов</span><span class="vl">2 871</span></div>
        <div class="stat-row"><span class="ic">${I.flame}</span><span class="nm">Ночей пережито</span><span class="vl">164</span></div>
        <div class="stat-row"><span class="ic">${I.heart}</span><span class="nm">Смертей</span><span class="vl">38</span></div>
      </div>
      <h4 style="display:flex;margin-top:4px">Любимые измерения <span class="r">по времени</span></h4>
      <div class="pstats">
        <div class="pstat"><span class="nm">Лестингия</span><span class="bar"><i style="width:72%;background:linear-gradient(90deg,#9ef07a,#4fbe3f)"></i></span><span class="vl">72%</span></div>
        <div class="pstat"><span class="nm">Пещеры</span><span class="bar"><i style="width:21%;background:linear-gradient(90deg,#b9a6ff,#6b4fd8)"></i></span><span class="vl">21%</span></div>
        <div class="pstat"><span class="nm">Разломы</span><span class="bar"><i style="width:7%;background:linear-gradient(90deg,#ffb648,#e0610a)"></i></span><span class="vl">7%</span></div>
      </div>`;
    host.appendChild(c2);

    const c3 = el('div', 'pcard');
    c3.innerHTML = `<h4 style="display:flex">Друзья (24) <span class="r">6 онлайн</span></h4>
      <div class="friends" style="gap:9px">
        ${FRIENDS.map(f => `<div class="friend${f.on ? '' : ' off'}" title="${f.n}"><canvas width="8" height="8" class="mini-face"></canvas></div>`).join('')}
        <span class="all">Показать всех →</span>
      </div>
      <h4 style="display:flex;margin-top:6px">Активность <span class="r">сегодня</span></h4>
      <div class="stat-list">
        <div class="stat-row"><span class="ic">${I.flame}</span><span class="nm">Серия дней</span><span class="vl">7</span></div>
        <div class="stat-row"><span class="ic">${I.trophy}</span><span class="nm">Новые достижения</span><span class="vl">3</span></div>
      </div>
      <div style="margin-top:auto;display:flex;flex-direction:column;gap:8px">
        <h4 style="display:flex">Играли вместе <span class="r">недавно</span></h4>
        <div class="stat-list">
          <div class="stat-row"><span class="ic">${I.users}</span><span class="nm">MfiSerli Network</span><span class="vl">вчера</span></div>
          <div class="stat-row"><span class="ic">${I.users}</span><span class="nm">Мир «Деревня мечты»</span><span class="vl">3 дня</span></div>
        </div>
        <button class="btn btn-primary" style="width:100%;justify-content:center">${I.plus} Пригласить друга</button>
      </div>`;
    host.appendChild(c3);

    // мини-лица
    host.querySelectorAll('canvas').forEach((cv, i) => paintFace(cv, ['', '#ff7a18', '#4fbf5f', '#6fb2ff', '#c58cff'][i % 5], i % 3 === 0));
  }

  /* ---------------------------------------------------------------- Магазин */
  function renderShop() {
    const host = $('#shop-body');
    host.innerHTML = '';
    const layout = el('div', 'shop-layout');

    const leftCol = el('div', 'col-list');
    leftCol.appendChild(tabs(['Все', 'Cosmetics', 'Преимущества', 'Подписки'], S.tabShop, t => { S.tabShop = t; renderShop(); }));
    const grid = el('div', 'shop-cards');
    SHOP.forEach(p => {
      const c = el('div', 'shop-card');
      c.innerHTML = `
        <div class="pic" style="background:${p.bg || 'radial-gradient(70% 70% at 50% 42%,rgba(255,138,52,.18),rgba(0,0,0,0) 70%),linear-gradient(180deg,#1b1418,#120d0f)'}">
          ${p.badge ? `<span class="badge ${p.badge.c}">${p.badge.t}</span>` : ''}
          ${p.art}
        </div>
        <div class="body">
          <div class="nm">${p.n}</div>
          <div class="price"><b>${p.price}</b><button>Купить</button></div>
        </div>`;
      grid.appendChild(c);
    });
    leftCol.appendChild(grid);
    layout.appendChild(leftCol);

    const promoCol = el('div', 'shop-promo-col');
    const promo = el('div', 'promo-card');
    promo.innerHTML = `${CROWN}<h3>Премиум<span>+</span></h3>
      <p>Больше возможностей и бонусов!</p>
      <button class="btn">Узнать больше ${I.arrow}</button>`;
    promoCol.appendChild(promo);

    const info = el('div', 'pcard');
    info.innerHTML = `<h4 style="display:flex">Твои покупки <span class="r">2</span></h4>
      <div class="stat-list">
        <div class="stat-row"><span class="ic">${I.flame}</span><span class="nm">Косметика «Искры»</span><span class="vl">активно</span></div>
        <div class="stat-row"><span class="ic">${I.shield}</span><span class="nm">Набор плащей</span><span class="vl">активно</span></div>
      </div>
      <div class="kv" style="margin-top:10px"><span>Баланс жетов</span><b>340</b></div>`;
    promoCol.appendChild(info);
    layout.appendChild(promoCol);
    host.appendChild(layout);
  }

  /* ======================================================================
     ИГРА
     ====================================================================== */
  const INV = {
    equip: [
      { id: 130 }, { id: 104 }, { id: 131 }, { id: 132 },
      { id: 105, dur: 152 }, { id: 106, dur: 214 }, { id: 107, dur: 176 }, { id: 108, dur: 141 }
    ],
    offhand: { id: 148, count: 1 },
    main: [
      { id: 1, count: 64 }, { id: 1, count: 64 }, { id: 2, count: 48 }, { id: 4, count: 32 },
      { id: 120, count: 64 }, { id: 121, count: 32 }, { id: 122, count: 11 }, { id: 148, count: 32 },
      { id: 140, count: 9 }, { id: 141, count: 6 }, { id: 142, count: 3 }, { id: 123, count: 24 },
      { id: 149, count: 12 }, { id: 11, count: 3 }, { id: 165, count: 48 }, { id: 139, count: 7 },
      { id: 135, count: 4 }, { id: 138, count: 5 }, { id: 110, count: 18 }, { id: 111, count: 6 },
      { id: 113, count: 5 }, { id: 114, count: 2 }, { id: 102, count: 1, dur: 88 }, { id: 16, count: 1 },
      { id: 17, count: 1 }, { id: 5, count: 16 }, { id: 6, count: 40 }
    ],
    hotbar: [
      { id: 103, count: 1, dur: 132 }, { id: 151, count: 1, dur: 1266 }, { id: 102, count: 1, dur: 88 },
      { id: 148, count: 32 }, { id: 111, count: 6 }, { id: 110, count: 18 }, { id: 120, count: 64 },
      { id: 16, count: 1 }, { id: 11, count: 3 }
    ],
    craft: new Array(9).fill(null)
  };
  const cursor = { id: 0, count: 0, dur: 0 };

  const RECIPES = [
    { out: { id: 121, count: 4 }, p: [[0, 120], [3, 120]] },
    { out: { id: 16, count: 1 }, p: [[0, 120], [1, 120], [3, 120], [4, 120]] },
    { out: { id: 17, count: 1 }, p: [[0, 1], [1, 1], [2, 1], [3, 1], [5, 1], [6, 1], [7, 1], [8, 1]] },
    { out: { id: 148, count: 4 }, p: [[1, 123], [4, 121]] }
  ];

  function craftResult() {
    const filled = INV.craft.map((s, i) => s ? i + ':' + s.id : null).filter(Boolean);
    if (!filled.length) return null;
    for (const r of RECIPES) {
      const need = r.p.map(([i, id]) => i + ':' + id).sort().join('|');
      if (need === filled.sort().join('|')) return r.out;
    }
    return null;
  }

  function enterGame(title, isServer) {
    S.inGame = true; S.paused = false; S.invOpen = false; S.sessionStart = Date.now();
    $('#gameLayer').classList.add('on');
    $('#gameWorldTitle').textContent = title || 'Мой мир';
    $('#gameMode').textContent = isServer ? 'Мультиплеер' : 'Выживание';
    buildHud();
    buildInventory();
    toast('ESC — пауза · E — инвентарь · 1–9 — слот');
  }

  function leaveGame(to) {
    S.inGame = false; S.paused = false; S.invOpen = false;
    $('#gameLayer').classList.remove('on');
    $('#pause').classList.remove('on');
    $('#inv').classList.remove('on');
    if (to) { S.screen = to; render(); }
  }

  function slotHTML(stack, extraCls) {
    if (!stack || !stack.id) return `<button class="slot ${extraCls || ''}"></button>`;
    const it = ITEMS[stack.id];
    let dur = '';
    if (it.maxDur && stack.dur != null) {
      const p = Math.max(0, Math.min(1, stack.dur / it.maxDur));
      const cls = p > .5 ? '' : p > .25 ? 'mid' : 'low';
      dur = `<span class="dur"><i class="${cls}" style="width:${(p * 100).toFixed(0)}%"></i></span>`;
    }
    return `<button class="slot ${extraCls || ''}" data-id="${stack.id}">
      <img src="${icon(stack.id)}" alt="">
      ${stack.count > 1 ? `<span class="cnt">${stack.count}</span>` : ''}${dur}</button>`;
  }

  function buildHud() {
    const hud = $('#hud');
    hud.innerHTML = `
      <div class="top-left">
        <div class="pill">${I.clock} <span id="hud-clock">День 214 · 14:32</span></div>
        <div class="pill coords" id="hud-coords">X 128 · Y 68 · Z -342</div>
      </div>
      <div class="top-right">
        <button id="btn-inv">${I.bag} Инвентарь <b>E</b></button>
        <button id="btn-pause">${I.pause} Пауза <b>ESC</b></button>
      </div>
      <div class="crosshair"></div>
      <div class="hud-bottom">
        <div class="vitals">
          <div class="bars-group">
            <div class="stat-bar armor">${Array.from({ length: 10 }, (_, i) => `<i class="${i < 7 ? 'on' : ''}"></i>`).join('')}</div>
            <div class="stat-bar hearts">${Array.from({ length: 10 }, (_, i) => `<i class="${i < 8 ? 'on' : ''}"></i>`).join('')}</div>
          </div>
          <div class="bars-group" style="align-items:flex-end">
            <div class="stat-bar food">${Array.from({ length: 10 }, (_, i) => `<i class="${i < 8 ? 'on' : ''}"></i>`).join('')}</div>
          </div>
        </div>
        <div class="hotbar" id="hotbar"></div>
        <div class="xpbar"><i style="width:44%"></i><span class="lvl">42</span></div>
      </div>`;
    const hb = $('#hotbar');
    hb.innerHTML = INV.hotbar.map((s, i) => {
      const it = ITEMS[s.id];
      const dur = it.maxDur ? `<span class="dur"><i style="width:${(s.dur / it.maxDur * 100).toFixed(0)}%"></i></span>` : '';
      return `<div class="hbar-slot ${i === S.hotbarSel ? 'sel' : ''}" data-i="${i}">
        <span class="key">${i + 1}</span>
        <img src="${icon(s.id)}" alt="">
        ${s.count > 1 ? `<span class="cnt">${s.count}</span>` : ''}${dur}</div>`;
    }).join('');
    hb.querySelectorAll('.hbar-slot').forEach(sl => {
      sl.onclick = () => { S.hotbarSel = +sl.dataset.i; refreshHotbar(); };
    });
    $('#btn-pause').onclick = () => openPause();
    $('#btn-inv').onclick = () => openInventory();
  }

  function refreshHotbar() {
    document.querySelectorAll('#hotbar .hbar-slot').forEach(sl => {
      sl.classList.toggle('sel', +sl.dataset.i === S.hotbarSel);
    });
  }

  function openPause() {
    if (S.invOpen) return;
    S.paused = true;
    $('#gameWorld').classList.add('blur');
    $('#hud').classList.add('hidden');
    $('#pause').classList.add('on');
    const mins = Math.max(1, Math.round((Date.now() - S.sessionStart) / 60000));
    $('#session-time').textContent = mins + ' мин';
    const skin = window.SKIN_IMG;
    const cv = $('#pause-face');
    if (cv && skin) { cv.width = 8; cv.height = 8; paintFace(cv, null, false); }
  }

  function closePause() {
    S.paused = false;
    $('#gameWorld').classList.remove('blur');
    $('#hud').classList.remove('hidden');
    $('#pause').classList.remove('on');
  }

  function openInventory() {
    if (S.paused) closePause();
    S.invOpen = true;
    $('#inv').classList.add('on');
    $('#hud').classList.add('hidden');
    $('#gameWorld').classList.add('blur');
    buildInventory();
    initModel();
  }

  function closeInventory() {
    S.invOpen = false;
    $('#inv').classList.remove('on');
    $('#hud').classList.remove('hidden');
    $('#gameWorld').classList.remove('blur');
    hideTooltip();
  }

  let model = null;
  function initModel() {
    const cv = $('#model-canvas');
    if (!cv || !window.SKIN_IMG) return;
    if (model) { model.dispose(); model = null; }
    model = window.PlayerModel(cv, window.SKIN_IMG, { scale: 7.6, autoRotate: 0.55 });
  }

  /* --------------------------------------------------- инвентарь: отрисовка */
  function Equipment_ins() {
    const sum = INV.equip.reduce((n, s) => n + (s ? (ITEMS[s.id].ins || 0) : 0), 0);
    return Math.min(100, sum * 4);
  }

  function buildInventory() {
    const eqNames = ['Головной', 'Одежда', 'Штаны', 'Обувь', 'Шлем', 'Нагрудник', 'Поножи', 'Сапоги'];
    const eqIcons = [I.helmet, I.chest, I.legs, I.boots, I.helmet, I.chest, I.legs, I.boots];
    const body = $('#inv-body');
    if (!body) return;
    body.innerHTML = `
      <div class="inv-left">
        <div class="mc-panel" style="margin-bottom:12px">
          <h5>${I.users} Экипировка</h5>
          <div class="eq-grid">
            ${INV.equip.map((s, i) => `<div class="eq-col">
                <span class="lbl">${eqNames[i]}</span>
                ${slotHTML(s, 'eq-slot')}
              </div>`).join('')}
          </div>
        </div>
        <div class="mc-panel">
          <h5>${I.flame} Вторая рука</h5>
          <div style="display:flex;align-items:center;gap:10px">
            ${slotHTML(INV.offhand, 'off-slot')}
            <span style="font-size:11px;color:var(--dim-2);line-height:1.4">Факел освещает путь,<br>не занимая руку</span>
          </div>
        </div>
        <div class="mc-panel" style="margin-top:12px">
          <h5>${I.chevron} Управление</h5>
          <div class="stat-list">
            <div class="stat-row"><span class="nm">ЛКМ</span><span class="vl" style="font-size:11px;font-weight:700;color:var(--dim)">взять стак</span></div>
            <div class="stat-row"><span class="nm">ПКМ</span><span class="vl" style="font-size:11px;font-weight:700;color:var(--dim)">половину</span></div>
            <div class="stat-row"><span class="nm">Shift</span><span class="vl" style="font-size:11px;font-weight:700;color:var(--dim)">быстро</span></div>
            <div class="stat-row"><span class="nm">Q</span><span class="vl" style="font-size:11px;font-weight:700;color:var(--dim)">выбросить</span></div>
          </div>
          <div style="margin-top:10px;font-size:11px;color:var(--dim-2);line-height:1.45">
            Экипировка: ${INV.equip.filter(Boolean).length} / 8 слотов. Тепло ${Equipment_ins()} %.
          </div>
        </div>
      </div>

      <div class="inv-center">
        <div class="model-wrap">
          <div class="model-stage" id="model-stage"><canvas id="model-canvas"></canvas></div>
          <div class="hintline">${I.rotate} Потяните модель, чтобы повернуть</div>
        </div>
        <div class="mc-panel">
          <h5>${I.bag} Инвентарь</h5>
          <div class="grid-9" id="grid-main">${INV.main.map(s => slotHTML(s)).join('')}</div>
          <div style="height:10px"></div>
          <div class="grid-9" id="grid-hotbar">${INV.hotbar.map((s, i) => slotHTML(s, i === S.hotbarSel ? 'hotbar-mark' : '')).join('')}</div>
        </div>
      </div>

      <div class="inv-right">
        <div class="mc-panel">
          <h5>${I.shield} Состояние</h5>
          <div class="pstats">
            <div class="pstat"><span class="nm">Здоровье</span><span class="bar"><i style="width:80%;background:linear-gradient(90deg,#ff8f7f,#d8352a)"></i></span><span class="vl">8/10</span></div>
            <div class="pstat"><span class="nm">Броня</span><span class="bar"><i style="width:64%;background:linear-gradient(90deg,#dfe7f2,#8b96a6)"></i></span><span class="vl">64%</span></div>
            <div class="pstat"><span class="nm">Сытость</span><span class="bar"><i style="width:80%;background:linear-gradient(90deg,#ffd08a,#d08a12)"></i></span><span class="vl">16/20</span></div>
            <div class="pstat"><span class="nm">Тепло</span><span class="bar"><i style="width:38%;background:linear-gradient(90deg,#9fd0ff,#3a7bd5)"></i></span><span class="vl">38%</span></div>
            <div class="pstat"><span class="nm">Уровень</span><span class="bar"><i style="width:44%;background:linear-gradient(90deg,#9ef07a,#4fbe3f)"></i></span><span class="vl">42</span></div>
          </div>
        </div>

        <div class="mc-panel">
          <h5>${I.craft} Крафт 3 × 3</h5>
          <div style="display:flex;align-items:center;gap:12px;justify-content:center">
            <div class="craft-grid" id="grid-craft">${INV.craft.map(s => slotHTML(s, 'craft-slot')).join('')}</div>
            <div class="craft-arrow">${I.arrow}</div>
            <div class="craft-result">
              ${slotHTML(craftResult(), 'out')}
              <span style="font-size:9.5px;color:var(--dim-2);letter-spacing:.4px">РЕЗУЛЬТАТ</span>
            </div>
          </div>
        </div>

        <div class="mc-panel">
          <h5>${I.blocks} Быстрые действия</h5>
          <div style="display:grid;grid-template-columns:1fr 1fr;gap:7px">
            <button class="btn btn-ghost" id="sort-inv">Сортировать</button>
            <button class="btn btn-ghost" id="drop-inv">Выбросить</button>
          </div>
        </div>
      </div>`;

    bindSlots();
    $('#sort-inv').onclick = () => { INV.main.sort((a, b) => (a ? a.id : 999) - (b ? b.id : 999)); buildInventory(); initModel(); };
    $('#drop-inv').onclick = () => { if (cursor.id) { cursor.id = 0; cursor.count = 0; hideCursor(); buildInventory(); initModel(); } };
  }

  function stackOf(kind, i) {
    if (kind === 'main') return INV.main[i];
    if (kind === 'hotbar') return INV.hotbar[i];
    if (kind === 'craft') return INV.craft[i];
    if (kind === 'equip') return INV.equip[i];
    if (kind === 'off') return INV.offhand;
    if (kind === 'out') return craftResult();
    return null;
  }
  function setStack(kind, i, v) {
    if (kind === 'main') INV.main[i] = v;
    else if (kind === 'hotbar') INV.hotbar[i] = v;
    else if (kind === 'craft') INV.craft[i] = v;
    else if (kind === 'equip') INV.equip[i] = v;
    else if (kind === 'off') INV.offhand = v;
  }

  function bindSlots() {
    const sel = '#grid-main .slot, #grid-hotbar .slot, #grid-craft .slot, .eq-slot, .off-slot';
    document.querySelectorAll(sel).forEach((node, idx) => {
      let kind, i;
      if (node.parentElement.id === 'grid-main') { kind = 'main'; i = [...node.parentElement.children].indexOf(node); }
      else if (node.parentElement.id === 'grid-hotbar') { kind = 'hotbar'; i = [...node.parentElement.children].indexOf(node); }
      else if (node.parentElement.id === 'grid-craft') { kind = 'craft'; i = [...node.parentElement.children].indexOf(node); }
      else if (node.classList.contains('eq-slot')) { kind = 'equip'; i = [...document.querySelectorAll('.eq-slot')].indexOf(node); }
      else { kind = 'off'; i = 0; }

      node.onmouseenter = e => showTooltip(e, stackOf(kind, i) || (cursor.id ? cursor : null));
      node.onmousemove = e => positionTooltip(e);
      node.onmouseleave = hideTooltip;
      node.onclick = e => clickSlot(kind, i, e);
      node.oncontextmenu = e => { e.preventDefault(); clickSlot(kind, i, e, true); };
    });

    document.querySelectorAll('.slot.out').forEach(node => {
      node.onclick = () => takeResult();
    });
  }

  function clickSlot(kind, i, e, right) {
    let s = stackOf(kind, i);
    const cur = cursor;

    if (kind === 'out') { takeResult(); return; }

    if (!cur.id) {
      if (!s || !s.id) return;
      if (right) {
        const half = Math.ceil(s.count / 2);
        cursor.id = s.id; cursor.count = half; cursor.dur = s.dur || 0;
        s.count -= half;
        if (s.count <= 0) setStack(kind, i, null);
      } else {
        cursor.id = s.id; cursor.count = s.count; cursor.dur = s.dur || 0;
        setStack(kind, i, null);
      }
    } else {
      const def = ITEMS[cur.id];
      if (!s || !s.id) {
        if (right) {
          setStack(kind, i, { id: cur.id, count: 1, dur: cur.dur });
          cur.count--;
        } else {
          setStack(kind, i, { id: cur.id, count: cur.count, dur: cur.dur });
          cur.count = 0;
        }
        if (cur.count <= 0) { cur.id = 0; cur.count = 0; }
      } else if (s.id === cur.id) {
        const max = def.stack;
        const can = Math.max(0, Math.min(cur.count, max - s.count));
        s.count += can; cur.count -= can;
        if (cur.count <= 0) { cur.id = 0; cur.count = 0; }
      } else {
        const tmp = { id: s.id, count: s.count, dur: s.dur };
        setStack(kind, i, { id: cur.id, count: cur.count, dur: cur.dur });
        cursor.id = tmp.id; cursor.count = tmp.count; cursor.dur = tmp.dur;
      }
    }
    afterChange();
  }

  function takeResult() {
    const r = craftResult();
    if (!r) return;
    const def = ITEMS[r.id];
    if (cursor.id && (cursor.id !== r.id || cursor.count + r.count > def.stack)) return;
    cursor.id = r.id;
    cursor.count = (cursor.id === r.id ? cursor.count : 0) + r.count;
    cursor.dur = def.maxDur || 0;
    INV.craft.forEach((s, i) => { if (s) { s.count--; if (s.count <= 0) INV.craft[i] = null; } });
    afterChange();
    toast('Скрафчено: ' + def.name + (r.count > 1 ? ' ×' + r.count : ''));
  }

  function afterChange() {
    buildInventory();
    initModel();
    drawCursor();
    updateCraftPreview();
  }

  function updateCraftPreview() {
    const out = document.querySelector('.slot.out');
    if (!out) return;
    const r = craftResult();
    out.innerHTML = r ? `<img src="${icon(r.id)}" alt="">${r.count > 1 ? `<span class="cnt">${r.count}</span>` : ''}` : '';
    out.onclick = takeResult;
  }

  /* ------------------------------------------------------------- курсор/тултип */
  function drawCursor() {
    const c = $('#cursor-stack');
    if (!cursor.id) { c.style.display = 'none'; return; }
    const it = ITEMS[cursor.id];
    c.innerHTML = `<img src="${icon(cursor.id)}" alt="">${cursor.count > 1 ? `<span>${cursor.count}</span>` : ''}`;
    c.style.display = 'block';
  }
  function hideCursor() { $('#cursor-stack').style.display = 'none'; }

  document.addEventListener('mousemove', e => {
    if (cursor.id) {
      const c = $('#cursor-stack');
      c.style.left = (e.clientX - 21) + 'px';
      c.style.top = (e.clientY - 21) + 'px';
    }
    positionTooltip(e);
  });

  function showTooltip(e, stack) {
    const tt = $('#tooltip');
    if (!stack || !stack.id) { tooltipLock = false; tt.style.display = 'none'; return; }
    const it = ITEMS[stack.id];
    if (!it) { tt.style.display = 'none'; return; }
    let html = `<div class="tt-name ${it.cls}">${it.name}</div><div class="tt-type">${it.type}${it.stack > 1 ? ' · стак до ' + it.stack : ''}</div>`;
    if (it.desc) html += `<div class="tt-desc">${it.desc}</div>`;
    if (it.food) html += `<div class="tt-prop">Сытость +${it.food}</div>`;
    if (it.ins) html += `<div class="tt-prop">Тепло +${it.ins}</div>`;
    if (it.maxDur && stack.dur != null) {
      const p = Math.max(0, Math.min(1, stack.dur / it.maxDur));
      html += `<div class="tt-dur"><span>Прочность</span><span class="bar"><i style="width:${(p * 100).toFixed(0)}%"></i></span><span>${stack.dur} / ${it.maxDur}</span></div>`;
    }
    html += `<div class="tt-id">ID ${it.id}</div>`;
    tt.innerHTML = html;
    tt.style.display = 'block';
    positionTooltip(e);
  }
  let tooltipLock = false;
  function positionTooltip(e) {
    const tt = $('#tooltip');
    if (!tt || tt.style.display !== 'block' || !e) return;
    const w = tt.offsetWidth, h = tt.offsetHeight;
    let x = e.clientX + 16, y = e.clientY + 14;
    if (x + w > innerWidth - 8) x = e.clientX - w - 16;
    if (y + h > innerHeight - 8) y = innerHeight - h - 8;
    tt.style.left = x + 'px'; tt.style.top = y + 'px';
  }
  function hideTooltip() { const tt = $('#tooltip'); if (tt) tt.style.display = 'none'; }

  /* ----------------------------------------------------------------- тосты */
  function toast(text) {
    const host = $('#toasts');
    const t = el('div', 'toast', text);
    host.appendChild(t);
    setTimeout(() => { t.classList.add('fade'); setTimeout(() => t.remove(), 400); }, 2100);
  }

  /* ------------------------------------------------------------- клавиатура */
  document.addEventListener('keydown', e => {
    if (!S.inGame) return;
    if (e.key === 'Escape') {
      e.preventDefault();
      if (S.invOpen) { closeInventory(); return; }
      S.paused ? closePause() : openPause();
    } else if (e.key === 'e' || e.key === 'E' || e.key === 'и' || e.key === 'И') {
      if (S.paused) return;
      S.invOpen ? closeInventory() : openInventory();
    } else if (/^[1-9]$/.test(e.key) && !S.paused && !S.invOpen) {
      S.hotbarSel = +e.key - 1;
      refreshHotbar();
    } else if ((e.key === 'F1')) {
      e.preventDefault();
      S.hiddenHud = !S.hiddenHud;
      $('#hud').classList.toggle('hidden', S.hiddenHud);
    }
  });

  /* ------------------------------------------------------------------ старт */
  function boot() {
    $('#brand').innerHTML = LOGO + '<div><h1>LestingCraft</h1><span class="era">New Era</span></div>';

    // предзагрузка скина
    const skin = new Image();
    skin.onload = () => { window.SKIN_IMG = skin; initModel(); };
    skin.src = 'assets/skin.png';

    document.querySelectorAll('[data-icon]').forEach(n => { n.innerHTML = I[n.dataset.icon] || ''; });

    $('#side-back').innerHTML = I.back + ' Вернуться';
    $('#side-back').onclick = () => { S.screen = 'home'; render(); };

    // профиль-чип и кнопки окна
    $('#topbar-right').innerHTML = `
      <button class="profile-chip" id="chip-profile">
        <span class="ava"><canvas width="8" height="8" id="chip-face"></canvas></span>
        <span class="meta"><span class="name">EHOT_ЕНОТЫ4</span><span class="sub"><i></i>Бесплатно</span></span>
      </button>
      <div class="win-btns">
        <button title="Свернуть">${I.min}</button>
        <button title="Развернуть">${I.max}</button>
        <button class="close" title="Закрыть">${I.close}</button>
      </div>
      <div style="display:flex;gap:6px;margin-left:4px">
        <button class="icon-btn" title="Уведомления">${I.bell}<span class="dot"></span></button>
        <button class="icon-btn" title="Друзья">${I.users}</button>
      </div>`;
    $('#chip-profile').onclick = () => { S.screen = 'profile'; render(); };
    setTimeout(() => { const f = $('#chip-face'); if (f && window.SKIN_IMG) paintFace(f, null, false); }, 300);

    $('#play-main').onclick = () => enterGame('Мой мир');

    // кнопки паузы
    $('#pa-resume').onclick = closePause;
    $('#pa-inventory').onclick = openInventory;
    $('#pa-settings').onclick = () => { closePause(); leaveGame('settings'); };
    $('#pa-save').onclick = () => { toast('Мир сохранён'); };
    $('#pa-quit').onclick = () => leaveGame('home');
    $('#inv-close').onclick = closeInventory;

    render();
    setInterval(() => {
      const c = $('#hud-clock');
      if (c) {
        const t = new Date();
        c.textContent = 'День 214 · ' + String(t.getHours()).padStart(2, '0') + ':' + String(t.getMinutes()).padStart(2, '0');
      }
      const st = $('#session-time');
      if (st && S.paused) {
        const mins = Math.max(1, Math.round((Date.now() - S.sessionStart) / 60000));
        st.textContent = mins + ' мин';
      }
    }, 1000);
  }

  document.addEventListener('DOMContentLoaded', boot);
})();
