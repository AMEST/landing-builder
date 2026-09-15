import type { Block } from '../shared/types';

export interface TemplateDef {
  id: string;
  category: string;
  nameKey: string;
  descriptionKey: string;
  tree: Block;
}

function s(type: string, props: Record<string, unknown>, children?: Block[]): Block {
  return { id: `tpl_${type}_${Math.random().toString(36).slice(2, 8)}`, type, props, children };
}

/* ─────────────────────────── 1. HERO SECTIONS ─────────────────────────── */

const heroFullscreenMedia = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#111827', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '100', heightUnit: 'vh', maxWidth: '1200',
}, [
  s('heading', { text: 'Ваш главный заголовок', level: 1, align: 'center', color: '#ffffff' }),
  s('text', {
    html: '<p>Подзаголовок, который вовлекает посетителей и рассказывает, что именно вы предлагаете.</p>',
    align: 'center', color: '#d1d5db', bodySize: 18, h2Size: 24, h3Size: 20,
  }),
  s('button', { label: 'Начать сейчас', href: '#', variant: 'outline', size: 'lg' }),
]);

const heroSplitScreen = s('section', {
  padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '100', heightUnit: 'vh', maxWidth: '1200',
}, [
  s('columns', { gap: 0, ratio: '50/50' }, [
    s('section', {
      padding: 'lg', horizontalPadding: 'lg', contentAlign: 'center',
      background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '600',
    }, [
      s('heading', { text: 'Разделённый экран', level: 1, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>Чистая, сбалансированная раскладка с сильным визуальным образом. Идеально для современных лендингов.</p>',
        align: 'left', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
      s('button', { label: 'Подробнее', href: '#', variant: 'primary', size: 'md' }),
    ]),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'center',
      background: '#f3f4f6', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: 'Изображение героя', width: '100%', radius: 0, align: 'center' }),
    ]),
  ]),
]);

const heroMinimalism = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#f9fafb', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '100', heightUnit: 'vh', maxWidth: '1200',
}, [
  s('heading', { text: 'Смело. Просто. Красиво.', level: 1, align: 'center', color: '#111827' }),
  s('divider', { style: 'solid', color: '#111827' }),
  s('text', {
    html: '<p>Минимализм в лучшем виде. Дайте своему сообщению говорить через чистую типографику и осознанный воздух.</p>',
    align: 'center', color: '#6b7280', bodySize: 18, h2Size: 24, h3Size: 20,
  }),
]);

/* ─────────────────────────── 2. TYPOGRAPHY ─────────────────────────── */

const swissDesign = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('columns', { gap: 48, ratio: '30/70' }, [
    s('heading', { text: 'Швейцарский стиль', level: 1, align: 'left', color: '#111827' }),
    s('text', {
      html: '<p>Вдохновлено Международным типографским стилем. Большой воздух, асимметричная раскладка и строгая сетка создают премиальное, вневременное ощущение. Во главе — ясность и читаемость.</p><p>Каждый элемент дышит. Пустое пространство здесь важнее контента: оно ведёт взгляд по иерархии информации.</p>',
      align: 'left', color: '#374151', bodySize: 16, h2Size: 24, h3Size: 20,
    }),
  ]),
]);

const accentParagraphs = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '800',
}, [
  s('heading', { text: 'Контент с ритмом', level: 2, align: 'left', color: '#111827' }),
  s('text', {
    html: '<blockquote style="border-left: 4px solid #2563eb; padding-left: 24px; margin: 32px 0; font-size: 24px; line-height: 1.4; color: #1e40af; font-style: italic;">&laquo;Хороший дизайн — это как можно меньше дизайна. Меньше, но лучше.&raquo;</blockquote><p>Дитер Рамс, один из самых влиятельных дизайнеров XX века, понимал: сдержанность — это форма элегантности. Его десять принципов до сих пор ведут дизайнеров по всему миру.</p>',
    align: 'left', color: '#374151', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
  s('text', {
    html: '<ol style="list-style: none; padding: 0; counter-reset: item;"><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">01</span> Инновации &mdash; технологии меняются, и дизайн должен развиваться вместе с ними.</li><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">02</span> Полезность &mdash; продукт сначала должен быть полезным, только потом красивым.</li><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">03</span> Эстетика &mdash; эстетическое качество продукта неотделимо от его функциональности.</li><li style="counter-increment: item; padding: 12px 0; border-bottom: 1px solid #e5e7eb; font-size: 16px;"><span style="color: #2563eb; font-weight: 700; margin-right: 12px;">04</span> Честность &mdash; дизайн не должен манипулировать потребителем ложными обещаниями.</li></ol>',
    align: 'left', color: '#374151', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
]);

/* ─────────────────────────── 3. GRID & CARDS ─────────────────────────── */

const minimalistCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: 'Наши услуги', level: 2, align: 'center', color: '#111827' }),
  s('text', {
    html: '<p style="color: #6b7280; text-align: center; margin-bottom: 48px;">Чистая сетка для показа ваших лучших работ.</p>',
    align: 'center', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
  s('columns', { gap: 32, ratio: '50/50' }, [
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: 'Услуга 1', width: '100%', radius: 0, align: 'left' }),
      s('heading', { text: 'Дизайн', level: 3, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>Чистый, современный дизайн, который доносит ваше бренд-сообщение и оставляет впечатление.</p>',
        align: 'left', color: '#6b7280', bodySize: 14, h2Size: 24, h3Size: 20,
      }),
    ]),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: 'Услуга 2', width: '100%', radius: 0, align: 'left' }),
      s('heading', { text: 'Разработка', level: 3, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>Надёжные, масштабируемые решения на современных технологиях — производительность и стабильность.</p>',
        align: 'left', color: '#6b7280', bodySize: 14, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
]);

const masonryGrid = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: 'Галерея', level: 2, align: 'center', color: '#111827' }),
  s('html', {
    raw: `<div style="display: grid; grid-template-columns: repeat(3, 1fr); gap: 16px; margin-top: 32px;">
  <div style="grid-row: span 2; background: #e5e7eb; min-height: 320px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Изображение 1</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Изображение 2</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Изображение 3</div>
  <div style="grid-row: span 2; background: #e5e7eb; min-height: 320px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Изображение 4</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Изображение 5</div>
  <div style="background: #e5e7eb; min-height: 150px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Изображение 6</div>
</div>`,
  }),
]);

const brutalismCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#fbbf24', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: 'БРУТАЛЬНЫЕ КАРТОЧКИ', level: 2, align: 'center', color: '#000000' }),
  s('columns', { gap: 24, ratio: '50/50' }, [
    s('html', {
      raw: `<div style="background: #ffffff; border: 3px solid #000000; box-shadow: 8px 8px 0px #000000; padding: 32px;">
  <h3 style="margin: 0 0 12px; font-size: 24px; font-weight: 900; text-transform: uppercase;">Фича первая</h3>
  <p style="margin: 0; color: #374151; line-height: 1.6;">Чистый, бескомпромиссный дизайн: толстые рамки, жёсткие тени и дерзкая типографика.</p>
</div>`,
    }),
    s('html', {
      raw: `<div style="background: #ffffff; border: 3px solid #000000; box-shadow: 8px 8px 0px #000000; padding: 32px;">
  <h3 style="margin: 0 0 12px; font-size: 24px; font-weight: 900; text-transform: uppercase;">Фича вторая</h3>
  <p style="margin: 0; color: #374151; line-height: 1.6;">Без скруглений и градиентов — только уверенная структура, которая выделяется.</p>
</div>`,
    }),
  ]),
]);

const gradientCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#f8fafc', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: 'Наши преимущества', level: 2, align: 'center', color: '#0f172a' }),
  s('columns', { gap: 24, ratio: 'equal', columns: 3 }, [
    s('html', {
      raw: `<div style="background:#ffffff; border-radius:8px; box-shadow:0 4px 14px rgba(15,23,42,0.08); overflow:hidden;">
  <div style="height:4px; background:linear-gradient(90deg,#6366f1,#22d3ee);"></div>
  <div style="padding:28px 24px;">
    <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">Заголовок первый</h3>
    <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">Короткое описание преимущества, укладывающееся в пару строк.</p>
  </div>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#ffffff; border-radius:8px; box-shadow:0 4px 14px rgba(15,23,42,0.08); overflow:hidden;">
  <div style="height:4px; background:linear-gradient(90deg,#6366f1,#22d3ee);"></div>
  <div style="padding:28px 24px;">
    <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">Заголовок второй</h3>
    <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">Ещё одно важное преимущество, которое стоит подчеркнуть.</p>
  </div>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#ffffff; border-radius:8px; box-shadow:0 4px 14px rgba(15,23,42,0.08); overflow:hidden;">
  <div style="height:4px; background:linear-gradient(90deg,#6366f1,#22d3ee);"></div>
  <div style="padding:28px 24px;">
    <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">Заголовок третий</h3>
    <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">И третье преимущество, завершающее общее впечатление.</p>
  </div>
</div>`,
    }),
  ]),
]);

const rowsCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: 'Почему мы', level: 2, align: 'center', color: '#0f172a' }),
  s('columns', { gap: 24, ratio: '30/70' }, [
    s('heading', { text: '01', level: 1, align: 'left', color: '#6366f1' }),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: 'Дизайн', level: 3, align: 'left', color: '#0f172a' }),
      s('text', {
        html: '<p>Продумываем структуру и подачу, чтобы страница читалась легко и приводила к нужному действию.</p>',
        align: 'left', color: '#475569', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
  s('divider', { style: 'solid', color: '#e2e8f0' }),
  s('columns', { gap: 24, ratio: '30/70' }, [
    s('heading', { text: '02', level: 1, align: 'left', color: '#6366f1' }),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: 'Разработка', level: 3, align: 'left', color: '#0f172a' }),
      s('text', {
        html: '<p>Собираем быстрые и аккуратные страницы, которые корректно выглядят на любых экранах.</p>',
        align: 'left', color: '#475569', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
  s('divider', { style: 'solid', color: '#e2e8f0' }),
  s('columns', { gap: 24, ratio: '30/70' }, [
    s('heading', { text: '03', level: 1, align: 'left', color: '#6366f1' }),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: 'Запуск', level: 3, align: 'left', color: '#0f172a' }),
      s('text', {
        html: '<p>Публикуем, проверяем работу форм и аналитики и помогаем с первыми правками.</p>',
        align: 'left', color: '#475569', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
    ]),
  ]),
]);

const softCards = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('heading', { text: 'Наши услуги', level: 2, align: 'center', color: '#0f172a' }),
  s('columns', { gap: 24, ratio: 'equal', columns: 3 }, [
    s('html', {
      raw: `<div style="background:#f1f5f9; border-radius:12px; padding:28px; text-align:center;">
  <div style="width:52px; height:52px; margin:0 auto 16px; border-radius:50%; background:#6366f1; color:#ffffff; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:20px;">A</div>
  <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">Услуга первая</h3>
  <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">Что делаем и какую задачу решаем — коротко и по делу.</p>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#f1f5f9; border-radius:12px; padding:28px; text-align:center;">
  <div style="width:52px; height:52px; margin:0 auto 16px; border-radius:50%; background:#6366f1; color:#ffffff; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:20px;">B</div>
  <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">Услуга вторая</h3>
  <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">Второе направление работ: описание пользы для клиента.</p>
</div>`,
    }),
    s('html', {
      raw: `<div style="background:#f1f5f9; border-radius:12px; padding:28px; text-align:center;">
  <div style="width:52px; height:52px; margin:0 auto 16px; border-radius:50%; background:#6366f1; color:#ffffff; display:flex; align-items:center; justify-content:center; font-weight:700; font-size:20px;">C</div>
  <h3 style="margin:0 0 10px; font-size:18px; font-weight:700; color:#0f172a;">Услуга третья</h3>
  <p style="margin:0; color:#475569; line-height:1.6; font-size:15px;">Третье направление: оставляем то, что действительно работает.</p>
</div>`,
    }),
  ]),
]);

/* ─────────────────────────── 4. GALLERIES ─────────────────────────── */

const carouselEdge = s('section', {
  padding: 'lg', horizontalPadding: 'none', contentAlign: 'center',
  background: '#111827', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1400',
}, [
  s('heading', { text: 'Бесконечная прокрутка', level: 2, align: 'center', color: '#ffffff' }),
  s('html', {
    raw: `<div style="overflow-x: auto; display: flex; gap: 16px; padding: 24px 0; scroll-snap-type: x mandatory; -webkit-overflow-scrolling: touch;">
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Слайд 1</div>
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Слайд 2</div>
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Слайд 3</div>
  <div style="flex: 0 0 70vw; scroll-snap-align: center; background: #374151; min-height: 300px; border-radius: 4px; display: flex; align-items: center; justify-content: center; color: #9ca3af; font-size: 14px;">Слайд 4</div>
</div>`,
  }),
]);

const textImageParallax = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'stretch',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
}, [
  s('columns', { gap: 48, ratio: '50/50' }, [
    s('section', {
      padding: 'md', horizontalPadding: 'none', contentAlign: 'stretch',
      background: 'transparent', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('heading', { text: 'Многослойная история', level: 2, align: 'left', color: '#111827' }),
      s('text', {
        html: '<p>Картинки и текст, взаимодействуя, создают глубину. Асимметричная раскладка соединяет сильную типографику с визуалом для погружающего чтения.</p>',
        align: 'left', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
      }),
      s('button', { label: 'Узнать больше', href: '#', variant: 'primary', size: 'md' }),
    ]),
    s('section', {
      padding: 'none', horizontalPadding: 'none', contentAlign: 'center',
      background: '#f3f4f6', backgroundImage: '', backgroundSize: 'cover',
      width: '100', widthUnit: '%', height: '400', heightUnit: 'px', maxWidth: '1200',
    }, [
      s('image', { src: '', alt: 'Особенное изображение', width: '100%', radius: 0, align: 'center' }),
    ]),
  ]),
]);

/* ─────────────────────────── 5. UI ELEMENTS ─────────────────────────── */

const transparentForm = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#f9fafb', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '800',
}, [
  s('heading', { text: 'Связаться', level: 2, align: 'center', color: '#111827' }),
  s('html', {
    raw: `<div style="max-width: 480px; margin: 0 auto; display: flex; flex-direction: column; gap: 24px; padding: 48px 0;">
  <div style="border-bottom: 1px solid #d1d5db; padding: 8px 0;">
    <input type="text" placeholder="Ваше имя" style="width: 100%; border: none; outline: none; background: transparent; font-size: 16px; padding: 8px 0; color: #111827;" />
  </div>
  <div style="border-bottom: 1px solid #d1d5db; padding: 8px 0;">
    <input type="email" placeholder="Электронная почта" style="width: 100%; border: none; outline: none; background: transparent; font-size: 16px; padding: 8px 0; color: #111827;" />
  </div>
  <div style="border-bottom: 1px solid #d1d5db; padding: 8px 0;">
    <textarea placeholder="Ваше сообщение" rows="3" style="width: 100%; border: none; outline: none; background: transparent; font-size: 16px; padding: 8px 0; color: #111827; resize: vertical; font-family: inherit;"></textarea>
  </div>
  <div style="padding-top: 8px; text-align: center;">
    <a href="#" style="display: inline-block; padding: 12px 32px; background: #111827; color: #ffffff; text-decoration: none; font-size: 16px; font-weight: 500; transition: background 0.2s;">Отправить</a>
  </div>
</div>`,
  }),
]);

const monolithicForm = s('section', {
  padding: 'lg', horizontalPadding: 'md', contentAlign: 'center',
  background: '#ffffff', backgroundImage: '', backgroundSize: 'cover',
  width: '100', widthUnit: '%', height: '', heightUnit: 'px', maxWidth: '800',
}, [
  s('heading', { text: 'Свяжитесь с нами', level: 2, align: 'center', color: '#111827' }),
  s('text', {
    html: '<p style="text-align: center; color: #6b7280; margin-bottom: 32px;">Заполните форму — мы свяжемся с вами в течение 24 часов.</p>',
    align: 'center', color: '#6b7280', bodySize: 16, h2Size: 24, h3Size: 20,
  }),
  s('html', {
    raw: `<div style="max-width: 480px; margin: 0 auto; background: #f9fafb; border: 1px solid #e5e7eb; border-radius: 8px; padding: 32px; display: flex; flex-direction: column; gap: 20px;">
  <div>
    <label style="display: block; font-size: 14px; font-weight: 500; color: #374151; margin-bottom: 6px;">Имя</label>
    <input type="text" placeholder="Иван Петров" style="width: 100%; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; font-size: 15px; outline: none; background: #ffffff; box-sizing: border-box;" />
  </div>
  <div>
    <label style="display: block; font-size: 14px; font-weight: 500; color: #374151; margin-bottom: 6px;">Почта</label>
    <input type="email" placeholder="ivan@example.com" style="width: 100%; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; font-size: 15px; outline: none; background: #ffffff; box-sizing: border-box;" />
  </div>
  <div>
    <label style="display: block; font-size: 14px; font-weight: 500; color: #374151; margin-bottom: 6px;">Сообщение</label>
    <textarea placeholder="Чем можем помочь?" rows="4" style="width: 100%; border: 1px solid #d1d5db; border-radius: 6px; padding: 10px 14px; font-size: 15px; outline: none; background: #ffffff; resize: vertical; font-family: inherit; box-sizing: border-box;"></textarea>
  </div>
  <button style="width: 100%; padding: 12px; background: #2563eb; color: #ffffff; border: none; border-radius: 6px; font-size: 16px; font-weight: 500; cursor: pointer; transition: background 0.2s;">Отправить</button>
</div>`,
  }),
]);

/* ─────────────────────────── EXPORT ─────────────────────────── */

export const templateCategories = [
  { id: 'hero', nameKey: 'templates.cat.hero' },
  { id: 'typography', nameKey: 'templates.cat.typography' },
  { id: 'cards', nameKey: 'templates.cat.cards' },
  { id: 'gallery', nameKey: 'templates.cat.gallery' },
  { id: 'forms', nameKey: 'templates.cat.forms' },
];

export const templates: TemplateDef[] = [
  { id: 'hero-fullscreen', category: 'hero', nameKey: 'templates.heroFullscreen.name', descriptionKey: 'templates.heroFullscreen.desc', tree: heroFullscreenMedia },
  { id: 'hero-split', category: 'hero', nameKey: 'templates.heroSplit.name', descriptionKey: 'templates.heroSplit.desc', tree: heroSplitScreen },
  { id: 'hero-minimal', category: 'hero', nameKey: 'templates.heroMinimal.name', descriptionKey: 'templates.heroMinimal.desc', tree: heroMinimalism },
  { id: 'typo-swiss', category: 'typography', nameKey: 'templates.swiss.name', descriptionKey: 'templates.swiss.desc', tree: swissDesign },
  { id: 'typo-accent', category: 'typography', nameKey: 'templates.accent.name', descriptionKey: 'templates.accent.desc', tree: accentParagraphs },
  { id: 'cards-flat', category: 'cards', nameKey: 'templates.flatCards.name', descriptionKey: 'templates.flatCards.desc', tree: minimalistCards },
  { id: 'cards-masonry', category: 'cards', nameKey: 'templates.masonry.name', descriptionKey: 'templates.masonry.desc', tree: masonryGrid },
  { id: 'cards-brutal', category: 'cards', nameKey: 'templates.brutal.name', descriptionKey: 'templates.brutal.desc', tree: brutalismCards },
  { id: 'cards-gradient', category: 'cards', nameKey: 'templates.gradientCards.name', descriptionKey: 'templates.gradientCards.desc', tree: gradientCards },
  { id: 'cards-rows', category: 'cards', nameKey: 'templates.rowsCards.name', descriptionKey: 'templates.rowsCards.desc', tree: rowsCards },
  { id: 'cards-soft', category: 'cards', nameKey: 'templates.softCards.name', descriptionKey: 'templates.softCards.desc', tree: softCards },
  { id: 'gallery-carousel', category: 'gallery', nameKey: 'templates.carousel.name', descriptionKey: 'templates.carousel.desc', tree: carouselEdge },
  { id: 'gallery-parallax', category: 'gallery', nameKey: 'templates.parallax.name', descriptionKey: 'templates.parallax.desc', tree: textImageParallax },
  { id: 'form-minimal', category: 'forms', nameKey: 'templates.formMinimal.name', descriptionKey: 'templates.formMinimal.desc', tree: transparentForm },
  { id: 'form-solid', category: 'forms', nameKey: 'templates.formSolid.name', descriptionKey: 'templates.formSolid.desc', tree: monolithicForm },
];
